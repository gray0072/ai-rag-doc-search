using System.Runtime.CompilerServices;
using DocSearch.AI.Providers;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Usage;

/// <summary>
/// Pipeline step next to the provider: records tokens, cost and latency of every chat call that reached the provider.
/// Cache hits never get here (the cache is outside), so they cost nothing in the ledger.
/// </summary>
internal sealed partial class UsageTrackingChatClient(
    IChatClient innerClient,
    string profile,
    string model,
    ModelPricing? pricing,
    AiUsageLedger ledger,
    TimeProvider timeProvider,
    ILogger logger) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        var started = timeProvider.GetTimestamp();
        var response = await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        Track(response.Usage, response.ModelId, timeProvider.GetElapsedTime(started));
        return response;
    }

    public override async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
        IEnumerable<ChatMessage> messages,
        ChatOptions? options = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        // Providers send usage in the last chunk (OpenAI: stream_options.include_usage) as UsageContent.
        var started = timeProvider.GetTimestamp();
        UsageDetails? usage = null;
        string? responseModel = null;

        await foreach (var update in base.GetStreamingResponseAsync(messages, options, cancellationToken).ConfigureAwait(false))
        {
            responseModel ??= update.ModelId;
            foreach (var content in update.Contents.OfType<UsageContent>())
            {
                (usage ??= new UsageDetails()).Add(content.Details);
            }

            yield return update;
        }

        Track(usage, responseModel, timeProvider.GetElapsedTime(started));
    }

    private void Track(UsageDetails? usage, string? responseModel, TimeSpan elapsed)
    {
        var input = usage?.InputTokenCount ?? 0;
        var output = usage?.OutputTokenCount ?? 0;
        var cached = Math.Min(input, usage?.CachedInputTokenCount ?? 0);
        var cost = pricing?.Estimate(input, output, cached);
        ledger.Record(new AiUsageEntry(profile, model, AiOperation.Chat, 1, 1, 0, input, output, cost, elapsed, cached));
        var costText = AiUsageLedger.FormatCost(cost);
        LogUsage(logger, profile, responseModel ?? model, input, cached, output, costText, elapsed.TotalMilliseconds);
    }

    [LoggerMessage(Level = LogLevel.Information,
        Message = "chat {Profile} ({Model}): {InputTokens} input tokens ({CachedInputTokens} cached by the provider), {OutputTokens} output tokens, cost {Cost}, {ElapsedMs:0} ms")]
    private static partial void LogUsage(
        ILogger logger, string profile, string model, long inputTokens, long cachedInputTokens, long outputTokens, string cost, double elapsedMs);
}
