namespace DocSearch.Core.Corpus;

/// <summary>
/// A <c>## </c> section of an edition. <see cref="Start"/> is the offset of the heading in <see cref="Edition.Text"/>,
/// <see cref="End"/> the end of its last paragraph (or of the heading when the chapter is empty).
/// </summary>
public sealed class Chapter
{
    internal Chapter(string editionId, int number, string title, int start, int end, IReadOnlyList<Paragraph> paragraphs)
    {
        Id = $"{editionId}/{ParagraphId.FormatChapter(number)}";
        Number = number;
        Title = title;
        Start = start;
        End = end;
        Paragraphs = paragraphs;
    }

    /// <summary>For example <c>oz/en/c02</c>.</summary>
    public string Id { get; }

    /// <summary>1-based count of <c>## </c> headings; the title keeps the book's own numbering.</summary>
    public int Number { get; }

    public string Title { get; }

    public int Start { get; }

    public int End { get; }

    public IReadOnlyList<Paragraph> Paragraphs { get; }

    public override string ToString() => Id;
}
