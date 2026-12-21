using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// Turns scores of index entries into ranked hits. Expanded chunks (<see cref="Chunk.IsExpanded"/>:
/// <c>sentence-window</c>, <c>parent-child</c>) are collapsed: a hit whose indexed span lies inside a chunk already in the
/// list adds no new text and is dropped, so a parent is returned once, at the rank of its best child, and a window is not
/// returned again for a neighboring sentence it already contains.
/// </summary>
public static class Ranking
{
    /// <param name="chunks">The index entries.</param>
    /// <param name="scores">One score per entry.</param>
    /// <param name="depth">How many hits to return at most.</param>
    /// <param name="positiveOnly">Skip scores of zero or less (BM25: no query term in the chunk).</param>
    /// <param name="collapse">Collapse expanded chunks; see <see cref="NeedsCollapse"/>.</param>
    public static IReadOnlyList<SearchHit> Rank(IReadOnlyList<Chunk> chunks, float[] scores, int depth, bool positiveOnly, bool collapse)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(scores);
        if (!collapse)
        {
            return [.. TopK.Select(scores, depth, positiveOnly).Select(i => new SearchHit(chunks[i], scores[i]))];
        }

        var order = Enumerable.Range(0, scores.Length)
            .Where(i => !float.IsNegativeInfinity(scores[i]) && (!positiveOnly || scores[i] > 0))
            .OrderByDescending(i => scores[i])
            .ThenBy(i => i)
            .Select(i => new SearchHit(chunks[i], scores[i]));
        return Collapse(order, depth);
    }

    /// <summary>
    /// Sets the score of every chunk outside the query's books or edition languages (<see cref="SearchQuery.Includes"/>) to negative infinity, so
    /// that <see cref="Rank"/> skips it: a filter applied before the top k is taken, not after.
    /// </summary>
    public static void Exclude(IReadOnlyList<Chunk> chunks, float[] scores, SearchQuery query)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentNullException.ThrowIfNull(scores);
        ArgumentNullException.ThrowIfNull(query);
        if (query.Books is null && query.Editions is null)
        {
            return;
        }

        for (var i = 0; i < scores.Length; i++)
        {
            if (!query.Includes(chunks[i]))
            {
                scores[i] = float.NegativeInfinity;
            }
        }
    }

    /// <summary>True when some chunk is an expansion of a smaller match; computed once per index.</summary>
    public static bool NeedsCollapse(IReadOnlyList<Chunk> chunks)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        return chunks.Any(c => c.IsExpanded);
    }

    /// <summary>The first <paramref name="depth"/> hits of <paramref name="ordered"/> that are not inside an earlier hit.</summary>
    public static IReadOnlyList<SearchHit> Collapse(IEnumerable<SearchHit> ordered, int depth)
    {
        ArgumentNullException.ThrowIfNull(ordered);
        var kept = new List<SearchHit>();
        foreach (var hit in ordered)
        {
            if (kept.Count >= depth)
            {
                break;
            }

            var c = hit.Chunk;
            if (!kept.Any(k => k.Chunk.Edition == c.Edition && k.Chunk.Start <= c.MatchStart && c.MatchEnd <= k.Chunk.End))
            {
                kept.Add(hit);
            }
        }

        return kept;
    }
}
