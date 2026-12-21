using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// A query of a run: <c>oz-017/ru</c> with its text and language. <see cref="Books"/> limits the search to chunks of
/// these books (spec 05 §7), <see cref="Editions"/> to editions in these languages (EXP-11); null searches all.
/// </summary>
public sealed record SearchQuery(string Id, string Text, string Language, IReadOnlySet<string>? Books = null)
{
    /// <summary>Languages of the editions that may be searched (<see cref="EditionLanguages"/>); null: all.</summary>
    public IReadOnlySet<string>? Editions { get; init; }

    /// <summary>True when the chunk may be returned for this query.</summary>
    public bool Includes(Chunk chunk)
    {
        ArgumentNullException.ThrowIfNull(chunk);
        return (Books is null || Books.Contains(chunk.Book)) && (Editions is null || Editions.Contains(chunk.Language));
    }
}

public sealed record SearchHit(Chunk Chunk, double Score);

/// <summary>Time spent in one stage of the pipeline (spec 05 §1: every stage records its timing).</summary>
public readonly record struct StageTiming(string Stage, TimeSpan Elapsed);

/// <summary>
/// Ranked hits, best first, and the time of each stage. <see cref="Books"/> are the books the search was limited to
/// (null: all); <see cref="Problems"/> are failures that the pipeline survived with a fallback (an invalid LLM answer).
/// </summary>
public sealed record RetrievalResult(
    IReadOnlyList<SearchHit> Hits,
    IReadOnlyList<StageTiming> Timings,
    IReadOnlyList<string>? Books = null,
    IReadOnlyList<string>? Problems = null)
{
    /// <summary>
    /// The candidate list before the reranker, in the candidate retriever's order with its scores (the cosine of a
    /// dense search; the RRF score when a query transformation fused several lists). Set by
    /// <see cref="RetrievalPipeline"/>; null from a bare retriever, whose <see cref="Hits"/> are the candidates. The
    /// service reports each hit's candidate rank and similarity from it (spec 09 §4).
    /// </summary>
    public IReadOnlyList<SearchHit>? Candidates { get; init; }
}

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
