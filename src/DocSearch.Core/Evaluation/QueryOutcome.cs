namespace DocSearch.Core.Evaluation;

/// <summary>
/// The result of one query of a retrieval run: what was retrieved, its metrics (null for an unanswerable question) and
/// the time of each stage in milliseconds.
/// </summary>
public sealed record QueryOutcome
{
    /// <summary><c>oz-017/ru</c>.</summary>
    public required string Query { get; init; }

    public required string Question { get; init; }

    public required string Language { get; init; }

    public required string Type { get; init; }

    public required string Book { get; init; }

    public required string Split { get; init; }

    public IReadOnlyDictionary<string, double>? Metrics { get; init; }

    /// <summary>1-based rank of the first chunk that covers any evidence span; null when none in the list.</summary>
    public int? FirstHit { get; init; }

    /// <summary>The ids of the top chunks, best first (as many as the run keeps).</summary>
    public required IReadOnlyList<string> Hits { get; init; }

    public required IReadOnlyDictionary<string, double> TimingsMs { get; init; }

    /// <summary>The books the search was limited to by a book filter; null: all books.</summary>
    public IReadOnlyList<string>? Books { get; init; }

    /// <summary>Failures the pipeline survived with a fallback (an invalid router or reranker answer); null: none.</summary>
    public IReadOnlyList<string>? Problems { get; init; }
}

/// <summary>Aggregation of query outcomes: per question first (the bootstrap unit), then over questions.</summary>
public static class Outcomes
{
    /// <summary>
    /// The metric per question: the mean over the question's queries in <paramref name="outcomes"/> (three languages, or
    /// one in a per-language breakdown). Answerable questions only.
    /// </summary>
    public static IReadOnlyDictionary<string, double> PerQuestion(IEnumerable<QueryOutcome> outcomes, string metric)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        return outcomes
            .Where(o => o.Metrics is not null)
            .GroupBy(o => o.Question, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Average(o => o.Metrics![metric]), StringComparer.Ordinal);
    }

    public static Estimate Estimate(IEnumerable<QueryOutcome> outcomes, string metric) =>
        Bootstrap.Mean([.. PerQuestion(outcomes, metric).Values]);

    /// <summary>Paired difference <c>b − a</c> over the questions both runs scored.</summary>
    public static Estimate Difference(IEnumerable<QueryOutcome> a, IEnumerable<QueryOutcome> b, string metric)
    {
        var left = PerQuestion(a, metric);
        var right = PerQuestion(b, metric);
        return Bootstrap.Difference([.. left.Where(p => right.ContainsKey(p.Key)).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => (p.Value, right[p.Key]))]);
    }
}
