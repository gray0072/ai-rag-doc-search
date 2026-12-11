using System.Globalization;
using System.Text;
using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The Markdown report of a retrieval evaluation (spec 07 §7): header, configurations and their cost, the main table
/// with 95% confidence intervals (best candidate in bold; random and oracle are reference points and never bold),
/// paired differences against the baseline, breakdowns per language, type and book, the failures, and a conclusion
/// that a person writes after reading the numbers.
/// </summary>
public static class RetrievalReportWriter
{
    /// <summary>The metrics of the main table and of the paired comparison.</summary>
    public static IReadOnlyList<string> Headline { get; } =
    [
        RetrievalMetrics.Recall(5),
        RetrievalMetrics.Recall(10),
        RetrievalMetrics.Full(10),
        RetrievalMetrics.RecallAtBudget(1000),
        RetrievalMetrics.RecallAtBudget(2000),
        RetrievalMetrics.Mrr,
    ];

    private const int FailureCount = 10;

    private static readonly System.Text.Json.JsonSerializerOptions IndentedJson = new(RetrievalReport.JsonOptions) { WriteIndented = true };

    /// <param name="report">The report.</param>
    /// <param name="questions">The golden questions (texts and evidence for the failures).</param>
    /// <param name="chunks">Chunks per run name, for previews of retrieved chunks; may miss runs.</param>
    public static string Write(RetrievalReport report, IReadOnlyList<GoldenQuestion> questions, IReadOnlyDictionary<string, Func<string, Chunk?>> chunks)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(chunks);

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
        md.AppendLine(Invariant($"| Split | `{report.Split}`: {report.Dataset.Questions} questions, {report.Dataset.Answerable} answerable (scored), {report.Dataset.Queries} queries in {string.Join(", ", report.Languages)} |"));
        md.AppendLine(Invariant($"| Tokens | `{report.Tokenizer}` (chunk sizes, budgets, tokens@k) |"));
        md.AppendLine(Invariant($"| Baseline | `{report.Baseline}` |"));
        md.AppendLine(Invariant($"| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, {Bootstrap.Resamples} resamples |"));
        md.AppendLine();

        md.AppendLine("## Configurations");
        md.AppendLine();
        md.AppendLine("| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |");
        md.AppendLine("|---|---|---|---|---:|---|---|---:|---|");
        foreach (var run in report.Runs)
        {
            var embed = RetrievalEvaluator.Latency(run.Queries, "embed");
            var search = RetrievalEvaluator.Latency(run.Queries, "search");
            var latency = run.Mode == "dense"
                ? $"embed {RetrievalEvaluator.FormatMs(embed.Median)} / {RetrievalEvaluator.FormatMs(embed.P95)} ms, search {RetrievalEvaluator.FormatMs(search.Median)} / {RetrievalEvaluator.FormatMs(search.P95)} ms"
                : run.Mode == "bm25" ? $"search {RetrievalEvaluator.FormatMs(search.Median)} / {RetrievalEvaluator.FormatMs(search.P95)} ms" : "—";
            var i = run.Index;
            md.AppendLine(Invariant(
                $"| `{run.Name}` | {run.Mode} | {i.Chunker} | {Embedding(i)} | {(i.Passages > 0 ? i.Passages : i.Chunks):N0} | {i.MinTokens} / {i.AverageTokens:0} / {i.MaxTokens} | {i.Chunks:N0} / {i.IndexedTokens:N0} | {i.ChunkSeconds + i.EmbedSeconds:0.0} s | {latency} |"));
        }

        md.AppendLine();
        md.AppendLine("Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.");
        var shallow = report.Runs
            .Where(r => r.Index.AverageTokens > 0 && RetrievalMetrics.Budgets[^1] / r.Index.AverageTokens > Depth(r))
            .Select(r => $"`{r.Name}`")
            .ToList();
        if (shallow.Count > 0)
        {
            md.AppendLine();
            md.AppendLine(Invariant($"**Depth warning**: the search depth holds fewer than {RetrievalMetrics.Budgets[^1]} tokens of average chunks for {string.Join(", ", shallow)}; recall at the largest budgets is cut by the depth, not the budget."));
        }

        md.AppendLine();
        md.AppendLine("Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).");
        md.AppendLine();
        md.AppendLine(Invariant($"With chunks of at most {baseline.Index.MaxTokens} tokens, the budgets {string.Join(" / ", RetrievalMetrics.Budgets)} fit at least {string.Join(" / ", RetrievalMetrics.Budgets.Select(b => (int)(b / Math.Max(1, baseline.Index.MaxTokens))))} chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing)."));
        md.AppendLine();

        md.AppendLine("## Main results");
        md.AppendLine();
        md.AppendLine("All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", Headline) + " | tokens@10 |");
        md.AppendLine("|---|" + string.Concat(Headline.Select(_ => "---|")) + "---:|");
        foreach (var run in report.Runs)
        {
            var cells = Headline.Select(m => Bold(report, run, m, FormatEstimate(run.Summary[m])));
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", cells)} | {run.Summary[RetrievalMetrics.Tokens(10)].Mean:N0} |"));
        }

        md.AppendLine();
        md.AppendLine("### All metrics");
        md.AppendLine();
        md.AppendLine("Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.");
        md.AppendLine();
        var all = RetrievalMetrics.All;
        md.AppendLine("| Run | " + string.Join(" | ", all) + " |");
        md.AppendLine("|---|" + string.Concat(all.Select(_ => "---:|")));
        foreach (var run in report.Runs)
        {
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", all.Select(m => FormatPoint(m, run.Summary[m].Mean)))} |"));
        }

        md.AppendLine();
        WriteCurve(md, report);
        WriteComparison(md, report, baseline);
        WriteLanguages(md, report);
        WriteBreakdown(md, report, "Per type", RetrievalMetrics.Recall(10), o => o.Type, QuestionTypes.All);
        WriteBreakdown(md, report, "Per type", RetrievalMetrics.Full(10), o => o.Type, QuestionTypes.All);
        if (report.Languages.Count > 1)
        {
            foreach (var language in report.Languages)
            {
                WriteBreakdown(md, report, $"Per type, {language} only", RetrievalMetrics.Recall(10), o => o.Type, QuestionTypes.All, language);
            }
        }

        WriteBreakdown(md, report, "Per type", RetrievalMetrics.RecallAtBudget(1000), o => o.Type, QuestionTypes.All);
        WriteBreakdown(md, report, "Per type", RetrievalMetrics.RecallAtBudget(2000), o => o.Type, QuestionTypes.All);
        string[] books = ["oz", "alice", "jungle-book"];
        WriteBreakdown(md, report, "Per book", RetrievalMetrics.Recall(10), o => o.Book, books);
        WriteBreakdown(md, report, "Per book", RetrievalMetrics.RecallAtBudget(1000), o => o.Book, books);
        WriteBreakdown(md, report, "Per book", RetrievalMetrics.RecallAtBudget(2000), o => o.Book, books);
        WriteFailures(md, report, baseline, byId, chunks);
        WriteUsage(md, report);

        md.AppendLine("## Effective configurations");
        md.AppendLine();
        foreach (var run in report.Runs)
        {
            md.AppendLine("<details><summary><code>" + run.Name + "</code></summary>");
            md.AppendLine();
            md.AppendLine("```json");
            md.AppendLine(run.Config.ToJsonString(IndentedJson));
            md.AppendLine("```");
            md.AppendLine();
            md.AppendLine("</details>");
            md.AppendLine();
        }

        md.AppendLine("## Conclusion");
        md.AppendLine();
        md.AppendLine("_To be written after reading the numbers; copied into docs/research/findings.md._");
        return md.ToString().ReplaceLineEndings("\n");
    }

    /// <summary>Recall at every token budget: the curve that compares chunk sizes fairly (spec 04 §5).</summary>
    private static void WriteCurve(StringBuilder md, RetrievalReport report)
    {
        md.AppendLine("## Recall@B curve");
        md.AppendLine();
        md.AppendLine("Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.");
        md.AppendLine();
        var budgets = RetrievalMetrics.Budgets;
        md.AppendLine("| Run | " + string.Join(" | ", budgets.Select(b => Invariant($"B{b}"))) + " | chunks in B2000 |");
        md.AppendLine("|---|" + string.Concat(budgets.Select(_ => "---:|")) + "---:|");
        foreach (var run in report.Runs)
        {
            var cells = budgets.Select(b => Bold(report, run, RetrievalMetrics.RecallAtBudget(b), Invariant($"{run.Summary[RetrievalMetrics.RecallAtBudget(b)].Mean:0.00}")));
            var perChunk = run.Index.AverageTokens > 0 ? Invariant($"≈ {RetrievalMetrics.DensityBudget / run.Index.AverageTokens:0}") : "—";
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", cells)} | {perChunk} |"));
        }

        md.AppendLine();
    }

    /// <summary>Profile and model, and the variant of EXP-04: truncated dimensions, no prefixes.</summary>
    private static string Embedding(Pipeline.IndexStats i) =>
        i.EmbeddingModel is null
            ? "—"
            : Invariant($"{i.EmbeddingProfile} (`{i.EmbeddingModel}`){(i.Dimensions is { } d ? $", {d} d" : "")}{(i.Prefixes == false ? ", no prefixes" : "")}");

    private static int Depth(RunResult run) => run.Config["retrieval"]?["depth"]?.GetValue<int>() ?? int.MaxValue;

    private static void WriteComparison(StringBuilder md, RetrievalReport report, RunResult baseline)
    {
        if (report.Runs.Count < 2)
        {
            return;
        }

        md.AppendLine(Invariant($"## Paired comparison with `{baseline.Name}`"));
        md.AppendLine();
        md.AppendLine("Run − baseline on the same questions, 95% CI. \"no difference\" when the interval contains 0.");
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", Headline.Select(m => "Δ " + m)) + " |");
        md.AppendLine("|---|" + string.Concat(Headline.Select(_ => "---|")));
        foreach (var run in report.Runs.Where(r => r != baseline))
        {
            var cells = Headline.Select(m =>
            {
                var d = Outcomes.Difference(baseline.Queries, run.Queries, m);
                return Invariant($"{d.Mean:+0.00;-0.00;0.00} [{d.Low:+0.00;-0.00;0.00}, {d.High:+0.00;-0.00;0.00}] {d.Verdict}");
            });
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", cells)} |"));
        }

        md.AppendLine();
    }

    private static void WriteLanguages(StringBuilder md, RetrievalReport report)
    {
        md.AppendLine("## Per language");
        md.AppendLine();
        md.AppendLine("| Run | Language | " + string.Join(" | ", Headline) + " |");
        md.AppendLine("|---|---|" + string.Concat(Headline.Select(_ => "---|")));
        foreach (var run in report.Runs)
        {
            foreach (var language in report.Languages)
            {
                var outcomes = run.Queries.Where(q => q.Language == language).ToList();
                md.AppendLine(Invariant($"| `{run.Name}` | {language} | {string.Join(" | ", Headline.Select(m => FormatEstimate(Outcomes.Estimate(outcomes, m))))} |"));
            }
        }

        md.AppendLine();
    }

    private static void WriteBreakdown(
        StringBuilder md, RetrievalReport report, string title, string metric, Func<QueryOutcome, string> key, IReadOnlyList<string> values, string? language = null)
    {
        if (language is not null)
        {
            var inner = key;
            key = o => o.Language == language ? inner(o) : string.Empty;
        }

        var present = values.Where(v => report.Runs.Any(r => r.Queries.Any(q => q.Metrics is not null && key(q) == v))).ToList();
        md.AppendLine(Invariant($"## {title}: {metric}"));
        md.AppendLine();
        var counts = present.Select(v => Outcomes.PerQuestion(report.Runs[0].Queries.Where(q => key(q) == v), metric).Count);
        md.AppendLine("| Run | " + string.Join(" | ", present.Zip(counts, (v, n) => Invariant($"{v} (n={n})"))) + " |");
        md.AppendLine("|---|" + string.Concat(present.Select(_ => "---|")));
        foreach (var run in report.Runs)
        {
            var cells = present.Select(v => FormatEstimate(Outcomes.Estimate(run.Queries.Where(q => key(q) == v), metric)));
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", cells)} |"));
        }

        md.AppendLine();
    }

    private static void WriteFailures(
        StringBuilder md, RetrievalReport report, RunResult baseline, Dictionary<string, GoldenQuestion> questions,
        IReadOnlyDictionary<string, Func<string, Chunk?>> chunks)
    {
        var metric = RetrievalMetrics.Recall(10);
        md.AppendLine("## Failures");
        md.AppendLine();
        md.AppendLine(Invariant($"### Worst questions of `{baseline.Name}`"));
        md.AppendLine();
        md.AppendLine(Invariant($"Lowest {metric} over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list)."));
        md.AppendLine();
        var recall = Outcomes.PerQuestion(baseline.Queries, metric);
        var mrr = Outcomes.PerQuestion(baseline.Queries, RetrievalMetrics.Mrr);
        var worst = recall.OrderBy(p => p.Value).ThenBy(p => mrr[p.Key]).ThenBy(p => p.Key, StringComparer.Ordinal).Take(FailureCount);
        foreach (var (id, value) in worst)
        {
            WriteQuestion(md, baseline, questions[id], Invariant($"{metric} {value:0.00}"), chunks.GetValueOrDefault(baseline.Name));
        }

        foreach (var run in report.Runs.Where(r => r != baseline && !Pipeline.RetrievalModes.IsReference(r.Mode)))
        {
            md.AppendLine(Invariant($"### Largest losses of `{run.Name}` against `{baseline.Name}`"));
            md.AppendLine();
            var own = Outcomes.PerQuestion(run.Queries, metric);
            var losses = recall
                .Where(p => own.ContainsKey(p.Key))
                .Select(p => (Id: p.Key, Loss: p.Value - own[p.Key]))
                .Where(p => p.Loss > 0)
                .OrderByDescending(p => p.Loss).ThenBy(p => p.Id, StringComparer.Ordinal)
                .Take(FailureCount)
                .ToList();
            if (losses.Count == 0)
            {
                md.AppendLine("None: no question has a lower " + metric + ".");
                md.AppendLine();
            }

            foreach (var (id, loss) in losses)
            {
                WriteQuestion(md, run, questions[id], Invariant($"{metric} {own[id]:0.00}, baseline {recall[id]:0.00} (−{loss:0.00})"), chunks.GetValueOrDefault(run.Name));
            }
        }
    }

    private static void WriteQuestion(
        StringBuilder md, RunResult run, GoldenQuestion question, string score, Func<string, Chunk?>? chunks)
    {
        var outcomes = run.Queries.Where(q => q.Question == question.Id).ToList();
        var firstHits = string.Join(", ", outcomes.Select(o => $"{o.Language} {(o.FirstHit is { } r ? r.ToString(CultureInfo.InvariantCulture) : "—")}"));
        md.AppendLine(Invariant($"**{question.Id}** ({question.Type}) {question.Question.En}  "));
        md.AppendLine(Invariant($"{score}; first hit: {firstHits}  "));
        md.AppendLine("Evidence: " + string.Join(" · ", question.Evidence.Select(e => $"“{e.Quote}”")) + "  ");
        var english = outcomes.FirstOrDefault(o => o.Language == "en") ?? outcomes.FirstOrDefault();
        if (english is not null)
        {
            md.AppendLine(Invariant($"Top 3 ({english.Language}):"));
            md.AppendLine();
            foreach (var id in english.Hits.Take(3))
            {
                var chunk = chunks?.Invoke(id);
                md.AppendLine(chunk is null ? $"- `{id}`" : $"- `{id}` {Preview(chunk.Text)}");
            }
        }

        md.AppendLine();
    }

    private static void WriteUsage(StringBuilder md, RetrievalReport report)
    {
        var lines = report.Runs.SelectMany(r => r.Usage.Select(u => (Run: r.Name, Usage: u))).ToList();
        md.AppendLine("## Cost");
        md.AppendLine();
        md.AppendLine("Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):");
        md.AppendLine();
        if (lines.Count == 0)
        {
            md.AppendLine("No AI calls.");
            md.AppendLine();
            return;
        }

        md.AppendLine("| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |");
        md.AppendLine("|---|---|---|---:|---:|---:|---:|---:|---:|");
        foreach (var (run, u) in lines)
        {
            md.AppendLine(Invariant(
                $"| `{run}` | {u.Profile} | `{u.Model}` | {u.Items:N0} | {u.CachedItems:N0} | {u.Requests:N0} | {u.InputTokens:N0} | {(u.CostUsd is { } c ? c.ToString("0.######", CultureInfo.InvariantCulture) : "local")} | {u.Seconds:0.0} s |"));
        }

        md.AppendLine();
    }

    private static string Bold(RetrievalReport report, RunResult run, string metric, string text)
    {
        if (Pipeline.RetrievalModes.IsReference(run.Mode))
        {
            return text;
        }

        var best = report.Runs.Where(r => !Pipeline.RetrievalModes.IsReference(r.Mode)).Max(r => r.Summary[metric].Mean);
        return run.Summary[metric].Mean >= best - 1e-9 && report.Runs.Count(r => !Pipeline.RetrievalModes.IsReference(r.Mode)) > 1 ? $"**{text}**" : text;
    }

    public static string FormatEstimate(Estimate e) =>
        e.Count == 0 ? "—" : Invariant($"{e.Mean:0.00} [{e.Low:0.00}, {e.High:0.00}]");

    private static string FormatPoint(string metric, double value) =>
        metric.StartsWith("tokens@", StringComparison.Ordinal) ? Invariant($"{value:N0}")
        : metric.StartsWith("density@", StringComparison.Ordinal) ? Invariant($"{value:0.000}")
        : Invariant($"{value:0.00}");

    private static string Preview(string text)
    {
        var flat = text.ReplaceLineEndings(" ").Replace("|", "\\|", StringComparison.Ordinal);
        return flat.Length <= 160 ? $"“{flat}”" : $"“{flat[..160]}…”";
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
