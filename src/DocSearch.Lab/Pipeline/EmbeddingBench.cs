using System.CommandLine;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// <c>lab index bench</c> (EXP-04 cost side): for each embedding profile, a cold build of the configuration's chunks
/// and the latency of single golden questions embedded one by one. The cache is not read, only written, so the numbers
/// are model time (plus HTTP), and an evaluation afterwards is warm. Prints a Markdown table.
/// </summary>
public static class EmbeddingBench
{
    public static Command CreateCommand(Option<string?> books, LabAiFactory ai, TextWriter output, TextWriter error, TimeProvider timeProvider)
    {
        var config = new Option<string>("--config", "-c") { Description = "Configuration whose editions and chunking are embedded.", Required = true };
        var profiles = new Option<string[]>("--profile", "-p") { Description = "Embedding profiles (repeatable). Default: index.embedding of the configuration.", Arity = ArgumentArity.ZeroOrMore };
        var split = new Option<string>("--split", "-s") { Description = "Questions of this split are the queries: dev, test or all.", DefaultValueFactory = _ => Splits.Dev };
        split.AcceptOnlyFromAmong(Splits.Dev, Splits.Test, "all");
        var count = new Option<int?>("--queries", "-n") { Description = "Queries to time (questions × en/ru/sv, in order). Default: all of the split." };
        var file = new Option<string?>("--file", "-f") { Description = $"Golden set file. Default: {GoldenSet.DefaultRelativePath} of the repository." };
        var bench = new Command("bench", "Cold index build time and query latency per embedding profile (the cache is written, not read).")
        {
            config, profiles, split, count, file,
        };
        bench.SetAction((r, ct) => EvalCommands.RunAsync(error, async () =>
        {
            var pipeline = PipelineConfigLoader.Load(r.GetValue(config)!);
            if (ChunkingStrategies.NeedsEmbeddings(pipeline.Index.Chunking))
            {
                throw new ArgumentException("The bench needs a chunking strategy that needs no model.");
            }

            var corpus = await EvalCommands.LoadCorpusAsync(r.GetValue(books), ct).ConfigureAwait(false);
            var (set, _) = await EvalCommands.LoadGoldenSetAsync(corpus, r.GetValue(file), ct).ConfigureAwait(false);
            var splitName = r.GetValue(split)!;
            var queries = set.Questions
                .Where(q => splitName == "all" || q.Split == splitName)
                .SelectMany(q => QuestionText.Languages.Select(l => q.Question.Get(l)))
                .Take(r.GetValue(count) ?? int.MaxValue)
                .ToList();
            var names = r.GetValue(profiles) is { Length: > 0 } p ? p : [pipeline.Index.Embedding ?? throw new ArgumentException("No profile given and no index.embedding.")];

            var chunker = PipelineFactory.CreateChunker(pipeline.Index.Chunking);
            var chunks = pipeline.Editions
                .Select(id => corpus.FindEdition(id) ?? throw new ArgumentException($"No edition '{id}' in the corpus."))
                .SelectMany(chunker.Split)
                .Select(c => c.IndexText)
                .ToList();

            using var session = ai(error);
            output.WriteLine(EvalCommands.Invariant(
                $"Configuration `{pipeline.Name}` ({chunker.Name}, {string.Join(", ", pipeline.Editions)}): {chunks.Count:N0} chunks; {queries.Count} queries of the {splitName} split, embedded one by one; prefixes {(pipeline.Index.Prefixes ? "on" : "off")}."));
            output.WriteLine();
            output.WriteLine("| Profile | Model | Provider | Dim | Tokens (o200k) | First call | Build | Chunks/s | Query median / p95 | Provider tokens | Build USD |");
            output.WriteLine("|---|---|---|---:|---:|---:|---:|---:|---|---:|---:|");
            foreach (var name in names)
            {
                var embedder = IndexEmbedder.Create(pipeline with { Index = pipeline.Index with { Embedding = name, Dimensions = null } }, session, readCache: false).Embedder;
                var tokens = chunks.Sum(c => O200kTokenCounter.Instance.CountTokens(embedder.FormatDocument(c)));

                // The first call loads a local model (LM Studio loads on demand); it is timed apart from the build.
                var started = timeProvider.GetTimestamp();
                await embedder.EmbedQueryAsync("warm-up", ct).ConfigureAwait(false);
                var first = timeProvider.GetElapsedTime(started);

                var mark = session.Ledger.Entries.Count;
                started = timeProvider.GetTimestamp();
                await embedder.EmbedDocumentsAsync(chunks, ct).ConfigureAwait(false);
                var build = timeProvider.GetElapsedTime(started);
                var buildUsage = session.Ledger.Entries.Skip(mark).ToList();

                var latencies = new List<double>(queries.Count);
                foreach (var query in queries)
                {
                    started = timeProvider.GetTimestamp();
                    await embedder.EmbedQueryAsync(query, ct).ConfigureAwait(false);
                    latencies.Add(timeProvider.GetElapsedTime(started).TotalMilliseconds);
                }

                latencies.Sort();
                var cost = buildUsage.Any(e => e.CostUsd is not null) ? buildUsage.Sum(e => e.CostUsd ?? 0) : (decimal?)null;
                var providerTokens = buildUsage.Sum(e => e.InputTokens);
                output.WriteLine(EvalCommands.Invariant(
                    $"| {embedder.Profile} | `{embedder.Model}` | {embedder.Options.Provider} | {embedder.Dimensions} | {tokens:N0} | {first.TotalSeconds:0.0} s | {build.TotalSeconds:0.0} s | {chunks.Count / build.TotalSeconds:0} | {Percentile(latencies, 0.5):0} / {Percentile(latencies, 0.95):0} ms | {(providerTokens > 0 ? providerTokens.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : "—")} | {(cost is { } c ? c.ToString("0.0000", System.Globalization.CultureInfo.InvariantCulture) : "local")} |"));
            }

            return 0;
        }));
        return bench;
    }

    private static double Percentile(List<double> sorted, double p)
    {
        if (sorted.Count == 0)
        {
            return 0;
        }

        var position = p * (sorted.Count - 1);
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
    }
}
