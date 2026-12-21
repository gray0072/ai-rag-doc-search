using System.Globalization;
using System.Text;
using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Pipeline;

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
        if (report.Books is { } onlyBooks)
        {
            md.AppendLine(Invariant($"| Books | questions of {string.Join(", ", onlyBooks)} only |"));
        }

        md.AppendLine(report.Match == EvidenceMatching.Chapter
            ? "| Matching | **chapter level**: a chunk covers a quote when it lies in the quote's chapter (translations mapped by `evals/datasets/chapter-map.json`); density counts only characters of the English evidence |"
            : "| Matching | span: a chunk covers a quote when it holds at least half of its characters |");
        md.AppendLine(Invariant($"| Baseline | `{report.Baseline}` |"));
        foreach (var run in report.Runs.Where(r => r.Api is not null))
        {
            var c = run.Api!.Configuration;
            md.AppendLine(Invariant(
                $"| API | `{run.Name}`: `POST {run.Api.Url.TrimEnd('/')}/api/search` with k = depth; the service reported configuration `{c.Name}` (`{c.File}`), chunking `{c.Chunking}`, embedding `{c.Embedding}`. The service's AI calls are not in the Cost table |"));
        }

        md.AppendLine(Invariant($"| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, {Bootstrap.Resamples} resamples |"));
        md.AppendLine(report.ColdQueries
            ? "| Latency | cold: query embeddings, routers and rerankers were called for every query (`--cold`, after a warm-up) |"
            : "| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |");
        md.AppendLine();

        md.AppendLine("## Configurations");
        md.AppendLine();
        md.AppendLine("| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |");
        md.AppendLine("|---|---|---|---|---:|---|---|---:|---|");
        foreach (var run in report.Runs)
        {
            var total = RetrievalEvaluator.Latency(run.Queries, null);
            var latency = RetrievalModes.IsReference(run.Mode) ? "—" : $"{RetrievalEvaluator.FormatMs(total.Median)} / {RetrievalEvaluator.FormatMs(total.P95)} ms";
            var i = run.Index;
            md.AppendLine(Invariant(
                $"| `{run.Name}` | {run.Pipeline} | {i.Chunker}{(i.Enrichment is { } e ? $"; enriched: {e}" : "")} | {Embedding(i)} | {(i.Passages > 0 ? i.Passages : i.Chunks):N0} | {i.MinTokens} / {i.AverageTokens:0} / {i.MaxTokens} | {i.Chunks:N0} / {i.IndexedTokens:N0} | {i.ChunkSeconds + i.EnrichSeconds + i.EmbedSeconds:0.0} s | {latency} |"));
        }

        foreach (var run in report.Runs.Where(r => r.Index.ContextProblems > 0))
        {
            md.AppendLine();
            md.AppendLine(Invariant($"`{run.Name}`: {run.Index.ContextProblems} chunks got no context (empty answer of the writer)."));
        }

        md.AppendLine();
        md.AppendLine("Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).");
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
        md.AppendLine("Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).");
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
        WriteApiParity(md, report);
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
        WriteRouting(md, report, byId);
        WriteLatency(md, report);
        WriteProblems(md, report);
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

    /// <summary>Stage order of the latency table (spec 05 §1); other stages follow.</summary>
    private static readonly string[] StageOrder = ["route", "embed", "search", "bm25", "fusion", "rerank"];

    /// <summary>Median and p95 of every stage and of the whole query, per run (EXP-05/06: latency next to quality).</summary>
    private static void WriteLatency(StringBuilder md, RetrievalReport report)
    {
        var runs = report.Runs.Where(r => !RetrievalModes.IsReference(r.Mode)).ToList();
        var stages = runs.SelectMany(r => r.Queries.SelectMany(q => q.TimingsMs.Keys)).Distinct(StringComparer.Ordinal)
            .OrderBy(s => Array.IndexOf(StageOrder, s) is var i && i < 0 ? int.MaxValue : i).ThenBy(s => s, StringComparer.Ordinal).ToList();
        if (runs.Count == 0 || stages.Count == 0)
        {
            return;
        }

        md.AppendLine("## Latency per stage");
        md.AppendLine();
        md.AppendLine(Invariant($"Milliseconds per query, median / p95 over {runs[0].Queries.Count} queries. {(report.ColdQueries ? "Cold: every model call was made." : "Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those.")} route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker."));
        md.AppendLine();
        md.AppendLine("| Run | " + string.Join(" | ", stages) + " | total |");
        md.AppendLine("|---|" + string.Concat(stages.Select(_ => "---:|")) + "---:|");
        foreach (var run in runs)
        {
            var cells = stages.Select(s => run.Queries.Any(q => q.TimingsMs.ContainsKey(s)) ? Latency(RetrievalEvaluator.Latency(run.Queries, s)) : "—");
            md.AppendLine(Invariant($"| `{run.Name}` | {string.Join(" | ", cells)} | {Latency(RetrievalEvaluator.Latency(run.Queries, null))} |"));
        }

        md.AppendLine();
    }

    private static string Latency((double Median, double P95) l) => $"{RetrievalEvaluator.FormatMs(l.Median)} / {RetrievalEvaluator.FormatMs(l.P95)}";

    /// <summary>
    /// Book routing (EXP-05): per run with a book filter, the share of answerable queries routed to exactly the books of
    /// the evidence, to all books (the safe fallback) and away from an evidence book (the evidence is lost).
    /// </summary>
    private static void WriteRouting(StringBuilder md, RetrievalReport report, Dictionary<string, GoldenQuestion> questions)
    {
        var routed = report.Runs.Where(r => r.Config["retrieval"]?["books"] is not null).ToList();
        if (routed.Count == 0)
        {
            return;
        }

        md.AppendLine("## Book routing");
        md.AppendLine();
        md.AppendLine("Answerable queries. Right: searched exactly the book(s) of the evidence; all: searched all books (fallback); wrong: an evidence book was excluded, so its evidence cannot be found.");
        md.AppendLine();
        md.AppendLine("| Run | Language | Queries | Right | All books | Wrong |");
        md.AppendLine("|---|---|---:|---:|---:|---:|");
        foreach (var run in routed)
        {
            foreach (var language in report.Languages.Prepend("all"))
            {
                var outcomes = run.Queries.Where(q => q.Metrics is not null && (language == "all" || q.Language == language) && questions.ContainsKey(q.Question)).ToList();
                var verdicts = outcomes.Select(o => RouteVerdict(o, questions[o.Question])).ToList();
                double Share(string v) => verdicts.Count == 0 ? 0 : (double)verdicts.Count(x => x == v) / verdicts.Count;
                md.AppendLine(Invariant($"| `{run.Name}` | {language} | {verdicts.Count} | {Share("right"):P0} | {Share("all"):P0} | {Share("wrong"):P0} |"));
            }
        }

        md.AppendLine();
        var wrong = routed.SelectMany(r => r.Queries.Where(q => q.Metrics is not null && questions.ContainsKey(q.Question) && RouteVerdict(q, questions[q.Question]) == "wrong").Select(q => (Run: r.Name, Query: q))).Take(20).ToList();
        if (wrong.Count > 0)
        {
            md.AppendLine("Wrong routes (first 20):");
            md.AppendLine();
            foreach (var (run, q) in wrong)
            {
                md.AppendLine(Invariant($"- `{run}` {q.Query} ({q.Type}) → {string.Join(", ", q.Books ?? [])}, evidence in {string.Join(", ", OracleBookRouter.GoldBooks(questions[q.Question]))}: {questions[q.Question].Question.Get(q.Language)}"));
            }

            md.AppendLine();
        }
    }

    private static string RouteVerdict(QueryOutcome outcome, GoldenQuestion question)
    {
        if (outcome.Books is null)
        {
            return "all";
        }

        var gold = OracleBookRouter.GoldBooks(question);
        return gold.All(outcome.Books.Contains) ? (gold.Count == outcome.Books.Count ? "right" : "all") : "wrong";
    }

    /// <summary>Queries whose router or reranker fell back (an invalid LLM answer): counted, never a crash.</summary>
    private static void WriteProblems(StringBuilder md, RetrievalReport report)
    {
        var runs = report.Runs.Where(r => r.Queries.Any(q => q.Problems is { Count: > 0 })).ToList();
        if (runs.Count == 0)
        {
            return;
        }

        md.AppendLine("## Fallbacks");
        md.AppendLine();
        md.AppendLine("Queries where a model answer was invalid after one retry; the pipeline used what was valid (a ranking) or fell back (all books, the input order).");
        md.AppendLine();
        foreach (var run in runs)
        {
            var with = run.Queries.Where(q => q.Problems is { Count: > 0 }).ToList();
            md.AppendLine(Invariant($"- `{run.Name}`: {with.Count} of {run.Queries.Count} queries. First: {string.Join(" · ", with.Take(3).Select(q => $"{q.Query}: {Truncate(string.Join("; ", q.Problems!), 160)}"))}"));
        }

        md.AppendLine();
    }

    private static string Truncate(string text, int length) => text.Length <= length ? text : text[..length] + "…";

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

    /// <summary>
    /// Per run through the service (<c>--api</c>), the queries whose top hits or metrics differ from the in-memory run
    /// of the same configuration (spec 09 §6): the parity check names each one.
    /// </summary>
    private static void WriteApiParity(StringBuilder md, RetrievalReport report)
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
            var differing = pairs.Where(p => !SameHits(p.Local, p.Api) || !SameMetrics(p.Local, p.Api)).ToList();
            md.AppendLine(Invariant($"## API parity: `{run.Name}` against `{local.Name}`"));
            md.AppendLine();
            md.AppendLine(Invariant(
                $"{pairs.Count - differing.Count} of {pairs.Count} queries have the same top {RetrievalEvaluator.KeptHits} chunks in the same order and the same value of every metric (computed over the full list); {differing.Count} differ."));
            md.AppendLine();
            if (differing.Count > 0)
            {
                md.AppendLine("| Query | First different rank (top 10) | MRR | recall@B2000 | recall@10 | Problems (API) |");
                md.AppendLine("|---|---:|---|---|---|---|");
                foreach (var (a, b) in differing.Take(30))
                {
                    var first = Enumerable.Range(0, Math.Max(a.Hits.Count, b.Hits.Count))
                        .FirstOrDefault(i => i >= a.Hits.Count || i >= b.Hits.Count || a.Hits[i] != b.Hits[i], -1);
                    var rank = first < 0 ? "—" : (first + 1).ToString(CultureInfo.InvariantCulture);
                    md.AppendLine(Invariant(
                        $"| {a.Query} | {rank} | {Change(a, b, RetrievalMetrics.Mrr)} | {Change(a, b, RetrievalMetrics.RecallAtBudget(2000))} | {Change(a, b, RetrievalMetrics.Recall(10))} | {Truncate(string.Join("; ", b.Problems ?? []), 80)} |"));
                }

                md.AppendLine();
            }
        }
    }

    private static bool SameHits(QueryOutcome a, QueryOutcome b) => a.Hits.SequenceEqual(b.Hits, StringComparer.Ordinal);

    private static bool SameMetrics(QueryOutcome a, QueryOutcome b) =>
        a.Metrics is null ? b.Metrics is null : b.Metrics is not null && a.Metrics.All(m => b.Metrics.TryGetValue(m.Key, out var v) && Math.Abs(v - m.Value) < 1e-9);

    private static string Change(QueryOutcome a, QueryOutcome b, string metric) =>
        a.Metrics is null || b.Metrics is null ? "—" : Invariant($"{a.Metrics[metric]:0.00} → {b.Metrics[metric]:0.00}");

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

        foreach (var run in report.Runs.Where(r => r != baseline && !RetrievalModes.IsReference(r.Mode)))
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
        md.AppendLine("Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):");
        md.AppendLine();
        if (lines.Count == 0)
        {
            md.AppendLine("No AI calls.");
            md.AppendLine();
            return;
        }

        md.AppendLine("| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |");
        md.AppendLine("|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var (run, u) in lines)
        {
            md.AppendLine(Invariant(
                $"| `{run}` | {u.Operation} | {u.Profile} | `{u.Model}` | {u.Items:N0} | {u.CachedItems:N0} | {u.Requests:N0} | {u.InputTokens:N0}{(u.CachedInputTokens > 0 ? Invariant($" ({u.CachedInputTokens:N0} cached)") : "")} | {u.OutputTokens:N0} | {(u.CostUsd is { } c ? c.ToString("0.######", CultureInfo.InvariantCulture) : "local")} | {u.Seconds:0.0} s |"));
        }

        md.AppendLine();
    }

    private static string Bold(RetrievalReport report, RunResult run, string metric, string text)
    {
        if (RetrievalModes.IsReference(run.Mode))
        {
            return text;
        }

        var best = report.Runs.Where(r => !RetrievalModes.IsReference(r.Mode)).Max(r => r.Summary[metric].Mean);
        return run.Summary[metric].Mean >= best - 1e-9 && report.Runs.Count(r => !RetrievalModes.IsReference(r.Mode)) > 1 ? $"**{text}**" : text;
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
