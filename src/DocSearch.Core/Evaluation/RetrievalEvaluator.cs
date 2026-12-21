using System.Globalization;
using DocSearch.Core.Chunking;
using DocSearch.Core.Retrieval;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// Runs a retriever over the golden questions in the given languages (spec 07 §2, suite <c>retrieval</c>) and scores
/// each answerable query against its evidence spans. Unanswerable questions are searched too (they count for latency)
/// but get no metrics. <paramref name="covers"/> decides when a chunk covers a span (null: by characters; chapter level:
/// <see cref="ChapterMap.Covers"/>).
/// </summary>
public sealed class RetrievalEvaluator(EvidenceSpans evidence, Func<EvidenceSpan, Chunk, bool>? covers = null)
{
    /// <summary>Chunk ids kept per query in the outcome (the metrics use the full list).</summary>
    public const int KeptHits = 10;

    public async Task<IReadOnlyList<QueryOutcome>> RunAsync(
        IRetriever retriever,
        IReadOnlyList<GoldenQuestion> questions,
        IReadOnlyList<string> languages,
        int depth,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(retriever);
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(languages);

        var outcomes = new List<QueryOutcome>(questions.Count * languages.Count);
        foreach (var question in questions)
        {
            foreach (var language in languages)
            {
                var query = new SearchQuery($"{question.Id}/{language}", question.Question.Get(language), language);
                var result = await retriever.SearchAsync(query, depth, cancellationToken).ConfigureAwait(false);
                var ranked = result.Hits.Select(h => h.Chunk).ToList();
                var spans = evidence.For(question.Id);
                int? firstHit = null;
                var metrics = question.Answerable && spans.Count > 0 ? RetrievalMetrics.Compute(ranked, spans, out firstHit, covers) : null;
                outcomes.Add(new QueryOutcome
                {
                    Query = query.Id,
                    Question = question.Id,
                    Language = language,
                    Type = question.Type,
                    Book = question.Book,
                    Split = question.Split,
                    Metrics = metrics?.ToDictionary(m => m.Key, m => Math.Round(m.Value, 4), StringComparer.Ordinal),
                    FirstHit = firstHit,
                    Hits = [.. ranked.Take(KeptHits).Select(c => c.Id)],
                    TimingsMs = result.Timings
                        .GroupBy(t => t.Stage, StringComparer.Ordinal)
                        .ToDictionary(g => g.Key, g => Math.Round(g.Sum(t => t.Elapsed.TotalMilliseconds), 3), StringComparer.Ordinal),
                    Books = result.Books,
                    Problems = result.Problems,
                });
            }
        }

        return outcomes;
    }

    /// <summary>
    /// Median and 95th percentile of a stage's time over the queries, in milliseconds; a null stage is the total of
    /// all stages of a query.
    /// </summary>
    public static (double Median, double P95) Latency(IEnumerable<QueryOutcome> outcomes, string? stage)
    {
        ArgumentNullException.ThrowIfNull(outcomes);
        var values = outcomes.Select(o => stage is null ? o.TimingsMs.Values.Sum() : o.TimingsMs.GetValueOrDefault(stage)).Order().ToArray();
        if (values.Length == 0)
        {
            return (0, 0);
        }

        return (Percentile(values, 0.5), Percentile(values, 0.95));
    }

    public static string FormatMs(double ms) => ms.ToString(ms < 10 ? "0.00" : "0", CultureInfo.InvariantCulture);

    private static double Percentile(double[] sorted, double p)
    {
        var position = p * (sorted.Length - 1);
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
    }
}
