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

    public string Mode => Config["retrieval"]?["mode"]?.GetValue<string>() ?? "?";
}

/// <summary>AI usage of a run: embedding the chunks and the queries.</summary>
public sealed record UsageLine(string Profile, string Model, string Operation, int Items, int CachedItems, int Requests, long InputTokens, decimal? CostUsd, double Seconds);
