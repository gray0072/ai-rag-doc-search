using System.Text.Json;
using DocSearch.AI.Caching;
using DocSearch.AI.Telemetry;
using DocSearch.AI.Usage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Chat;

public static class ChatResponseCache
{
    /// <summary>Set to <c>true</c> in <see cref="ChatResponse.AdditionalProperties"/> of a response that came from the cache.</summary>
    public const string CacheHitProperty = "docsearch.cache_hit";

    public static bool IsFromCache(this ChatResponse response) =>
        response.AdditionalProperties?.ContainsKey(CacheHitProperty) == true;
}

/// <summary>
/// Opt-in cache of chat responses (spec 02 §6): lets an evaluation re-score answers with a new judge, or re-run a report,
/// without generating them again. Only deterministic calls are cached: temperature 0. Calls with tools (the agent of
/// EXP-12) are cached too: the tool declarations and the tool mode are part of the key, and the tool results in the
/// history are, so a re-run that gets the same tool results replays the same agent. Streaming calls are not cached.
/// <para>
/// The key hashes the endpoint, the model, every message (so the rendered prompt and its version) and the options
/// (temperature, output limit, reasoning effort, response format, tools). It sits after the profile defaults, so it sees the
/// options that are really sent. Without <c>readCache</c> the cache is only written: a cold run for timing.
/// </para>
/// <para>
/// A cacheable call is a span <c>cache chat</c> (I19) with the tag <c>docsearch.ai.cache.hit</c>; on a miss the GenAI
/// span of the provider call is its child, so a trace shows which calls were paid for.
/// </para>
/// </summary>
internal sealed partial class ResponseCachingChatClient(
    IChatClient innerClient,
    SqliteAiCache cache,
    string profile,
    string endpoint,
    string model,
    AiUsageLedger ledger,
    ILogger logger,
    bool readCache = true) : DelegatingChatClient(innerClient)
{
    public override async Task<ChatResponse> GetResponseAsync(
        IEnumerable<ChatMessage> messages, ChatOptions? options = null, CancellationToken cancellationToken = default)
    {
        if (!IsCacheable(options))
        {
            return await base.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
        }

        using var activity = AiTelemetry.Source.StartActivity("cache chat");
        activity?.SetTag(AiTelemetry.ProfileTag, profile);
        activity?.SetTag("gen_ai.request.model", model);

        var list = messages as IReadOnlyList<ChatMessage> ?? [.. messages];
        var key = Key(endpoint, model, list, options);

        var found = readCache ? await cache.GetManyAsync(AiCacheKinds.Chat, [key], cancellationToken).ConfigureAwait(false) : new Dictionary<string, byte[]>();
        if (found.TryGetValue(key, out var bytes)
            && JsonSerializer.Deserialize<ChatResponse>(bytes, AIJsonUtilities.DefaultOptions) is { } cached)
        {
            activity?.SetTag(AiTelemetry.CacheHitTag, true);
            (cached.AdditionalProperties ??= [])[ChatResponseCache.CacheHitProperty] = true;
            ledger.Record(new AiUsageEntry(profile, model, AiOperation.Chat, 0, 1, 1, 0, 0, null, TimeSpan.Zero));
            LogHit(logger, profile);
            return cached;
        }

        activity?.SetTag(AiTelemetry.CacheHitTag, false);
        var response = await base.GetResponseAsync(list, options, cancellationToken).ConfigureAwait(false);
        var json = JsonSerializer.SerializeToUtf8Bytes(response, AIJsonUtilities.DefaultOptions);
        await cache.SetManyAsync(AiCacheKinds.Chat, model, [new(key, json)], cancellationToken).ConfigureAwait(false);
        return response;
    }

    /// <summary>Temperature 0, and every tool a declaration (a schema the key can hash).</summary>
    internal static bool IsCacheable(ChatOptions? options) =>
        options is { Temperature: 0 } && (options.Tools is null || options.Tools.All(t => t is AIFunctionDeclaration));

    /// <summary>
    /// The key. Tool fields are added only when there are tools, so the keys of calls without tools stay as they were
    /// (the cache of earlier iterations remains valid).
    /// </summary>
    internal static string Key(string endpoint, string model, IReadOnlyList<ChatMessage> messages, ChatOptions? options)
    {
        List<object?> parts =
        [
            endpoint,
            model,
            messages,
            options?.Temperature,
            options?.TopP,
            options?.MaxOutputTokens,
            options?.Reasoning?.Effort,
            options?.ResponseFormat,
            options?.StopSequences,
            options?.Seed,
        ];
        if (options?.Tools is { Count: > 0 } tools)
        {
            parts.Add(tools.OfType<AIFunctionDeclaration>().Select(t => new object[] { t.Name, t.Description, t.JsonSchema }).ToList());
            parts.Add(options.ToolMode switch
            {
                RequiredChatToolMode { RequiredFunctionName: { } name } => $"required:{name}",
                RequiredChatToolMode => "required",
                NoneChatToolMode => "none",
                _ => "auto",
            });
            parts.Add(options.AllowMultipleToolCalls);
        }

        return AIJsonUtilities.HashDataToString([.. parts], AIJsonUtilities.DefaultOptions);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "chat {Profile}: cache hit")]
    private static partial void LogHit(ILogger logger, string profile);
}
