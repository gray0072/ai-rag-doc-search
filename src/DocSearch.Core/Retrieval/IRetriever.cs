using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>A query of a run: <c>oz-017/ru</c> with its text and language.</summary>
public sealed record SearchQuery(string Id, string Text, string Language);

public sealed record SearchHit(Chunk Chunk, double Score);

/// <summary>Time spent in one stage of the pipeline (spec 05 §1: every stage records its timing).</summary>
public readonly record struct StageTiming(string Stage, TimeSpan Elapsed);

/// <summary>Ranked hits, best first, and the time of each stage.</summary>
public sealed record RetrievalResult(IReadOnlyList<SearchHit> Hits, IReadOnlyList<StageTiming> Timings);

/// <summary>A retrieval pipeline over one index: the question goes in, ranked chunks come out (spec 05 §1).</summary>
public interface IRetriever
{
    /// <summary>Mode and index: <c>dense fixed-512 embeddinggemma</c>.</summary>
    string Name { get; }

    /// <param name="query">The question.</param>
    /// <param name="depth">How many chunks to return at most.</param>
    /// <param name="cancellationToken">Cancels the call.</param>
    Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken);
}

/// <summary>Turns a query into a vector. Implemented over an embedding model outside Core, which knows no providers.</summary>
public interface IQueryEncoder
{
    Task<ReadOnlyMemory<float>> EncodeQueryAsync(string query, CancellationToken cancellationToken);
}
