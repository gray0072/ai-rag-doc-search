using System.Globalization;
using System.Text;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Answering;

/// <summary>A piece of a paragraph inside a passage: the citable unit the answer model sees with its id.</summary>
public sealed record PassageSegment(ParagraphId Paragraph, int Start, int End, string Text);

/// <summary>
/// One numbered passage of an answer prompt: a retrieved chunk cut into its paragraphs, each prefixed with its id, under
/// a header with the book and chapter title (spec 06 §2).
/// </summary>
public sealed record Passage(int Number, Chunk Chunk, int Rank, string BookTitle, string ChapterTitle, IReadOnlyList<PassageSegment> Segments, string Text, int Tokens);

/// <summary>The passages an answer model gets, in prompt order, and what they cost.</summary>
public sealed record AnswerContext(IReadOnlyList<Passage> Passages, int Tokens, int Budget, string Order)
{
    public static AnswerContext Empty { get; } = new([], 0, 0, PassageOrders.Rank);

    /// <summary>The ids of every paragraph shown, the only ids an answer may cite.</summary>
    public IReadOnlySet<string> ParagraphIds { get; } = Passages.SelectMany(p => p.Segments).Select(s => s.Paragraph.ToString()).ToHashSet(StringComparer.Ordinal);

    /// <summary>The chunks in prompt order.</summary>
    public IReadOnlyList<Chunk> Chunks => [.. Passages.Select(p => p.Chunk)];

    /// <summary>The passage block of the prompt.</summary>
    public string Render() => string.Join("\n\n", Passages.Select(p => p.Text));

    /// <summary>The text shown for a paragraph id (its segments joined), or null when it is not in the context.</summary>
    public string? TextOf(string paragraphId) =>
        Passages.SelectMany(p => p.Segments).Where(s => s.Paragraph.ToString() == paragraphId).Select(s => s.Text).ToList() is { Count: > 0 } texts
            ? string.Join(" ", texts)
            : null;
}

public static class PassageOrders
{
    /// <summary>Best passage first.</summary>
    public const string Rank = "rank";

    /// <summary>In reading order of the book (edition, then position): a story told in order.</summary>
    public const string Book = "book";

    public static IReadOnlyList<string> All { get; } = [Rank, Book];
}

/// <summary>
/// Context assembly of spec 06 §2: the top <c>k</c> retrieved chunks in rank order while they fit into the token
/// budget (the first that does not fit ends the list, as in <c>recall@B</c>), then ordered by rank or by position in the
/// book. A paragraph piece already shown by an earlier passage (chunks overlap by a paragraph) is not repeated, and a
/// chunk with nothing new is skipped. The budget counts the rendered passages, headers and ids included: what the model
/// is sent.
/// </summary>
public static class ContextAssembler
{
    public static AnswerContext Assemble(
        IReadOnlyList<Chunk> ranked, Func<string, Edition?> editions, int k, int budget, string order, ITokenCounter tokens)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(tokens);
        if (!PassageOrders.All.Contains(order))
        {
            throw new ArgumentException($"Unknown passage order '{order}'; orders: {string.Join(", ", PassageOrders.All)}.", nameof(order));
        }

        var shown = new List<(ParagraphId Paragraph, int Start, int End)>();
        var selected = new List<(Chunk Chunk, int Rank, Edition Edition, IReadOnlyList<PassageSegment> Segments)>();
        var used = 0;
        for (var i = 0; i < Math.Min(k, ranked.Count); i++)
        {
            var chunk = ranked[i];
            var edition = editions(chunk.Edition) ?? throw new ArgumentException($"No edition '{chunk.Edition}' for chunk {chunk.Id}.", nameof(editions));
            var segments = Segments(chunk, edition)
                .Where(s => !shown.Any(x => x.Paragraph == s.Paragraph && x.Start <= s.Start && s.End <= x.End))
                .ToList();
            if (segments.Count == 0)
            {
                continue;
            }

            var cost = tokens.CountTokens(Render(0, edition, chunk, segments));
            if (used + cost > budget)
            {
                break;
            }

            used += cost;
            shown.AddRange(segments.Select(s => (s.Paragraph, s.Start, s.End)));
            selected.Add((chunk, i + 1, edition, segments));
        }

        if (order == PassageOrders.Book)
        {
            selected = [.. selected.OrderBy(s => s.Chunk.Edition, StringComparer.Ordinal).ThenBy(s => s.Chunk.Start)];
        }

        var passages = selected
            .Select((s, n) =>
            {
                var text = Render(n + 1, s.Edition, s.Chunk, s.Segments);
                return new Passage(n + 1, s.Chunk, s.Rank, s.Edition.Title, s.Edition.Chapters[s.Chunk.Chapter - 1].Title, s.Segments, text, tokens.CountTokens(text));
            })
            .ToList();
        return new AnswerContext(passages, passages.Sum(p => p.Tokens), budget, order);
    }

    /// <summary>The paragraphs a chunk overlaps, each cut to the chunk's span.</summary>
    public static IReadOnlyList<PassageSegment> Segments(Chunk chunk, Edition edition)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        ArgumentNullException.ThrowIfNull(edition);
        var segments = new List<PassageSegment>();
        foreach (var id in chunk.Paragraphs)
        {
            var paragraph = edition.FindParagraph(id);
            if (paragraph is null)
            {
                continue;
            }

            var start = Math.Max(chunk.Start, paragraph.Start);
            var end = Math.Min(chunk.End, paragraph.End);
            if (end > start)
            {
                segments.Add(new PassageSegment(id, start, end, edition.Text[start..end].Trim()));
            }
        }

        return segments;
    }

    private static string Render(int number, Edition edition, Chunk chunk, IReadOnlyList<PassageSegment> segments)
    {
        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"Passage {number}: {edition.Title}, {edition.Chapters[chunk.Chapter - 1].Title}");
        foreach (var s in segments)
        {
            text.Append('\n').Append('[').Append(s.Paragraph.ToString()).Append("] ").Append(s.Text);
        }

        return text.ToString();
    }
}
