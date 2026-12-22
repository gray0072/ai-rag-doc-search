using System.Globalization;
using System.Text;
using System.Text.Json;
using DocSearch.AI.Usage;
using DocSearch.Core.Evaluation;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The Markdown report of an answer evaluation (spec 07 §5, §7): header with the judge, configurations, the main table
/// of answer metrics with 95% CIs, checks, cost and latency, paired differences against the baseline, breakdowns per
/// language and type, and the failures with what the model said and why the judge graded it so.
/// </summary>
public static class AnswerReportWriter
{
    /// <summary>The metrics of the main table, in order; for <c>refused-answerable</c>, <c>hallucinated</c>, <c>uncited</c> and <c>misquotes</c> lower is better.</summary>
    public static IReadOnlyList<string> Headline { get; } =
    [
        AnswerMetrics.Correctness,
        AnswerMetrics.Correct,
        AnswerMetrics.Faithfulness,
        AnswerMetrics.CitationPrecision,
        AnswerMetrics.CitationRecall,
        AnswerMetrics.RefusedUnanswerable,
        AnswerMetrics.RefusedAnswerable,
        AnswerMetrics.Language,
        AnswerMetrics.Names,
        AnswerMetrics.ContextRecall,
        AnswerMetrics.ContextFull,
    ];

    /// <summary>The metrics of the paired comparison.</summary>
    public static IReadOnlyList<string> Compared { get; } =
    [
        AnswerMetrics.Correctness, AnswerMetrics.Faithfulness, AnswerMetrics.CitationRecall, AnswerMetrics.RefusedUnanswerable, AnswerMetrics.RefusedAnswerable,
    ];

    private const int FailureCount = 10;

    private const string ParityAnswer = "answer";
    private const string ParityCitations = "citations";
    private const string ParityContext = "context";
    private const string ParityTools = "tool calls";
    private const string ParityMetrics = "metrics";

    private static readonly JsonSerializerOptions IndentedJson = new(RetrievalReport.JsonOptions) { WriteIndented = true };

    public static bool LowerIsBetter(string metric) =>
        metric is AnswerMetrics.RefusedAnswerable or AnswerMetrics.Hallucinated or AnswerMetrics.Uncited or AnswerMetrics.Misquotes;

    public static string Write(AnswerReport report, IReadOnlyList<GoldenQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(questions);
        var md = new StringBuilder();
        var byId = questions.ToDictionary(q => q.Id, StringComparer.Ordinal);
        var baseline = report.GetRun(report.Baseline);

        md.AppendLine(Invariant($"# {report.Experiment} — {report.Label}"));
        md.AppendLine();
        md.AppendLine("| | |");
        md.AppendLine("|---|---|");
        md.AppendLine(Invariant($"| Date | {report.Date} |"));
        md.AppendLine(Invariant($"| Commit | `{report.Commit}` |"));
        md.AppendLine(Invariant($"| Dataset | golden set {report.Dataset.Version}, file hash `{report.Dataset.Hash}` |"));
        md.AppendLine(Invariant($"| Split | `{report.Split}`: {report.Dataset.Questions} questions ({report.Dataset.Answerable} answerable, {report.Dataset.Questions - report.Dataset.Answerable} unanswerable), {report.Dataset.Queries} queries in {string.Join(", ", report.Languages)}{(report.Types is null ? "" : $"; types {string.Join(", ", report.Types)}")}{(report.Books is null ? "" : $"; books {string.Join(", ", report.Books)}")} |"));
        md.AppendLine(report.Judge is { } j
            ? Invariant($"| Judge | {j.Profile} (`{j.Model}`), prompts `{j.Prompts}`, temperature 0 |")
            : "| Judge | none (`--no-judge`): correctness, faithfulness and judged citation support are missing |");
        md.AppendLine(Invariant($"| Baseline | `{report.Baseline}` |"));
        foreach (var run in report.Runs.Where(r => r.Api is not null))
        {
            var c = run.Api!.Configuration;
            md.AppendLine(Invariant(
                $"| API | `{run.Name}`: `POST {run.Api.Url.TrimEnd('/')}/api/ask` (JSON, method `{run.Api.Method}`, the golden language, no book filter); the service reported configuration `{c.Name}` (`{c.File}`), chunking `{c.Chunking}`, embedding `{c.Embedding}`, answer profile `{c.AnswerProfile}`, prompt `{c.Prompt}`. The service's AI calls are not in the usage table; its context, tool calls and tokens are rebuilt from the response |"));
        }

        md.AppendLine(Invariant($"| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, {Bootstrap.Resamples} resamples |"));
        md.AppendLine(report.ColdQueries
            ? Invariant($"| Latency | cold: retrieval and answer calls were made for every query (`--cold`), {report.Parallel} at a time |")
            : Invariant($"| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); {report.Parallel} queries at a time |"));
        md.AppendLine();

        md.AppendLine("## Configurations");
        md.AppendLine();
        md.AppendLine("| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context), steps (agent) | Retrieval |");
        md.AppendLine("|---|---|---|---|---|---|");
        foreach (var run in report.Runs)
        {
            var closed = run.Method == AnswerMethods.ClosedBook;
            var k = run.Config["retrieval"]?["k"]?.GetValue<int>();
            var context = run.Method == AnswerMethods.LongContext
                ? $"scope `{run.Scope}`"
                : run.Method == AnswerMethods.Agent
                ? Invariant($"≤ {run.Config["answer"]?["steps"]} rounds; per search ≤ {k} passages / {run.Budget:N0} new tokens")
                : closed ? "—" : Invariant($"{k} / {run.Budget:N0} / {run.Order}{(run.Config["answer"]?["neighbors"]?.GetValue<int>() is > 0 and var n ? $" / ±{n} paragraphs" : "")}");
            var retrieves = run.Method is AnswerMethods.Rag or AnswerMethods.Agent || (run.Method == AnswerMethods.LongContext && Core.Answering.LongContextScopes.UsesRetrieval(run.Scope ?? ""));
            var router = run.Method == AnswerMethods.LongContext && Core.Answering.LongContextScopes.UsesRouter(run.Scope ?? "")
                ? $"book router {run.Config["retrieval"]?["books"]?["profile"]} {run.Config["retrieval"]?["books"]?["prompt"]}"
                : "—";
            md.AppendLine(Invariant(
                $"| `{run.Name}` | {run.Method} | {run.AnswerProfile} (`{run.AnswerModel}`) | `{run.Prompt}` | {context} | {(retrieves ? Retrieval(run) : router)} |"));
        }

        md.AppendLine();
        md.AppendLine("## Main results");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", Headline) + " |");
        md.AppendLine("|---|" + string.Concat(Headline.Select(_ => "---|")));
        var best = Headline.ToDictionary(
            m => m,
            m =>
            {
                var values = report.Runs.Select(r => r.Summary.GetValueOrDefault(m)).OfType<Estimate>().Where(e => e.Count > 0).Select(e => e.Mean).ToList();
                return values.Count < 2 ? double.NaN : LowerIsBetter(m) ? values.Min() : values.Max();
            },
            StringComparer.Ordinal);
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", Headline.Select(m =>
            {
                var e = run.Summary.GetValueOrDefault(m);
                if (e is null || e.Count == 0)
                {
                    return "—";
                }

                var text = RetrievalReportWriter.FormatEstimate(e);
                return Math.Round(e.Mean, 2) == Math.Round(best[m], 2) ? $"**{text}**" : text;
            })) + " |");
        }

        md.AppendLine();
        md.AppendLine("Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.");
        md.AppendLine();

        md.AppendLine("## Checks, cost and latency");
        md.AppendLine();
        md.AppendLine("| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |");
        md.AppendLine("|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|");
        foreach (var run in report.Runs)
        {
            var q = run.Queries;
            var n = Math.Max(1, q.Count);
            var answer = Latency(q, o => o.TimingsMs.GetValueOrDefault("answer"));
            var total = Latency(q, o => o.TimingsMs.Where(t => t.Key != "judge").Sum(t => t.Value));
            md.AppendLine(Invariant(
                $"| `{run.Name}` | {q.Count(o => o.Problems?.Any(p => p.StartsWith("answer:", StringComparison.Ordinal)) == true && o.Answer == LlmAnswerer.FallbackAnswer)} | {q.Count(o => o.Attempts > 1)} | {q.Sum(o => o.Hallucinated?.Count ?? 0)} | {q.Count(o => o.Metrics.GetValueOrDefault(AnswerMetrics.Uncited) > 0)} | {q.Sum(o => o.Misquotes?.Count ?? 0)} | {q.Average(o => o.Passages.Count):0.0} / {q.Average(o => o.ContextTokens):N0} | {run.AnswerInputTokens / n:N0} / {run.AnswerOutputTokens / n:N0} | {Ms(answer)} | {Ms(total)} | {(run.AnswerUsd is { } usd ? (usd * 100 / n).ToString("0.0000", CultureInfo.InvariantCulture) : "local")} | {(run.AnswerUsdWithProviderCache is { } cached ? Invariant($"{cached * 100 / n:0.0000} ({100.0 * run.AnswerCachedInputTokens / Math.Max(1, run.AnswerInputTokens):0}%)") : "—")} |"));
        }

        md.AppendLine();
        md.AppendLine("Fallbacks: answers that stayed invalid after one retry and became the \"could not answer\" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; \"with provider cache\": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).");
        md.AppendLine();
        md.AppendLine("### Usage of the runs as they happened");
        md.AppendLine();
        md.AppendLine("| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |");
        md.AppendLine("|---|---|---|---|---:|---:|---:|---:|---:|");
        foreach (var run in report.Runs)
        {
            foreach (var u in run.Usage)
            {
                md.AppendLine(Invariant($"| `{run.Name}` | {u.Profile} | `{u.Model}` | {u.Operation} | {u.Items:N0} | {u.CachedItems:N0} | {u.InputTokens:N0} | {u.OutputTokens:N0} | {AiUsageLedger.FormatCost(u.CostUsd)} |"));
            }
        }

        md.AppendLine();
        if (report.Runs.Count > 1)
        {
            md.AppendLine(Invariant($"## Paired comparison with `{report.Baseline}`"));
            md.AppendLine();
            md.AppendLine("Difference run − baseline over the questions both have; an interval that contains 0 is no difference.");
            md.AppendLine();
            md.AppendLine("| Run | " + string.Join(" | ", Compared) + " |");
            md.AppendLine("|---|" + string.Concat(Compared.Select(_ => "---|")));
            foreach (var run in report.Runs.Where(r => r != baseline))
            {
                md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", Compared.Select(m =>
                {
                    var d = AnswerOutcomes.Difference(baseline.Queries, run.Queries, m);
                    return d.Count == 0 ? "—" : Invariant($"{d.Mean:+0.00;-0.00;0.00} [{d.Low:+0.00;-0.00;0.00}, {d.High:+0.00;-0.00;0.00}]");
                })) + " |");
            }

            md.AppendLine();
        }

        WriteApiParity(md, report);
        md.AppendLine("## Per language");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", report.Languages.SelectMany(l => new[] { $"{l} correctness", $"{l} faithfulness", $"{l} language", $"{l} names" })) + " |");
        md.AppendLine("|---|" + string.Concat(Enumerable.Repeat("---|", 4 * report.Languages.Count)));
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", report.Languages.SelectMany(l =>
            {
                var q = run.Queries.Where(o => o.Language == l).ToList();
                return new[] { AnswerMetrics.Correctness, AnswerMetrics.Faithfulness, AnswerMetrics.Language, AnswerMetrics.Names }.Select(m => Point(AnswerOutcomes.Estimate(q, m)));
            })) + " |");
        }

        md.AppendLine();
        var types = QuestionTypes.All.Where(t => report.Runs.Any(r => r.Queries.Any(q => q.Type == t))).ToList();
        md.AppendLine("## Per type");
        md.AppendLine();
        md.AppendLine("Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", types.Select(t => Invariant($"{t} ({baseline.Queries.Where(q => q.Type == t).Select(q => q.Question).Distinct().Count()})"))) + " |");
        md.AppendLine("|---|" + string.Concat(types.Select(_ => "---:|")));
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", types.Select(t =>
                Point(AnswerOutcomes.Estimate(run.Queries.Where(q => q.Type == t), t == QuestionTypes.Unanswerable ? AnswerMetrics.RefusedUnanswerable : AnswerMetrics.Correctness)))) + " |");
        }

        md.AppendLine();
        md.AppendLine("Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.");
        md.AppendLine();
        var answerableTypes = types.Where(t => t != QuestionTypes.Unanswerable).ToList();
        md.AppendLine("| Run | " + string.Join(" | ", answerableTypes) + " |");
        md.AppendLine("|---|" + string.Concat(answerableTypes.Select(_ => "---:|")));
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", answerableTypes.Select(t =>
            {
                var q = run.Queries.Where(o => o.Type == t).ToList();
                return $"{Point(AnswerOutcomes.Estimate(q, AnswerMetrics.ContextFull))} / {Point(AnswerOutcomes.Estimate(q, AnswerMetrics.ContextRecall))}";
            })) + " |");
        }

        md.AppendLine();
        WriteAgent(md, report, types);
        WriteDepth(md, report);
        md.AppendLine("## Failures");
        md.AppendLine();
        WriteWorst(md, baseline, byId);
        foreach (var run in report.Runs.Where(r => r != baseline && r.Queries.Any(q => q.Agent is not null)))
        {
            WriteWorst(md, run, byId);
        }

        WriteUnrefused(md, baseline, byId);
        foreach (var run in report.Runs.Where(r => r != baseline))
        {
            WriteLosses(md, baseline, run, byId);
        }

        var problems = report.Runs.SelectMany(r => r.Queries.Where(q => q.Problems is not null).Select(q => (Run: r.Name, q.Query, Problems: q.Problems!))).ToList();
        if (problems.Count > 0)
        {
            md.AppendLine("### Problems (fallbacks of retrieval, answer and judge)");
            md.AppendLine();
            foreach (var (run, query, list) in problems.Take(30))
            {
                md.AppendLine(Invariant($"- `{run}` {query}: {Cell(string.Join("; ", list), 300)}"));
            }

            if (problems.Count > 30)
            {
                md.AppendLine(Invariant($"- … {problems.Count - 30} more in the JSON report."));
            }

            md.AppendLine();
        }

        md.AppendLine("## Conclusion");
        md.AppendLine();
        md.AppendLine("_Written by a person after reading the numbers, and copied into docs/research/findings.md._");
        md.AppendLine();
        md.AppendLine("## Effective configurations");
        md.AppendLine();
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"`{run.Name}`:"));
            md.AppendLine();
            md.AppendLine("```json");
            md.AppendLine(run.Config.ToJsonString(IndentedJson));
            md.AppendLine("```");
            md.AppendLine();
        }

        return md.ToString();
    }

    /// <summary>
    /// Per run through the service (<c>--api</c>), how many queries have the same answer text, citations, context
    /// (passage ids and texts), tool calls and metrics as the in-memory run of the same configuration, and every query
    /// that differs with what differs (spec 09 §6).
    /// </summary>
    private static void WriteApiParity(StringBuilder md, AnswerReport report)
    {
        foreach (var run in report.Runs.Where(r => r.Api is not null))
        {
            var local = report.Runs.FirstOrDefault(r => r.Api is null && EvalCommands.ApiRunName(r.Name) == run.Name);
            if (local is null)
            {
                continue;
            }

            var byQuery = local.Queries.ToDictionary(q => q.Query, StringComparer.Ordinal);
            var pairs = run.Queries.Where(q => byQuery.ContainsKey(q.Query)).Select(q => (Local: byQuery[q.Query], Api: q)).ToList();
            var differences = pairs.Select(p => (p.Local, p.Api, Reasons: Differences(p.Local, p.Api))).ToList();
            var differing = differences.Where(d => d.Reasons.Count > 0).ToList();
            int Same(string reason) => differences.Count(d => !d.Reasons.Contains(reason));
            md.AppendLine(Invariant($"## API parity: `{run.Name}` against `{local.Name}`"));
            md.AppendLine();
            md.AppendLine("| Queries | Same answer text | Same citations | Same context (passage ids and texts) | Same tool calls | Same metrics | Differ |");
            md.AppendLine("|---:|---:|---:|---:|---:|---:|---:|");
            md.AppendLine(Invariant(
                $"| {pairs.Count} | {Same(ParityAnswer)} | {Same(ParityCitations)} | {Same(ParityContext)} | {Same(ParityTools)} | {Same(ParityMetrics)} | {differing.Count} |"));
            md.AppendLine();
            md.AppendLine("Citations: the valid and the hallucinated ids, in order. Context: the passages in prompt order and the hash of the passage block the model read. Tool calls: tool, arguments, new passages and error of every call of an agent. Metrics: every metric of the query, judge verdicts included.");
            md.AppendLine();
            var budget = run.Queries.Where(q => q.Problems?.Contains(AgentAnswerer.BudgetProblem) == true).Select(q => q.Query).ToList();
            if (budget.Count > 0)
            {
                md.AppendLine(Invariant($"The service's token budget stopped the agent on {budget.Count} queries: {string.Join(", ", budget)}."));
                md.AppendLine();
            }

            if (differing.Count > 0)
            {
                md.AppendLine("| Query | Differs in | In memory | API | Problems (API) |");
                md.AppendLine("|---|---|---|---|---|");
                foreach (var (a, b, reasons) in differing.Take(30))
                {
                    md.AppendLine(Invariant(
                        $"| {a.Query} | {string.Join(", ", reasons)} | {Cell(a.Answer, 150)} | {Cell(b.Answer, 150)} | {Cell(string.Join("; ", b.Problems ?? []), 120)} |"));
                }

                if (differing.Count > 30)
                {
                    md.AppendLine(Invariant($"| … {differing.Count - 30} more in the JSON report | | | | |"));
                }

                md.AppendLine();
            }
        }
    }

    /// <summary>What differs between the in-memory answer of a query and the service's.</summary>
    public static IReadOnlyList<string> Differences(AnswerOutcome a, AnswerOutcome b)
    {
        var reasons = new List<string>();
        if (a.Answer != b.Answer || a.Refused != b.Refused)
        {
            reasons.Add(ParityAnswer);
        }

        if (!a.Citations.SequenceEqual(b.Citations, StringComparer.Ordinal) || !(a.Hallucinated ?? []).SequenceEqual(b.Hallucinated ?? [], StringComparer.Ordinal))
        {
            reasons.Add(ParityCitations);
        }

        if (!a.Passages.SequenceEqual(b.Passages, StringComparer.Ordinal) || a.ContextHash != b.ContextHash)
        {
            reasons.Add(ParityContext);
        }

        static IEnumerable<string> Calls(AnswerOutcome o) =>
            (o.Agent?.ToolCalls ?? []).Select(c => $"{c.Step} {c.Tool} {c.Arguments} {string.Join(",", c.Passages)} {c.Error}");
        if (!Calls(a).SequenceEqual(Calls(b), StringComparer.Ordinal))
        {
            reasons.Add(ParityTools);
        }

        if (a.Metrics.Count != b.Metrics.Count || a.Metrics.Any(m => !b.Metrics.TryGetValue(m.Key, out var v) || Math.Abs(v - m.Value) > 1e-9))
        {
            reasons.Add(ParityMetrics);
        }

        return reasons;
    }

    /// <summary>What the agents did (EXP-12): rounds, tool calls, the step limit, tokens and time, overall and per type.</summary>
    private static void WriteAgent(StringBuilder md, AnswerReport report, IReadOnlyList<string> types)
    {
        var runs = report.Runs.Where(r => r.Queries.Any(q => q.Agent is not null)).ToList();
        if (runs.Count == 0)
        {
            return;
        }

        md.AppendLine("## Agent");
        md.AppendLine();
        md.AppendLine("| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |");
        md.AppendLine("|---|---|---:|---:|---:|---:|---:|---|---|---|---|");
        foreach (var run in runs)
        {
            var q = run.Queries.Where(o => o.Agent is not null).ToList();
            var n = Math.Max(1, q.Count);
            var tokens = Latency(q, o => o.ContextTokens);
            md.AppendLine(Invariant(
                $"| `{run.Name}` | {q.Average(o => o.Agent!.Steps):0.00} / {q.Max(o => o.Agent!.Steps)} | {q.Average(o => o.Agent!.Searches):0.00} | {q.Average(o => o.Agent!.Reads):0.00} | {q.Sum(o => o.Agent!.ToolCalls.Count(c => c.Error is not null))} | {q.Count(o => o.Agent!.LimitHit)} ({100.0 * q.Count(o => o.Agent!.LimitHit) / n:0}%) | {q.Average(o => o.Agent!.ModelCalls.Count):0.00} | {tokens.Median:N0} / {tokens.P95:N0} | {q.Sum(o => o.InputTokens) / n:N0} / {q.Sum(o => o.OutputTokens) / n:N0} | {Ms(Latency(q, o => o.TimingsMs.GetValueOrDefault("answer")))} | {Ms(Latency(q, o => o.TimingsMs.GetValueOrDefault("tools")))} |"));
        }

        md.AppendLine();
        md.AppendLine("Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).");
        md.AppendLine();
        md.AppendLine("Rounds / searches / reads per query by type:");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", types) + " |");
        md.AppendLine("|---|" + string.Concat(types.Select(_ => "---:|")));
        foreach (var run in runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", types.Select(t =>
            {
                var q = run.Queries.Where(o => o.Type == t && o.Agent is not null).ToList();
                return q.Count == 0 ? "—" : Invariant($"{q.Average(o => o.Agent!.Steps):0.0} / {q.Average(o => o.Agent!.Searches):0.0} / {q.Average(o => o.Agent!.Reads):0.0}");
            })) + " |");
        }

        md.AppendLine();
    }

    /// <summary>"Lost in the middle": correctness by where the evidence sits in a long context (runs that record it).</summary>
    private static void WriteDepth(StringBuilder md, AnswerReport report)
    {
        var runs = report.Runs.Where(r => r.Queries.Any(q => q.EvidenceDepth is not null)).ToList();
        if (runs.Count == 0)
        {
            return;
        }

        (string Name, double Low, double High)[] bands = [("start (0–⅓)", 0, 1 / 3.0), ("middle (⅓–⅔)", 1 / 3.0, 2 / 3.0), ("end (⅔–1)", 2 / 3.0, 1.01)];
        md.AppendLine("## Evidence position in a long context");
        md.AppendLine();
        md.AppendLine("Correctness of answerable queries by where their evidence sits in the passage block (0 start, 1 end; mean over the evidence spans), queries in brackets: the \"lost in the middle\" check.");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", bands.Select(b => b.Name)) + " |");
        md.AppendLine("|---|" + string.Concat(bands.Select(_ => "---:|")));
        foreach (var run in runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | ") + string.Join(" | ", bands.Select(b =>
            {
                var q = run.Queries.Where(o => o.EvidenceDepth is { } d && d >= b.Low && d < b.High && o.Metrics.ContainsKey(AnswerMetrics.Correctness)).ToList();
                return q.Count == 0 ? "—" : Invariant($"{q.Average(o => o.Metrics[AnswerMetrics.Correctness]):0.00} ({q.Count})");
            })) + " |");
        }

        md.AppendLine();
    }

    private static void WriteWorst(StringBuilder md, AnswerRun run, Dictionary<string, GoldenQuestion> byId)
    {
        var worst = AnswerOutcomes.PerQuestion(run.Queries, AnswerMetrics.Correctness)
            .OrderBy(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal)
            .Where(p => p.Value < 1)
            .Take(FailureCount)
            .ToList();
        md.AppendLine(Invariant($"### Worst answerable questions of `{run.Name}`"));
        md.AppendLine();
        if (worst.Count == 0)
        {
            md.AppendLine("None: every answerable question is correct and complete in every language.");
            md.AppendLine();
            return;
        }

        foreach (var (id, value) in worst)
        {
            var q = byId.GetValueOrDefault(id);
            md.AppendLine(Invariant($"**{id}** ({q?.Type}, correctness {value:0.00}): {Cell(q?.Question.En ?? "", 300)} — reference: {Cell(q?.Answer ?? "", 300)}"));
            md.AppendLine();
            foreach (var o in run.Queries.Where(o => o.Question == id).OrderBy(o => o.Language, StringComparer.Ordinal))
            {
                md.AppendLine(Invariant($"- {o.Language}: {Describe(o)}"));
            }

            md.AppendLine();
        }
    }

    private static void WriteUnrefused(StringBuilder md, AnswerRun run, Dictionary<string, GoldenQuestion> byId)
    {
        var answered = run.Queries.Where(o => !o.Answerable && !o.Refused).ToList();
        md.AppendLine(Invariant($"### Unanswerable questions that `{run.Name}` answered ({answered.Count} of {run.Queries.Count(o => !o.Answerable)} queries)"));
        md.AppendLine();
        foreach (var o in answered.Take(FailureCount))
        {
            md.AppendLine(Invariant($"- {o.Query} ({Cell(byId.GetValueOrDefault(o.Question)?.Question.En ?? "", 200)}): {Cell(o.Answer, 300)}"));
        }

        md.AppendLine();
    }

    private static void WriteLosses(StringBuilder md, AnswerRun baseline, AnswerRun run, Dictionary<string, GoldenQuestion> byId)
    {
        var a = AnswerOutcomes.PerQuestion(baseline.Queries, AnswerMetrics.Correctness);
        var b = AnswerOutcomes.PerQuestion(run.Queries, AnswerMetrics.Correctness);
        var losses = a.Where(p => b.ContainsKey(p.Key) && b[p.Key] < p.Value)
            .Select(p => (Id: p.Key, Delta: b[p.Key] - p.Value))
            .OrderBy(x => x.Delta).ThenBy(x => x.Id, StringComparer.Ordinal)
            .Take(5)
            .ToList();
        md.AppendLine(Invariant($"### Largest correctness losses of `{run.Name}` against `{baseline.Name}`"));
        md.AppendLine();
        if (losses.Count == 0)
        {
            md.AppendLine("None.");
            md.AppendLine();
            return;
        }

        foreach (var (id, delta) in losses)
        {
            md.AppendLine(Invariant($"**{id}** ({byId.GetValueOrDefault(id)?.Type}, {delta:+0.00;-0.00}): {Cell(byId.GetValueOrDefault(id)?.Question.En ?? "", 300)}"));
            md.AppendLine();
            foreach (var o in run.Queries.Where(o => o.Question == id && o.Metrics.GetValueOrDefault(AnswerMetrics.Correctness, 1) < 1).OrderBy(o => o.Language, StringComparer.Ordinal))
            {
                md.AppendLine(Invariant($"- {o.Language}: {Describe(o)}"));
            }

            md.AppendLine();
        }
    }

    private static string Describe(AnswerOutcome o)
    {
        var verdict = o.Refused ? "refused" : o.Grade is { } g ? Invariant($"grade {g}: {Cell(o.GradeReason ?? "", 300)}") : "not graded";
        var context = o.Metrics.TryGetValue(AnswerMetrics.ContextRecall, out var recall) ? Invariant($"; evidence in the passages {recall:0.00}") : "";
        return Invariant($"\"{Cell(o.Answer, 400)}\" — {verdict}{context}{Trace(o.Agent)}");
    }

    /// <summary>The tool calls of an agent answer, in one line: <c>1 search "…" [oz] +6</c>.</summary>
    private static string Trace(Core.Answering.AgentTrace? trace)
    {
        if (trace is null)
        {
            return "";
        }

        var calls = trace.ToolCalls.Select(c =>
        {
            var args = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(c.Arguments) ?? [];
            string Arg(string name) => args.TryGetValue(name, out var v) ? (v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : v.GetRawText()) : "";
            var what = c.Tool == Core.Answering.AgentTools.Search
                ? $"search \"{Arg("query")}\"{(Arg("book") is { Length: > 0 } b ? $" [{b}]" : "")}"
                : c.Tool == Core.Answering.AgentTools.Read ? $"read {Arg("id")} {Arg("n")}".TrimEnd() : c.Tool;
            return Invariant($"{c.Step} {what} {(c.Error is null ? $"+{c.Passages.Count}" : "error")}");
        });
        return Cell($"; agent: {string.Join(", ", calls)}{(trace.LimitHit ? " (step limit)" : "")}", 600);
    }

    private static string Retrieval(AnswerRun run)
    {
        var r = run.Config["retrieval"];
        var parts = new List<string> { $"{r?["mode"]} {run.Config["index"]?["embedding"]}" };
        if (run.Config["index"]?["headers"]?.GetValue<string>() is { } headers and not "none")
        {
            parts.Add($"headers {headers}");
        }

        if (run.Config["index"]?["context"] is { } context)
        {
            parts.Add($"context {context["profile"]} {context["prompt"]}");
        }

        if (r?["query"] is { } query)
        {
            parts.Add($"query {query["method"]} {query["profile"]}");
        }

        if (r?["rerank"] is { } rerank)
        {
            parts.Add($"rerank {rerank["method"]} {rerank["profile"]} @{rerank["depth"]}");
        }

        if (r?["books"] is { } books)
        {
            parts.Add($"books {books["filter"]}");
        }

        return string.Join("; ", parts);
    }

    private static (double Median, double P95) Latency(IReadOnlyList<AnswerOutcome> outcomes, Func<AnswerOutcome, double> value)
    {
        var values = outcomes.Select(value).Order().ToArray();
        if (values.Length == 0)
        {
            return (0, 0);
        }

        static double Percentile(double[] sorted, double p)
        {
            var position = p * (sorted.Length - 1);
            var lower = (int)Math.Floor(position);
            var upper = (int)Math.Ceiling(position);
            return sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
        }

        return (Percentile(values, 0.5), Percentile(values, 0.95));
    }

    private static string Ms((double Median, double P95) l) => Invariant($"{RetrievalEvaluatorFormat(l.Median)} / {RetrievalEvaluatorFormat(l.P95)} ms");

    private static string RetrievalEvaluatorFormat(double ms) => Core.Evaluation.RetrievalEvaluator.FormatMs(ms);

    private static string Point(Estimate e) => e.Count == 0 ? "—" : Invariant($"{e.Mean:0.00}");

    private static string Cell(string text, int max)
    {
        var flat = string.Join(' ', text.Split((char[])['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).Replace("|", "\\|", StringComparison.Ordinal);
        return flat.Length <= max ? flat : flat[..max] + " …";
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
