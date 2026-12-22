using System.Globalization;
using System.Text;
using DocSearch.AI.Usage;
using DocSearch.Core.Evaluation;

namespace DocSearch.Lab.Eval;

/// <summary>The Markdown view of a <see cref="FollowUpReport"/> (<c>lab eval followups</c>, I15).</summary>
public static class FollowUpReportWriter
{
    /// <summary>The largest loss of a rewrite against its golden question that still counts as "within" (the hypothesis).</summary>
    public const double Tolerance = 0.05;

    private const int WorstCases = 10;

    private static readonly System.Text.Json.JsonSerializerOptions IndentedJson = new(RetrievalReport.JsonOptions) { WriteIndented = true };

    public static string Write(FollowUpReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        var md = new StringBuilder();
        var raw = report.GetRun(FollowUpCommands.Raw);
        var rewrite = report.GetRun(FollowUpCommands.Rewrite);
        var golden = report.GetRun(FollowUpCommands.Golden);
        var languages = raw.Summary.Keys.ToList();
        var recall = FollowUpCommands.Metrics[0];
        var mrr = FollowUpCommands.Metrics[1];

        md.AppendLine(Invariant($"# {report.Experiment} — {report.Label}"));
        md.AppendLine();
        md.AppendLine("| | |");
        md.AppendLine("|---|---|");
        md.AppendLine(Invariant($"| Date | {report.Date} |"));
        md.AppendLine(Invariant($"| Commit | `{report.Commit}` |"));
        md.AppendLine(Invariant(
            $"| Follow-ups | `{report.FollowUps.Path}`, file hash `{report.FollowUps.Hash}`: {report.FollowUps.Count} follow-ups on dev golden questions, {report.Golden.Queries} queries in {string.Join(", ", report.Languages)} |"));
        md.AppendLine(Invariant($"| Evidence | golden set {report.Golden.Version}, file hash `{report.Golden.Hash}`: each follow-up is scored by the evidence of its golden question |"));
        md.AppendLine(Invariant($"| Retrieval | `{report.Configuration}` (configuration below), the same evaluator as `lab eval retrieval` |"));
        md.AppendLine(Invariant($"| Rewrite | `QuestionCondenser` of the service: profile `{report.RewriteProfile}` (`{report.RewriteModel}`), prompt `{report.RewritePrompt}`, temperature 0, the follow-up's history in its language |"));
        md.AppendLine("| Runs | `raw`: the follow-up as asked; `rewrite`: its rewrite (the follow-up when the rewrite kept it or failed); `golden`: the golden question (upper bound) |");
        md.AppendLine(Invariant($"| Statistics | mean over follow-ups, 95% bootstrap CI, {Bootstrap.Resamples} resamples; paired differences on the same follow-ups |"));
        md.AppendLine();

        md.AppendLine("## Hypothesis");
        md.AppendLine();
        md.AppendLine("Written before the run (spec 09 §4, I15 plan): " + report.Hypothesis);
        md.AppendLine();

        md.AppendLine("## Results");
        md.AppendLine();
        md.AppendLine("Mean [95% CI].");
        md.AppendLine();
        md.AppendLine(Invariant($"| Language | {recall} raw | {recall} rewrite | {recall} golden | {mrr} raw | {mrr} rewrite | {mrr} golden |"));
        md.AppendLine("|---|---|---|---|---|---|---|");
        foreach (var language in languages)
        {
            md.AppendLine(Invariant(
                $"| {language} | {Format(raw, language, recall)} | {Format(rewrite, language, recall)} | {Format(golden, language, recall)} | {Format(raw, language, mrr)} | {Format(rewrite, language, mrr)} | {Format(golden, language, mrr)} |"));
        }

        md.AppendLine();
        md.AppendLine("## Paired differences");
        md.AppendLine();
        md.AppendLine("Against the golden question, on the same follow-ups, 95% CI; \"no difference\" when the interval contains 0.");
        md.AppendLine();
        md.AppendLine("| Language | Metric | rewrite − golden | Verdict | raw − golden | Verdict |");
        md.AppendLine("|---|---|---|---|---|---|");
        foreach (var language in languages)
        {
            foreach (var metric in new[] { recall, mrr })
            {
                var r = Difference(rewrite, golden, language, metric);
                var w = Difference(raw, golden, language, metric);
                md.AppendLine(Invariant($"| {language} | {metric} | {FormatDifference(r)} | {r.Verdict} | {FormatDifference(w)} | {w.Verdict} |"));
            }
        }

        md.AppendLine();
        md.AppendLine("## Hypothesis check");
        md.AppendLine();
        md.AppendLine(Invariant(
            $"\"Lose most of the recall\": raw keeps less than half of the golden {recall}. \"Within {Tolerance:0.00}\": the mean of rewrite − golden is at least −{Tolerance:0.00} (the CI shows how sure that is with {report.FollowUps.Count} follow-ups)."));
        md.AppendLine();
        md.AppendLine(Invariant($"| Language | raw / golden {recall} | Raw loses most | rewrite − golden {recall} | rewrite − golden {mrr} | Rewrite within {Tolerance:0.00} |"));
        md.AppendLine("|---|---:|---|---|---|---|");
        foreach (var language in languages)
        {
            var share = golden.Summary[language][recall].Mean > 0 ? raw.Summary[language][recall].Mean / golden.Summary[language][recall].Mean : double.NaN;
            var r = Difference(rewrite, golden, language, recall);
            var m = Difference(rewrite, golden, language, mrr);
            md.AppendLine(Invariant(
                $"| {language} | {share:0.00} | {(share < 0.5 ? "yes" : "no")} | {FormatDifference(r)} | {FormatDifference(m)} | {(r.Mean >= -Tolerance && m.Mean >= -Tolerance ? "yes" : "no")} |"));
        }

        WriteRewrites(md, report, raw, rewrite, golden, recall);
        WriteWorst(md, report, rewrite, golden, recall, "Largest losses of `rewrite` against `golden`");
        WriteWorst(md, report, raw, golden, recall, "Largest losses of `raw` against `golden`");
        WriteProblems(md, report);
        WriteUsage(md, report);

        md.AppendLine("## Configuration");
        md.AppendLine();
        md.AppendLine("<details><summary><code>" + report.Configuration + "</code></summary>");
        md.AppendLine();
        md.AppendLine("```json");
        md.AppendLine(report.Config.ToJsonString(IndentedJson));
        md.AppendLine("```");
        md.AppendLine();
        md.AppendLine("</details>");
        md.AppendLine();
        md.AppendLine("## Conclusion");
        md.AppendLine();
        md.AppendLine("_To be written after reading the numbers._");
        return md.ToString().ReplaceLineEndings("\n");
    }

    private static void WriteRewrites(StringBuilder md, FollowUpReport report, FollowUpRun raw, FollowUpRun rewrite, FollowUpRun golden, string metric)
    {
        md.AppendLine();
        md.AppendLine("## Rewrites");
        md.AppendLine();
        md.AppendLine(Invariant($"Every follow-up with its rewrite and the golden question; the last column is {metric} of raw / rewrite / golden. *kept*: the rewrite returned the follow-up unchanged."));
        md.AppendLine();
        md.AppendLine("| Follow-up | Lang | Asked | Rewrite | Golden question | Recall |");
        md.AppendLine("|---|---|---|---|---|---|");
        foreach (var w in report.Rewrites)
        {
            var query = $"{w.Golden}/{w.Language}";
            md.AppendLine(Invariant(
                $"| {w.Id} ({w.Golden}) | {w.Language} | {Cell(w.FollowUp)} | {(w.Problem is not null ? $"*failed*: {Cell(w.Problem)}" : w.Rewritten ? Cell(w.Rewrite) : "*kept*")} | {Cell(w.GoldenQuestion)} | {Value(raw, query, metric)} / {Value(rewrite, query, metric)} / {Value(golden, query, metric)} |"));
        }
    }

    private static void WriteWorst(StringBuilder md, FollowUpReport report, FollowUpRun run, FollowUpRun golden, string metric, string title)
    {
        md.AppendLine();
        md.AppendLine("## " + title);
        md.AppendLine();
        var goldenByQuery = golden.Queries.Where(q => q.Metrics is not null).ToDictionary(q => q.Query, StringComparer.Ordinal);
        var losses = run.Queries
            .Where(q => q.Metrics is not null && goldenByQuery.ContainsKey(q.Query))
            .Select(q => (Query: q, Golden: goldenByQuery[q.Query], Loss: goldenByQuery[q.Query].Metrics![metric] - q.Metrics![metric]))
            .Where(x => x.Loss > 0)
            .OrderByDescending(x => x.Loss)
            .ThenBy(x => x.Query.Query, StringComparer.Ordinal)
            .Take(WorstCases)
            .ToList();
        if (losses.Count == 0)
        {
            md.AppendLine(Invariant($"None: `{run.Name}` reaches the golden {metric} on every query."));
            return;
        }

        md.AppendLine(Invariant($"Queries where `{run.Name}` has a lower {metric} than the golden question, largest first (at most {WorstCases}); first hit is the rank of the first chunk with evidence."));
        md.AppendLine();
        foreach (var (query, gold, loss) in losses)
        {
            var w = report.Rewrites.First(x => $"{x.Golden}/{x.Language}" == query.Query);
            var text = run.Name == FollowUpCommands.Raw ? w.FollowUp : w.Rewrite;
            md.AppendLine(Invariant(
                $"- `{query.Query}` ({query.Type}, {w.Id}): {metric} {query.Metrics![metric]:0.00} vs {gold.Metrics![metric]:0.00} (−{loss:0.00}), first hit {Rank(query.FirstHit)} vs {Rank(gold.FirstHit)}. Searched: \"{Cell(text)}\"; golden: \"{Cell(w.GoldenQuestion)}\"; top 3: {string.Join(", ", query.Hits.Take(3).Select(h => $"`{h}`"))}"));
        }
    }

    private static void WriteProblems(StringBuilder md, FollowUpReport report)
    {
        var failed = report.Rewrites.Where(w => w.Problem is not null).ToList();
        var retrieval = report.Runs.SelectMany(r => r.Queries.Where(q => q.Problems is { Count: > 0 }).Select(q => (Run: r.Name, Query: q))).ToList();
        md.AppendLine();
        md.AppendLine("## Problems");
        md.AppendLine();
        if (failed.Count == 0 && retrieval.Count == 0)
        {
            md.AppendLine("None: every rewrite was valid at the first or second call, and no retrieval stage fell back.");
            return;
        }

        foreach (var w in failed)
        {
            md.AppendLine(Invariant($"- rewrite of `{w.Id}/{w.Language}` (answered as asked): {Cell(w.Problem!)}"));
        }

        foreach (var (run, query) in retrieval)
        {
            md.AppendLine(Invariant($"- `{run}` `{query.Query}`: {string.Join("; ", query.Problems!)}"));
        }
    }

    private static void WriteUsage(StringBuilder md, FollowUpReport report)
    {
        md.AppendLine();
        md.AppendLine("## Cost");
        md.AppendLine();
        var calls = report.Rewrites.Sum(w => w.Attempts);
        md.AppendLine(Invariant(
            $"Rewrites: {report.Rewrites.Count} follow-ups, {calls} calls ({calls - report.Rewrites.Count} retries), {report.Rewrites.Sum(w => w.InputTokens):N0} input and {report.Rewrites.Sum(w => w.OutputTokens):N0} output tokens (cached responses report the tokens of the original call). Model calls per phase (from the AI cache: items from cache):"));
        md.AppendLine();
        md.AppendLine("| Phase | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD |");
        md.AppendLine("|---|---|---|---|---:|---:|---:|---:|---:|---:|");
        foreach (var (phase, u) in report.Usage)
        {
            md.AppendLine(Invariant(
                $"| {phase} | {u.Operation} | {u.Profile} | `{u.Model}` | {u.Items:N0} | {u.CachedItems:N0} | {u.Requests:N0} | {u.InputTokens:N0} | {u.OutputTokens:N0} | {(u.CostUsd is { } c ? c.ToString("0.######", CultureInfo.InvariantCulture) : u.Requests == 0 ? "0" : "no price")} |"));
        }

        var total = report.Usage.Where(u => u.Usage.CostUsd is not null).Sum(u => u.Usage.CostUsd!.Value);
        md.AppendLine();
        md.AppendLine(Invariant($"Total paid in this run: {AiUsageLedger.FormatCost(total)}."));
        md.AppendLine();
    }

    private static Estimate Difference(FollowUpRun a, FollowUpRun golden, string language, string metric) =>
        Outcomes.Difference(golden.Queries.Where(q => Matches(q, language)), a.Queries.Where(q => Matches(q, language)), metric);

    private static bool Matches(QueryOutcome query, string language) => language == "all" || query.Language == language;

    private static string Format(FollowUpRun run, string language, string metric) => RetrievalReportWriter.FormatEstimate(run.Summary[language][metric]);

    private static string FormatDifference(Estimate d) =>
        Invariant($"{d.Mean:+0.000;-0.000;0.000} [{d.Low:+0.000;-0.000;0.000}, {d.High:+0.000;-0.000;0.000}]");

    private static string Value(FollowUpRun run, string query, string metric) =>
        run.Queries.FirstOrDefault(q => q.Query == query)?.Metrics?[metric] is { } value ? Invariant($"{value:0.00}") : "–";

    private static string Rank(int? rank) => rank?.ToString(CultureInfo.InvariantCulture) ?? "none";

    private static string Cell(string text) => text.ReplaceLineEndings(" ").Replace("|", "\\|", StringComparison.Ordinal);

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
