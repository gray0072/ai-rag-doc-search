namespace DocSearch.Core.Retrieval;

/// <summary>The candidates in the reranker's order with its scores; <see cref="Problem"/>: why it fell back to the input order.</summary>
public sealed record RerankResult(IReadOnlyList<SearchHit> Hits, string? Problem = null);

/// <summary>
/// Reorders the top candidates of a search (spec 05 §5, EXP-06). A reranker reads the question and each passage
/// together, which a bi-encoder embedding cannot do: a cross-encoder scores each pair, an LLM orders the whole list.
/// It returns the same candidates, never fewer; on failure it returns them in the input order with a problem.
/// </summary>
public interface IReranker
{
    /// <summary><c>cross-encoder bge-reranker-v2-m3</c>, <c>llm deepseek-flash</c>.</summary>
    string Name { get; }

    Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken);
}
