namespace DocSearch.Core.Corpus;

/// <summary>
/// The citable unit of the corpus (spec 03 §3). <see cref="Start"/> and <see cref="End"/> are character offsets into
/// <see cref="Edition.Text"/>: <c>edition.Text[Start..End] == Text</c>.
/// </summary>
public sealed class Paragraph
{
    internal Paragraph(ParagraphId id, ParagraphKind kind, string text, int start, int ordinal)
    {
        Id = id;
        Kind = kind;
        Text = text;
        Start = start;
        Ordinal = ordinal;
    }

    public ParagraphId Id { get; }

    public ParagraphKind Kind { get; }

    /// <summary>Normalized text: no Markdown markup; verse lines separated by <c>\n</c>.</summary>
    public string Text { get; }

    public int Start { get; }

    /// <summary>Exclusive end offset.</summary>
    public int End => Start + Text.Length;

    /// <summary>Position of the paragraph in <see cref="Edition.Paragraphs"/> (0-based, across chapters).</summary>
    public int Ordinal { get; }

    public override string ToString() => Id.ToString();
}
