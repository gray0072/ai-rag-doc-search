namespace DocSearch.Api.Modules.Library;

// The JSON of GET /api/books and GET /api/chapters/{id} (I16), camelCase.

/// <summary>A chapter in the list of a book.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02</c>.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
/// <param name="Paragraphs">Paragraphs of the chapter.</param>
public sealed record LibraryChapterSummary(string Id, int Number, string Title, int Paragraphs);

/// <summary>The latest imported version of an edition.</summary>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition: <c>en</c>, <c>ru</c> or <c>sv</c>.</param>
/// <param name="Title">Title of the edition.</param>
/// <param name="Author">The author; null when the file names none.</param>
/// <param name="Translator">The translator; null for an original.</param>
/// <param name="Version">Version of the imported document (1, 2, …).</param>
/// <param name="Paragraphs">Paragraphs of that version.</param>
/// <param name="Chapters">Its chapters by number.</param>
public sealed record LibraryBook(
    string Book,
    string Edition,
    string Language,
    string Title,
    string? Author,
    string? Translator,
    int Version,
    int Paragraphs,
    IReadOnlyList<LibraryChapterSummary> Chapters);

/// <summary>A paragraph of a chapter.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02/p001</c>.</param>
/// <param name="Kind"><c>prose</c> or <c>verse</c>.</param>
/// <param name="Start">Character offset into the edition's normalized text.</param>
/// <param name="End">Exclusive end offset.</param>
/// <param name="Text">The paragraph's text; verse lines are joined by <c>\n</c>.</param>
public sealed record ChapterParagraph(string Id, string Kind, int Start, int End, string Text);

/// <summary>The previous or next chapter.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c01</c>.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
public sealed record ChapterLink(string Id, int Number, string Title);

/// <summary>A whole chapter with links to its neighbors.</summary>
/// <param name="Id">The chapter id, canonical: <c>oz/en/c02</c>.</param>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition.</param>
/// <param name="BookTitle">Title of the edition.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
/// <param name="Paragraphs">All paragraphs of the chapter, in text order.</param>
/// <param name="Previous">The previous chapter; null for the first.</param>
/// <param name="Next">The next chapter; null for the last.</param>
public sealed record ChapterResponse(
    string Id,
    string Book,
    string Edition,
    string Language,
    string BookTitle,
    int Number,
    string Title,
    IReadOnlyList<ChapterParagraph> Paragraphs,
    ChapterLink? Previous,
    ChapterLink? Next);
