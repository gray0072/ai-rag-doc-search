using System.Diagnostics.Metrics;
using DocSearch.AI.Usage;

namespace DocSearch.AI.Telemetry;

/// <summary>
/// Metrics of the AI calls from the usage ledger (meter <see cref="MeterName"/>, spec 13): calls that reached the provider,
/// items read from the AI cache, tokens and the estimated cost, each by profile, model and operation. The GenAI metrics of
/// the middleware count provider calls too, but have no cost and no cache hits.
/// </summary>
public sealed class AiMetrics
{
    /// <summary>The meter of the service's own metrics (the name ServiceDefaults listens to).</summary>
    public const string MeterName = "DocSearch";

    private readonly Counter<long> _calls;
    private readonly Counter<long> _cacheHits;
    private readonly Counter<long> _tokens;
    private readonly Counter<double> _cost;

    public AiMetrics(IMeterFactory meterFactory)
    {
        ArgumentNullException.ThrowIfNull(meterFactory);
        var meter = meterFactory.Create(MeterName);
        _calls = meter.CreateCounter<long>(
            "docsearch.ai.calls", unit: "{call}", description: "AI calls that reached the provider (chat, embedding batches, rerank).");
        _cacheHits = meter.CreateCounter<long>(
            "docsearch.ai.cache.hits", unit: "{item}", description: "Chat responses and embeddings read from the AI cache instead of the provider.");
        _tokens = meter.CreateCounter<long>(
            "docsearch.ai.tokens", unit: "{token}", description: "Tokens of the provider calls; direction input or output.");
        _cost = meter.CreateCounter<double>(
            "docsearch.ai.cost", unit: "USD", description: "Estimated cost of the provider calls (AI:Pricing); cache hits cost nothing.");
    }

    /// <summary>Records one ledger entry (a provider call, or the cache hits of a call).</summary>
    public void Record(AiUsageEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        var profile = new KeyValuePair<string, object?>("profile", entry.Profile);
        var model = new KeyValuePair<string, object?>("model", entry.Model);
        var operation = new KeyValuePair<string, object?>("operation", Operation(entry.Operation));

        if (entry.Requests > 0)
        {
            _calls.Add(entry.Requests, profile, model, operation);
        }

        if (entry.CachedItems > 0)
        {
            _cacheHits.Add(entry.CachedItems, profile, model, operation);
        }

        if (entry.InputTokens > 0)
        {
            _tokens.Add(entry.InputTokens, profile, model, operation, new("direction", "input"));
        }

        if (entry.OutputTokens > 0)
        {
            _tokens.Add(entry.OutputTokens, profile, model, operation, new("direction", "output"));
        }

        if (entry.CostUsd is { } cost && cost > 0)
        {
            _cost.Add((double)cost, profile, model, operation);
        }
    }

    /// <summary>The <c>operation</c> tag: <c>chat</c>, <c>embedding</c> or <c>rerank</c>.</summary>
    public static string Operation(AiOperation operation) => operation switch
    {
        AiOperation.Chat => "chat",
        AiOperation.Embedding => "embedding",
        AiOperation.Rerank => "rerank",
        _ => operation.ToString().ToLowerInvariant(),
    };
}
