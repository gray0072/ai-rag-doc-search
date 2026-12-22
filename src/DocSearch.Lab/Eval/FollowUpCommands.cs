using System.CommandLine;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.Core.Evaluation;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using static DocSearch.Lab.Eval.EvalCommands;

namespace DocSearch.Lab.Eval;

/// <summary>
/// <c>lab eval followups</c> (I15, spec 09 §4 "Conversations"): measures the follow-up rewrite of the service. For every
/// follow-up of <c>evals/datasets/followups.jsonl</c> and language, the service's <see cref="QuestionCondenser"/>
/// rewrites the follow-up with its history; then the configuration's retrieval runs three times, scored by the evidence
/// of the golden question the follow-up stands for: <c>raw</c> (the follow-up as asked), <c>rewrite</c> (its rewrite) and
/// <c>golden</c> (the golden question, the upper bound). Same evaluator and metrics as <c>lab eval retrieval</c>.
/// </summary>
public static class FollowUpCommands
{
    public const string Raw = "raw";
    public const string Rewrite = "rewrite";
    public const string Golden = "golden";

    /// <summary>The hypothesis of the measurement, written before the first run (spec 09 §4, I15 plan).</summary>
    public const string Hypothesis =
        "Raw follow-ups lose most of the recall of the golden questions; rewrites are within 0.05 of the golden questions (recall@B2000 and MRR).";

    /// <summary>The metrics of the report: the headline metric of the research (recall@B2000) and the rank of the first hit.</summary>
    public static IReadOnlyList<string> Metrics { get; } = [RetrievalMetrics.RecallAtBudget(2000), RetrievalMetrics.Mrr, RetrievalMetrics.Recall(10)];

    private static readonly string[] Runs = [Raw, Rewrite, Golden];

    public static Command CreateCommand(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var config = new Option<string>("--config", "-c") { Description = "Pipeline configuration file: its retrieval is measured (evals/configs/recommended.json).", Required = true };
        var set = new Option<string[]>("--set") { Description = "Override a configuration value (repeatable).", Arity = ArgumentArity.ZeroOrMore };
        var profile = new Option<string?>("--profile", "-p") { Description = "Chat profile of the rewrite. Default: answer.profile of the configuration (the service's)." };
        var followUps = new Option<string?>("--followups") { Description = $"Follow-up set. Default: {FollowUpSet.DefaultRelativePath} of the repository." };
        var languages = new Option<string[]>("--lang", "-l") { Description = "Languages. Default: en ru sv.", Arity = ArgumentArity.OneOrMore, AllowMultipleArgumentsPerToken = true };
        var experiment = new Option<string?>("--exp", "-e") { Description = "Experiment id (EXP-M5). With it, the report is written to the report folder." };
        var label = new Option<string?>("--label") { Description = "Report label. Default: followups-<configuration>." };
        var command = new Command(
            "followups",
            "Rewrite each follow-up with its history (the service's query-condense) and score the retrieval of the raw follow-up, the rewrite and the golden question: recall@B2000 and MRR per language, with 95% CIs.")
        {
            config, set, profile, followUps, languages, experiment, label,
        };
        command.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var pipeline = PipelineConfigLoader.Load(r.GetValue(config)!, r.GetValue(set));
            var root = RepositoryPaths.FindRoot();
            var corpus = await LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (golden, evidence) = await LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var followUpPath = r.GetValue(followUps) ?? Path.Combine(root, FollowUpSet.DefaultRelativePath);
            var followUpSet = await FollowUpSet.LoadAsync(followUpPath, ct).ConfigureAwait(false);
            var invalid = followUpSet.Validate(golden);
            if (invalid.Count > 0)
            {
                throw new InvalidDataException($"The follow-up set has {invalid.Count} errors:\n" + string.Join("\n", invalid));
            }

            var langs = r.GetValue(languages) is { Length: > 0 } l ? l : [.. QuestionText.Languages];
            var unknown = langs.Where(x => !QuestionText.Languages.Contains(x)).ToList();
            if (unknown.Count > 0)
            {
                throw new ArgumentException($"Unknown language(s) {string.Join(", ", unknown)}; languages: en ru sv.");
            }

            var profileName = r.GetValue(profile) ?? pipeline.Answer?.Profile
                ?? throw new ArgumentException($"Configuration '{pipeline.Name}' has no answer section: name the rewrite's chat profile with -p.");

            using var session = ai(error);
            var index = await IndexBuilder.BuildAsync(pipeline, corpus, evidence, session, timeProvider, ct).ConfigureAwait(false);
            var usage = new List<FollowUpUsage>();
            var mark = session.Ledger.Entries.Count;
            void Phase(string name)
            {
                usage.AddRange(Usage(session.Ledger.Entries.Skip(mark)).Select(u => new FollowUpUsage(name, u)));
                mark = session.Ledger.Entries.Count;
            }

            Phase("index");

            // 1. The rewrites, as the service makes them.
            var condenser = AnswerFactory.CreateCondenser(pipeline, session, timeProvider, profileName);
            var rewrites = new List<FollowUpRewrite>();
            var byId = golden.Questions.ToDictionary(q => q.Id, StringComparer.Ordinal);
            foreach (var followUp in followUpSet.FollowUps)
            {
                foreach (var language in langs)
                {
                    var history = followUp.History.Select(t => new ConversationTurn(t.Question.Get(language), t.Answer.Get(language))).ToList();
                    var asked = followUp.FollowUpText.Get(language);
                    var condensed = await condenser.CondenseAsync(history, asked, language, ct).ConfigureAwait(false);
                    rewrites.Add(new FollowUpRewrite(
                        followUp.Id, followUp.Golden, language, asked, condensed.Question, byId[followUp.Golden].Question.Get(language), condensed.Rewritten,
                        condensed.Problem, condensed.Attempts, condensed.InputTokens, condensed.OutputTokens));
                }
            }

            Phase(Rewrite + " calls");
            output.WriteLine(Invariant(
                $"{condenser.Name}: {rewrites.Count} follow-ups rewritten ({rewrites.Count(w => w.Rewritten)} changed, {rewrites.Count(w => w.Problem is not null)} with problems)"));

            // 2. The same retrieval over the three texts of each follow-up, scored by the golden question's evidence.
            var evaluator = new RetrievalEvaluator(evidence);
            var runs = new List<FollowUpRun>();
            foreach (var run in Runs)
            {
                var questions = followUpSet.FollowUps.Select(f => run switch
                {
                    Golden => byId[f.Golden],
                    _ => byId[f.Golden] with { Question = Texts(f, langs, language => run == Raw ? f.FollowUpText.Get(language) : rewrites.Single(w => w.Id == f.Id && w.Language == language).Rewrite) },
                }).ToList();
                var outcomes = await evaluator.RunAsync(index.Retriever, questions, langs, pipeline.Retrieval.Depth, ct).ConfigureAwait(false);
                runs.Add(new FollowUpRun(run, Summaries(outcomes, langs), outcomes));
                Phase(run);
            }

            var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var report = new FollowUpReport
            {
                Experiment = r.GetValue(experiment) ?? "ad hoc",
                Label = r.GetValue(label) ?? $"followups-{pipeline.Name}",
                Date = date,
                Commit = await GitInfo.DescribeAsync(root, ct).ConfigureAwait(false),
                FollowUps = new FollowUpDataset(Path.GetRelativePath(root, Path.GetFullPath(followUpPath)).Replace('\\', '/'), followUpSet.Hash, followUpSet.FollowUps.Count),
                Golden = new DatasetInfo(
                    await ReadDatasetVersionAsync(golden.Path, ct).ConfigureAwait(false), golden.Hash, followUpSet.FollowUps.Count, followUpSet.FollowUps.Count,
                    followUpSet.FollowUps.Count * langs.Length),
                Languages = langs,
                Configuration = pipeline.Name,
                Config = JsonNode.Parse(PipelineConfigLoader.ToJson(pipeline))!.AsObject(),
                RewriteProfile = profileName,
                RewriteModel = session.Providers.Options.ChatProfiles.TryGetValue(profileName, out var chat) ? chat.Model : profileName,
                RewritePrompt = condenser.PromptId,
                Hypothesis = Hypothesis,
                Rewrites = rewrites,
                Runs = runs,
                Usage = usage,
            };

            output.WriteLine();
            WriteSummary(report, output);
            if (r.GetValue(experiment) is { } exp)
            {
                var folder = r.GetValue(reports) ?? Path.Combine(root, "evals", "reports");
                Directory.CreateDirectory(folder);
                var stem = Path.Combine(folder, $"{date}_{exp}_{Slug(report.Label)}");
                await File.WriteAllTextAsync(stem + ".json", JsonSerializer.Serialize(report, RetrievalReport.JsonOptions) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
                await File.WriteAllTextAsync(stem + ".md", FollowUpReportWriter.Write(report), new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine();
                output.WriteLine($"Report: {stem}.md");
                output.WriteLine($"Data:   {stem}.json");
            }

            return 0;
        }));
        return command;
    }

    /// <summary>The metrics over all languages (key <c>all</c>) and per language, mean and 95% CI over follow-ups.</summary>
    private static Dictionary<string, Dictionary<string, Estimate>> Summaries(IReadOnlyList<QueryOutcome> outcomes, IReadOnlyList<string> languages) =>
        languages.Prepend("all").ToDictionary(
            language => language,
            language => Metrics.ToDictionary(
                m => m,
                m => Round(Outcomes.Estimate(outcomes.Where(o => language == "all" || o.Language == language), m)),
                StringComparer.Ordinal),
            StringComparer.Ordinal);

    private static QuestionText Texts(FollowUp followUp, IReadOnlyList<string> languages, Func<string, string> text)
    {
        // Languages that are not run keep the follow-up: the evaluator reads only the run's languages.
        string Of(string language) => languages.Contains(language) ? text(language) : followUp.FollowUpText.Get(language);
        return new QuestionText { En = Of("en"), Ru = Of("ru"), Sv = Of("sv") };
    }

    private static Estimate Round(Estimate e) => new(Math.Round(e.Mean, 4), Math.Round(e.Low, 4), Math.Round(e.High, 4), e.Count);

    private static void WriteSummary(FollowUpReport report, TextWriter output)
    {
        output.WriteLine(Invariant($"{report.FollowUps.Count} follow-ups, languages {string.Join(" ", report.Languages)}; mean [95% CI] over follow-ups"));
        output.WriteLine();
        output.WriteLine("| Language | Run | " + string.Join(" | ", Metrics.Take(2)) + " |");
        output.WriteLine("|---|---|---|---|");
        foreach (var language in report.Runs[0].Summary.Keys)
        {
            foreach (var run in report.Runs)
            {
                output.WriteLine(Invariant(
                    $"| {language} | {run.Name} | {string.Join(" | ", Metrics.Take(2).Select(m => RetrievalReportWriter.FormatEstimate(run.Summary[language][m])))} |"));
            }
        }
    }
}

/// <summary>The follow-up set of a report: its path in the repository, the file hash and the number of follow-ups.</summary>
public sealed record FollowUpDataset(string Path, string Hash, int Count);

/// <summary>
/// The rewrite of one follow-up in one language: the follow-up as asked, the question the rewrite returned (the
/// follow-up itself when it was kept or the answer was unusable), the golden question it should match, and the call.
/// </summary>
public sealed record FollowUpRewrite(
    string Id, string Golden, string Language, string FollowUp, string Rewrite, string GoldenQuestion, bool Rewritten, string? Problem, int Attempts,
    long InputTokens, long OutputTokens);

/// <summary>One of the three retrieval runs: its metrics per language (<c>all</c> first) and every query.</summary>
public sealed record FollowUpRun(string Name, IReadOnlyDictionary<string, Dictionary<string, Estimate>> Summary, IReadOnlyList<QueryOutcome> Queries);

/// <summary>AI usage of a phase of the run: <c>index</c>, <c>rewrite calls</c>, then each retrieval run.</summary>
public sealed record FollowUpUsage(string Phase, UsageLine Usage);

/// <summary>The JSON report of <c>lab eval followups</c>.</summary>
public sealed record FollowUpReport
{
    public required string Experiment { get; init; }

    public required string Label { get; init; }

    public required string Date { get; init; }

    public required string Commit { get; init; }

    public required FollowUpDataset FollowUps { get; init; }

    /// <summary>The golden set whose evidence scores the runs.</summary>
    public required DatasetInfo Golden { get; init; }

    public required IReadOnlyList<string> Languages { get; init; }

    public required string Configuration { get; init; }

    public required JsonObject Config { get; init; }

    public required string RewriteProfile { get; init; }

    public required string RewriteModel { get; init; }

    public required string RewritePrompt { get; init; }

    public required string Hypothesis { get; init; }

    public required IReadOnlyList<FollowUpRewrite> Rewrites { get; init; }

    public required IReadOnlyList<FollowUpRun> Runs { get; init; }

    public required IReadOnlyList<FollowUpUsage> Usage { get; init; }

    public FollowUpRun GetRun(string name) => Runs.First(r => r.Name == name);
}
