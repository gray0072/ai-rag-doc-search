using System.Globalization;
using DocSearch.Core.Chunking;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// Retrieval metrics of one query (spec 07 §4), scored against evidence spans, not chunk ids, so any two chunkings
/// compare on the same golden set. Names: <c>recall@5</c>, <c>full@10</c>, <c>recall@B2000</c> (token budget),
/// <c>mrr</c>, <c>tokens@10</c>, <c>density@B2000</c>.
/// </summary>
public static class RetrievalMetrics
{
    public const string Mrr = "mrr";

    /// <summary>Cuts by rank.</summary>
    public static IReadOnlyList<int> Ks { get; } = [1, 3, 5, 10, 20];

    /// <summary>Cuts by tokens: chunks are taken in rank order while they fit (spec 04 §5).</summary>
    public static IReadOnlyList<int> Budgets { get; } = [500, 1000, 1500, 2000, 3000, 4000];

    /// <summary>The budget at which evidence density is measured.</summary>
    public const int DensityBudget = 2000;

    public static string Recall(int k) => Name("recall@", k);

    public static string Full(int k) => Name("full@", k);

    public static string Tokens(int k) => Name("tokens@", k);

    public static string RecallAtBudget(int budget) => Name("recall@B", budget);

    public static string Density(int budget) => Name("density@B", budget);

    /// <summary>Every metric name in report order.</summary>
    public static IReadOnlyList<string> All { get; } =
    [
        .. Ks.Select(Recall),
        .. Ks.Select(Full),
        .. Budgets.Select(RecallAtBudget),
        Mrr,
        .. Ks.Select(Tokens),
        Density(DensityBudget),
    ];

    /// <summary>
    /// Metrics of a ranked list against the evidence of an answerable question; <c>firstHit</c> is the 1-based rank of
    /// the first chunk that covers any span, or null. <paramref name="covers"/> decides when a chunk covers a span; null:
    /// <see cref="EvidenceSpan.IsCoveredBy"/> (half of the characters). Density always counts characters of the span's
    /// edition.
    /// </summary>
    public static IReadOnlyDictionary<string, double> Compute(
        IReadOnlyList<Chunk> ranked, IReadOnlyList<EvidenceSpan> spans, out int? firstHit, Func<EvidenceSpan, Chunk, bool>? covers = null)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        ArgumentNullException.ThrowIfNull(spans);
        if (spans.Count == 0)
        {
            throw new ArgumentException("Retrieval metrics need at least one evidence span.", nameof(spans));
        }

        covers ??= static (s, c) => s.IsCoveredBy(c);

        // The rank (0-based) at which each span is first covered.
        var coveredAt = spans.Select(s => IndexOf(ranked, c => covers(s, c))).ToArray();
        var hit = IndexOf(ranked, c => spans.Any(s => covers(s, c)));
        firstHit = hit < 0 ? null : hit + 1;

        var metrics = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var k in Ks)
        {
            var covered = coveredAt.Count(r => r >= 0 && r < k);
            metrics[Recall(k)] = (double)covered / spans.Count;
            metrics[Full(k)] = covered == spans.Count ? 1 : 0;
        }

        foreach (var budget in Budgets)
        {
            var fit = FitBudget(ranked, budget);
            metrics[RecallAtBudget(budget)] = (double)coveredAt.Count(r => r >= 0 && r < fit) / spans.Count;
        }

        metrics[Mrr] = hit < 0 ? 0 : 1.0 / (hit + 1);
        foreach (var k in Ks)
        {
            metrics[Tokens(k)] = ranked.Take(k).Sum(c => c.Tokens);
        }

        metrics[Density(DensityBudget)] = Density(ranked.Take(FitBudget(ranked, DensityBudget)).ToList(), spans);
        return metrics;
    }

    /// <summary>How many chunks, from the top, fit into <paramref name="budget"/> tokens; the first that does not fit ends the list.</summary>
    public static int FitBudget(IReadOnlyList<Chunk> ranked, int budget)
    {
        ArgumentNullException.ThrowIfNull(ranked);
        var used = 0;
        var count = 0;
        foreach (var chunk in ranked)
        {
            if (used + chunk.Tokens > budget)
            {
                break;
            }

            used += chunk.Tokens;
            count++;
        }

        return count;
    }

    /// <summary>
    /// Evidence characters in the chunks (each evidence character counted once) divided by all characters of the chunks
    /// (a character sent twice by overlapping chunks counts twice): how much of the context is useful. 0 for no chunks.
    /// </summary>
    private static double Density(IReadOnlyList<Chunk> chunks, IReadOnlyList<EvidenceSpan> spans)
    {
        var retrieved = chunks.Sum(c => c.Length());
        if (retrieved == 0)
        {
            return 0;
        }

        var evidence = 0;
        foreach (var span in spans.DistinctBy(s => (s.Edition, s.Start, s.Length)))
        {
            for (var position = span.Start; position < span.End; position++)
            {
                if (chunks.Any(c => c.Edition == span.Edition && c.Start <= position && position < c.End))
                {
                    evidence++;
                }
            }
        }

        return (double)evidence / retrieved;
    }

    private static int Length(this Chunk chunk) => chunk.End - chunk.Start;

    private static int IndexOf(IReadOnlyList<Chunk> ranked, Func<Chunk, bool> predicate)
    {
        for (var i = 0; i < ranked.Count; i++)
        {
            if (predicate(ranked[i]))
            {
                return i;
            }
        }

        return -1;
    }

    private static string Name(string prefix, int value) => prefix + value.ToString(CultureInfo.InvariantCulture);
}
