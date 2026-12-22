using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using DocSearch.Core.Evaluation;

namespace DocSearch.Lab.Eval;

/// <summary>The kinds of runs of the CI suite.</summary>
public static class CiRunKinds
{
    public const string Retrieval = "retrieval";
    public const string Answers = "answers";
}

/// <summary>
/// The CI evaluation suite (<c>evals/ci/suite.json</c>, spec 14): which configurations <c>lab eval ci</c> replays on
/// which split, with which judge, and which metrics gate a change (I20, ADR-0014).
/// </summary>
public sealed record CiSuite
{
    public const string DefaultRelativePath = "evals/ci/suite.json";

    /// <summary>The split of the golden set: dev (the CI never looks at test, spec 07 §6).</summary>
    public string Split { get; init; } = Splits.Dev;

    public IReadOnlyList<string> Languages { get; init; } = QuestionText.Languages;

    /// <summary>Chat profile of the answer judge (another family than the answer models).</summary>
    public string Judge { get; init; } = AnswerCommands.DefaultJudge;

    /// <summary>Answers at a time in the answer runs.</summary>
    public int Parallel { get; init; } = 4;

    public required IReadOnlyList<CiRun> Runs { get; init; }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>Loads and checks a suite file; an invalid one is an <see cref="InvalidDataException"/>.</summary>
    public static async Task<CiSuite> LoadAsync(string path, CancellationToken cancellationToken)
    {
        CiSuite? suite;
        try
        {
            await using var stream = File.OpenRead(path);
            suite = await JsonSerializer.DeserializeAsync<CiSuite>(stream, Json, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }

        var errors = Validate(suite ?? throw new InvalidDataException($"{path} is empty."));
        return errors.Count == 0 ? suite : throw new InvalidDataException($"{path}: {string.Join(" ", errors)}");
    }

    public static IReadOnlyList<string> Validate(CiSuite suite)
    {
        ArgumentNullException.ThrowIfNull(suite);
        var errors = new List<string>();
        if (suite.Split != Splits.Dev)
        {
            errors.Add($"'split' must be '{Splits.Dev}': the CI tunes nothing, but a gate on test would be read on every change (spec 07 §6).");
        }

        if (suite.Languages.Count == 0 || suite.Languages.Any(l => !QuestionText.Languages.Contains(l)))
        {
            errors.Add($"'languages' must be some of {string.Join(", ", QuestionText.Languages)}.");
        }

        if (suite.Parallel is < 1 or > 16)
        {
            errors.Add("'parallel' must be 1..16.");
        }

        if (suite.Runs is not { Count: > 0 })
        {
            errors.Add("'runs' is empty.");
            return errors;
        }

        foreach (var duplicate in suite.Runs.GroupBy(r => r.Name, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            errors.Add($"Two runs are named '{duplicate.Key}'.");
        }

        foreach (var run in suite.Runs)
        {
            if (string.IsNullOrWhiteSpace(run.Name) || string.IsNullOrWhiteSpace(run.Config))
            {
                errors.Add("Every run needs 'name' and 'config'.");
                continue;
            }

            var metrics = run.Kind switch
            {
                CiRunKinds.Retrieval => RetrievalMetrics.All,
                CiRunKinds.Answers => AnswerMetrics.All,
                _ => null,
            };
            if (metrics is null)
            {
                errors.Add($"Run '{run.Name}': 'kind' must be '{CiRunKinds.Retrieval}' or '{CiRunKinds.Answers}', not '{run.Kind}'.");
                continue;
            }

            if (run.Gates is not { Count: > 0 })
            {
                errors.Add($"Run '{run.Name}' has no 'gates'.");
            }

            foreach (var gate in run.Gates?.Where(g => !metrics.Contains(g)) ?? [])
            {
                errors.Add($"Run '{run.Name}': unknown {run.Kind} metric '{gate}'.");
            }
        }

        return errors;
    }
}

/// <summary>One run of the suite: a configuration file (relative to the repository root) and its gated metrics.</summary>
public sealed record CiRun(string Name, string Kind, string Config, IReadOnlyList<string> Gates);

/// <summary>
/// The committed reference of the CI gates (<c>evals/ci/reference.json</c>): per run and gated metric, the mean with its
/// 95% CI and the value of every question, so a new run is compared question by question (a paired bootstrap).
/// Written by <c>lab eval ci --update-reference</c>; a change of it is a reviewed change of the expected quality.
/// </summary>
public sealed record CiReference
{
    public const string DefaultRelativePath = "evals/ci/reference.json";

    public required string Date { get; init; }

    public required string Commit { get; init; }

    public required DatasetInfo Dataset { get; init; }

    public required string Split { get; init; }

    public required IReadOnlyList<string> Languages { get; init; }

    public JudgeInfo? Judge { get; init; }

    public required IReadOnlyList<CiReferenceRun> Runs { get; init; }

    /// <summary>Indented, so a change of the reference shows question by question in a diff; '+' and non-ASCII as they are; LF on every platform (the files are committed).</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };

    public static async Task<CiReference?> LoadAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            await using var stream = File.OpenRead(path);
            return await JsonSerializer.DeserializeAsync<CiReference>(stream, Json, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }
    }

    public CiReferenceMetric? Find(string run, string metric) =>
        Runs.FirstOrDefault(r => r.Name == run)?.Metrics.GetValueOrDefault(metric);
}

/// <summary>A run of the reference: its kind, the configuration name and the gated metrics.</summary>
public sealed record CiReferenceRun(string Name, string Kind, string Configuration, IReadOnlyDictionary<string, CiReferenceMetric> Metrics);

/// <summary>A gated metric of the reference: mean and 95% CI over questions, and each question's value (its languages averaged).</summary>
public sealed record CiReferenceMetric(double Mean, double Low, double High, int Count, IReadOnlyDictionary<string, double> Questions);

/// <summary>The comparison of one gated metric with the reference.</summary>
/// <param name="Run">The suite run.</param>
/// <param name="Metric">The metric.</param>
/// <param name="HigherIsBetter">The direction of the metric.</param>
/// <param name="Reference">The reference mean; null without a reference.</param>
/// <param name="Now">The mean of this run.</param>
/// <param name="Difference">Now − reference, paired over the questions, with its 95% CI; null when not compared.</param>
/// <param name="Changed">Questions whose value changed.</param>
/// <param name="Verdict"><c>same</c>, <c>no difference</c>, <c>better</c>, <c>worse</c>, <c>no reference</c> or <c>other questions</c>.</param>
/// <param name="Failed">Whether the gate stops the change.</param>
public sealed record CiGateResult(
    string Run, string Metric, bool HigherIsBetter, double? Reference, double Now, Estimate? Difference, int Changed, string Verdict, bool Failed);

/// <summary>
/// The gate rule of spec 14: a gated metric fails when the paired 95% bootstrap CI of (now − reference) over the
/// questions lies wholly on the bad side of zero, the same rule as "a difference inside the interval is no difference"
/// of the research (NFR-4). A replay of an unchanged pipeline from the cache gives exactly the reference ("same").
/// </summary>
public static class CiGates
{
    /// <summary>Per-question values are stored with 6 decimals; smaller differences are equal.</summary>
    private const double Tolerance = 1e-6;

    /// <summary>Metrics where less is better; all others are better when higher.</summary>
    private static readonly HashSet<string> LowerIsBetter = new(StringComparer.Ordinal)
    {
        AnswerMetrics.RefusedAnswerable,
        AnswerMetrics.Hallucinated,
        AnswerMetrics.Uncited,
        AnswerMetrics.Misquotes,
    };

    public static bool HigherIsBetter(string metric) =>
        !LowerIsBetter.Contains(metric) && !metric.StartsWith("tokens@", StringComparison.Ordinal);

    /// <summary>A metric of a run as the reference stores it.</summary>
    public static CiReferenceMetric Measure(IReadOnlyDictionary<string, double> perQuestion)
    {
        ArgumentNullException.ThrowIfNull(perQuestion);
        var estimate = Bootstrap.Mean([.. perQuestion.Values]);
        return new CiReferenceMetric(
            Math.Round(estimate.Mean, 4),
            Math.Round(estimate.Low, 4),
            Math.Round(estimate.High, 4),
            estimate.Count,
            perQuestion.OrderBy(p => p.Key, StringComparer.Ordinal).ToDictionary(p => p.Key, p => Math.Round(p.Value, 6), StringComparer.Ordinal));
    }

    public static CiGateResult Compare(string run, string metric, CiReferenceMetric? reference, IReadOnlyDictionary<string, double> now)
    {
        ArgumentNullException.ThrowIfNull(now);
        var higher = HigherIsBetter(metric);
        var mean = now.Count == 0 ? double.NaN : Math.Round(now.Values.Average(), 4);
        if (reference is null)
        {
            return new CiGateResult(run, metric, higher, null, mean, null, 0, "no reference", true);
        }

        var rounded = now.ToDictionary(p => p.Key, p => Math.Round(p.Value, 6), StringComparer.Ordinal);
        if (!rounded.Keys.ToHashSet(StringComparer.Ordinal).SetEquals(reference.Questions.Keys))
        {
            return new CiGateResult(run, metric, higher, reference.Mean, mean, null, 0, "other questions", true);
        }

        var pairs = reference.Questions.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => (A: p.Value, B: rounded[p.Key])).ToList();
        var changed = pairs.Count(p => Math.Abs(p.A - p.B) > Tolerance);
        if (changed == 0)
        {
            return new CiGateResult(run, metric, higher, reference.Mean, mean, new Estimate(0, 0, 0, pairs.Count), 0, "same", false);
        }

        var difference = Bootstrap.Difference(pairs);
        var (low, high) = higher ? (difference.Low, difference.High) : (-difference.High, -difference.Low);
        var verdict = high < 0 ? "worse" : low > 0 ? "better" : "no difference";
        return new CiGateResult(run, metric, higher, reference.Mean, mean, difference, changed, verdict, verdict == "worse");
    }
}
