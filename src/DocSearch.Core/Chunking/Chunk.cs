using DocSearch.Core.Corpus;

namespace DocSearch.Core.Chunking;

/// <summary>
/// A piece of an edition that is embedded and retrieved (spec 04 §1, FR-I2). <see cref="Start"/> and
/// <see cref="End"/> are character offsets into <see cref="Corpus.Edition.Text"/> of <see cref="Edition"/>, so a chunk is
/// matched to evidence spans by offsets, whatever the strategy: <c>edition.Text[Start..End] == Text</c>.
/// </summary>
/// <remarks>
/// The span that is <em>indexed</em> (embedded, or scored by BM25) is the <see cref="MatchText"/>. For most strategies it is
/// the chunk itself. <c>sentence-window</c> and <c>parent-child</c> index a small piece and return a larger one: the
/// match is one sentence or a child chunk, the chunk is its window or its parent. Metrics and token budgets always use
/// the returned chunk, because that is what an answer model reads. Enrichment (spec 04 §3) adds an
/// <see cref="IndexPrefix"/> before the match when it is indexed: a header line or an LLM-written context. The prefix
/// helps the search find the chunk; the answer model never sees it.
/// </remarks>
public sealed class Chunk
{
    public Chunk(string id, string edition, int chapter, int start, int end, string text, int tokens, IReadOnlyList<ParagraphId> paragraphs)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(edition);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(paragraphs);
        if (end < start || end - start != text.Length)
        {
            throw new ArgumentException($"Chunk {id}: the span {start}..{end} does not fit a text of {text.Length} characters.", nameof(text));
        }

        Id = id;
        Edition = edition;
        Chapter = chapter;
        Start = start;
        End = end;
        Text = text;
        Tokens = tokens;
        Paragraphs = paragraphs;
        MatchStart = start;
        MatchEnd = end;
        MatchText = text;
        MatchTokens = tokens;
    }

    /// <summary>Chapter id and a 1-based number within the chapter: <c>oz/en/c02#003</c>.</summary>
    public string Id { get; }

    /// <summary>Edition id, <c>oz/en</c>.</summary>
    public string Edition { get; }

    public string Book => Edition[..Edition.IndexOf('/', StringComparison.Ordinal)];

    /// <summary>Language of the edition, <c>en</c>.</summary>
    public string Language => Edition[(Edition.IndexOf('/', StringComparison.Ordinal) + 1)..];

    /// <summary>1-based chapter number (the <c>cNN</c> of paragraph ids).</summary>
    public int Chapter { get; }

    public int Start { get; }

    /// <summary>Exclusive end offset.</summary>
    public int End { get; }

    public string Text { get; }

    /// <summary>Tokens of <see cref="Text"/> in the neutral tokenizer (spec 02 §5): what the chunk costs in a prompt.</summary>
    public int Tokens { get; }

    /// <summary>The paragraphs the chunk overlaps, in order; the first and last may be covered only in part.</summary>
    public IReadOnlyList<ParagraphId> Paragraphs { get; }

    /// <summary>Start of the indexed span; equal to <see cref="Start"/> unless the chunk is an expansion of a smaller match.</summary>
    public int MatchStart { get; private init; }

    /// <summary>Exclusive end of the indexed span.</summary>
    public int MatchEnd { get; private init; }

    /// <summary>The text that is embedded or scored by BM25.</summary>
    public string MatchText { get; private init; }

    /// <summary>Tokens of <see cref="MatchText"/>: what indexing the chunk costs.</summary>
    public int MatchTokens { get; private init; }

    /// <summary>Enrichment placed before <see cref="MatchText"/> when the chunk is indexed (spec 04 §3); empty: none.</summary>
    public string IndexPrefix { get; private init; } = "";

    /// <summary>Tokens of <see cref="IndexPrefix"/>.</summary>
    public int IndexPrefixTokens { get; private init; }

    /// <summary>What is embedded and scored by BM25: the prefix, an empty line, the match.</summary>
    public string IndexText => IndexPrefix.Length == 0 ? MatchText : $"{IndexPrefix}\n\n{MatchText}";

    /// <summary>Tokens of <see cref="IndexText"/> (the separator not counted): what indexing the chunk costs.</summary>
    public int IndexTokens => MatchTokens + IndexPrefixTokens;

    /// <summary>True when the indexed span is smaller than the returned chunk (<c>sentence-window</c>, <c>parent-child</c>).</summary>
    public bool IsExpanded => MatchStart != Start || MatchEnd != End;

    /// <summary>
    /// This chunk indexed by a smaller piece of itself: <paramref name="text"/> at <paramref name="start"/> must lie
    /// inside the chunk.
    /// </summary>
    public Chunk WithMatch(int start, string text, int tokens)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (start < Start || start + text.Length > End)
        {
            throw new ArgumentException($"Chunk {Id}: the match {start}..{start + text.Length} is outside the chunk {Start}..{End}.", nameof(start));
        }

        return new Chunk(Id, Edition, Chapter, Start, End, Text, Tokens, Paragraphs)
        {
            MatchStart = start,
            MatchEnd = start + text.Length,
            MatchText = text,
            MatchTokens = tokens,
            IndexPrefix = IndexPrefix,
            IndexPrefixTokens = IndexPrefixTokens,
        };
    }

    /// <summary>This chunk with an enrichment <paramref name="prefix"/> of <paramref name="tokens"/> tokens; empty removes it.</summary>
    public Chunk WithIndexPrefix(string prefix, int tokens)
    {
        ArgumentNullException.ThrowIfNull(prefix);
        return new Chunk(Id, Edition, Chapter, Start, End, Text, Tokens, Paragraphs)
        {
            MatchStart = MatchStart,
            MatchEnd = MatchEnd,
            MatchText = MatchText,
            MatchTokens = MatchTokens,
            IndexPrefix = prefix.Trim(),
            IndexPrefixTokens = prefix.Trim().Length == 0 ? 0 : tokens,
        };
    }

    /// <summary>Characters of <c>[start, end)</c> inside this chunk.</summary>
    public int Overlap(int start, int end) => Math.Max(0, Math.Min(End, end) - Math.Max(Start, start));

    public override string ToString() => Id;
}
