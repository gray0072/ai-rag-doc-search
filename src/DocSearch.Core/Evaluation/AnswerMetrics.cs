using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Evaluation;

/// <summary>What the judge said about one answer; null parts were not asked or failed.</summary>
public sealed record JudgeVerdict
{
    /// <summary>Correctness against the reference: 2 correct and complete, 1 partly, 0 wrong.</summary>
    public int? Grade { get; init; }

    public string? GradeReason { get; init; }

    /// <summary>The answer's claims, each supported by the passages or not.</summary>
    public IReadOnlyList<JudgedClaim>? Claims { get; init; }
}

/// <summary>A claim of an answer and the paragraphs that support it (empty when unsupported).</summary>
public sealed record JudgedClaim(string Claim, bool Supported, IReadOnlyList<string> Paragraphs);

/// <summary>
/// The answer metrics of spec 07 §5 for one query. A metric is present only where it applies, so averages are taken
/// over the queries it applies to (the report says over which):
/// <list type="bullet">
/// <item><c>correctness</c> (grade / 2) and <c>correct</c> (grade 2): answerable questions; a refusal scores 0.</item>
/// <item><c>faithfulness</c>: share of claims the passages support; answers (not refusals) with passages.</item>
/// <item><c>citation-precision</c>: share of cited ids that overlap an evidence span or support a claim (judge); answers of answerable questions that cite something.</item>
/// <item><c>citation-recall</c>: share of evidence spans with a cited paragraph; answers of answerable questions.</item>
/// <item><c>refused-unanswerable</c> / <c>refused-answerable</c>: the refusal pair (high / low is good).</item>
/// <item><c>language</c>: the answer is in the language of the question; all queries.</item>
/// <item><c>names</c>: of the glossary names the question uses, the share the answer repeats in the same form (<see cref="NameForms"/>); answers to questions with such names.</item>
/// <item><c>context-recall</c>: share of evidence spans covered by the passages (the retrieval side); answerable questions with passages.</item>
/// <item><c>context-full</c>: 1 when the passages cover every evidence span (an aggregation question needs all of them); the same queries.</item>
/// <item><c>hallucinated</c> (cited ids not in the passages), <c>uncited</c> (an answer without a valid citation), <c>misquotes</c>: per answer.</item>
/// </list>
/// </summary>
public static class AnswerMetrics
{
    public const string Correctness = "correctness";
    public const string Correct = "correct";
    public const string Faithfulness = "faithfulness";
    public const string CitationPrecision = "citation-precision";
    public const string CitationRecall = "citation-recall";
    public const string RefusedUnanswerable = "refused-unanswerable";
    public const string RefusedAnswerable = "refused-answerable";
    public const string Language = "language";
    public const string Names = "names";
    public const string ContextRecall = "context-recall";
    public const string ContextFull = "context-full";
    public const string Hallucinated = "hallucinated";
    public const string Uncited = "uncited";
    public const string Misquotes = "misquotes";

    public static IReadOnlyList<string> All { get; } =
    [
        Correctness, Correct, Faithfulness, CitationPrecision, CitationRecall, RefusedUnanswerable, RefusedAnswerable,
        Language, Names, ContextRecall, ContextFull, Hallucinated, Uncited, Misquotes,
    ];

    /// <param name="question">The golden question.</param>
    /// <param name="language">The language the question was asked in.</param>
    /// <param name="spans">Its evidence spans (empty for an unanswerable question).</param>
    /// <param name="context">The passages the model got; null in closed-book mode.</param>
    /// <param name="answer">The checked answer.</param>
    /// <param name="verdict">The judge's verdict; null when the run is not judged (then no correctness, faithfulness or judged support).</param>
    /// <param name="corpus">Resolves cited paragraph ids to text spans.</param>
    /// <param name="names">The name forms of the books; null: no <c>names</c> metric.</param>
    public static IReadOnlyDictionary<string, double> Compute(
        GoldenQuestion question,
        string language,
        IReadOnlyList<EvidenceSpan> spans,
        AnswerContext? context,
        CheckedAnswer answer,
        JudgeVerdict? verdict,
        BookCorpus corpus,
        NameForms? names = null)
    {
        ArgumentNullException.ThrowIfNull(question);
        ArgumentNullException.ThrowIfNull(spans);
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(corpus);

        var m = new Dictionary<string, double>(StringComparer.Ordinal);
        var answerable = question.Answerable && spans.Count > 0;
        var text = AnswerChecks.WithoutCitations(answer.Answer.Answer);
        m[Language] = LanguageDetector.Detect(text) == language ? 1 : 0;
        m[question.Answerable ? RefusedAnswerable : RefusedUnanswerable] = answer.Refused ? 1 : 0;

        if (context is not null && answerable)
        {
            var covered = spans.Count(s => context.Chunks.Any(s.IsCoveredBy));
            m[ContextRecall] = (double)covered / spans.Count;
            m[ContextFull] = covered == spans.Count ? 1 : 0;
        }

        if (answerable && verdict is not null && (answer.Refused || verdict.Grade is not null))
        {
            var grade = answer.Refused ? 0 : verdict.Grade!.Value;
            m[Correctness] = grade / 2.0;
            m[Correct] = grade == 2 ? 1 : 0;
        }

        if (answer.Refused)
        {
            return m;
        }

        if (names?.Kept(question.Book, language, question.Question.Get(language), text) is { } kept)
        {
            m[Names] = kept;
        }

        if (context is not null)
        {
            m[Hallucinated] = answer.Hallucinated.Count;
            m[Uncited] = answer.Uncited ? 1 : 0;
            m[Misquotes] = answer.Misquotes.Count;
            if (verdict?.Claims is { Count: > 0 } claims)
            {
                m[Faithfulness] = (double)claims.Count(c => c.Supported) / claims.Count;
            }

            if (answerable)
            {
                var cited = answer.Citations.Select(id => ParagraphId.TryParse(id, out var p) ? corpus.FindParagraph(p) : null).OfType<Paragraph>().ToList();
                m[CitationRecall] = (double)spans.Count(s => cited.Any(p => Overlaps(p, s))) / spans.Count;
                var all = answer.Citations.Count + answer.Hallucinated.Count;
                if (all > 0)
                {
                    var supporting = (verdict?.Claims ?? []).Where(c => c.Supported).SelectMany(c => c.Paragraphs).ToHashSet(StringComparer.Ordinal);
                    var good = cited.Count(p => supporting.Contains(p.Id.ToString()) || spans.Any(s => Overlaps(p, s)));
                    m[CitationPrecision] = (double)good / all;
                }
            }
        }

        return m;
    }

    private static bool Overlaps(Paragraph p, EvidenceSpan s) => p.Id.Edition == s.Edition && p.Start < s.End && s.Start < p.End;
}

/// <summary>
/// Agreement of a judge with human labels (spec 07 §5, "Calibration"): Cohen's kappa corrects the share of equal labels
/// for the agreement two raters reach by chance with their own label frequencies; 1 is perfect, 0 chance level. Above
/// 0.6 is usually read as substantial, above 0.8 as almost perfect.
/// </summary>
public static class Agreement
{
    public static double CohensKappa<T>(IReadOnlyList<(T A, T B)> pairs)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(pairs);
        if (pairs.Count == 0)
        {
            return double.NaN;
        }

        double n = pairs.Count;
        var observed = pairs.Count(p => EqualityComparer<T>.Default.Equals(p.A, p.B)) / n;
        var a = pairs.GroupBy(p => p.A).ToDictionary(g => g.Key, g => g.Count() / n);
        var b = pairs.GroupBy(p => p.B).ToDictionary(g => g.Key, g => g.Count() / n);
        var expected = a.Sum(x => x.Value * b.GetValueOrDefault(x.Key));
        return expected >= 1 ? (observed >= 1 ? 1 : 0) : (observed - expected) / (1 - expected);
    }

    public static double Accuracy<T>(IReadOnlyList<(T A, T B)> pairs)
        where T : notnull
    {
        ArgumentNullException.ThrowIfNull(pairs);
        return pairs.Count == 0 ? double.NaN : (double)pairs.Count(p => EqualityComparer<T>.Default.Equals(p.A, p.B)) / pairs.Count;
    }
}
