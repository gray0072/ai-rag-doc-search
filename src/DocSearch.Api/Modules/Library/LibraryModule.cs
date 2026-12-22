using DocSearch.Api.Hosting;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Reading;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocSearch.Api.Modules.Library;

/// <summary>
/// Library module (I16): <c>GET /api/books</c>, the served version (I17) of every edition with its chapters, and
/// <c>GET /api/chapters/{id}</c>, a whole chapter with links to the previous and next one, read from the database
/// (<see cref="LibraryReader"/>), so a client can browse the books and read them without asking. Errors are Problem
/// Details with a <c>code</c>: 400 for a malformed chapter id, 404 for a chapter no imported document has.
/// </summary>
public static class LibraryModule
{
    /// <summary>The <c>code</c> of each Problem Details response.</summary>
    public static class Codes
    {
        public const string InvalidChapterId = "invalidChapterId";
        public const string ChapterNotFound = "chapterNotFound";
    }

    public static IServiceCollection AddLibraryModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddReading();
    }

    public static IEndpointRouteBuilder MapLibraryEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapGet("/api/books", ListBooksAsync)
            .WithName("ListBooks")
            .WithTags("Library")
            .WithSummary("The imported books with their chapters")
            .WithDescription(
                "The served version (I17) of every edition, ordered by edition id: title, author, translator, version, "
                + "paragraph count and the chapters by number with their paragraph counts. Empty while nothing is imported.")
            .Produces<IReadOnlyList<LibraryBook>>();

        // Catch-all: the id has slashes (/api/chapters/oz/en/c02).
        app.MapGet("/api/chapters/{**id}", GetChapterAsync)
            .WithName("GetChapter")
            .WithTags("Library")
            .WithSummary("A whole chapter with links to its neighbors")
            .WithDescription(
                "The id is a corpus chapter id such as oz/en/c02 (c002 is the same chapter). Returns all paragraphs of the "
                + "chapter from the served version (I17) of its edition, and the previous and next chapter (null at the ends). "
                + "400: invalid id (code invalidChapterId); 404: no such chapter (chapterNotFound).")
            .Produces<ChapterResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<Ok<IReadOnlyList<LibraryBook>>> ListBooksAsync(LibraryReader reader, Visitor visitor, CancellationToken cancellationToken)
    {
        // I18: the documents the visitor may read.
        var editions = await reader.ListAsync(visitor.Scope, cancellationToken);
        IReadOnlyList<LibraryBook> books =
        [
            .. editions.Select(e => new LibraryBook(
                e.Book,
                e.Edition,
                e.Language,
                e.Title,
                e.Author,
                e.Translator,
                e.Version,
                e.Paragraphs,
                [.. e.Chapters.Select(c => new LibraryChapterSummary(c.Id, c.Number, c.Title, c.Paragraphs))])),
        ];
        return TypedResults.Ok(books);
    }

    private static async Task<Results<Ok<ChapterResponse>, ValidationProblem, ProblemHttpResult>> GetChapterAsync(
        string? id,
        LibraryReader reader,
        Visitor visitor,
        CancellationToken cancellationToken)
    {
        // A client may escape the slashes of the id (encodeURIComponent); the route keeps %2F as it came.
        var raw = id is null ? null : Uri.UnescapeDataString(id);
        if (!ChapterId.TryParse(raw, out var chapterId))
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]>(StringComparer.Ordinal) { ["id"] = [$"'{raw}' is not a chapter id like oz/en/c02."] },
                title: "The chapter request is invalid.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.InvalidChapterId });
        }

        // I18: a chapter of a document the visitor may not read is "not found", as one that does not exist.
        var chapter = await reader.ReadChapterAsync(chapterId, visitor.Scope, cancellationToken);
        if (chapter is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "The chapter was not found.",
                detail: $"No imported document has the chapter '{chapterId}'.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.ChapterNotFound });
        }

        return TypedResults.Ok(ToResponse(chapter));
    }

    private static ChapterResponse ToResponse(ChapterText chapter) =>
        new(
            chapter.Id,
            chapter.Book,
            chapter.Edition,
            chapter.Language,
            chapter.BookTitle,
            chapter.Number,
            chapter.Title,
            [.. chapter.Paragraphs.Select(p => new ChapterParagraph(p.Id, KindName(p.Kind), p.Start, p.End, p.Text))],
            ToLink(chapter.Previous),
            ToLink(chapter.Next));

    private static ChapterLink? ToLink(ChapterReference? chapter) =>
        chapter is null ? null : new ChapterLink(chapter.Id, chapter.Number, chapter.Title);

    /// <summary>Lower-case, as the rest of the API's string values (<c>prose</c>, <c>verse</c>).</summary>
    private static string KindName(ParagraphKind kind) => kind switch
    {
        ParagraphKind.Prose => "prose",
        ParagraphKind.Verse => "verse",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown paragraph kind."),
    };
}
