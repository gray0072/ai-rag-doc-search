namespace DocSearch.Core.Retrieval;

/// <summary>Searches the texts of a query transformation and fuses them (EXP-09).</summary>
/// <param name="Transformer">Writes the search texts.</param>
/// <param name="Original">Search the question as asked too, as the first list of the fusion.</param>
/// <param name="FusionK">The <c>k</c> of RRF over the lists.</param>
public sealed record QueryStage(IQueryTransformer Transformer, bool Original, double FusionK = 60);

/// <summary>
/// The retrieval pipeline of spec 05 §1 around a candidate retriever: route the question to its book(s) (stage
/// <c>route</c>), transform it into search texts (stage <c>transform</c>), search the candidates within the books for
/// each text and fuse the lists with RRF, rerank the first <c>rerankDepth</c> (stage <c>rerank</c>); the candidates
/// below the rerank depth keep their order after the reranked ones, so every depth-based metric still sees the full
/// list. The router and the reranker read the question as asked, not the transformed texts. An edition language filter
/// (<see cref="EditionLanguages"/>, EXP-11) limits every search to the editions in the language of the question (and
/// English). The result keeps the candidate list before the reranker (<see cref="RetrievalResult.Candidates"/>).
/// </summary>
public sealed class RetrievalPipeline(
    string name,
    IRetriever candidates,
    IBookRouter? router,
    IReranker? reranker,
    int rerankDepth,
    TimeProvider timeProvider,
    QueryStage? queryStage = null,
    string editionLanguages = EditionLanguages.Any) : IRetriever
{
    public string Name { get; } = name;

    public IRetriever Candidates { get; } = candidates;

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        query = query with { Editions = EditionLanguages.For(editionLanguages, query.Language) };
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

        var hits = await SearchTextsAsync(query, depth, timings, problems, cancellationToken).ConfigureAwait(false);
        var candidates = hits;
        if (reranker is not null && hits.Count > 0)
        {
            var started = timeProvider.GetTimestamp();
            var reranked = await reranker.RerankAsync(query, [.. hits.Take(rerankDepth)], cancellationToken).ConfigureAwait(false);
            timings.Add(new StageTiming("rerank", timeProvider.GetElapsedTime(started)));
            hits = [.. reranked.Hits, .. hits.Skip(rerankDepth)];
            AddProblem(problems, "rerank", reranked.Problem);
        }

        return new RetrievalResult(hits, timings, books, problems.Count == 0 ? null : problems) { Candidates = candidates };
    }

    /// <summary>
    /// The candidates of the question, or of each text of the transformation fused with RRF. The searches run at the
    /// same time, so a stage's time is the longest of them.
    /// </summary>
    private async Task<IReadOnlyList<SearchHit>> SearchTextsAsync(
        SearchQuery question, int depth, List<StageTiming> timings, List<string> problems, CancellationToken cancellationToken)
    {
        if (queryStage is not { } stage)
        {
            var single = await Candidates.SearchAsync(question, depth, cancellationToken).ConfigureAwait(false);
            timings.AddRange(single.Timings);
            problems.AddRange(single.Problems ?? []);
            return single.Hits;
        }

        var started = timeProvider.GetTimestamp();
        var expansion = await stage.Transformer.TransformAsync(question, cancellationToken).ConfigureAwait(false);
        timings.Add(new StageTiming("transform", timeProvider.GetElapsedTime(started)));
        AddProblem(problems, "transform", expansion.Problem);
        var texts = new List<string>();
        if (stage.Original || expansion.Texts.Count == 0)
        {
            texts.Add(question.Text);
        }

        texts.AddRange(expansion.Texts.Where(t => !string.IsNullOrWhiteSpace(t) && !texts.Contains(t, StringComparer.Ordinal)));
        var results = await Task.WhenAll(texts.Select(t => Candidates.SearchAsync(question with { Text = t }, depth, cancellationToken))).ConfigureAwait(false);
        timings.AddRange(results
            .SelectMany(r => r.Timings)
            .GroupBy(t => t.Stage, StringComparer.Ordinal)
            .Select(g => new StageTiming(g.Key, g.Max(t => t.Elapsed))));
        problems.AddRange(results.SelectMany(r => r.Problems ?? []).Distinct(StringComparer.Ordinal));
        return results.Length == 1
            ? results[0].Hits
            : Fusion.Rrf([.. results.Select(r => r.Hits)], [.. results.Select(_ => 1.0)], stage.FusionK, depth);
    }

    private static void AddProblem(List<string> problems, string stage, string? problem)
    {
        if (problem is not null)
        {
            problems.Add($"{stage}: {problem}");
        }
    }
}
