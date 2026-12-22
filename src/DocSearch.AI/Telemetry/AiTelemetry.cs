using System.Diagnostics;

namespace DocSearch.AI.Telemetry;

/// <summary>
/// Telemetry of the AI calls (I19, spec 13). The OpenTelemetry middleware of Microsoft.Extensions.AI writes the GenAI
/// spans (<c>chat {model}</c>, <c>embeddings {model}</c>, semantic conventions v1.41) and the GenAI metrics
/// (<c>gen_ai.client.token.usage</c>, <c>gen_ai.client.operation.duration</c>) under <see cref="SourceName"/>; the cache
/// writes its own <c>cache chat</c> / <c>cache embeddings</c> spans under the same source. The middleware sits inside the
/// cache, so a GenAI span and its metrics mean a call that reached the provider, and a cache hit is only a cache span.
/// </summary>
public static class AiTelemetry
{
    /// <summary>Activity source and meter of the GenAI middleware and of the cache spans.</summary>
    public const string SourceName = "DocSearch.AI";

    /// <summary>Profile of the call (span tag; also a tag of the <c>docsearch.ai.*</c> metrics).</summary>
    public const string ProfileTag = "docsearch.ai.profile";

    /// <summary>Estimated cost in USD of a provider call (a tag of its GenAI span), priced with <c>AI:Pricing</c>.</summary>
    public const string CostTag = "docsearch.ai.cost_usd";

    /// <summary>A chat cache span: whether the response came from the cache.</summary>
    public const string CacheHitTag = "docsearch.ai.cache.hit";

    /// <summary>An embedding cache span: texts found in the cache.</summary>
    public const string CacheHitsTag = "docsearch.ai.cache.hits";

    /// <summary>An embedding cache span: distinct texts sent to the provider.</summary>
    public const string CacheMissesTag = "docsearch.ai.cache.misses";

    internal static readonly ActivitySource Source = new(SourceName);
}

/// <summary>
/// How the providers report telemetry. <see cref="Off"/> (the lab): no OpenTelemetry middleware in the clients, so the
/// lab's calls are exactly those of the research. The service turns it on.
/// </summary>
/// <param name="Enabled">Add the GenAI middleware to every chat client and embedder.</param>
/// <param name="CaptureContent">
/// The GenAI spans carry the messages, tool arguments and results, and the responses (<c>EnableSensitiveData</c>):
/// questions and book text. Off by default; the service allows it only in Development (spec 13).
/// </param>
public sealed record AiTelemetryOptions(bool Enabled, bool CaptureContent = false)
{
    public static AiTelemetryOptions Off { get; } = new(false);
}
