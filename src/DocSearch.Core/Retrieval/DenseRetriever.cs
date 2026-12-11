namespace DocSearch.Core.Retrieval;

/// <summary>Dense retrieval: embed the query (stage <c>embed</c>), scan the index (stage <c>search</c>).</summary>
public sealed class DenseRetriever(string name, DenseIndex index, IQueryEncoder encoder, TimeProvider timeProvider) : IRetriever
{
    public string Name { get; } = name;

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = timeProvider.GetTimestamp();
        var vector = await encoder.EncodeQueryAsync(query.Text, cancellationToken).ConfigureAwait(false);
        var embedded = timeProvider.GetTimestamp();
        var hits = index.Search(vector.Span, depth, query);
        return new RetrievalResult(hits,
        [
            new StageTiming("embed", timeProvider.GetElapsedTime(started, embedded)),
            new StageTiming("search", timeProvider.GetElapsedTime(embedded)),
        ]);
    }
}
