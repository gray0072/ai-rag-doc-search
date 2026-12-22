using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DocSearch.Infrastructure.Reading;

/// <summary>
/// A chapter id <c>&lt;book&gt;/&lt;lang&gt;/c&lt;NN&gt;</c>, e.g. <c>oz/en/c02</c>: the chapter part of a
/// <see cref="ParagraphId"/>, with the same rules (two or three digits, so <c>c002</c> is <c>c02</c>; chapter 1 or more).
/// </summary>
public readonly partial record struct ChapterId(string Book, string Language, int Number)
{
    public string Edition => $"{Book}/{Language}";

    /// <summary>The canonical form: <c>oz/en/c02</c>.</summary>
    public override string ToString() => $"{Edition}/c{Number.ToString("00", CultureInfo.InvariantCulture)}";

    public static bool TryParse([NotNullWhen(true)] string? value, out ChapterId id)
    {
        id = default;
        var match = value is null ? Match.Empty : IdPattern().Match(value);
        if (!match.Success)
        {
            return false;
        }

        id = new ChapterId(
            match.Groups["book"].Value,
            match.Groups["lang"].Value,
            int.Parse(match.Groups["chapter"].Value, CultureInfo.InvariantCulture));
        return id.Number > 0;
    }

    [GeneratedRegex(@"^(?<book>[a-z0-9]+(?:-[a-z0-9]+)*)/(?<lang>[a-z]{2})/c(?<chapter>\d{2,3})$")]
    private static partial Regex IdPattern();
}

/// <summary>A chapter of a library book: id, number, title and the number of its paragraphs.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02</c>.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
/// <param name="Paragraphs">Paragraphs of the chapter.</param>
public sealed record LibraryChapterEntry(string Id, int Number, string Title, int Paragraphs);

/// <summary>The served version (I17) of an edition, with its chapters.</summary>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition.</param>
/// <param name="Title">Title of the edition.</param>
/// <param name="Author">The author, if the file names one.</param>
/// <param name="Translator">Null for an original.</param>
/// <param name="Version"><c>documents.version</c> of the served version (I17).</param>
/// <param name="Paragraphs">Paragraphs of that version.</param>
/// <param name="Chapters">Its chapters by number.</param>
public sealed record LibraryEdition(
    string Book,
    string Edition,
    string Language,
    string Title,
    string? Author,
    string? Translator,
    int Version,
    int Paragraphs,
    IReadOnlyList<LibraryChapterEntry> Chapters);

/// <summary>A paragraph of a chapter, as stored in <c>paragraphs</c>.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02/p001</c>.</param>
/// <param name="Kind">Prose or verse.</param>
/// <param name="Start">Character offset into the edition's normalized text.</param>
/// <param name="End">Exclusive end offset.</param>
/// <param name="Text">The paragraph's text (verse lines joined by <c>\n</c>).</param>
public sealed record ChapterTextParagraph(string Id, ParagraphKind Kind, int Start, int End, string Text);

/// <summary>Id, number and title of a neighboring chapter.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c01</c>.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
public sealed record ChapterReference(string Id, int Number, string Title);

/// <summary>A whole chapter of the served version (I17) of its edition, with links to its neighbors.</summary>
/// <param name="Id">Corpus id of the chapter, canonical: <c>oz/en/c02</c>.</param>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition.</param>
/// <param name="BookTitle">Title of the edition (<c>documents.title</c>).</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
/// <param name="Paragraphs">All paragraphs of the chapter, in text order.</param>
/// <param name="Previous">The chapter with the nearest lower number of the same version; null for the first.</param>
/// <param name="Next">The chapter with the nearest higher number of the same version; null for the last.</param>
public sealed record ChapterText(
    string Id,
    string Book,
    string Edition,
    string Language,
    string BookTitle,
    int Number,
    string Title,
    IReadOnlyList<ChapterTextParagraph> Paragraphs,
    ChapterReference? Previous,
    ChapterReference? Next);

/// <summary>
/// Reads the library from the database (I16, <c>GET /api/books</c>, <c>GET /api/chapters/{id}</c>): the served version (I17) of
/// every imported edition with its chapters, and whole chapters with their neighbors. At most three queries per call,
/// no tracking. Scoped (uses the request's <see cref="DocSearchDbContext"/>). I18: only the documents the request's
/// <see cref="AccessScope"/> may read; a chapter of another document is "not found", as one that does not exist.
/// </summary>
public sealed class LibraryReader(DocSearchDbContext db)
{
    /// <summary>The served version (I17) of every imported edition <paramref name="scope"/> may read, by edition id (ordinal); empty while nothing is imported.</summary>
    public async Task<IReadOnlyList<LibraryEdition>> ListAsync(AccessScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var documents = await db.Documents.AsNoTracking()
            .Where(d => db.ReadableEditions(scope).Any(e => e.ServedDocumentId == d.Id))
            .Select(d => new { d.Id, d.Book, d.Edition, d.Language, d.Title, d.Author, d.Translator, d.Version })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        if (documents.Count == 0)
        {
            return [];
        }

        var documentIds = documents.Select(d => d.Id).ToList();
        var chapters = await db.Chapters.AsNoTracking()
            .Where(c => documentIds.Contains(c.DocumentId))
            .Select(c => new { c.DocumentId, c.CorpusId, c.Number, c.Title, Paragraphs = c.Paragraphs.Count })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var byDocument = chapters.ToLookup(c => c.DocumentId);

        return [.. documents
            .OrderBy(d => d.Edition, StringComparer.Ordinal)
            .Select(d =>
            {
                var entries = byDocument[d.Id]
                    .OrderBy(c => c.Number)
                    .Select(c => new LibraryChapterEntry(c.CorpusId, c.Number, c.Title, c.Paragraphs))
                    .ToList();
                return new LibraryEdition(
                    d.Book, d.Edition, d.Language, d.Title, d.Author, d.Translator, d.Version, entries.Sum(c => c.Paragraphs), entries);
            })];
    }

    /// <summary>
    /// The chapter <paramref name="id"/> with all its paragraphs; null when the served version (I17) of its edition has
    /// no such chapter or <paramref name="scope"/> may not read the edition.
    /// </summary>
    public async Task<ChapterText?> ReadChapterAsync(ChapterId id, AccessScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var corpusId = id.ToString();
        var edition = id.Edition;

        var target = await (
            from d in db.Documents.AsNoTracking()
            where d.Edition == edition
                && db.ReadableEditions(scope).Any(e => e.Edition == edition && e.ServedDocumentId == d.Id)
            join c in db.Chapters.AsNoTracking() on d.Id equals c.DocumentId
            where c.CorpusId == corpusId
            select new
            {
                DocumentId = d.Id,
                d.Book,
                d.Language,
                BookTitle = d.Title,
                ChapterRowId = c.Id,
                c.Number,
                c.Title,
            })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (target is null)
        {
            return null;
        }

        // The chapters of a version are few (tens): read them all and pick the nearest numbers.
        var siblings = await db.Chapters.AsNoTracking()
            .Where(c => c.DocumentId == target.DocumentId && c.Id != target.ChapterRowId)
            .Select(c => new ChapterReference(c.CorpusId, c.Number, c.Title))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var previous = siblings.Where(c => c.Number < target.Number).MaxBy(c => c.Number);
        var next = siblings.Where(c => c.Number > target.Number).MinBy(c => c.Number);

        var paragraphs = await db.Paragraphs.AsNoTracking()
            .Where(p => p.ChapterId == target.ChapterRowId)
            .OrderBy(p => p.Ordinal)
            .Select(p => new ChapterTextParagraph(p.CorpusId, p.Kind, p.StartOffset, p.EndOffset, p.Text))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        return new ChapterText(
            corpusId, target.Book, edition, target.Language, target.BookTitle, target.Number, target.Title, paragraphs, previous, next);
    }
}
