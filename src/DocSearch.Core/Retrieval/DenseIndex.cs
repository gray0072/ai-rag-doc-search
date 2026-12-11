using System.Numerics.Tensors;
using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// Exact cosine search in memory (spec 05 §2): the vectors are normalized once into one matrix, a query is one dot
/// product per row (<see cref="TensorPrimitives"/>, SIMD). At the corpus size (at most ~20k chunks) a scan takes well
/// under a millisecond, so an approximate index (HNSW) would add error and buy nothing.
/// </summary>
public sealed class DenseIndex
{
    private readonly float[] _matrix;
    private readonly bool _collapse;

    public DenseIndex(IReadOnlyList<Chunk> chunks, IReadOnlyList<ReadOnlyMemory<float>> vectors)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(vectors);
        if (chunks.Count != vectors.Count)
        {
            throw new ArgumentException($"{chunks.Count} chunks but {vectors.Count} vectors.", nameof(vectors));
        }

        Chunks = chunks;
        _collapse = Ranking.NeedsCollapse(chunks);
        Dimensions = vectors.Count == 0 ? 0 : vectors[0].Length;
        _matrix = new float[chunks.Count * Dimensions];
        for (var i = 0; i < vectors.Count; i++)
        {
            if (vectors[i].Length != Dimensions)
            {
                throw new ArgumentException($"Vector {i} has {vectors[i].Length} dimensions, the first has {Dimensions}.", nameof(vectors));
            }

            Normalize(vectors[i].Span, _matrix.AsSpan(i * Dimensions, Dimensions));
        }
    }

    public IReadOnlyList<Chunk> Chunks { get; }

    public int Dimensions { get; }

    /// <summary>
    /// The <paramref name="k"/> chunks with the highest cosine similarity to <paramref name="query"/>; expanded chunks are
    /// collapsed (<see cref="Ranking"/>). <paramref name="filter"/> limits the search to its books.
    /// </summary>
    public IReadOnlyList<SearchHit> Search(ReadOnlySpan<float> query, int k, SearchQuery? filter = null)
    {
        if (query.Length != Dimensions)
        {
            throw new ArgumentException($"The query has {query.Length} dimensions, the index {Dimensions}.", nameof(query));
        }

        var normalized = new float[Dimensions];
        Normalize(query, normalized);
        var scores = new float[Chunks.Count];
        for (var i = 0; i < scores.Length; i++)
        {
            scores[i] = TensorPrimitives.Dot(normalized, _matrix.AsSpan(i * Dimensions, Dimensions));
        }

        if (filter is not null)
        {
            Ranking.Exclude(Chunks, scores, filter);
        }

        return Ranking.Rank(Chunks, scores, k, positiveOnly: false, _collapse);
    }

    private static void Normalize(ReadOnlySpan<float> source, Span<float> destination)
    {
        var norm = TensorPrimitives.Norm(source);
        if (norm == 0)
        {
            destination.Clear();
            return;
        }

        TensorPrimitives.Divide(source, norm, destination);
    }
}
