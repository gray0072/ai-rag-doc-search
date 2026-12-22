using System.CommandLine;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocSearch.AI.Usage;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Eval;

/// <summary>
/// <c>lab index build</c>, <c>lab search</c>, <c>lab eval retrieval|diff|closed-book</c>: building indexes from
/// configuration files and scoring them against the golden set (I04, spec 07 §2–7).
/// </summary>
public static partial class EvalCommands
{
    /// <summary>Questions searched once before a <c>--cold</c> run is timed.</summary>
    private const int WarmUpQuestions = 3;

    public static IEnumerable<Command> Create(
        Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider, Func<HttpMessageHandler>? apiTransport = null)
    {
        yield return CreateIndexCommand(books, ai, output, error, timeProvider);
        yield return ChunkCommands.Create(books, ai, output, error);
        yield return CreateSearchCommand(books, ai, output, error, timeProvider);
        yield return CreateEvalCommand(books, ai, output, error, timeProvider, apiTransport);
        yield return AnswerCommands.CreateAskCommand(books, ai, output, error, timeProvider);
    }

    private static Option<string[]> SetOption() => new("--set")
    {
        Description = "Override a configuration value: --set retrieval.k=8 (repeatable).",
        Arity = ArgumentArity.ZeroOrMore,
    };

    /// <summary><c>--book</c>: only the golden questions of these books (EXP-11: the books that have translations).</summary>
    internal static Option<string[]> BookOption() => new("--book")
    {
        Description = "Only the questions of these books (repeatable): alice jungle-book.",
        Arity = ArgumentArity.OneOrMore,
        AllowMultipleArgumentsPerToken = true,
    };

    /// <summary>The books of <c>--book</c>, checked against the golden set; null: all.</summary>
    internal static HashSet<string>? SelectedBooks(string[]? books, GoldenSet set)
    {
        if (books is not { Length: > 0 })
        {
            return null;
        }

        var known = set.Questions.Select(q => q.Book).ToHashSet(StringComparer.Ordinal);
        var unknown = books.Where(b => !known.Contains(b)).ToList();
        return unknown.Count > 0
            ? throw new ArgumentException($"No questions of the book(s) {string.Join(", ", unknown)}; books: {string.Join(", ", known.Order(StringComparer.Ordinal))}.")
            : books.ToHashSet(StringComparer.Ordinal);
    }

    private static Command CreateIndexCommand(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var config = new Option<string>("--config", "-c") { Description = "Pipeline configuration file (evals/configs/...).", Required = true };
        var set = SetOption();
        var build = new Command("build", "Chunk and embed the editions of a configuration (embeddings are cached) and print the index statistics.") { config, set };
        build.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var pipeline = PipelineConfigLoader.Load(r.GetValue(config)!, r.GetValue(set));
            var corpus = await LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            using var session = pipeline.NeedsAi ? ai(error) : null;
            var index = await IndexBuilder.BuildAsync(pipeline, corpus, null, session, timeProvider, ct).ConfigureAwait(false);
            output.WriteLine(PipelineConfigLoader.ToJson(pipeline));
            WriteIndexStats(index.Stats, output);
            if (session is not null)
            {
                WriteUsage(Usage(session.Ledger.Entries), output);
            }

            return 0;
        }));

        var index = new Command("index", "Build the in-memory index of a configuration.");
        index.Subcommands.Add(build);
        index.Subcommands.Add(EmbeddingBench.CreateCommand(books, ai, output, error, timeProvider));
        return index;
    }

    private static Command CreateSearchCommand(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var query = new Argument<string>("query") { Description = "The question." };
        var config = new Option<string>("--config", "-c") { Description = "Pipeline configuration file.", Required = true };
        var set = SetOption();
        var k = new Option<int?>("--top", "-k") { Description = "Chunks to show. Default: retrieval.k of the configuration." };
        var search = new Command("search", "Search an index with one question and print the ranked chunks.") { query, config, set, k };
        search.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var pipeline = PipelineConfigLoader.Load(r.GetValue(config)!, r.GetValue(set));
            if (pipeline.Retrieval.Mode == RetrievalModes.Oracle)
            {
                throw new ArgumentException("The oracle mode answers golden questions only; use lab eval retrieval.");
            }

            var corpus = await LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            using var session = pipeline.NeedsAi ? ai(error) : null;
            var index = await IndexBuilder.BuildAsync(pipeline, corpus, null, session, timeProvider, ct).ConfigureAwait(false);
            var text = r.GetValue(query)!;
            var result = await index.Retriever.SearchAsync(new SearchQuery("query", text, LanguageDetector.Detect(text)), r.GetValue(k) ?? pipeline.Retrieval.K, ct).ConfigureAwait(false);

            output.WriteLine(Invariant($"{index.Retriever.Name}: {index.Stats.Chunks:N0} chunks; {string.Join(", ", result.Timings.Select(t => Invariant($"{t.Stage} {t.Elapsed.TotalMilliseconds:0.0} ms")))}"));
            if (result.Books is not null)
            {
                output.WriteLine($"Books: {string.Join(", ", result.Books)}");
            }

            foreach (var problem in result.Problems ?? [])
            {
                output.WriteLine($"Problem: {problem}");
            }
            output.WriteLine();
            var rank = 0;
            foreach (var hit in result.Hits)
            {
                var c = hit.Chunk;
                output.WriteLine(Invariant($"{++rank,2}. {hit.Score:0.0000}  {c.Id}  ({ChunkCommands.Paragraphs(c)}, {c.Tokens} tokens)"));
                if (c.IndexPrefix.Length > 0)
                {
                    output.WriteLine("    indexed with: " + c.IndexPrefix.ReplaceLineEndings(" | "));
                }

                if (c.IsExpanded)
                {
                    var match = c.MatchText.ReplaceLineEndings(" ");
                    output.WriteLine("    matched: " + (match.Length <= 200 ? match : match[..200] + " …"));
                }

                var flat = c.Text.ReplaceLineEndings(" ");
                output.WriteLine("    " + (flat.Length <= 300 ? flat : flat[..300] + " …"));
            }

            return 0;
        }));
        return search;
    }

    private static Command CreateEvalCommand(
        Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider, Func<HttpMessageHandler>? apiTransport)
    {
        var file = new Option<string?>("--file", "-f") { Description = $"Golden set file. Default: {GoldenSet.DefaultRelativePath} of the repository.", Recursive = true };
        var reports = new Option<string?>("--reports") { Description = "Report folder. Default: evals/reports of the repository.", Recursive = true };
        var eval = new Command("eval", "Evaluate configurations against the golden set (spec 07).");
        eval.Options.Add(file);
        eval.Options.Add(reports);
        eval.Subcommands.Add(CreateRetrievalCommand(books, file, reports, ai, output, error, timeProvider, apiTransport));
        eval.Subcommands.Add(CreateDiffCommand(output, error));
        eval.Subcommands.Add(ClosedBook.CreateCommand(books, file, reports, ai, output, error, timeProvider));
        eval.Subcommands.Add(FollowUpCommands.CreateCommand(books, file, reports, ai, output, error, timeProvider));
        eval.Subcommands.Add(CiCommands.Create(books, file, reports, ai, output, error, timeProvider));
        eval.Subcommands.Add(LiveCommands.Create(reports, ai, output, error, timeProvider, apiTransport));
        foreach (var command in AnswerCommands.CreateEvalCommands(books, file, reports, ai, output, error, timeProvider, apiTransport))
        {
            eval.Subcommands.Add(command);
        }
        return eval;
    }

    private static Command CreateRetrievalCommand(
        Option<string?> books, Option<string?> file, Option<string?> reports, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider,
        Func<HttpMessageHandler>? apiTransport)
    {
        var configs = new Option<string[]>("--config", "-c") { Description = "Configuration files, one run each (repeatable).", Required = true, Arity = ArgumentArity.OneOrMore };
        var set = SetOption();
        var split = new Option<string>("--split", "-s") { Description = "dev (tuning), test (conclusions; logged) or all.", DefaultValueFactory = _ => Splits.Dev };
        split.AcceptOnlyFromAmong(Splits.Dev, Splits.Test, "all");
        var languages = new Option<string[]>("--lang", "-l") { Description = "Question languages. Default: en ru sv.", Arity = ArgumentArity.OneOrMore, AllowMultipleArgumentsPerToken = true };
        var experiment = new Option<string?>("--exp", "-e") { Description = "Experiment id (EXP-01). With it, the report is written to the report folder." };
        var label = new Option<string?>("--label") { Description = "Report label. Default: the run names and the split." };
        var baseline = new Option<string?>("--baseline", "-b") { Description = "Run to compare the others with. Default: the first." };
        var cold = new Option<bool>("--cold")
        {
            Description = "Query-time model calls (query embeddings, book router, reranker) skip the cache read, after a warm-up of a few queries: real latency per stage. The index still comes from the cache.",
        };
        var match = new Option<string>("--match", "-m")
        {
            Description = "How a chunk covers evidence: span (half of the quote's characters) or chapter (the same chapter, translations mapped by evals/datasets/chapter-map.json; EXP-11).",
            DefaultValueFactory = _ => EvidenceMatching.Span,
        };
        match.AcceptOnlyFromAmong([.. EvidenceMatching.All]);
        var bookFilter = BookOption();
        var api = new Option<string?>("--api")
        {
            Description = "Base URL of the service (http://127.0.0.1:5190): each configuration also runs through its POST /api/search as run '<name>@api', scored like the in-memory run (spec 09 §6). The service must report the same configuration.",
        };
        var retrieval = new Command("retrieval", "Score each configuration over the golden questions: recall@k, full@k, recall@B, MRR, tokens, density, latency, with 95% CIs.")
        {
            configs, set, split, languages, experiment, label, baseline, cold, match, bookFilter, api,
        };
        retrieval.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var pipelines = r.GetValue(configs)!.Select(c => PipelineConfigLoader.Load(c, r.GetValue(set))).ToList();
            var duplicate = pipelines.GroupBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
            if (duplicate is not null)
            {
                throw new ArgumentException($"Two configurations are named '{duplicate.Key}'.");
            }

            var corpus = await LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (set_, evidence) = await LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var splitName = r.GetValue(split)!;
            var onlyBooks = SelectedBooks(r.GetValue(bookFilter), set_);
            var questions = set_.Questions.Where(q => (splitName == "all" || q.Split == splitName) && (onlyBooks is null || onlyBooks.Contains(q.Book))).ToList();
            var langs = r.GetValue(languages) is { Length: > 0 } l ? l : [.. QuestionText.Languages];
            var baselineName = r.GetValue(baseline) ?? pipelines[0].Name;
            var matching = r.GetValue(match)!;
            Func<EvidenceSpan, Chunk, bool>? covers = null;
            if (matching == EvidenceMatching.Chapter)
            {
                var map = await ChapterMap.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), ChapterMap.DefaultRelativePath), corpus, ct).ConfigureAwait(false);
                covers = map.Covers;
            }
            var apiUrl = r.GetValue(api);
            if (apiUrl is not null && (!Uri.TryCreate(apiUrl, UriKind.Absolute, out var apiUri) || apiUri.Scheme is not ("http" or "https")))
            {
                throw new ArgumentException($"--api needs an http(s) URL, not '{apiUrl}'.");
            }

            if (apiUrl is not null && r.GetValue(cold))
            {
                throw new ArgumentException("--cold cannot be used with --api: the lab does not control the service's cache.");
            }

            if (!pipelines.Any(p => p.Name == baselineName) && !(apiUrl is not null && pipelines.Any(p => ApiRunName(p.Name) == baselineName)))
            {
                throw new ArgumentException($"No run named '{baselineName}'.");
            }

            using var session = pipelines.Any(p => p.NeedsAi) ? ai(error) : null;
            var evaluator = new RetrievalEvaluator(evidence, covers);
            var runs = new List<RunResult>();
            var indexes = new Dictionary<string, Func<string, Chunk?>>(StringComparer.Ordinal);
            foreach (var pipeline in pipelines)
            {
                var mark = session?.Ledger.Entries.Count ?? 0;
                var index = await IndexBuilder.BuildAsync(pipeline, corpus, evidence, session, timeProvider, ct, r.GetValue(cold)).ConfigureAwait(false);
                var warmUp = (Start: 0, End: 0);
                if (r.GetValue(cold))
                {
                    warmUp.Start = session?.Ledger.Entries.Count ?? 0;
                    // Loads the models and compiles the GPU kernels of a local server (llama.cpp: 3–10 s for a new batch shape).
                    await evaluator.RunAsync(index.Retriever, [.. questions.Skip(questions.Count / 2).Take(WarmUpQuestions)], [langs[0]], pipeline.Retrieval.Depth, ct).ConfigureAwait(false);
                    warmUp.End = session?.Ledger.Entries.Count ?? 0;
                }

                var started = timeProvider.GetTimestamp();
                var outcomes = await evaluator.RunAsync(index.Retriever, questions, langs, pipeline.Retrieval.Depth, ct).ConfigureAwait(false);
                var querySeconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                var byId = index.Chunks.ToDictionary(c => c.Id, StringComparer.Ordinal);
                indexes[pipeline.Name] = id => byId.GetValueOrDefault(id);
                runs.Add(Run(pipeline.Name, pipeline, index.Stats, session is null ? [] : Usage(session.Ledger.Entries.Skip(mark).Where((_, i) => i + mark < warmUp.Start || i + mark >= warmUp.End)), querySeconds, outcomes));
                output.WriteLine(Invariant($"{pipeline.Name}: {index.Stats.Chunks:N0} chunks, build {index.Stats.ChunkSeconds + index.Stats.EmbedSeconds:0.0} s, {outcomes.Count} queries in {querySeconds:0.0} s"));

                if (apiUrl is not null)
                {
                    // The same questions through the service; its hits are mapped to this index's chunks by id.
                    using var http = new HttpClient(apiTransport?.Invoke() ?? new SocketsHttpHandler { UseProxy = !new Uri(apiUrl).IsLoopback }, disposeHandler: true)
                    {
                        Timeout = TimeSpan.FromMinutes(2),
                    };
                    var chunking = index.Stats.Enrichment is { } enrichment ? $"{index.Stats.Chunker} + {enrichment}" : index.Stats.Chunker;
                    var remote = new ApiRetriever(http, apiUrl, pipeline.Name, chunking, pipeline.Index.Embedding, indexes[pipeline.Name], timeProvider);
                    var name = ApiRunName(pipeline.Name);
                    started = timeProvider.GetTimestamp();
                    var remoteOutcomes = await evaluator.RunAsync(remote, questions, langs, pipeline.Retrieval.Depth, ct).ConfigureAwait(false);
                    querySeconds = timeProvider.GetElapsedTime(started).TotalSeconds;
                    if (remote.Configuration is null)
                    {
                        throw new ArgumentException("No question to send to the API: the selection is empty.");
                    }

                    indexes[name] = indexes[pipeline.Name];
                    var stats = index.Stats with { ChunkSeconds = 0, EnrichSeconds = 0, EmbedSeconds = 0 };
                    runs.Add(Run(name, pipeline, stats, [], querySeconds, remoteOutcomes) with { Api = new ApiRun(apiUrl, remote.Configuration) });
                    output.WriteLine(Invariant($"{name}: {remote.Configuration.Name} ({remote.Configuration.File}) at {apiUrl}, {remoteOutcomes.Count} queries in {querySeconds:0.0} s"));
                }
            }

            var root = RepositoryPaths.FindRoot();
            var date = timeProvider.GetLocalNow().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var answerable = questions.Count(q => q.Answerable);
            var report = new RetrievalReport
            {
                Experiment = r.GetValue(experiment) ?? "ad hoc",
                Label = r.GetValue(label) ?? $"{string.Join(" vs ", pipelines.Select(p => p.Name))} ({splitName})",
                Date = date,
                Commit = await GitInfo.DescribeAsync(root, ct).ConfigureAwait(false),
                Dataset = new DatasetInfo(await ReadDatasetVersionAsync(set_.Path, ct).ConfigureAwait(false), set_.Hash, questions.Count, answerable, questions.Count * langs.Length),
                Split = splitName,
                Languages = langs,
                Tokenizer = O200kTokenCounter.Instance.Name,
                Baseline = baselineName,
                ColdQueries = r.GetValue(cold),
                Match = matching,
                Books = onlyBooks is null ? null : [.. onlyBooks.Order(StringComparer.Ordinal)],
                Runs = runs,
            };

            output.WriteLine();
            WriteSummary(report, output);

            var folder = r.GetValue(reports) ?? Path.Combine(root, "evals", "reports");
            if (splitName != Splits.Dev)
            {
                await LogTestRunAsync(folder, report.Date, report.Commit, report.Experiment, report.Split, report.Runs.Select(r => r.Name), ct).ConfigureAwait(false);
            }

            if (r.GetValue(experiment) is { } exp)
            {
                Directory.CreateDirectory(folder);
                var stem = Path.Combine(folder, $"{date}_{exp}_{Slug(r.GetValue(label) ?? $"{string.Join("-", pipelines.Select(p => p.Name))}-{splitName}")}");
                await File.WriteAllTextAsync(stem + ".json", JsonSerializer.Serialize(report, RetrievalReport.JsonOptions) + "\n", new UTF8Encoding(false), ct).ConfigureAwait(false);
                await File.WriteAllTextAsync(stem + ".md", RetrievalReportWriter.Write(report, questions, indexes), new UTF8Encoding(false), ct).ConfigureAwait(false);
                output.WriteLine();
                output.WriteLine($"Report: {stem}.md");
                output.WriteLine($"Data:   {stem}.json");
            }

            return 0;
        }));
        return retrieval;
    }

    /// <summary>The name of a configuration's run through the service (<c>--api</c>).</summary>
    internal static string ApiRunName(string name) => name + "@api";

    internal static RunResult Run(string name, PipelineConfig pipeline, IndexStats stats, IReadOnlyList<UsageLine> usage, double querySeconds, IReadOnlyList<QueryOutcome> outcomes) => new()
    {
        Name = name,
        Config = JsonNode.Parse(PipelineConfigLoader.ToJson(pipeline))!.AsObject(),
        Index = stats,
        Usage = usage,
        QuerySeconds = Math.Round(querySeconds, 3),
        Summary = RetrievalMetrics.All.ToDictionary(m => m, m => Round(Outcomes.Estimate(outcomes, m)), StringComparer.Ordinal),
        Queries = outcomes,
    };

    private static Command CreateDiffCommand(TextWriter output, TextWriter error)
    {
        var a = new Argument<string>("a") { Description = "Report JSON, optionally with a run: evals/reports/x.json#bm25. Default run: the report's baseline." };
        var b = new Argument<string>("b") { Description = "The run to compare with a, same form." };
        var metric = new Option<string>("--metric", "-m") { Description = "Metric of the per-question gains and losses.", DefaultValueFactory = _ => RetrievalMetrics.Recall(10) };
        var diff = new Command("diff", "Paired comparison of two runs on the same questions: b − a with 95% CIs, and the questions that changed most.") { a, b, metric };
        diff.SetAction((r, ct) => RunAsync(error, async () =>
        {
            var (nameA, runA) = await LoadRunAsync(r.GetValue(a)!, ct).ConfigureAwait(false);
            var (nameB, runB) = await LoadRunAsync(r.GetValue(b)!, ct).ConfigureAwait(false);
            var m = r.GetValue(metric)!;
            if (!RetrievalMetrics.All.Contains(m))
            {
                throw new ArgumentException($"Unknown metric '{m}'; metrics: {string.Join(", ", RetrievalMetrics.All)}.");
            }

            var common = runA.Queries.Select(q => q.Query).Intersect(runB.Queries.Select(q => q.Query), StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);
            var qa = runA.Queries.Where(q => common.Contains(q.Query)).ToList();
            var qb = runB.Queries.Where(q => common.Contains(q.Query)).ToList();
            output.WriteLine(Invariant($"a = {nameA}"));
            output.WriteLine(Invariant($"b = {nameB}"));
            output.WriteLine(Invariant($"{common.Count} common queries, {Outcomes.PerQuestion(qa, m).Count} scored questions."));
            output.WriteLine();
            output.WriteLine("| Metric | a | b | b − a [95% CI] | Verdict |");
            output.WriteLine("|---|---:|---:|---|---|");
            foreach (var name in RetrievalReportWriter.Headline.Append(RetrievalMetrics.RecallAtBudget(1000)).Append(RetrievalMetrics.RecallAtBudget(4000)).Distinct())
            {
                var d = Outcomes.Difference(qa, qb, name);
                output.WriteLine(Invariant(
                    $"| {name} | {Outcomes.Estimate(qa, name).Mean:0.000} | {Outcomes.Estimate(qb, name).Mean:0.000} | {d.Mean:+0.000;-0.000;0.000} [{d.Low:+0.000;-0.000;0.000}, {d.High:+0.000;-0.000;0.000}] | {d.Verdict} |"));
            }

            foreach (var language in qa.Select(q => q.Language).Distinct())
            {
                var d = Outcomes.Difference(qa.Where(q => q.Language == language), qb.Where(q => q.Language == language), m);
                output.WriteLine(Invariant($"| {m} ({language}) | | | {d.Mean:+0.000;-0.000;0.000} [{d.Low:+0.000;-0.000;0.000}, {d.High:+0.000;-0.000;0.000}] | {d.Verdict} |"));
            }

            var left = Outcomes.PerQuestion(qa, m);
            var right = Outcomes.PerQuestion(qb, m);
            var changes = left.Where(p => right.ContainsKey(p.Key)).Select(p => (Id: p.Key, Delta: right[p.Key] - p.Value)).ToList();
            WriteChanges("Largest losses (b below a)", changes.Where(c => c.Delta < 0).OrderBy(c => c.Delta), m, output);
            WriteChanges("Largest gains (b above a)", changes.Where(c => c.Delta > 0).OrderByDescending(c => c.Delta), m, output);
            return 0;
        }));
        return diff;
    }

    private static void WriteChanges(string title, IEnumerable<(string Id, double Delta)> changes, string metric, TextWriter output)
    {
        output.WriteLine();
        output.WriteLine(Invariant($"{title}, {metric} per question:"));
        var any = false;
        foreach (var (id, delta) in changes.Take(10))
        {
            output.WriteLine(Invariant($"  {id,-16} {delta:+0.00;-0.00}"));
            any = true;
        }

        if (!any)
        {
            output.WriteLine("  none");
        }
    }

    private static async Task<(string Name, RunResult Run)> LoadRunAsync(string reference, CancellationToken ct)
    {
        var hash = reference.LastIndexOf('#');
        var path = hash < 0 ? reference : reference[..hash];
        var report = await RetrievalReport.LoadAsync(path, ct).ConfigureAwait(false);
        var run = report.GetRun(hash < 0 ? report.Baseline : reference[(hash + 1)..]);
        return ($"{Path.GetFileName(path)}#{run.Name} ({report.Split})", run);
    }

    private static void WriteSummary(RetrievalReport report, TextWriter output)
    {
        output.WriteLine(Invariant($"Split {report.Split}: {report.Dataset.Answerable} answerable questions, languages {string.Join(" ", report.Languages)}; mean [95% CI]"));
        output.WriteLine();
        output.WriteLine("| Run | " + string.Join(" | ", RetrievalReportWriter.Headline) + " | tokens@10 |");
        output.WriteLine("|---|" + string.Concat(RetrievalReportWriter.Headline.Select(_ => "---|")) + "---:|");
        foreach (var run in report.Runs)
        {
            output.WriteLine(Invariant(
                $"| {run.Name} | {string.Join(" | ", RetrievalReportWriter.Headline.Select(m => RetrievalReportWriter.FormatEstimate(run.Summary[m])))} | {run.Summary[RetrievalMetrics.Tokens(10)].Mean:N0} |"));
        }

        output.WriteLine();
        foreach (var run in report.Runs)
        {
            var total = RetrievalEvaluator.Latency(run.Queries, null);
            var problems = run.Queries.Count(q => q.Problems is { Count: > 0 });
            output.WriteLine(Invariant(
                $"{run.Name}: query {RetrievalEvaluator.FormatMs(total.Median)} / {RetrievalEvaluator.FormatMs(total.P95)} ms (median / p95){(problems > 0 ? $", {problems} queries with problems" : "")}"));
        }
    }

    private static void WriteIndexStats(IndexStats s, TextWriter output) =>
        output.WriteLine(Invariant(
            $"{s.Chunker}: {s.Chunks:N0} index entries, {s.Passages:N0} distinct chunks, {s.Tokens:N0} tokens (per chunk {s.MinTokens} / {s.AverageTokens:0} / {s.MaxTokens}), {s.IndexedTokens:N0} tokens indexed, chunking {s.ChunkSeconds:0.00} s, embedding {s.EmbedSeconds:0.00} s{(s.EmbeddingModel is null ? "" : $" ({s.EmbeddingProfile}, {s.EmbeddingModel})")}"));

    private static void WriteUsage(IReadOnlyList<UsageLine> usage, TextWriter output)
    {
        foreach (var u in usage)
        {
            output.WriteLine(Invariant(
                $"Usage {u.Profile} ({u.Model}) {u.Operation}: {u.Items:N0} items, {u.CachedItems:N0} from cache, {u.Requests} requests, {u.InputTokens:N0} input tokens ({u.CachedInputTokens:N0} cached by the provider), {u.OutputTokens:N0} output tokens, {AiUsageLedger.FormatCost(u.CostUsd)}, {u.Seconds:0.0} s"));
        }
    }

    internal static IReadOnlyList<UsageLine> Usage(IEnumerable<AiUsageEntry> entries) =>
    [
        .. entries
            .GroupBy(e => (e.Profile, e.Model, e.Operation))
            .Select(g => new UsageLine(
                g.Key.Profile,
                g.Key.Model,
                g.Key.Operation.ToString().ToLowerInvariant(),
                g.Sum(e => e.Items),
                g.Sum(e => e.CachedItems),
                g.Sum(e => e.Requests),
                g.Sum(e => e.InputTokens),
                g.Any(e => e.CostUsd is not null) ? g.Sum(e => e.CostUsd ?? 0) : null,
                Math.Round(g.Sum(e => e.Elapsed.TotalSeconds), 2),
                g.Sum(e => e.OutputTokens),
                g.Sum(e => e.CachedInputTokens))),
    ];

    /// <summary>Spec 07 §6: every run on the test split is logged, so that choosing parameters on test would show.</summary>
    internal static async Task LogTestRunAsync(string folder, string date, string commit, string experiment, string split, IEnumerable<string> runs, CancellationToken ct)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "test-runs.md");
        var builder = new StringBuilder();
        if (!File.Exists(path))
        {
            builder.Append("# Runs on the test split\n\nWritten by `lab eval retrieval` and `lab eval answers` for every run with `--split test` or `all` (spec 07 §6).\n\n");
            builder.Append("| Date | Commit | Experiment | Split | Runs |\n|---|---|---|---|---|\n");
        }

        builder.Append(Invariant($"| {date} | `{commit}` | {experiment} | {split} | {string.Join(", ", runs.Select(r => $"`{r}`"))} |\n"));
        await File.AppendAllTextAsync(path, builder.ToString(), new UTF8Encoding(false), ct).ConfigureAwait(false);
    }

    internal static async Task<BookCorpus> LoadCorpusAsync(string? books, CancellationToken ct) =>
        await BookCorpus.LoadAsync(books ?? RepositoryPaths.FindBooksDirectory(), ct).ConfigureAwait(false);

    /// <summary>The golden set and its evidence spans; an invalid set is refused (its quotes would not resolve).</summary>
    internal static async Task<(GoldenSet Set, EvidenceSpans Evidence)> LoadGoldenSetAsync(BookCorpus corpus, string? file, CancellationToken ct)
    {
        var path = file ?? Path.Combine(RepositoryPaths.FindRoot(), GoldenSet.DefaultRelativePath);
        var set = await GoldenSet.LoadAsync(path, ct).ConfigureAwait(false);
        var validation = GoldenSetValidator.Validate(set.Questions, corpus);
        if (!validation.IsValid)
        {
            throw new InvalidDataException($"The golden set has {validation.Errors.Count()} errors; run lab dataset validate.");
        }

        return (set, new EvidenceSpans(validation.Evidence));
    }

    /// <summary>The <c>**Version: v1**</c> line of the README next to the golden set, or <c>unknown</c>.</summary>
    internal static async Task<string> ReadDatasetVersionAsync(string goldenPath, CancellationToken ct)
    {
        var readme = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(goldenPath))!, "README.md");
        if (!File.Exists(readme))
        {
            return "unknown";
        }

        var match = VersionPattern().Match(await File.ReadAllTextAsync(readme, ct).ConfigureAwait(false));
        return match.Success ? match.Groups[1].Value : "unknown";
    }

    private static Estimate Round(Estimate e) => new(Math.Round(e.Mean, 4), Math.Round(e.Low, 4), Math.Round(e.High, 4), e.Count);

    internal static string Slug(string text) => SlugPattern().Replace(text.ToLowerInvariant(), "-").Trim('-');

    internal static async Task<int> RunAsync(TextWriter error, Func<Task<int>> action)
    {
        try
        {
            return await action().ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is InvalidDataException or ArgumentException or FileNotFoundException or DirectoryNotFoundException or CorpusFormatException)
        {
            await error.WriteLineAsync(ex.Message).ConfigureAwait(false);
            return 2;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Provider errors (HTTP, timeouts) and configuration errors of the AI section: one line, no stack trace.
            await error.WriteLineAsync($"{ex.GetType().Name}: {ex.Message}").ConfigureAwait(false);
            return 3;
        }
    }

    internal static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\*\*Version:\s*(v[0-9.]+)\*\*")]
    private static partial Regex VersionPattern();

    [GeneratedRegex(@"[^a-z0-9.]+")]
    private static partial Regex SlugPattern();
}
