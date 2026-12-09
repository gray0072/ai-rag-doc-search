namespace DocSearch.Core.Corpus;

/// <summary>One book in one language, loaded from <c>data/books/&lt;book&gt;/&lt;lang&gt;.md</c> (spec 03).</summary>
public sealed class Edition
{
    internal Edition(
        string book,
        string language,
        string title,
        IReadOnlyDictionary<string, string> metadata,
        string text,
        IReadOnlyList<Chapter> chapters,
        IReadOnlyList<Paragraph> paragraphs)
    {
        Book = book;
        Language = language;
        Title = title;
        Metadata = metadata;
        Text = text;
        Chapters = chapters;
        Paragraphs = paragraphs;
    }

    /// <summary>For example <c>oz/en</c>.</summary>
    public string Id => $"{Book}/{Language}";

    /// <summary>Book id: the folder name, for example <c>jungle-book</c>.</summary>
    public string Book { get; }

    /// <summary>Language code: the file name, for example <c>en</c>.</summary>
    public string Language { get; }

    public string Title { get; }

    /// <summary>Header comments (<c>&lt;!-- key: value --&gt;</c>): author, published, language, translator, source, license.</summary>
    public IReadOnlyDictionary<string, string> Metadata { get; }

    public string? Author => Meta("author");

    /// <summary>The translator, or <c>null</c> for an original (the file says <c>—</c>).</summary>
    public string? Translator => Meta("translator");

    public string? Source => Meta("source");

    public string? License => Meta("license");

    /// <summary>
    /// Normalized text: chapter headings and paragraph texts in order, separated by blank lines, without markup.
    /// All offsets of chapters and paragraphs point into this string.
    /// </summary>
    public string Text { get; }

    public IReadOnlyList<Chapter> Chapters { get; }

    /// <summary>All paragraphs of the edition in reading order.</summary>
    public IReadOnlyList<Paragraph> Paragraphs { get; }

    public Chapter GetChapter(Paragraph paragraph)
    {
        ArgumentNullException.ThrowIfNull(paragraph);
        return Chapters[paragraph.Id.Chapter - 1];
    }

    public Paragraph? FindParagraph(ParagraphId id)
    {
        if (id.Edition != Id || id.Chapter < 1 || id.Chapter > Chapters.Count)
        {
            return null;
        }

        var chapter = Chapters[id.Chapter - 1];
        return id.Paragraph >= 1 && id.Paragraph <= chapter.Paragraphs.Count ? chapter.Paragraphs[id.Paragraph - 1] : null;
    }

    public override string ToString() => Id;

    private string? Meta(string key) =>
        Metadata.TryGetValue(key, out var value) && value is not ("" or "—" or "-") ? value : null;
}
