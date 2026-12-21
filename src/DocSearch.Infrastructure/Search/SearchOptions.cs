using DocSearch.Infrastructure.Ingestion;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Search;

/// <summary>How the vector query finds the nearest chunks (ADR-0009).</summary>
public enum VectorIndexMode
{
    /// <summary>Exact scan: the cosine distance of every vector of the index identity, sorted. The default.</summary>
    Exact,

    /// <summary>
    /// HNSW on <c>halfvec</c>: the partial expression index of the dimension finds the top <c>depth</c> candidates, which
    /// are then ordered by the exact distance of the full vectors. The query switches sequential scans and sorts off for
    /// its transaction, so the planner takes the index even where it would estimate a scan as cheaper (930 chunks).
    /// </summary>
    Hnsw,
}

/// <summary>The <c>Search</c> section (spec 09 §5).</summary>
public sealed class SearchOptions
{
    public const string SectionName = "Search";

    /// <summary>pgvector's range of <c>hnsw.ef_search</c>.</summary>
    public const int MaxEfSearch = 1000;

    /// <summary><c>Exact</c> (default) or <c>Hnsw</c>.</summary>
    public VectorIndexMode VectorIndex { get; set; } = VectorIndexMode.Exact;

    /// <summary>
    /// <c>hnsw.ef_search</c> of a search in <c>Hnsw</c> mode: the size of the candidate list the graph walk keeps. At
    /// least <c>retrieval.depth</c> is used, since a scan returns at most ef_search rows before the iterative scan goes on.
    /// </summary>
    public int HnswEfSearch { get; set; } = 200;

    /// <summary>The ef_search of a search for <paramref name="depth"/> candidates.</summary>
    public int EfSearchFor(int depth) => Math.Clamp(Math.Max(HnswEfSearch, depth), 1, MaxEfSearch);

    /// <summary>Checks the options against the service's index: HNSW on <c>halfvec</c> allows at most 4000 dimensions.</summary>
    internal sealed class Validation(IndexIdentity identity) : IValidateOptions<SearchOptions>
    {
        public ValidateOptionsResult Validate(string? name, SearchOptions options)
        {
            if (options.HnswEfSearch is < 1 or > MaxEfSearch)
            {
                return ValidateOptionsResult.Fail($"Search:HnswEfSearch must be between 1 and {MaxEfSearch}; it is {options.HnswEfSearch}.");
            }

            if (options.VectorIndex == VectorIndexMode.Hnsw && identity.Dimensions > VectorQuery.HalfvecMaxDimensions)
            {
                return ValidateOptionsResult.Fail(
                    $"Search:VectorIndex Hnsw needs at most {VectorQuery.HalfvecMaxDimensions} dimensions (halfvec); the index has {identity.Dimensions}. Use Exact.");
            }

            return ValidateOptionsResult.Success;
        }
    }
}
