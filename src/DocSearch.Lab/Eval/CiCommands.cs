using System.CommandLine;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Eval;

/// <summary>The CI cache file the suite needs (<c>evals/ci/cache.json</c>): where CI downloads it from and how to check it.</summary>
/// <param name="File">The file name, content-addressed: <c>ai-cache-ci-&lt;first 12 hex digits of the SHA-256&gt;.db.gz</c>.</param>
/// <param name="Sha256">SHA-256 of the file.</param>
/// <param name="Bytes">Size of the file.</param>
/// <param name="Release">The GitHub release that holds the file as an asset.</param>
/// <param name="Date">When it was exported.</param>
/// <param name="Commit">The commit it was exported at.</param>
/// <param name="Entries">Entries per kind and model.</param>
public sealed record CiCacheManifest(string File, string Sha256, long Bytes, string Release, string Date, string Commit, IReadOnlyList<CiCacheEntries> Entries)
{
    public const string FileName = "cache.json";

    /// <summary>The release whose assets are the CI caches (ADR-0014).</summary>
    public const string DefaultRelease = "ci-cache";
}

/// <summary>Cache entries of one kind and model.</summary>
public sealed record CiCacheEntries(string Kind, string Model, long Count);

/// <summary>
/// <c>lab eval ci</c> (I20, spec 14, ADR-0014): replays the CI suite over the golden set and compares the gated
/// metrics with the committed reference. In CI the AI cache is the small CI cache and <c>AI:Offline</c> is on, so the
/// run is free and deterministic; a cache miss fails it (exit code 4). Locally, against the full cache, the same command
/// is the paid dev run of a change: <c>--update-reference</c> writes the new reference, <c>--export-cache</c> the new CI
/// cache.
/// </summary>
public static class CiCommands
{
    /// <summary>Exit code of a regression (a gate failed).</summary>
    public const int Regression = 1;

    /// <summary>Exit code of an offline run that needed a provider call.</summary>
    public const int CacheMiss = 4;

    /// <summary>Misses listed in the output; the first one is the one to look at.</summary>
    private const int MissesShown = 10;

    public static Command Create(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var suiteOption = new Option<string?>("--suite") { Description = $"Suite file. Default: {CiSuite.DefaultRelativePath}." };
        var referenceOption = new Option<string?>("--reference") { Description = $"Reference file of the gates. Default: {CiReference.DefaultRelativePath}; the cache manifest ({CiCacheManifest.FileName}) sits next to it." };
        var update = new Option<bool>("--update-reference") { Description = "Write this run's metrics as the new reference (a reviewed change: the gates do not fail)." };
        var export = new Option<string?>("--export-cache") { Description = "Folder (.cache/ci): write every cache entry this run read or wrote as the new CI cache and update the manifest." };
        var summary = new Option<string?>("--summary") { Description = "Append the Markdown summary to this file (CI: $GITHUB_STEP_SUMMARY)." };
        var command = new Command("ci", "Replay the CI suite (evals/ci/suite.json) on the golden set and compare the gated metrics with the committed reference (spec 14).")
        {
            suiteOption, referenceOption, update, export, summary,
        };
        command.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var root = RepositoryPaths.FindRoot();
            var suitePath = r.GetValue(suiteOption) ?? Path.Combine(root, CiSuite.DefaultRelativePath);
            var referencePath = r.GetValue(referenceOption) ?? Path.Combine(root, CiReference.DefaultRelativePath);
            var suite = await CiSuite.LoadAsync(suitePath, ct).ConfigureAwait(false);
            var configs = suite.Runs.ToDictionary(run => run.Name, run => PipelineConfigLoader.Load(RepositoryPaths.Resolve(run.Config)), StringComparer.Ordinal);
            if (suite.Runs.FirstOrDefault(run => run.Kind == CiRunKinds.Answers && configs[run.Name].Answer is null) is { } noAnswer)
            {
                throw new ArgumentException($"Run '{noAnswer.Name}': configuration '{configs[noAnswer.Name].Name}' has no 'answer' section.");
            }

            var reference = await CiReference.LoadAsync(referencePath, ct).ConfigureAwait(false);
            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (golden, evidence) = await EvalCommands.LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var questions = golden.Questions.Where(q => q.Split == suite.Split).ToList();
            var langs = suite.Languages;
            var dataset = new DatasetInfo(
                await EvalCommands.ReadDatasetVersionAsync(golden.Path, ct).ConfigureAwait(false), golden.Hash, questions.Count, questions.Count(q => q.Answerable), questions.Count * langs.Count);
            var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var commit = await GitInfo.DescribeAsync(root, ct).ConfigureAwait(false);
            var folder = r.GetValue(reports) ?? Path.Combine(root, ".cache", "ci", "reports");
            Directory.CreateDirectory(folder);

            using var session = ai(error);
            var options = session.Providers.Options;
            if (r.GetValue(export) is not null)
            {
                session.Cache.StartRecording();
            }

            output.WriteLine(Invariant($"CI suite {Path.GetFileName(suitePath)}: {suite.Runs.Count} runs, split {suite.Split}, {questions.Count} questions x {langs.Count} languages; {(options.Offline ? "offline (cache only)" : "online: cache misses call the providers and cost money")}, cache {options.CachePath}"));

            var gates = new List<CiGateResult>();
            var measured = new List<CiReferenceRun>();
            var lines = new List<string>();
            JudgeInfo? judgeInfo = null;
            try
            {
                AnswerEvaluator? answers = null;
                foreach (var run in suite.Runs)
                {
                    var pipeline = configs[run.Name];
                    var mark = session.Ledger.Entries.Count;
                    var started = timeProvider.GetTimestamp();
                    Func<string, IReadOnlyDictionary<string, double>> perQuestion;
                    if (run.Kind == CiRunKinds.Retrieval)
                    {
                        var index = await IndexBuilder.BuildAsync(pipeline, corpus, evidence, session, timeProvider, ct).ConfigureAwait(false);
                        var outcomes = await new RetrievalEvaluator(evidence).RunAsync(index.Retriever, questions, langs, pipeline.Retrieval.Depth, ct).ConfigureAwait(false);
                        var seconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                        var result = EvalCommands.Run(run.Name, pipeline, index.Stats, EvalCommands.Usage(session.Ledger.Entries.Skip(mark)), seconds, outcomes);
                        var report = new RetrievalReport
                        {
                            Experiment = "CI",
                            Label = run.Name,
                            Date = date,
                            Commit = commit,
                            Dataset = dataset,
                            Split = suite.Split,
                            Languages = langs,
                            Tokenizer = O200kTokenCounter.Instance.Name,
                            Baseline = run.Name,
                            Runs = [result],
                        };
                        var byId = index.Chunks.ToDictionary(c => c.Id, StringComparer.Ordinal);
                        var chunks = new Dictionary<string, Func<string, Chunk?>>(StringComparer.Ordinal) { [run.Name] = id => byId.GetValueOrDefault(id) };
                        await WriteReportAsync(folder, run.Name, JsonSerializer.Serialize(report, RetrievalReport.JsonOptions), RetrievalReportWriter.Write(report, questions, chunks), ct).ConfigureAwait(false);
                        perQuestion = metric => Outcomes.PerQuestion(outcomes, metric);
                        lines.Add(RunLine(run, pipeline.Name, outcomes.Count, seconds, result.Usage));
                    }
                    else
                    {
                        if (answers is null)
                        {
                            var judgeProfile = AiOptions.CanonicalName(options.ChatProfiles, suite.Judge);
                            var judge = AnswerCommands.CreateJudge(session, judgeProfile, timeProvider);
                            judgeInfo = new JudgeInfo(judgeProfile, options.GetChatProfile(judgeProfile).Model, judge.Prompts);
                            answers = new AnswerEvaluator(corpus, evidence, judge, await AnswerCommands.LoadNameFormsAsync(ct).ConfigureAwait(false));
                        }

                        var built = await AnswerPipeline.BuildAsync(pipeline, corpus, evidence, session, timeProvider, ct).ConfigureAwait(false);
                        var outcomes = await answers.RunAsync(built, questions, langs, suite.Parallel, null, ct).ConfigureAwait(false);
                        var seconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                        var result = AnswerCommands.Run(run.Name, pipeline, session, outcomes, seconds, mark);
                        var report = new AnswerReport
                        {
                            Experiment = "CI",
                            Label = run.Name,
                            Date = date,
                            Commit = commit,
                            Dataset = dataset,
                            Split = suite.Split,
                            Languages = langs,
                            Tokenizer = O200kTokenCounter.Instance.Name,
                            Baseline = run.Name,
                            Judge = judgeInfo,
                            Parallel = suite.Parallel,
                            Runs = [result],
                        };
                        await WriteReportAsync(folder, run.Name, JsonSerializer.Serialize(report, RetrievalReport.JsonOptions), AnswerReportWriter.Write(report, questions), ct).ConfigureAwait(false);
                        perQuestion = metric => AnswerOutcomes.PerQuestion(outcomes, metric);
                        lines.Add(RunLine(run, pipeline.Name, outcomes.Count, seconds, result.Usage));
                    }

                    var metrics = new Dictionary<string, CiReferenceMetric>(StringComparer.Ordinal);
                    foreach (var gate in run.Gates)
                    {
                        var values = perQuestion(gate);
                        metrics[gate] = CiGates.Measure(values);
                        gates.Add(CiGates.Compare(run.Name, gate, reference?.Find(run.Name, gate), values));
                    }

                    measured.Add(new CiReferenceRun(run.Name, run.Kind, pipeline.Name, metrics));
                    output.WriteLine(lines[^1]);
                }
            }
            catch (Exception ex) when (session.Providers.CacheMisses.Count > 0 && ex is not OperationCanceledException)
            {
                var misses = session.Providers.CacheMisses.All;
                await error.WriteLineAsync(Invariant($"Offline run stopped: {misses.Count} AI call(s) had no cached response (exit code {CacheMiss}).")).ConfigureAwait(false);
                foreach (var miss in misses.Take(MissesShown))
                {
                    await error.WriteLineAsync($"  {miss.Method} {miss.Url}{(miss.Model is null ? "" : $" model {miss.Model}")}{(miss.Input is null ? "" : $": \"{miss.Input}\"")}").ConfigureAwait(false);
                }

                await error.WriteLineAsync(
                    "A prompt, model or pipeline change? Run the paid dev run with your full cache and refresh the CI cache: "
                    + "docs/handbook/change-a-model-or-prompt.md.").ConfigureAwait(false);
                return CacheMiss;
            }

            var updating = r.GetValue(update);
            var markdown = Summary(suite, reference, gates, lines, options.Offline, dataset, commit, updating);
            output.WriteLine();
            output.WriteLine(markdown);
            output.WriteLine($"Reports: {folder}");
            if (r.GetValue(summary) is { } summaryPath)
            {
                await File.AppendAllTextAsync(summaryPath, markdown + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
            }

            if (updating)
            {
                var next = new CiReference
                {
                    Date = date,
                    Commit = commit,
                    Dataset = dataset,
                    Split = suite.Split,
                    Languages = langs,
                    Judge = judgeInfo,
                    Runs = measured,
                };
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(referencePath))!);
                await File.WriteAllTextAsync(referencePath, JsonSerializer.Serialize(next, CiReference.Json) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine($"Reference written: {referencePath}");
            }

            if (r.GetValue(export) is { } exportFolder)
            {
                var manifest = await ExportCacheAsync(session.Cache, exportFolder, date, commit, ct).ConfigureAwait(false);
                var manifestPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(referencePath))!, CiCacheManifest.FileName);
                await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(manifest, CiReference.Json) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine(Invariant($"CI cache written: {Path.Combine(exportFolder, manifest.File)} ({manifest.Bytes / 1048576.0:0.0} MB, {manifest.Entries.Sum(e => e.Count):N0} entries); manifest {manifestPath}"));
                output.WriteLine($"Publish it before the push: bash tools/eval/ci-cache.sh publish");
            }

            return !updating && gates.Any(g => g.Failed) ? Regression : 0;
        }));
        return command;
    }

    /// <summary>Exports the recorded entries as <c>ai-cache-ci-&lt;sha12&gt;.db.gz</c> in <paramref name="folder"/>.</summary>
    internal static async Task<CiCacheManifest> ExportCacheAsync(SqliteAiCache cache, string folder, string date, string commit, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var temporary = Path.Combine(folder, "ai-cache-ci.export.db.gz");
        var counts = await cache.ExportAsync(temporary, cache.RecordedKeys, ct).ConfigureAwait(false);
        string sha;
        await using (var stream = File.OpenRead(temporary))
        {
            sha = Convert.ToHexStringLower(await SHA256.HashDataAsync(stream, ct).ConfigureAwait(false));
        }

        var name = $"ai-cache-ci-{sha[..12]}.db.gz";
        var target = Path.Combine(folder, name);
        File.Move(temporary, target, overwrite: true);
        return new CiCacheManifest(
            name, sha, new FileInfo(target).Length, CiCacheManifest.DefaultRelease, date, commit, [.. counts.Select(c => new CiCacheEntries(c.Kind, c.Model, c.Count))]);
    }

    private static async Task WriteReportAsync(string folder, string run, string json, string markdown, CancellationToken ct)
    {
        var stem = Path.Combine(folder, $"ci-{EvalCommands.Slug(run)}");
        await File.WriteAllTextAsync(stem + ".json", json + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
        await File.WriteAllTextAsync(stem + ".md", markdown, new UTF8Encoding(false), ct).ConfigureAwait(false);
    }

    private static string RunLine(CiRun run, string configuration, int queries, double seconds, IReadOnlyList<UsageLine> usage)
    {
        var calls = usage.Sum(u => u.Items);
        var cached = usage.Sum(u => u.CachedItems);
        var cost = usage.Sum(u => u.CostUsd ?? 0);
        return Invariant($"- `{run.Name}` ({run.Kind}, `{configuration}`): {queries} queries in {seconds:0.0} s; AI calls {calls:N0}, from cache {cached:N0}, new cost ${cost:0.0000}");
    }

    /// <summary>The Markdown summary: the gates against the reference and the runs.</summary>
    internal static string Summary(
        CiSuite suite, CiReference? reference, IReadOnlyList<CiGateResult> gates, IReadOnlyList<string> runs, bool offline, DatasetInfo dataset, string commit, bool update)
    {
        var md = new StringBuilder();
        var failed = gates.Where(g => g.Failed).ToList();
        md.AppendLine("## AI evaluation (lab eval ci)");
        md.AppendLine();
        md.AppendLine(failed.Count == 0
            ? "**Passed**: no gated metric is worse than the reference beyond its 95% confidence interval."
            : update
                ? Invariant($"**Reference updated** with {failed.Count} gate(s) that would fail: review the change of `evals/ci/reference.json`.")
                : Invariant($"**Failed**: {failed.Count} gate(s): {string.Join(", ", failed.Select(g => $"`{g.Run}` {g.Metric} ({g.Verdict})"))}."));
        md.AppendLine();
        md.AppendLine(Invariant($"Split {suite.Split}, {dataset.Questions} questions ({dataset.Answerable} answerable) x {string.Join(" ", suite.Languages)}, golden set {dataset.Version} `{dataset.Hash}`; commit `{commit}`; {(offline ? "offline replay from the CI cache" : "online, with the full cache")}. Reference: {(reference is null ? "none" : $"{reference.Date}, `{reference.Commit}`")}."));
        md.AppendLine();
        md.AppendLine("| Run | Metric | Reference | Now | Now − reference [95% CI] | Questions changed | Verdict |");
        md.AppendLine("|---|---|---:|---:|---|---:|---|");
        foreach (var g in gates)
        {
            var difference = g.Difference is { } d ? Invariant($"{d.Mean:+0.000;-0.000;0.000} [{d.Low:+0.000;-0.000;0.000}, {d.High:+0.000;-0.000;0.000}]") : "—";
            var verdict = g.Failed ? $"**{g.Verdict}**" : g.Verdict;
            var direction = g.HigherIsBetter ? "" : " (lower is better)";
            md.AppendLine(Invariant($"| `{g.Run}` | {g.Metric}{direction} | {(g.Reference is { } rf ? rf.ToString("0.000", CultureInfo.InvariantCulture) : "—")} | {g.Now:0.000} | {difference} | {g.Changed} | {verdict} |"));
        }

        md.AppendLine();
        md.AppendLine("Runs:");
        md.AppendLine();
        foreach (var line in runs)
        {
            md.AppendLine(line);
        }

        md.AppendLine();
        md.AppendLine("Rule: a gate fails when the paired 95% bootstrap interval of (now − reference) over the questions is wholly on the worse side of zero. An unchanged pipeline replays the reference exactly (`same`).");
        return md.ToString();
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
