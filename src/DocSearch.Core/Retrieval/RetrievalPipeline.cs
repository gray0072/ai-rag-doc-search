namespace DocSearch.Core.Retrieval;

/// <summary>
/// The retrieval pipeline of spec 05 §1 around a candidate retriever: route the question to its book(s) (stage
/// <c>route</c>), search the candidates within them, rerank the first <c>rerankDepth</c> (stage <c>rerank</c>); the
/// candidates below the rerank depth keep their order after the reranked ones, so every depth-based metric still sees
/// the full list.
/// </summary>
public sealed class RetrievalPipeline(
    string name, IRetriever candidates, IBookRouter? router, IReranker? reranker, int rerankDepth, TimeProvider timeProvider) : IRetriever
{
    public string Name { get; } = name;

    public IRetriever Candidates { get; } = candidates;

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var timings = new List<StageTiming>();
        var problems = new List<string>();
        IReadOnlyList<string>? books = null;
        if (router is not null)
        {
            var started = timeProvider.GetTimestamp();
            var route = await router.RouteAsync(query, cancellationToken).ConfigureAwait(false);
            timings.Add(new StageTiming("route", timeProvider.GetElapsedTime(started)));
            query = query with { Books = route.Books };
            books = route.Books is null ? null : [.. route.Books.Order(StringComparer.Ordinal)];
            AddProblem(problems, "route", route.Problem);
        }

        var result = await Candidates.SearchAsync(query, depth, cancellationToken).ConfigureAwait(false);
        timings.AddRange(result.Timings);
        problems.AddRange(result.Problems ?? []);
        var hits = result.Hits;
        if (reranker is not null && hits.Count > 0)
        {
            var started = timeProvider.GetTimestamp();
            var reranked = await reranker.RerankAsync(query, [.. hits.Take(rerankDepth)], cancellationToken).ConfigureAwait(false);
            timings.Add(new StageTiming("rerank", timeProvider.GetElapsedTime(started)));
            hits = [.. reranked.Hits, .. hits.Skip(rerankDepth)];
            AddProblem(problems, "rerank", reranked.Problem);
        }

        return new RetrievalResult(hits, timings, books, problems.Count == 0 ? null : problems);
    }

    private static void AddProblem(List<string> problems, string stage, string? problem)
    {
        if (problem is not null)
        {
            problems.Add($"{stage}: {problem}");
        }
    }
}
