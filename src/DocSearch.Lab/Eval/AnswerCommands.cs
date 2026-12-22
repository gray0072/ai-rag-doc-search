using System.CommandLine;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocSearch.AI.Providers;
using DocSearch.Core.Answering;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Lab.Dataset;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Eval;

/// <summary>
/// <c>lab ask</c> (one question, the answer with rendered citations) and <c>lab eval answers|labels|judge-agreement</c>
/// (the answer suite of spec 07 §5 and the calibration of its judge), I08.
/// </summary>
public static partial class AnswerCommands
{
    /// <summary>The judge of <c>lab eval answers</c> unless <c>--judge</c> names another (chosen by calibration, EXP-07).</summary>
    public const string DefaultJudge = "claude-haiku";

    public static Command CreateAskCommand(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var question = new Argument<string>("question") { Description = "The question, in English, Russian or Swedish." };
        var config = new Option<string?>("--config", "-c") { Description = "Pipeline configuration with an answer section. Default: evals/configs/baseline.json." };
        var set = new Option<string[]>("--set") { Description = "Override a configuration value: --set answer.profile=gemma-e4b (repeatable).", Arity = ArgumentArity.ZeroOrMore };
        var passages = new Option<bool>("--passages") { Description = "Print the passages the model got." };
        var ask = new Command("ask", "Answer a question from the books with citations (spec 06): retrieve, assemble passages, answer, check the citations.")
        {
            question, config, set, passages,
        };
        ask.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var path = r.GetValue(config) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "baseline.json");
            var pipeline = PipelineConfigLoader.Load(path, r.GetValue(set));
            if (pipeline.Retrieval.Mode == RetrievalModes.Oracle || pipeline.Retrieval.Books?.Filter == BookFilters.Oracle)
            {
                throw new ArgumentException("The oracle retrieval mode and book filter answer golden questions only; use lab eval answers.");
            }

            if (pipeline.Answer is { Method: AnswerMethods.LongContext, Scope: LongContextScopes.OracleChapter or LongContextScopes.Book })
            {
                throw new ArgumentException($"The long-context scope '{pipeline.Answer.Scope}' answers golden questions only (it needs the question's book or evidence); use scope 'all' or 'retrieved-chapter', or lab eval answers.");
            }

            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            using var session = ai(error);
            var answers = await AnswerPipeline.BuildAsync(pipeline, corpus, null, session, timeProvider, ct).ConfigureAwait(false);
            var text = r.GetValue(question)!;
            var result = await answers.AskAsync(new SearchQuery("ask", text, LanguageDetector.Detect(text)), ct).ConfigureAwait(false);

            if (r.GetValue(passages))
            {
                output.WriteLine(result.Context.Render());
                output.WriteLine();
            }

            WriteAnswer(result, output);
            output.WriteLine();
            var stages = (result.Retrieval?.Timings ?? []).Select(t => Invariant($"{t.Stage} {t.Elapsed.TotalMilliseconds:0} ms"));
            output.WriteLine(Invariant(
                $"{answers.AnswererName}: {result.Answer.Elapsed.TotalSeconds:0.0} s{(result.ToolTime is { } tools ? Invariant($" + tools {tools.TotalSeconds:0.0} s") : "")}, {result.Answer.InputTokens:N0} input / {result.Answer.OutputTokens:N0} output tokens{(result.Answer.Attempts > 1 ? ", 1 retry" : "")}; {result.Context.Passages.Count} passages ({result.Context.Tokens:N0} tokens){(result.Retrieval is null ? "" : $"; retrieval {string.Join(", ", stages)}")}"));
            if (result.Agent is { } agent)
            {
                WriteTrace(agent, output);
            }

            foreach (var problem in (result.Retrieval?.Problems ?? []).Concat(result.Answer.Problems))
            {
                output.WriteLine($"Problem: {problem}");
            }

            return 0;
        }));
        return ask;
    }

    /// <summary>The agent's rounds: each tool call with its arguments and what it showed.</summary>
    public static void WriteTrace(AgentTrace trace, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(trace);
        ArgumentNullException.ThrowIfNull(output);
        output.WriteLine(Invariant($"Agent: rounds {trace.Steps}, searches {trace.Searches}, reads {trace.Reads}{(trace.LimitHit ? ", stopped by the step limit" : "")}"));
        foreach (var call in trace.ToolCalls)
        {
            var shown = call.Error is { } e ? $"error: {e}" : Invariant($"{call.Passages.Count} new passages, {call.Tokens:N0} tokens");
            output.WriteLine(Invariant($"  {call.Step}. {call.Tool} {call.Arguments} -> {shown}"));
        }
    }

    /// <summary>
    /// The answer with its citations as numbers, then the sources: book, chapter, paragraph id and first words. An id
    /// that was not in the passages is shown as <c>[?]</c> and listed.
    /// </summary>
    public static void WriteAnswer(AskResult result, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(output);
        var numbers = new Dictionary<string, int>(StringComparer.Ordinal);
        var text = CitationGroup().Replace(result.Answer.Answer.Answer, m =>
        {
            var ids = IdPattern().Matches(m.Value).Select(x => x.Value).ToList();
            var marks = ids.Select(id =>
            {
                if (!result.Context.ParagraphIds.Contains(id))
                {
                    return "?";
                }

                if (!numbers.TryGetValue(id, out var n))
                {
                    n = numbers.Count + 1;
                    numbers[id] = n;
                }

                return n.ToString(CultureInfo.InvariantCulture);
            });
            return $" [{string.Join(", ", marks)}]";
        });
        foreach (var id in result.Checked.Citations.Where(id => !numbers.ContainsKey(id)))
        {
            numbers[id] = numbers.Count + 1;
        }

        output.WriteLine(result.Checked.Refused ? $"(no answer) {text.Trim()}" : text.Trim());
        if (numbers.Count > 0)
        {
            output.WriteLine();
            output.WriteLine("Sources:");
            foreach (var (id, n) in numbers)
            {
                var passage = result.Context.Passages.First(p => p.Segments.Any(s => s.Paragraph.ToString() == id));
                output.WriteLine(Invariant($"[{n}] {passage.BookTitle}, {passage.ChapterTitle} ({id}): \"{FirstWords(result.Context.TextOf(id) ?? "", 14)}\""));
            }
        }

        if (result.Checked.Hallucinated.Count > 0)
        {
            output.WriteLine($"Not in the passages (removed): {string.Join(", ", result.Checked.Hallucinated)}");
        }

        if (result.Checked.Uncited)
        {
            output.WriteLine("Warning: the answer cites no passage.");
        }

        foreach (var quote in result.Checked.Misquotes)
        {
            output.WriteLine($"Misquote: \"{quote}\" is not in the cited paragraphs.");
        }
    }

    public static IEnumerable<Command> CreateEvalCommands(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider,
        Func<HttpMessageHandler>? apiTransport = null)
    {
        yield return CreateAnswersCommand(books, file, reports, ai, output, error, timeProvider, apiTransport);
        yield return CreateLabelsCommand(books, file, output, error);
        yield return CreateAgreementCommand(reports, ai, output, error, timeProvider);
    }

    private static Command CreateAnswersCommand(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider,
        Func<HttpMessageHandler>? apiTransport)
    {
        var configs = new Option<string[]>("--config", "-c") { Description = "Configuration files with an answer section, one run each (repeatable).", Required = true, Arity = ArgumentArity.OneOrMore };
        var set = new Option<string[]>("--set") { Description = "Override a configuration value in every run (repeatable).", Arity = ArgumentArity.ZeroOrMore };
        var split = new Option<string>("--split", "-s") { Description = "dev (tuning), test (conclusions; logged) or all.", DefaultValueFactory = _ => Splits.Dev };
        split.AcceptOnlyFromAmong(Splits.Dev, Splits.Test, "all");
        var languages = new Option<string[]>("--lang", "-l") { Description = "Question languages. Default: en ru sv.", Arity = ArgumentArity.OneOrMore, AllowMultipleArgumentsPerToken = true };
        var types = new Option<string[]>("--type", "-t") { Description = "Only these question types (repeatable).", Arity = ArgumentArity.OneOrMore, AllowMultipleArgumentsPerToken = true };
        var count = new Option<int?>("--count", "-n") { Description = "Only the first n questions of the split in id-hash order (a fixed sample)." };
        var experiment = new Option<string?>("--exp", "-e") { Description = "Experiment id (EXP-07). With it, the report is written to the report folder." };
        var label = new Option<string?>("--label") { Description = "Report label. Default: the run names and the split." };
        var baseline = new Option<string?>("--baseline", "-b") { Description = "Run to compare the others with. Default: the first." };
        var judge = new Option<string>("--judge", "-j") { Description = $"Chat profile of the judge (another family than the answer models). Default: {DefaultJudge}.", DefaultValueFactory = _ => DefaultJudge };
        var noJudge = new Option<bool>("--no-judge") { Description = "Do not judge: only the checks, refusals, language and context recall." };
        var parallel = new Option<int>("--parallel", "-p") { Description = "Queries answered at a time.", DefaultValueFactory = _ => 4 };
        var cold = new Option<bool>("--cold") { Description = "Retrieval and answer calls skip the cache read (the judge still reads it): real latency." };
        var bookFilter = EvalCommands.BookOption();
        var api = new Option<string?>("--api")
        {
            Description = "Base URL of the service (http://127.0.0.1:5190): each configuration (method rag or agent) also answers through its POST /api/ask as run '<name>@api', after the in-memory run, scored and judged the same way (spec 09 §6). The service must report the same configuration.",
        };
        var answers = new Command("answers", "Answer the golden questions with each configuration and score the answers: correctness, faithfulness, citations, refusals, language, cost (spec 07 §5).")
        {
            configs, set, split, languages, types, count, experiment, label, baseline, judge, noJudge, parallel, cold, bookFilter, api,
        };
        answers.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var pipelines = r.GetValue(configs)!.Select(c => PipelineConfigLoader.Load(c, r.GetValue(set))).ToList();
            var missing = pipelines.FirstOrDefault(p => p.Answer is null);
            if (missing is not null)
            {
                throw new ArgumentException($"Configuration '{missing.Name}' has no 'answer' section.");
            }

            var duplicate = pipelines.GroupBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null)
            {
                throw new ArgumentException($"Two configurations are named '{duplicate.Key}'.");
            }

            var apiUrl = r.GetValue(api);
            if (apiUrl is not null)
            {
                if (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var apiUri) || apiUri.Scheme is not ("http" or "https"))
                {
                    throw new ArgumentException($"--api needs an http(s) URL, not '{apiUrl}'.");
                }

                if (r.GetValue(cold))
                {
                    throw new ArgumentException("--cold cannot be used with --api: the lab does not control the service's cache.");
                }

                if (pipelines.FirstOrDefault(p => p.Answer!.Method is not (AnswerMethods.Rag or AnswerMethods.Agent)) is { } other)
                {
                    throw new ArgumentException($"The service answers with 'rag' or 'agent', not '{other.Answer!.Method}' ({other.Name}).");
                }
            }

            var baselineName = r.GetValue(baseline) ?? pipelines[0].Name;
            if (!pipelines.Any(p => p.Name == baselineName) && !(apiUrl is not null && pipelines.Any(p => EvalCommands.ApiRunName(p.Name) == baselineName)))
            {
                throw new ArgumentException($"No run named '{baselineName}'.");
            }

            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (set_, evidence) = await EvalCommands.LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var splitName = r.GetValue(split)!;
            var typeFilter = r.GetValue(types) is { Length: > 0 } t ? t : null;
            if (typeFilter?.FirstOrDefault(x => !QuestionTypes.All.Contains(x)) is { } unknown)
            {
                throw new ArgumentException($"Unknown question type '{unknown}'; types: {string.Join(", ", QuestionTypes.All)}.");
            }

            var onlyBooks = EvalCommands.SelectedBooks(r.GetValue(bookFilter), set_);
            var questions = set_.Questions
                .Where(q => (splitName == "all" || q.Split == splitName) && (typeFilter is null || typeFilter.Contains(q.Type)) && (onlyBooks is null || onlyBooks.Contains(q.Book)))
                .OrderBy(q => r.GetValue(count) is null ? "" : GoldenSplit.Hash(q.Id), StringComparer.Ordinal)
                .Take(r.GetValue(count) ?? int.MaxValue)
                .ToList();
            var langs = r.GetValue(languages) is { Length: > 0 } l ? l : [.. QuestionText.Languages];

            using var session = ai(error);
            AnswerJudge? answerJudge = null;
            JudgeInfo? judgeInfo = null;
            if (!r.GetValue(noJudge))
            {
                var judgeProfile = AiOptions.CanonicalName(session.Providers.Options.ChatProfiles, r.GetValue(judge)!);
                answerJudge = CreateJudge(session, judgeProfile, timeProvider);
                judgeInfo = new JudgeInfo(judgeProfile, session.Providers.Options.GetChatProfile(judgeProfile).Model, answerJudge.Prompts);
                foreach (var p in pipelines.Where(p => p.Answer!.Profile == judgeProfile))
                {
                    await error.WriteLineAsync($"Warning: '{p.Name}' is judged by its own answer model ({judgeProfile}).").ConfigureAwait(false);
                }
            }

            var evaluator = new AnswerEvaluator(corpus, evidence, answerJudge, await LoadNameFormsAsync(ct).ConfigureAwait(false));
            var runs = new List<AnswerRun>();
            foreach (var pipeline in pipelines)
            {
                var mark = session.Ledger.Entries.Count;
                var built = await AnswerPipeline.BuildAsync(pipeline, corpus, evidence, session, timeProvider, ct, r.GetValue(cold)).ConfigureAwait(false);
                var started = timeProvider.GetTimestamp();
                var done = 0;
                var total = questions.Count * langs.Length;
                var outcomes = await evaluator.RunAsync(built, questions, langs, r.GetValue(parallel), _ =>
                {
                    var n = Interlocked.Increment(ref done);
                    if (n % 25 == 0 || n == total)
                    {
                        error.WriteLine(Invariant($"{pipeline.Name}: {n} / {total}"));
                    }
                }, ct).ConfigureAwait(false);
                var seconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                runs.Add(Run(pipeline.Name, pipeline, session, outcomes, seconds, mark));
                output.WriteLine(Invariant($"{pipeline.Name}: {outcomes.Count} queries in {seconds:0} s"));
                if (apiUrl is not null)
                {
                    // The same questions through the service, after the in-memory run has cached every answer it made.
                    using var http = new HttpClient(apiTransport?.Invoke() ?? new SocketsHttpHandler { UseProxy = !new Uri(apiUrl).IsLoopback }, disposeHandler: true)
                    {
                        Timeout = TimeSpan.FromMinutes(3),
                    };
                    var stats = built.Index!.Stats;
                    var chunks = built.Index.Chunks.ToDictionary(c => c.Id, StringComparer.Ordinal);
                    var remote = new ApiAnswerer(
                        http, apiUrl, pipeline, stats.Enrichment is { } enrichment ? $"{stats.Chunker} + {enrichment}" : stats.Chunker, chunks.GetValueOrDefault, corpus.FindEdition, timeProvider);
                    var name = EvalCommands.ApiRunName(pipeline.Name);
                    mark = session.Ledger.Entries.Count;
                    started = timeProvider.GetTimestamp();
                    done = 0;
                    var remoteOutcomes = await evaluator.RunAsync(built.Through(remote.AskAsync), questions, langs, r.GetValue(parallel), _ =>
                    {
                        var n = Interlocked.Increment(ref done);
                        if (n % 25 == 0 || n == total)
                        {
                            error.WriteLine(Invariant($"{name}: {n} / {total}"));
                        }
                    }, ct).ConfigureAwait(false);
                    seconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                    var reported = remote.Configuration ?? throw new ArgumentException("No question to send to the API: the selection is empty.");
                    runs.Add(Run(name, pipeline, session, remoteOutcomes, seconds, mark) with { Api = new ApiAnswerRun(apiUrl, remote.Method, reported) });
                    output.WriteLine(Invariant($"{name}: {reported.Name} ({reported.File}) at {apiUrl}, {remoteOutcomes.Count} queries in {seconds:0} s"));
                }
            }

            static AnswerRun Run(string name, PipelineConfig pipeline, LabAiSession session, IReadOnlyList<AnswerOutcome> outcomes, double seconds, int mark)
            {
                var profile = session.Providers.Options.GetChatProfile(pipeline.Answer!.Profile);
                var pricing = session.Providers.Options.FindPricing(profile.Model);
                long input = outcomes.Sum(o => o.InputTokens), outputTokens = outcomes.Sum(o => o.OutputTokens), cachedInput = outcomes.Sum(o => o.CachedInputTokens);
                return new AnswerRun
                {
                    Name = name,
                    Config = JsonNode.Parse(PipelineConfigLoader.ToJson(pipeline))!.AsObject(),
                    AnswerProfile = pipeline.Answer.Profile,
                    AnswerModel = profile.Model,
                    Prompt = pipeline.Answer.Prompt!,
                    Summary = AnswerMetrics.All.ToDictionary(m => m, m => Round(AnswerOutcomes.Estimate(outcomes, m)), StringComparer.Ordinal),
                    AnswerInputTokens = input,
                    AnswerOutputTokens = outputTokens,
                    AnswerUsd = pricing?.Estimate(input, outputTokens),
                    AnswerCachedInputTokens = cachedInput,
                    AnswerUsdWithProviderCache = pricing?.Estimate(input, outputTokens, cachedInput),
                    Usage = EvalCommands.Usage(session.Ledger.Entries.Skip(mark)),
                    Seconds = Math.Round(seconds, 1),
                    Queries = outcomes,
                };
            }

            var root = RepositoryPaths.FindRoot();
            var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var report = new AnswerReport
            {
                Experiment = r.GetValue(experiment) ?? "ad hoc",
                Label = r.GetValue(label) ?? $"{string.Join(" vs ", pipelines.Select(p => p.Name))} ({splitName})",
                Date = date,
                Commit = await GitInfo.DescribeAsync(root, ct).ConfigureAwait(false),
                Dataset = new DatasetInfo(await EvalCommands.ReadDatasetVersionAsync(set_.Path, ct).ConfigureAwait(false), set_.Hash, questions.Count, questions.Count(q => q.Answerable), questions.Count * langs.Length),
                Split = splitName,
                Languages = langs,
                Types = typeFilter,
                Books = onlyBooks is null ? null : [.. onlyBooks.Order(StringComparer.Ordinal)],
                Tokenizer = O200kTokenCounter.Instance.Name,
                Baseline = baselineName,
                Judge = judgeInfo,
                Parallel = r.GetValue(parallel),
                ColdQueries = r.GetValue(cold),
                Runs = runs,
            };

            output.WriteLine();
            WriteSummary(report, output);
            var folder = r.GetValue(reports) ?? Path.Combine(root, "evals", "reports");
            if (splitName != Splits.Dev)
            {
                await EvalCommands.LogTestRunAsync(folder, report.Date, report.Commit, report.Experiment, report.Split, report.Runs.Select(x => x.Name), ct).ConfigureAwait(false);
            }

            if (r.GetValue(experiment) is { } exp)
            {
                Directory.CreateDirectory(folder);
                var stem = Path.Combine(folder, $"{date}_{exp}_{EvalCommands.Slug(r.GetValue(label) ?? $"{string.Join("-", pipelines.Select(p => p.Name))}-{splitName}")}");
                await File.WriteAllTextAsync(stem + ".json", JsonSerializer.Serialize(report, RetrievalReport.JsonOptions) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
                await File.WriteAllTextAsync(stem + ".md", AnswerReportWriter.Write(report, questions), new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine();
                output.WriteLine($"Report: {stem}.md");
                output.WriteLine($"Data:   {stem}.json");
            }

            return 0;
        }));
        return answers;
    }

    private static void WriteSummary(AnswerReport report, TextWriter output)
    {
        string[] metrics = [AnswerMetrics.Correctness, AnswerMetrics.Faithfulness, AnswerMetrics.CitationRecall, AnswerMetrics.RefusedUnanswerable, AnswerMetrics.RefusedAnswerable, AnswerMetrics.Language, AnswerMetrics.ContextRecall];
        output.WriteLine(Invariant($"Split {report.Split}: {report.Dataset.Questions} questions ({report.Dataset.Answerable} answerable), languages {string.Join(" ", report.Languages)}; mean [95% CI]"));
        output.WriteLine();
        output.WriteLine("| Run | " + string.Join(" | ", metrics) + " | USD / 100 |");
        output.WriteLine("|---|" + string.Concat(metrics.Select(_ => "---|")) + "---:|");
        foreach (var run in report.Runs)
        {
            var usd = run.AnswerUsd is { } u ? (u * 100 / Math.Max(1, run.Queries.Count)).ToString("0.0000", CultureInfo.InvariantCulture) : "local";
            output.WriteLine(Invariant($"| {run.Name} | ") + string.Join(" | ", metrics.Select(m => RetrievalReportWriter.FormatEstimate(run.Summary[m]))) + $" | {usd} |");
        }
    }

    public static AnswerJudge CreateJudge(LabAiSession session, string profile, TimeProvider timeProvider) =>
        new(
            session.Providers.CreateChatClient(profile, cacheResponses: true),
            session.Prompts.Get("judge-correctness"),
            session.Prompts.Get("judge-faithfulness"),
            profile,
            timeProvider);

    /// <summary>The name forms of <c>evals/datasets/glossary.json</c> for the <c>names</c> metric; null when the file is missing.</summary>
    internal static async Task<NameForms?> LoadNameFormsAsync(CancellationToken ct)
    {
        var path = Path.Combine(RepositoryPaths.FindRoot(), "evals", "datasets", "glossary.json");
        if (!File.Exists(path))
        {
            return null;
        }

        var glossary = await QuestionTranslator.LoadGlossaryAsync(path, ct).ConfigureAwait(false);
        return new NameForms(glossary.ToDictionary(
            p => p.Key,
            p => (IReadOnlyList<IReadOnlyDictionary<string, string>>)[.. p.Value.Select(e => (IReadOnlyDictionary<string, string>)new Dictionary<string, string> { ["en"] = e.En, ["ru"] = e.Ru, ["sv"] = e.Sv })],
            StringComparer.Ordinal));
    }

    private static Command CreateLabelsCommand(Option<string?> books, Option<string?> file, TextWriter output, TextWriter error)
    {
        var sources = new Option<string[]>("--report", "-r") { Description = "Answer report JSON with a run: evals/reports/x.json#run (repeatable; default run: the baseline).", Required = true, Arity = ArgumentArity.OneOrMore };
        var count = new Option<int>("--count", "-n") { Description = "Answers in the sheet.", DefaultValueFactory = _ => 40 };
        var path = new Option<string?>("--out", "-o") { Description = "Labels file (JSONL). Default: evals/datasets/answer-labels.jsonl." };
        var labels = new Command("labels", "Draw answers from answer reports into a labels file for a person to grade (judge calibration, spec 07 §5).")
        {
            sources, count, path,
        };
        labels.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (golden, _) = await EvalCommands.LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var pools = new List<List<AnswerLabel>>();
            foreach (var source in r.GetValue(sources)!)
            {
                var hash = source.LastIndexOf('#');
                var reportPath = hash < 0 ? source : source[..hash];
                var report = await AnswerReport.LoadAsync(reportPath, ct).ConfigureAwait(false);
                var run = report.GetRun(hash < 0 ? report.Baseline : source[(hash + 1)..]);
                pools.Add(AnswerLabels.Candidates(run, $"{Path.GetFileName(reportPath)}#{run.Name}", corpus, golden.Questions));
            }

            var drawn = AnswerLabels.Draw(pools, r.GetValue(count));
            var target = r.GetValue(path) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "datasets", "answer-labels.jsonl");
            if (File.Exists(target))
            {
                throw new ArgumentException($"{target} exists; labels are not overwritten (choose another --out).");
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(target))!);
            await AnswerLabels.SaveAsync(target, drawn, ct).ConfigureAwait(false);
            output.WriteLine(Invariant($"{drawn.Count} answers ({drawn.Count(d => d.Reference is not null)} to grade for correctness, {drawn.Count(d => d.Context is not null)} for faithfulness): {target}"));
            output.WriteLine("Fill in \"correctness\" (0, 1, 2), \"faithful\" (true, false) and \"labeler\" of each line; then run lab eval judge-agreement.");
            return 0;
        }));
        return labels;
    }

    private static Command CreateAgreementCommand(Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var path = new Option<string?>("--labels") { Description = "Labels file. Default: evals/datasets/answer-labels.jsonl." };
        var judges = new Option<string[]>("--judge", "-j") { Description = "Chat profiles of the judges to calibrate (repeatable).", Arity = ArgumentArity.OneOrMore, DefaultValueFactory = _ => [DefaultJudge] };
        var experiment = new Option<string?>("--exp", "-e") { Description = "Experiment id. With it, the report is written to the report folder." };
        var agreement = new Command("judge-agreement", "Judge the hand-labeled answers and report agreement with the labels: Cohen's kappa for correctness, accuracy for faithfulness.")
        {
            path, judges, experiment,
        };
        agreement.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var file = r.GetValue(path) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "datasets", "answer-labels.jsonl");
            var items = (await AnswerLabels.LoadAsync(file, ct).ConfigureAwait(false)).Where(i => i.Correctness is not null || i.Faithful is not null).ToList();
            if (items.Count == 0)
            {
                throw new InvalidDataException($"{file}: no labeled answers (fill in \"correctness\" and \"faithful\").");
            }

            using var session = ai(error);
            var results = new List<JudgeAgreement>();
            foreach (var profile in r.GetValue(judges)!)
            {
                var mark = session.Ledger.Entries.Count;
                var judge = CreateJudge(session, AiOptions.CanonicalName(session.Providers.Options.ChatProfiles, profile), timeProvider);
                var verdicts = new List<(AnswerLabel Item, JudgeVerdict Verdict)>();
                long input = 0, outputTokens = 0;
                foreach (var item in items)
                {
                    var passages = item.Faithful is null ? null : item.Context;
                    var judged = await judge.JudgeAsync(
                        item.Question, item.Correctness is null ? null : item.Reference, passages, passages is null ? null : AnswerLabels.IdsOf(passages), item.Answer, ct).ConfigureAwait(false);
                    verdicts.Add((item, judged.Verdict));
                    (input, outputTokens) = (input + judged.InputTokens, outputTokens + judged.OutputTokens);
                }

                var model = session.Providers.Options.GetChatProfile(judge.Profile).Model;
                results.Add(JudgeAgreement.Compute(judge.Profile, model, judge.Prompts, verdicts, EvalCommands.Usage(session.Ledger.Entries.Skip(mark))) with
                {
                    Usd = session.Providers.Options.FindPricing(model)?.Estimate(input, outputTokens),
                });
            }

            var markdown = JudgeAgreement.Write(results, file, items);
            output.WriteLine(markdown);
            if (r.GetValue(experiment) is { } exp)
            {
                var folder = r.GetValue(reports) ?? Path.Combine(RepositoryPaths.FindRoot(), "evals", "reports");
                Directory.CreateDirectory(folder);
                var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                var target = Path.Combine(folder, $"{date}_{exp}_judge-agreement.md");
                await File.WriteAllTextAsync(target, markdown, new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine($"Report: {target}");
            }

            return 0;
        }));
        return agreement;
    }

    private static string FirstWords(string text, int words)
    {
        var parts = text.Split((char[])[' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        return parts.Length <= words ? string.Join(' ', parts) : string.Join(' ', parts.Take(words)) + " …";
    }

    private static Estimate Round(Estimate e) => new(Math.Round(e.Mean, 4), Math.Round(e.Low, 4), Math.Round(e.High, 4), e.Count);

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\s*\[[^\[\]]*?[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4}[^\[\]]*\]")]
    private static partial Regex CitationGroup();

    [GeneratedRegex(@"[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4}")]
    private static partial Regex IdPattern();
}
