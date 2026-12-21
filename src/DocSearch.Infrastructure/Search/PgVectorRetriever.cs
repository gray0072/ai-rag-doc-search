using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DocSearch.Infrastructure.Search;

/// <summary>The query could not be embedded (provider down, no key): the search answers 503 <c>embeddingUnavailable</c>.</summary>
public sealed class EmbeddingUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>
/// Dense candidates from pgvector (spec 09 §4), the service's counterpart of the lab's <see cref="DenseRetriever"/>:
/// embed the question with the configuration's query embedder (stage <c>embed</c>; <see cref="IQueryEncoder"/> over the
/// same profile as the lab, so the cache keys are equal), then one SQL query (stage <c>search</c>,
/// <see cref="VectorQuery"/>, exact or HNSW by <see cref="SearchOptions.VectorIndex"/>) over the chunks of the
/// configuration's <see cref="IndexIdentity"/>. The score of a hit is
/// the cosine similarity <c>1 − distance</c>, as in memory, and ties are broken the same way. The chunks are rebuilt
/// from their rows (text, offsets, tokens, paragraph ids): what the reranker and the answer model read. A singleton: each
/// search takes a database context from its own scope.
/// </summary>
public sealed class PgVectorRetriever(
    string name,
    IServiceScopeFactory scopes,
    IndexIdentity identity,
    IReadOnlyList<string> editions,
    IQueryEncoder encoder,
    SearchOptions options,
    TimeProvider timeProvider) : IRetriever
{
    public string Name { get; } = name;

    /// <exception cref="EmbeddingUnavailableException">The query embedder failed.</exception>
    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = timeProvider.GetTimestamp();
        ReadOnlyMemory<float> vector;
        try
        {
            vector = await encoder.EncodeQueryAsync(query.Text, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            throw new EmbeddingUnavailableException($"The question could not be embedded with '{identity.EmbeddingProfile}': {ex.Message}", ex);
        }

        var embedded = timeProvider.GetTimestamp();
        var filter = new VectorFilter(identity.Chunking, identity.Model, identity.Dimensions, editions, query.Books, query.Editions);
        var rows = await SearchAsync(vector, filter, depth, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<SearchHit> hits = [.. rows.Select(r => new SearchHit(ToChunk(r), 1 - r.Distance))];
        return new RetrievalResult(hits,
        [
            new StageTiming("embed", timeProvider.GetElapsedTime(started, embedded)),
            new StageTiming("search", timeProvider.GetElapsedTime(embedded)),
        ]);
    }

    private async Task<IReadOnlyList<VectorRow>> SearchAsync(ReadOnlyMemory<float> vector, VectorFilter filter, int depth, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();

        // The retrying execution strategy (Aspire) replays the delegate on a transient failure.
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await db.Database.OpenConnectionAsync(ct).ConfigureAwait(false);
            try
            {
                return await VectorQuery.RunAsync((NpgsqlConnection)db.Database.GetDbConnection(), vector, filter, depth, options, ct).ConfigureAwait(false);
            }
            finally
            {
                await db.Database.CloseConnectionAsync().ConfigureAwait(false);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    private static Chunk ToChunk(VectorRow row) =>
        new(row.ChunkId, row.Edition, row.Chapter, row.Start, row.End, row.Text, row.Tokens, [.. row.ParagraphIds.Select(ParagraphId.Parse)]);
}
