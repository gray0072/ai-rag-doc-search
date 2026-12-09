namespace DocSearch.Core.Corpus;

/// <summary>All editions of the corpus folder (<c>data/books</c>), ordered by book, then language.</summary>
public sealed class BookCorpus
{
    /// <summary>Folders under the corpus root that are not books (the owner's private copies, ADR-0003).</summary>
    private static readonly HashSet<string> SkippedFolders = new(StringComparer.OrdinalIgnoreCase) { "private" };

    private readonly Dictionary<string, Edition> _byId;

    public BookCorpus(IEnumerable<Edition> editions)
    {
        ArgumentNullException.ThrowIfNull(editions);
        Editions = [.. editions.OrderBy(e => e.Book, StringComparer.Ordinal).ThenBy(e => e.Language, StringComparer.Ordinal)];
        _byId = Editions.ToDictionary(e => e.Id, StringComparer.Ordinal);
    }

    public IReadOnlyList<Edition> Editions { get; }

    /// <summary>
    /// Loads every <c>&lt;book&gt;/&lt;lang&gt;.md</c> under <paramref name="directory"/>. Files whose name is not a
    /// two-letter language code (README.md) are skipped.
    /// </summary>
    public static async Task<BookCorpus> LoadAsync(string directory, CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(directory))
        {
            throw new DirectoryNotFoundException($"The corpus folder '{directory}' does not exist.");
        }

        var editions = new List<Edition>();
        foreach (var bookDirectory in Directory.EnumerateDirectories(directory))
        {
            var book = Path.GetFileName(bookDirectory);
            if (SkippedFolders.Contains(book))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(bookDirectory, "*.md"))
            {
                var language = Path.GetFileNameWithoutExtension(file);
                if (language.Length != 2 || !language.All(char.IsAsciiLetterLower))
                {
                    continue;
                }

                var content = await File.ReadAllTextAsync(file, cancellationToken).ConfigureAwait(false);
                editions.Add(EditionParser.Parse(content, book, language, Path.GetRelativePath(Directory.GetCurrentDirectory(), file)));
            }
        }

        return new BookCorpus(editions);
    }

    public Edition? FindEdition(string id) => _byId.GetValueOrDefault(id);

    public Paragraph? FindParagraph(ParagraphId id) => FindEdition(id.Edition)?.FindParagraph(id);

    /// <summary>
    /// Editions selected by <paramref name="filter"/>: an edition id (<c>oz/en</c>), a book id (<c>oz</c>), a language
    /// (<c>ru</c>), or all editions when it is empty.
    /// </summary>
    public IReadOnlyList<Edition> Select(string? filter) =>
        string.IsNullOrWhiteSpace(filter)
            ? Editions
            : [.. Editions.Where(e => e.Id == filter || e.Book == filter || e.Language == filter)];
}
