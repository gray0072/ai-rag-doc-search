using DocSearch.AI.Providers;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Usage;

/// <summary>Records tokens, cost and latency of every embedding request that reached the provider (see <see cref="UsageTrackingChatClient"/>).</summary>
internal sealed partial class UsageTrackingEmbeddingGenerator(
    IEmbeddingGenerator<string, Embedding<float>> innerGenerator,
    string profile,
    string model,
    ModelPricing? pricing,
    AiUsageLedger ledger,
    TimeProvider timeProvider,
    ILogger logger) : DelegatingEmbeddingGenerator<string, Embedding<float>>(innerGenerator)
{
    public override async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var started = timeProvider.GetTimestamp();
        var embeddings = await base.GenerateAsync(values, options, cancellationToken).ConfigureAwait(false);
        var elapsed = timeProvider.GetElapsedTime(started);

        var input = embeddings.Usage?.InputTokenCount ?? 0;
        var cost = pricing?.Estimate(input, 0);
        ledger.Record(new AiUsageEntry(profile, model, AiOperation.Embedding, 1, embeddings.Count, 0, input, 0, cost, elapsed));
        UsageTrackingChatClient.TagSpan(profile, cost);
        var costText = AiUsageLedger.FormatCost(cost);
        LogUsage(logger, profile, model, embeddings.Count, input, costText, elapsed.TotalMilliseconds);

        return embeddings;
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "embed {Profile} ({Model}): {Count} texts sent, {InputTokens} input tokens, cost {Cost}, {ElapsedMs:0} ms")]
    private static partial void LogUsage(
        ILogger logger, string profile, string model, int count, long inputTokens, string cost, double elapsedMs);
}
