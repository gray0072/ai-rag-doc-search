using System.Globalization;
using DocSearch.Api.Hosting;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Reading;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocSearch.Api.Modules.Paragraphs;

/// <summary>
/// Paragraphs module (I15): <c>GET /api/paragraphs/{id}</c>, a paragraph and its neighbors in the same chapter, read
/// from the database (<see cref="ParagraphReader"/>), so a client can show a citation in its context. Errors are Problem
/// Details with a <c>code</c>: 400 for a malformed id or a neighbor count out of range, 404 for an id no imported
/// document has (also while nothing is imported).
/// </summary>
public static class ParagraphsModule
{
    public const int DefaultNeighbors = 2;
    public const int MaxNeighbors = 20;

    /// <summary>The <c>code</c> of each Problem Details response.</summary>
    public static class Codes
    {
        public const string InvalidParagraphId = "invalidParagraphId";
        public const string NeighborsOutOfRange = "neighborsOutOfRange";
        public const string ParagraphNotFound = "paragraphNotFound";
        public const string InvalidVersion = "invalidVersion";
    }

    public static IServiceCollection AddParagraphsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddReading();
    }

    public static IEndpointRouteBuilder MapParagraphsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        // Catch-all: the id has slashes (/api/paragraphs/oz/en/c02/p001).
        app.MapGet("/api/paragraphs/{**id}", GetAsync)
            .WithName("GetParagraph")
            .WithTags("Paragraphs")
            .WithSummary("A paragraph with its neighbors in the same chapter")
            .WithDescription(
                "The id is a corpus paragraph id such as oz/en/c02/p001 (the ids search hits and answers cite). "
                + $"before and after (0–{MaxNeighbors}, default {DefaultNeighbors}) are the neighbors to return on each side; "
                + "the window stays inside the chapter, and hasBefore / hasAfter tell whether the chapter goes on. "
                + "version (I17): a document version that is still kept; default the served version. "
                + "400: invalid request (code invalidParagraphId, neighborsOutOfRange, invalidVersion); 404: no such paragraph (paragraphNotFound).")
            .Produces<ParagraphResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<Results<Ok<ParagraphResponse>, ValidationProblem, ProblemHttpResult>> GetAsync(
        string? id,
        int? before,
        int? after,
        int? version,
        ParagraphReader reader,
        Visitor visitor,
        CancellationToken cancellationToken)
    {
        if (Validate(id, before, after, version, out var paragraphId, out var neighborsBefore, out var neighborsAfter) is { } invalid)
        {
            return invalid;
        }

        // I18: a paragraph of a document the visitor may not read is "not found", as one that does not exist.
        var window = await reader.ReadAsync(paragraphId, neighborsBefore, neighborsAfter, version, visitor.Scope, cancellationToken);
        if (window is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "The paragraph was not found.",
                detail: version is null
                    ? $"No imported document has the paragraph '{paragraphId}'."
                    : $"Version {version.Value.ToString(CultureInfo.InvariantCulture)} of '{paragraphId.Edition}' does not exist (any more) or has no paragraph '{paragraphId}'.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.ParagraphNotFound });
        }

        return TypedResults.Ok(ToResponse(window));
    }

    /// <summary>The request rules; the <c>code</c> is that of the first broken rule.</summary>
    private static ValidationProblem? Validate(
        string? id, int? before, int? after, int? version, out ParagraphId paragraphId, out int neighborsBefore, out int neighborsAfter)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string? code = null;
        void Fail(string field, string message, string errorCode)
        {
            errors[field] = [message];
            code ??= errorCode;
        }

        // A client may escape the slashes of the id (encodeURIComponent); the route keeps %2F as it came.
        var raw = id is null ? null : Uri.UnescapeDataString(id);
        if (!ParagraphId.TryParse(raw, out paragraphId))
        {
            Fail("id", $"'{raw}' is not a paragraph id like oz/en/c02/p001.", Codes.InvalidParagraphId);
        }

        neighborsBefore = before ?? DefaultNeighbors;
        neighborsAfter = after ?? DefaultNeighbors;
        foreach (var (field, value) in new[] { ("before", neighborsBefore), ("after", neighborsAfter) })
        {
            if (value is < 0 or > MaxNeighbors)
            {
                Fail(field, $"{field} must be between 0 and {MaxNeighbors.ToString(CultureInfo.InvariantCulture)}.", Codes.NeighborsOutOfRange);
            }
        }

        if (version is < 1)
        {
            Fail("version", "version must be 1 or more.", Codes.InvalidVersion);
        }

        return code is null
            ? null
            : TypedResults.ValidationProblem(errors, title: "The paragraph request is invalid.", extensions: new Dictionary<string, object?> { ["code"] = code });
    }

    private static ParagraphResponse ToResponse(ParagraphWindow window) =>
        new(
            window.Id,
            window.Book,
            window.Edition,
            window.Language,
            window.BookTitle,
            new ParagraphChapter(window.ChapterId, window.ChapterNumber, window.ChapterTitle),
            [.. window.Paragraphs.Select(p => new ParagraphItem(p.Id, KindName(p.Kind), p.Start, p.End, p.Text, p.Target))],
            window.HasBefore,
            window.HasAfter,
            window.Version,
            window.Served);

    /// <summary>Lower-case, as the rest of the API's string values (<c>prose</c>, <c>verse</c>).</summary>
    private static string KindName(ParagraphKind kind) => kind switch
    {
        ParagraphKind.Prose => "prose",
        ParagraphKind.Verse => "verse",
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown paragraph kind."),
    };
}
