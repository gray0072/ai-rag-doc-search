using DocSearch.Core.Corpus;

namespace DocSearch.Core.Chunking;

/// <summary>
/// A piece of an edition that is embedded and retrieved (spec 04 §1, FR-I2). <see cref="Start"/> and
/// <see cref="End"/> are character offsets into <see cref="Corpus.Edition.Text"/> of <see cref="Edition"/>, so a chunk is
/// matched to evidence spans by offsets, whatever the strategy: <c>edition.Text[Start..End] == Text</c>.
/// </summary>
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
    }

    /// <summary>Chapter id and a 1-based number within the chapter: <c>oz/en/c02#003</c>.</summary>
    public string Id { get; }

    /// <summary>Edition id, <c>oz/en</c>.</summary>
    public string Edition { get; }

    public string Book => Edition[..Edition.IndexOf('/', StringComparison.Ordinal)];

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

    /// <summary>Characters of <c>[start, end)</c> inside this chunk.</summary>
    public int Overlap(int start, int end) => Math.Max(0, Math.Min(End, end) - Math.Max(Start, start));

    public override string ToString() => Id;
}
