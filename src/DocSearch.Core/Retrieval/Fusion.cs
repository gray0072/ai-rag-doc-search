namespace DocSearch.Core.Retrieval;

/// <summary>
/// Merges ranked lists of different retrievers into one (spec 05 §4). Both methods give every list a weight; a chunk
/// that is missing from a list gets nothing from it. Chunks are identified by their returned span (edition, start,
/// end), so a parent of <c>parent-child</c> found through different children counts once.
/// </summary>
public static class Fusion
{
    /// <summary>
    /// Reciprocal Rank Fusion: <c>score = Σ wᵢ / (k + rankᵢ)</c>, ranks 1-based. Only ranks matter, so the score scales of
    /// cosine and BM25 need no calibration; <c>k</c> flattens the curve (a large <c>k</c> lets the lower ranks of
    /// one list compete with the top of the other).
    /// </summary>
    public static IReadOnlyList<SearchHit> Rrf(IReadOnlyList<IReadOnlyList<SearchHit>> lists, IReadOnlyList<double> weights, double k, int depth)
    {
        Check(lists, weights);
        ArgumentOutOfRangeException.ThrowIfNegative(k);
        return Merge(lists, weights, depth, (list, rank) => 1.0 / (k + rank + 1));
    }

    /// <summary>
    /// Weighted fusion of scores: each list's scores are min-max normalized to 0..1 (the best hit of a list gets 1, its
    /// last 0; a list of equal scores gets 1), then <c>score = Σ wᵢ · normᵢ</c>. Unlike RRF it keeps how far ahead
    /// the best hit is, but depends on the score distribution of each retriever.
    /// </summary>
    public static IReadOnlyList<SearchHit> Weighted(IReadOnlyList<IReadOnlyList<SearchHit>> lists, IReadOnlyList<double> weights, int depth)
    {
        Check(lists, weights);
        var ranges = lists.Select(l => l.Count == 0 ? (Min: 0.0, Max: 0.0) : (Min: l.Min(h => h.Score), Max: l.Max(h => h.Score))).ToList();
        return Merge(lists, weights, depth, (list, rank) =>
        {
            var (min, max) = ranges[list];
            return max > min ? (lists[list][rank].Score - min) / (max - min) : 1;
        });
    }

    private static List<SearchHit> Merge(
        IReadOnlyList<IReadOnlyList<SearchHit>> lists, IReadOnlyList<double> weights, int depth, Func<int, int, double> contribution)
    {
        var fused = new Dictionary<(string, int, int), (SearchHit Hit, double Score, int BestRank, int Order)>();
        for (var l = 0; l < lists.Count; l++)
        {
            for (var rank = 0; rank < lists[l].Count; rank++)
            {
                var hit = lists[l][rank];
                var key = (hit.Chunk.Edition, hit.Chunk.Start, hit.Chunk.End);
                var add = weights[l] * contribution(l, rank);
                fused[key] = fused.TryGetValue(key, out var entry)
                    ? entry with { Score = entry.Score + add, BestRank = Math.Min(entry.BestRank, rank) }
                    : (hit, add, rank, fused.Count);
            }
        }

        return
        [
            .. fused.Values
                .OrderByDescending(e => e.Score)
                .ThenBy(e => e.BestRank)
                .ThenBy(e => e.Order)
                .Take(Math.Max(0, depth))
                .Select(e => new SearchHit(e.Hit.Chunk, e.Score)),
        ];
    }

    private static void Check(IReadOnlyList<IReadOnlyList<SearchHit>> lists, IReadOnlyList<double> weights)
    {
        ArgumentNullException.ThrowIfNull(lists);
        ArgumentNullException.ThrowIfNull(weights);
        if (lists.Count != weights.Count)
        {
            throw new ArgumentException($"{lists.Count} lists but {weights.Count} weights.", nameof(weights));
        }

        if (weights.Any(w => w < 0 || double.IsNaN(w)))
        {
            throw new ArgumentException("Fusion weights must be ≥ 0.", nameof(weights));
        }
    }
}
