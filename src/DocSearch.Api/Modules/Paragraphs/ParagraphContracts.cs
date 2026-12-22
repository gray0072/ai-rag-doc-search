namespace DocSearch.Api.Modules.Paragraphs;

// The JSON of GET /api/paragraphs/{id} (I15), camelCase.

/// <summary>The chapter of the paragraph.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02</c>.</param>
/// <param name="Number">1-based.</param>
/// <param name="Title">Title of the chapter.</param>
public sealed record ParagraphChapter(string Id, int Number, string Title);

/// <summary>One paragraph of the window.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02/p001</c>.</param>
/// <param name="Kind"><c>prose</c> or <c>verse</c>.</param>
/// <param name="Start">Character offset into the edition's normalized text.</param>
/// <param name="End">Exclusive end offset.</param>
/// <param name="Text">The paragraph's text; verse lines are joined by <c>\n</c>.</param>
/// <param name="Target">The requested paragraph; false for its neighbors.</param>
public sealed record ParagraphItem(string Id, string Kind, int Start, int End, string Text, bool Target);

/// <summary>A paragraph with its neighbors in the same chapter.</summary>
/// <param name="Id">The requested paragraph id.</param>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition: <c>en</c>, <c>ru</c> or <c>sv</c>.</param>
/// <param name="BookTitle">Title of the edition.</param>
/// <param name="Chapter">Id, number and title of the chapter.</param>
/// <param name="Paragraphs">Up to <c>before</c> neighbors, the paragraph, up to <c>after</c> neighbors, in text order.</param>
/// <param name="HasBefore">The chapter has more paragraphs before the window.</param>
/// <param name="HasAfter">The chapter has more paragraphs after the window.</param>
/// <param name="Version">The document version the paragraphs come from (I17).</param>
/// <param name="Served">Whether it is the served version; false for an older version that is still kept.</param>
public sealed record ParagraphResponse(
    string Id,
    string Book,
    string Edition,
    string Language,
    string BookTitle,
    ParagraphChapter Chapter,
    IReadOnlyList<ParagraphItem> Paragraphs,
    bool HasBefore,
    bool HasAfter,
    int Version,
    bool Served);
