using DocSearch.Api.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Search;
using DocSearch.Pipeline;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocSearch.Api.Modules.Search;

/// <summary>
/// Search module (spec 09 §4): <c>POST /api/search</c>, the configuration's retrieval pipeline over pgvector candidates
/// (<see cref="SearchService"/>). Errors are Problem Details with a <c>code</c>: 400 for an invalid request, 503 while the
/// index is not ready or the question cannot be embedded.
/// </summary>
public static class SearchModule
{
    public const int MaxQuestionLength = 1000;

    /// <summary>The <c>code</c> of each Problem Details response of the search.</summary>
    public static class Codes
    {
        public const string QuestionRequired = "questionRequired";
        public const string QuestionTooLong = "questionTooLong";
        public const string KOutOfRange = "kOutOfRange";
        public const string UnknownBook = "unknownBook";
        public const string IndexNotReady = "indexNotReady";
        public const string EmbeddingUnavailable = "embeddingUnavailable";
    }

    public static IServiceCollection AddSearchModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddSearch(configuration);
    }

    public static IEndpointRouteBuilder MapSearchEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapPost("/api/search", SearchAsync)
            .WithName("Search")
            .WithTags("Search")
            .WithSummary("Search the books: ranked chunks with paragraph ids, scores and stage timings")
            .WithDescription(
                "Runs the retrieval of the service's pipeline configuration (dense search in pgvector, then the configured reranker) "
                + "for a question in English, Russian or Swedish. k defaults to retrieval.k and may go up to retrieval.depth. "
                + "A reranker that fails keeps the candidate order and is listed under problems. "
                + "400: invalid request (code questionRequired, questionTooLong, kOutOfRange, unknownBook); "
                + "503: index not ready (indexNotReady) or the question cannot be embedded (embeddingUnavailable).")
            .Accepts<SearchRequest>("application/json")
            .Produces<SearchResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);
        return app;
    }

    private static async Task<Results<Ok<SearchResponse>, ValidationProblem, ProblemHttpResult>> SearchAsync(
        SearchRequest request,
        SearchService search,
        IndexStatus status,
        DocSearchDbContext db,
        TimeProvider timeProvider,
        Visitor visitor,
        CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();

        // I18 (spec 12): the documents the visitor may read; a book outside them is "unknown", as one that does not exist.
        var readable = await search.ReadableAsync(visitor.Scope, cancellationToken);
        if (Validate(request, search, readable.Books, out var question, out var k, out var books) is { } invalid)
        {
            return invalid;
        }

        if (!await status.IsReadyAsync(db, cancellationToken))
        {
            return Unavailable(
                Codes.IndexNotReady,
                "The search index is not ready.",
                $"The database holds no complete index of '{search.Identity}' yet; import the books first (spec 09 §3).");
        }

        ServiceSearchResult found;
        try
        {
            found = await search.SearchAsync(question, k, books, readable, cancellationToken);
        }
        catch (EmbeddingUnavailableException ex)
        {
            return Unavailable(Codes.EmbeddingUnavailable, "The question could not be embedded.", ex.Message);
        }

        return TypedResults.Ok(ToResponse(question, found, search, timeProvider.GetElapsedTime(started)));
    }

    /// <summary>The request rules of spec 09 §4; the <c>code</c> is that of the first broken rule.</summary>
    private static ValidationProblem? Validate(
        SearchRequest request,
        SearchService search,
        IReadOnlyList<string> readableBooks,
        out string question,
        out int k,
        out IReadOnlySet<string>? books)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string? code = null;
        void Fail(string field, string message, string errorCode)
        {
            errors[field] = [message];
            code ??= errorCode;
        }

        question = request.Question?.Trim() ?? "";
        if (question.Length == 0)
        {
            Fail("question", "The question is required.", Codes.QuestionRequired);
        }
        else if (question.Length > MaxQuestionLength)
        {
            Fail("question", $"The question has {question.Length} characters; at most {MaxQuestionLength} are allowed.", Codes.QuestionTooLong);
        }

        k = request.K ?? search.DefaultK;
        if (k < 1 || k > search.MaxK)
        {
            Fail("k", $"k must be between 1 and {search.MaxK} (retrieval.depth of the configuration).", Codes.KOutOfRange);
        }

        books = null;
        if (request.Books is { Count: > 0 } requested)
        {
            var unknown = requested.Where(b => !readableBooks.Contains(b, StringComparer.Ordinal)).ToList();
            if (unknown.Count > 0)
            {
                Fail(
                    "books",
                    $"Unknown book(s): {string.Join(", ", unknown.Select(b => $"'{b}'"))}. Books: {string.Join(", ", readableBooks)}.",
                    Codes.UnknownBook);
            }
            else
            {
                books = new HashSet<string>(requested, StringComparer.Ordinal);
            }
        }

        return code is null
            ? null
            : TypedResults.ValidationProblem(errors, title: "The search request is invalid.", extensions: new Dictionary<string, object?> { ["code"] = code });
    }

    private static ProblemHttpResult Unavailable(string code, string title, string detail) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status503ServiceUnavailable,
            title: title,
            detail: detail,
            extensions: new Dictionary<string, object?> { ["code"] = code });

    private static SearchResponse ToResponse(string question, ServiceSearchResult found, SearchService search, TimeSpan elapsed)
    {
        var result = found.Result;
        var candidates = result.Candidates ?? result.Hits;
        var candidateRanks = new Dictionary<string, (int Rank, double Similarity)>(StringComparer.Ordinal);
        for (var i = 0; i < candidates.Count; i++)
        {
            candidateRanks.TryAdd(candidates[i].Chunk.Id, (i + 1, candidates[i].Score));
        }

        // Rerank fell back to the candidate order: no hit was ordered by the reranker.
        var rerankFailed = result.Problems?.Any(p => p.StartsWith($"rerank: {FallbackReranker.Unavailable}", StringComparison.Ordinal)) == true;
        var rerankDepth = rerankFailed ? 0 : search.RerankDepth;
        var hits = result.Hits.Select((hit, i) =>
        {
            var c = hit.Chunk;
            var (candidateRank, similarity) = candidateRanks.GetValueOrDefault(c.Id, (i + 1, hit.Score));
            return new SearchHitResponse(
                i + 1,
                candidateRank,
                Math.Round(similarity, 6),
                Math.Round(hit.Score, 6),
                candidateRank <= rerankDepth,
                c.Id,
                c.Book,
                c.Edition,
                new SearchChapter(c.Chapter, search.ChapterTitle(c.Edition, c.Chapter)),
                [.. c.Paragraphs.Select(p => p.ToString())],
                c.Start,
                c.End,
                c.Tokens,
                c.Text);
        }).ToList();

        var config = search.Config;
        return new SearchResponse(
            question,
            found.Language,
            new SearchConfiguration(config.Name, search.ConfigFile, search.Identity.Chunking, search.Identity.EmbeddingProfile),
            found.Books,
            hits,
            [.. result.Timings.Select(t => new SearchTiming(t.Stage, Math.Round(t.Elapsed.TotalMilliseconds, 1)))],
            Math.Round(elapsed.TotalMilliseconds, 1),
            result.Problems);
    }
}
