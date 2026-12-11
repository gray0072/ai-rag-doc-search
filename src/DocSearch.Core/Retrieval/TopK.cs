namespace DocSearch.Core.Retrieval;

/// <summary>
/// The best <c>k</c> of a score array: highest score first, ties by index (deterministic). A score of negative infinity
/// marks an excluded chunk (<see cref="Ranking.Exclude"/>) and is never returned.
/// </summary>
internal static class TopK
{
    /// <param name="scores">One score per chunk.</param>
    /// <param name="k">How many to return at most.</param>
    /// <param name="positiveOnly">Skip scores of zero or less (BM25: no query term in the chunk).</param>
    public static IReadOnlyList<int> Select(float[] scores, int k, bool positiveOnly = false) =>
    [
        .. Enumerable.Range(0, scores.Length)
            .Where(i => !float.IsNegativeInfinity(scores[i]) && (!positiveOnly || scores[i] > 0))
            .OrderByDescending(i => scores[i])
            .ThenBy(i => i)
            .Take(Math.Max(0, k)),
    ];
}
