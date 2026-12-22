using System.Globalization;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Answering;

/// <summary>What a tool call showed the agent: the text of the tool result and the passages it added.</summary>
/// <param name="Text">The tool result the model reads.</param>
/// <param name="Passages">Chunk ids of the new passages (a <c>read</c> passage is <c>read:first-id..last-id</c>).</param>
/// <param name="Tokens">Tokens of the new passages.</param>
/// <param name="Error">Why the call was refused (bad id, empty query); null when it ran.</param>
public sealed record AgentToolResult(string Text, IReadOnlyList<string> Passages, int Tokens, string? Error = null);

/// <summary>
/// The passages an agent has seen (spec 06 §6, EXP-12): every <c>search</c> and <c>read</c> result is rendered as the
/// numbered passages of RAG (spec 06 §2: paragraph ids, book and chapter header) and kept, so the final answer is checked
/// and judged against all of them, as a RAG answer is against its context. A paragraph piece already shown is not shown
/// again (a later search often finds the same chunks): the result says how many were left out, which also tells the
/// model that its new search found nothing new.
/// </summary>
public sealed class AgentContext(Func<string, Edition?> editions, ITokenCounter tokens)
{
    /// <summary>The most paragraphs one <c>read</c> shows besides the one asked for.</summary>
    public const int MaxRead = 10;

    private readonly List<Passage> _passages = [];
    private readonly List<PassageSegment> _shown = [];

    public IReadOnlyList<Passage> Passages => _passages;

    /// <summary>The ids of every paragraph shown so far.</summary>
    public IReadOnlySet<string> ParagraphIds => _shown.Select(s => s.Paragraph.ToString()).ToHashSet(StringComparer.Ordinal);

    /// <summary>
    /// Adds the top <paramref name="k"/> of a ranked list within <paramref name="budget"/> tokens of new text (the
    /// first passage that does not fit ends the list, as in RAG context assembly); chunks with nothing new are skipped
    /// and counted.
    /// </summary>
    public AgentToolResult AddSearch(IReadOnlyList<Chunk> ranked, int k, int budget)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var added = new List<Passage>();
        var skipped = 0;
        var used = 0;
        foreach (var chunk in ranked.Take(k))
        {
            var edition = editions(chunk.Edition) ?? throw new ArgumentException($"No edition '{chunk.Edition}' for chunk {chunk.Id}.", nameof(ranked));
            var segments = ContextAssembler.Segments(chunk, edition).Where(s => !IsShown(s)).ToList();
            if (segments.Count == 0)
            {
                skipped++;
                continue;
            }

            var passage = Render(chunk, edition, segments, _passages.Count + added.Count + 1);
            if (used + passage.Tokens > budget)
            {
                break;
            }

            used += passage.Tokens;
            _shown.AddRange(segments);
            added.Add(passage);
        }

        _passages.AddRange(added);
        var text = added.Count == 0
            ? (skipped > 0 ? Invariant($"No new passages: the {skipped} best matches were shown before.") : "No passages found.")
            : string.Join("\n\n", added.Select(p => p.Text)) + (skipped > 0 ? Invariant($"\n\n({skipped} more matches were shown before.)") : "");
        return new AgentToolResult(text, [.. added.Select(p => p.Chunk.Id)], used);
    }

    /// <summary>
    /// Adds the paragraph <paramref name="id"/> and <paramref name="n"/> paragraphs after it in its chapter (before it
    /// when <paramref name="n"/> is negative; at most <see cref="MaxRead"/>). Paragraphs already shown whole are left
    /// out; a paragraph shown only in part (a chunk cut it) is shown whole.
    /// </summary>
    public AgentToolResult AddRead(string id, int n)
    {
        if (!ParagraphId.TryParse(id?.Trim(), out var paragraphId))
        {
            return Refuse($"'{id}' is not a paragraph id; ids look like oz/en/c04/p015.");
        }

        var edition = editions(paragraphId.Edition);
        var paragraph = edition?.FindParagraph(paragraphId);
        if (edition is null || paragraph is null)
        {
            return Refuse($"There is no paragraph {paragraphId}: use an id that a passage showed.");
        }

        n = Math.Clamp(n, -MaxRead, MaxRead);
        var chapter = edition.GetChapter(paragraph);
        var at = paragraphId.Paragraph - 1;
        var first = n < 0 ? Math.Max(0, at + n) : at;
        var last = n < 0 ? at : Math.Min(chapter.Paragraphs.Count - 1, at + n);
        var all = chapter.Paragraphs.Skip(first).Take(last - first + 1).ToList();
        var fresh = all.Where(p => !IsShown(new PassageSegment(p.Id, p.Start, p.End, p.Text))).ToList();
        if (fresh.Count == 0)
        {
            return new AgentToolResult(Invariant($"Nothing new: {all[0].Id}..{all[^1].Id} were shown before."), [], 0);
        }

        var (chunk, segments) = ReadPassage(edition, chapter, fresh);
        var passage = Render(chunk, edition, segments, _passages.Count + 1);
        _shown.AddRange(segments);
        _passages.Add(passage);
        var note = fresh.Count < all.Count ? Invariant($"\n\n({all.Count - fresh.Count} of the {all.Count} paragraphs were shown before.)") : "";
        var endNote = n >= 0 && last == chapter.Paragraphs.Count - 1 ? "\n\n(End of the chapter.)" : "";
        return new AgentToolResult(passage.Text + note + endNote, [chunk.Id], passage.Tokens);
    }

    /// <summary>
    /// The passage of a <c>read</c>: whole paragraphs of one chapter as a chunk with the id
    /// <c>read:&lt;first&gt;..&lt;last&gt;</c> (the span from the first to the last) and one segment per paragraph.
    /// The paragraphs left out because they were shown before are not in <paramref name="paragraphs"/>, so the list can
    /// have gaps. <c>lab eval answers --api</c> rebuilds a service's <c>read</c> passages with it (spec 09 §6).
    /// </summary>
    public static (Chunk Chunk, IReadOnlyList<PassageSegment> Segments) ReadPassage(Edition edition, Chapter chapter, IReadOnlyList<Paragraph> paragraphs)
    {
        ArgumentNullException.ThrowIfNull(edition);
        ArgumentNullException.ThrowIfNull(chapter);
        ArgumentNullException.ThrowIfNull(paragraphs);
        if (paragraphs.Count == 0)
        {
            throw new ArgumentException("A read passage needs at least one paragraph.", nameof(paragraphs));
        }

        var start = paragraphs[0].Start;
        var end = paragraphs[^1].End;
        var chunk = new Chunk(
            $"read:{paragraphs[0].Id}..{paragraphs[^1].Id}", edition.Id, chapter.Number, start, end, edition.Text[start..end], 0, [.. paragraphs.Select(p => p.Id)]);
        return (chunk, [.. paragraphs.Select(p => new PassageSegment(p.Id, p.Start, p.End, p.Text.Trim()))]);
    }

    /// <summary>The answer context: every passage shown, in the order the agent saw them.</summary>
    public AnswerContext ToAnswerContext()
    {
        var tokenSum = _passages.Sum(p => p.Tokens);
        return new AnswerContext([.. _passages], tokenSum, tokenSum, PassageOrders.Rank);
    }

    private bool IsShown(PassageSegment s) => _shown.Any(x => x.Paragraph == s.Paragraph && x.Start <= s.Start && s.End <= x.End);

    private Passage Render(Chunk chunk, Edition edition, IReadOnlyList<PassageSegment> segments, int number)
    {
        var text = ContextAssembler.RenderPassage(number, edition, chunk, segments);
        return new Passage(number, chunk, number, edition.Title, edition.Chapters[chunk.Chapter - 1].Title, segments, text, tokens.CountTokens(text));
    }

    private static AgentToolResult Refuse(string error) => new($"Error: {error}", [], 0, error);

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
