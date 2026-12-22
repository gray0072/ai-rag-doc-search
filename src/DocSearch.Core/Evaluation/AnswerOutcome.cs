using DocSearch.Core.Answering;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// One query of an answer run: what the model was given and said, what the checks and the judge found, and the
/// metrics (only those that apply, see <see cref="AnswerMetrics"/>).
/// </summary>
public sealed record AnswerOutcome
{
    /// <summary><c>oz-017/ru</c>.</summary>
    public required string Query { get; init; }

    public required string Question { get; init; }

    public required string Language { get; init; }

    public required string Type { get; init; }

    public required string Book { get; init; }

    public required string Split { get; init; }

    public required bool Answerable { get; init; }

    /// <summary>The chunk ids of the passages in prompt order; empty in closed-book mode.</summary>
    public required IReadOnlyList<string> Passages { get; init; }

    /// <summary>Tokens of the passage block (neutral tokenizer).</summary>
    public int ContextTokens { get; init; }

    /// <summary>
    /// SHA-256 of the passage block as the model saw it (first 16 hex digits): two runs with the same hash showed the
    /// model the same passage texts (the API parity of spec 09 §6 compares it); null without passages and in reports
    /// before I15.
    /// </summary>
    public string? ContextHash { get; init; }

    public required bool Refused { get; init; }

    public required string Answer { get; init; }

    /// <summary>Valid citations (ids of the passages).</summary>
    public required IReadOnlyList<string> Citations { get; init; }

    public IReadOnlyList<string>? Hallucinated { get; init; }

    public IReadOnlyList<string>? Misquotes { get; init; }

    public int? Grade { get; init; }

    public string? GradeReason { get; init; }

    public IReadOnlyList<JudgedClaim>? Claims { get; init; }

    public required IReadOnlyDictionary<string, double> Metrics { get; init; }

    /// <summary>Provider tokens of the answer call(s), retries included.</summary>
    public long InputTokens { get; init; }

    /// <summary>The part of <see cref="InputTokens"/> the provider read from its prompt cache.</summary>
    public long CachedInputTokens { get; init; }

    public long OutputTokens { get; init; }

    /// <summary>
    /// Long-context mode: where the evidence sits in the passage block, 0 start to 1 end (mean over the spans; "lost in
    /// the middle"); null otherwise.
    /// </summary>
    public double? EvidenceDepth { get; init; }

    /// <summary>Agent mode (EXP-12): the steps and tool calls of the agent; null otherwise.</summary>
    public AgentTrace? Agent { get; init; }

    /// <summary>Attempts of the structured answer call (2: one retry).</summary>
    public int Attempts { get; init; } = 1;

    /// <summary>Milliseconds per stage: the retrieval stages, <c>answer</c> (all model calls of an agent), <c>tools</c> (an agent's tool calls), <c>judge</c>.</summary>
    public required IReadOnlyDictionary<string, double> TimingsMs { get; init; }

    /// <summary>Failures survived with a fallback: invalid answer or judge output, retrieval problems; null: none.</summary>
    public IReadOnlyList<string>? Problems { get; init; }
}

/// <summary>Aggregation of answer outcomes: per question first (the bootstrap unit), then over questions.</summary>
public static class AnswerOutcomes
{
    /// <summary>The metric per question: the mean over the question's queries where the metric applies.</summary>
    public static IReadOnlyDictionary<string, double> PerQuestion(IEnumerable<AnswerOutcome> outcomes, string metric)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        return outcomes
            .Where(o => o.Metrics.ContainsKey(metric))
            .GroupBy(o => o.Question, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Average(o => o.Metrics[metric]), StringComparer.Ordinal);
    }

    public static Estimate Estimate(IEnumerable<AnswerOutcome> outcomes, string metric) =>
        Bootstrap.Mean([.. PerQuestion(outcomes, metric).Values]);

    /// <summary>Paired difference <c>b − a</c> over the questions where both runs have the metric.</summary>
    public static Estimate Difference(IEnumerable<AnswerOutcome> a, IEnumerable<AnswerOutcome> b, string metric)
    {
        var left = PerQuestion(a, metric);
        var right = PerQuestion(b, metric);
        return Bootstrap.Difference([.. left.Where(p => right.ContainsKey(p.Key)).OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => (p.Value, right[p.Key]))]);
    }
}
