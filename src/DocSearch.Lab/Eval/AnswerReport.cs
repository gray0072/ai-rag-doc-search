using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.Core.Evaluation;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The JSON report of an answer evaluation (spec 07 §7, suite <c>answers</c>): header, judge, the effective
/// configuration of every run, cost, and every query with its answer, verdict and metrics, so answers can be compared
/// and re-labeled without new calls.
/// </summary>
public sealed record AnswerReport
{
    public required string Experiment { get; init; }

    public required string Label { get; init; }

    public required string Date { get; init; }

    public required string Commit { get; init; }

    public required DatasetInfo Dataset { get; init; }

    public required string Split { get; init; }

    public required IReadOnlyList<string> Languages { get; init; }

    /// <summary>Question types the run was limited to; null: all.</summary>
    public IReadOnlyList<string>? Types { get; init; }

    /// <summary>Books the run was limited to (<c>--book</c>); null: all.</summary>
    public IReadOnlyList<string>? Books { get; init; }

    public required string Tokenizer { get; init; }

    public required string Baseline { get; init; }

    /// <summary>The judge; null when the run was not judged.</summary>
    public JudgeInfo? Judge { get; init; }

    /// <summary>Queries answered at a time.</summary>
    public int Parallel { get; init; }

    /// <summary>Answer and retrieval calls skipped the cache read: the latencies are real calls.</summary>
    public bool ColdQueries { get; init; }

    public required IReadOnlyList<AnswerRun> Runs { get; init; }

    public AnswerRun GetRun(string name) =>
        Runs.FirstOrDefault(r => r.Name == name)
        ?? throw new ArgumentException($"No run '{name}' in the report; runs: {string.Join(", ", Runs.Select(r => r.Name))}.");

    public static async Task<AnswerReport> LoadAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<AnswerReport>(stream, RetrievalReport.JsonOptions, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException($"{path}: empty report.");
    }
}

public sealed record JudgeInfo(string Profile, string Model, string Prompts);

/// <summary>One configuration of an answer report.</summary>
public sealed record AnswerRun
{
    public required string Name { get; init; }

    public required JsonObject Config { get; init; }

    public required string AnswerProfile { get; init; }

    public required string AnswerModel { get; init; }

    public required string Prompt { get; init; }

    /// <summary>Every metric over all languages: mean and 95% CI over questions.</summary>
    public required IReadOnlyDictionary<string, Estimate> Summary { get; init; }

    /// <summary>Provider tokens of the answer calls, all queries.</summary>
    public long AnswerInputTokens { get; init; }

    public long AnswerOutputTokens { get; init; }

    /// <summary>USD of the answer calls of all queries at the configured price (cache hits included: the cost of the configuration); null for a local model.</summary>
    public decimal? AnswerUsd { get; init; }

    /// <summary>The part of <see cref="AnswerInputTokens"/> the provider read from its prompt cache when the answers were made.</summary>
    public long AnswerCachedInputTokens { get; init; }

    /// <summary>USD of the answer calls with the provider's prompt cache as it was hit when the answers were made (cached input at its lower price).</summary>
    public decimal? AnswerUsdWithProviderCache { get; init; }

    /// <summary>AI usage of the run as it happened (cache hits cost nothing): retrieval, answers, judge.</summary>
    public required IReadOnlyList<UsageLine> Usage { get; init; }

    /// <summary>Wall time of all queries of the run, judge included.</summary>
    public required double Seconds { get; init; }

    public required IReadOnlyList<AnswerOutcome> Queries { get; init; }

    /// <summary>The service the run answered through (<c>--api</c>, run <c>&lt;name&gt;@api</c>); null: in memory.</summary>
    public ApiAnswerRun? Api { get; init; }

    public string Method => Config["answer"]?["method"]?.GetValue<string>() ?? "?";

    public int? Budget => Config["answer"]?["contextBudget"]?.GetValue<int>();

    public string? Order => Config["answer"]?["order"]?.GetValue<string>();

    public string? Scope => Config["answer"]?["scope"]?.GetValue<string>();
}
