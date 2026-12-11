namespace DocSearch.Core.Retrieval;

/// <summary>How a hybrid search merges its lists (spec 05 §4).</summary>
public enum FusionMethod
{
    /// <summary>Reciprocal Rank Fusion (<see cref="Fusion.Rrf"/>).</summary>
    Rrf,

    /// <summary>Min-max normalized scores (<see cref="Fusion.Weighted"/>).</summary>
    Weighted,
}

/// <summary>
/// Fusion settings. <see cref="DenseWeight"/> is the share of the dense list (0..1), the keyword list gets the rest; for
/// RRF the two weights are doubled, so 0.5 is the classic unweighted RRF.
/// </summary>
public sealed record FusionSettings(FusionMethod Method, double K, double DenseWeight, int Candidates)
{
    public IReadOnlyList<double> Weights => Method == FusionMethod.Rrf ? [2 * DenseWeight, 2 * (1 - DenseWeight)] : [DenseWeight, 1 - DenseWeight];
}

/// <summary>
/// Hybrid search (spec 05 §4, EXP-05): the top <see cref="FusionSettings.Candidates"/> of a dense and of a keyword
/// retriever, merged by <see cref="Fusion"/>. Stages: those of the dense retriever (<c>embed</c>, <c>search</c>),
/// <c>bm25</c> and <c>fusion</c>. The book filter of the query goes to both.
/// </summary>
public sealed class HybridRetriever(string name, IRetriever dense, IRetriever keyword, FusionSettings fusion, TimeProvider timeProvider) : IRetriever
{
    public string Name { get; } = name;

    public FusionSettings Fusion { get; } = fusion;

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var semantic = await dense.SearchAsync(query, Fusion.Candidates, cancellationToken).ConfigureAwait(false);
        var keywords = await keyword.SearchAsync(query, Fusion.Candidates, cancellationToken).ConfigureAwait(false);
        var started = timeProvider.GetTimestamp();
        IReadOnlyList<IReadOnlyList<SearchHit>> lists = [semantic.Hits, keywords.Hits];
        var hits = Fusion.Method == FusionMethod.Rrf
            ? Retrieval.Fusion.Rrf(lists, Fusion.Weights, Fusion.K, depth)
            : Retrieval.Fusion.Weighted(lists, Fusion.Weights, depth);
        var fused = timeProvider.GetElapsedTime(started);
        return new RetrievalResult(
            hits,
            [.. semantic.Timings, .. keywords.Timings.Select(t => t with { Stage = "bm25" }), new StageTiming("fusion", fused)]);
    }
}
