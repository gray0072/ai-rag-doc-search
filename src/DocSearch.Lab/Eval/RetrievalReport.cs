using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using DocSearch.Core.Evaluation;
using DocSearch.Lab.Pipeline;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The JSON report of a retrieval evaluation (spec 07 §7): header, the effective configuration of every run, the cost
/// of each index, and every query with its metrics, so that <c>lab eval diff</c> can compare runs of different reports.
/// </summary>
public sealed record RetrievalReport
{
    public required string Experiment { get; init; }

    public required string Label { get; init; }

    public required string Date { get; init; }

    public required string Commit { get; init; }

    public required DatasetInfo Dataset { get; init; }

    public required string Split { get; init; }

    public required IReadOnlyList<string> Languages { get; init; }

    public required string Tokenizer { get; init; }

    /// <summary>The run the others are compared with.</summary>
    public required string Baseline { get; init; }

    /// <summary>Query-time model calls skipped the cache read (<c>--cold</c>): the latencies are real calls.</summary>
    public bool ColdQueries { get; init; }

    /// <summary>How chunks were matched to evidence: <c>span</c> or <c>chapter</c> (EXP-11).</summary>
    public string Match { get; init; } = EvidenceMatching.Span;

    /// <summary>The books whose questions were evaluated (<c>--book</c>); null: all.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyList<string>? Books { get; init; }

    public required IReadOnlyList<RunResult> Runs { get; init; }

    /// <summary>Compact: a report holds every query of every run; the Markdown file is the readable view.</summary>
    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals,
    };

    public RunResult GetRun(string name) =>
        Runs.FirstOrDefault(r => r.Name == name)
        ?? throw new ArgumentException($"No run '{name}' in the report; runs: {string.Join(", ", Runs.Select(r => r.Name))}.");

    public static async Task<RetrievalReport> LoadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<RetrievalReport>(stream, JsonOptions, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException($"{path}: empty report.");
    }
}

/// <summary>The golden set a report used: version from the dataset README, hash of the file.</summary>
public sealed record DatasetInfo(string Version, string Hash, int Questions, int Answerable, int Queries);

/// <summary>One configuration of a report.</summary>
public sealed record RunResult
{
    public required string Name { get; init; }

    public required JsonObject Config { get; init; }

    public required IndexStats Index { get; init; }

    public required IReadOnlyList<UsageLine> Usage { get; init; }

    /// <summary>Wall time of all queries of the run.</summary>
    public required double QuerySeconds { get; init; }

    /// <summary>Every metric over all languages: mean and 95% CI over questions.</summary>
    public required IReadOnlyDictionary<string, Estimate> Summary { get; init; }

    public required IReadOnlyList<QueryOutcome> Queries { get; init; }

    /// <summary>The service the run searched through (<c>--api</c>, spec 09 §6); null: the in-memory index.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ApiRun? Api { get; init; }

    public string Mode => Config["retrieval"]?["mode"]?.GetValue<string>() ?? "?";

    /// <summary>Mode, fusion, query transformation, book filter and reranker in a few words: <c>hybrid rrf k60 w0.5 n50; query hyde deepseek-flash query-hyde.v1; books vote-5-0.6; rerank cross-encoder bge @20</c>.</summary>
    public string Pipeline
    {
        get
        {
            var r = Config["retrieval"];
            var parts = new List<string> { Mode };
            if (r?["fusion"] is JsonObject f)
            {
                parts[0] += FormattableString.Invariant(
                    $" {f["method"]} {(f["method"]?.GetValue<string>() == "rrf" ? $"k{f["k"]} " : "")}w{f["denseWeight"]} n{f["candidates"]}");
            }

            if (r?["bm25"] is JsonObject b && Mode is "bm25" or "hybrid")
            {
                parts[0] += FormattableString.Invariant($" (bm25 k1 {b["k1"]}, b {b["b"]})");
            }

            if (r?["query"] is JsonObject query)
            {
                var method = query["method"]?.GetValue<string>();
                parts.Add(FormattableString.Invariant(
                    $"query {method}{(method == "multi-query" ? $" {query["count"]}" : "")} {query["profile"]} {query["prompt"]}{(query["original"]?.GetValue<bool>() == true ? " +original" : "")}"));
            }

            if (r?["editionLanguages"] is JsonValue languages)
            {
                parts.Add($"editions {languages}");
            }

            if (r?["books"] is JsonObject books)
            {
                var filter = books["filter"]?.GetValue<string>();
                parts.Add(filter switch
                {
                    "vote" => FormattableString.Invariant($"books vote {books["votes"]} @{books["share"]}"),
                    "router" => $"books router {books["profile"]} {books["prompt"]}",
                    _ => $"books {filter}",
                });
            }

            if (r?["rerank"] is JsonObject rerank)
            {
                parts.Add(FormattableString.Invariant($"rerank {rerank["method"]} {rerank["profile"]} @{rerank["depth"]}{(rerank["prompt"] is { } p ? $" {p}" : "")}"));
            }

            return string.Join("; ", parts);
        }
    }
}

/// <summary>AI usage of a run: embedding the chunks and the queries.</summary>
public sealed record UsageLine(
    string Profile, string Model, string Operation, int Items, int CachedItems, int Requests, long InputTokens, decimal? CostUsd, double Seconds, long OutputTokens = 0,
    long CachedInputTokens = 0);
