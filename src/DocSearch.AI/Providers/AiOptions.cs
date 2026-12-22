using Microsoft.Extensions.AI;

namespace DocSearch.AI.Providers;

/// <summary>
/// The <c>AI</c> configuration section (spec 02 §4). A <b>provider</b> is an OpenAI-compatible endpoint with its key and
/// retry settings (LM Studio, OpenRouter); a <b>profile</b> is one model on a provider with its parameters. Experiments
/// name profiles (<c>"embedding": "embeddinggemma"</c>), so switching a model is a configuration change only.
/// Unlike FilmSearch, the key lives on the provider, not on each profile: the lab has many profiles per provider.
/// </summary>
public sealed class AiOptions
{
    public const string SectionName = "AI";

    /// <summary>SQLite file of the embedding and chat cache, relative to the repository root (spec 02 §6).</summary>
    public string CachePath { get; set; } = ".cache/ai-cache.db";

    /// <summary>
    /// Offline mode (I20, ADR-0014): every answer must come from the cache. A request that would reach a provider fails
    /// with <see cref="Caching.AiCacheMissException"/> and is listed in <see cref="AiProviders.CacheMisses"/>; no API
    /// key is needed. The CI evaluation replays the golden set this way (<c>DOCSEARCH_AI__Offline=true</c>).
    /// </summary>
    public bool Offline { get; set; }

    /// <summary>Chat profile of the lab commands when <c>--profile</c> is not given.</summary>
    public string DefaultChatProfile { get; set; } = "";

    /// <summary>Embedding profile of the lab commands when <c>--profile</c> is not given.</summary>
    public string DefaultEmbeddingProfile { get; set; } = "";

    public Dictionary<string, ProviderOptions> Providers { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, ChatProfileOptions> ChatProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public Dictionary<string, EmbeddingProfileOptions> EmbeddingProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Rerankers over an HTTP <c>/rerank</c> endpoint (llama.cpp <c>llama-server --reranking</c>); used from I07.</summary>
    public Dictionary<string, RerankProfileOptions> RerankProfiles { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// USD per million tokens by model id. A model without an entry has no cost estimate (local models are free).
    /// Configuration keys cannot contain ':', so a model id such as <c>vendor/model:free</c> cannot be priced here.
    /// </summary>
    public Dictionary<string, ModelPricing> Pricing { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public ChatProfileOptions GetChatProfile(string name) => Get(ChatProfiles, name, "ChatProfiles");

    public EmbeddingProfileOptions GetEmbeddingProfile(string name) => Get(EmbeddingProfiles, name, "EmbeddingProfiles");

    public RerankProfileOptions GetRerankProfile(string name) => Get(RerankProfiles, name, "RerankProfiles");

    public ProviderOptions GetProvider(string name) => Get(Providers, name, "Providers");

    public ModelPricing? FindPricing(string model) => Pricing.GetValueOrDefault(model);

    /// <summary>The configured spelling of a profile name (lookups ignore case; caches and reports use one spelling).</summary>
    public static string CanonicalName<T>(Dictionary<string, T> profiles, string name) =>
        profiles.Keys.FirstOrDefault(k => string.Equals(k, name, StringComparison.OrdinalIgnoreCase)) ?? name;

    private static T Get<T>(Dictionary<string, T> profiles, string name, string section) =>
        profiles.TryGetValue(name, out var value)
            ? value
            : throw new InvalidOperationException(
                $"'{name}' is not configured in AI:{section}. Configured: {string.Join(", ", profiles.Keys)}.");
}

/// <summary>An OpenAI-compatible API: LM Studio, OpenRouter, llama.cpp server.</summary>
public sealed class ProviderOptions
{
    /// <summary>Base URL, e.g. <c>http://localhost:1234/v1</c>.</summary>
    public string Endpoint { get; set; } = "";

    /// <summary>API key. LM Studio accepts any value; cloud keys come from user secrets, never from files.</summary>
    public string? ApiKey { get; set; }

    /// <summary>Whether calls need <see cref="ApiKey"/> (cloud providers).</summary>
    public bool RequiresApiKey { get; set; }

    /// <summary>
    /// Paths of the model lists, appended to <see cref="Endpoint"/> (dot segments resolve). OpenRouter lists embedding
    /// models under <c>/embeddings/models</c>, not <c>/models</c>; LM Studio's own <c>/../api/v0/models</c> adds type,
    /// state, quantization and context length to the OpenAI-style list. Empty: <c>/models</c>. (Empty by default
    /// because the configuration binder appends to a list instead of replacing it.)
    /// </summary>
    public List<string> ModelsPaths { get; set; } = [];

    internal IReadOnlyList<string> EffectiveModelsPaths => ModelsPaths.Count > 0 ? ModelsPaths : ["/models"];

    /// <summary>Timeout of one attempt, until the response headers. Profiles may override it.</summary>
    public int TimeoutSeconds { get; set; } = 120;

    /// <summary>Retries of failures where the request did not reach the model: connection errors, 429, 502, 503, 504.</summary>
    public int MaxRetries { get; set; } = 3;

    /// <summary>Base delay of the exponential backoff (with jitter); a <c>Retry-After</c> header wins.</summary>
    public int RetryDelayMs { get; set; } = 1000;
}

/// <summary>One model on a provider.</summary>
public abstract class ModelProfileOptions
{
    /// <summary>Name of the provider in <c>AI:Providers</c>.</summary>
    public string Provider { get; set; } = "";

    /// <summary>Model id as the provider knows it (LM Studio model key, OpenRouter <c>vendor/model</c>).</summary>
    public string Model { get; set; } = "";

    /// <summary>Overrides the provider's attempt timeout (a large local chat model needs more).</summary>
    public int? TimeoutSeconds { get; set; }
}

public sealed class ChatProfileOptions : ModelProfileOptions
{
    /// <summary>Default temperature when a call does not set one. Research runs use 0.</summary>
    public float? Temperature { get; set; }

    /// <summary>Default output token limit when a call does not set one.</summary>
    public int? MaxOutputTokens { get; set; }

    /// <summary>
    /// Default reasoning effort (<c>reasoning_effort</c> on the wire). <c>None</c> turns thinking off for Gemma 4 / Qwen,
    /// which otherwise think before every answer. Null leaves the model default.
    /// </summary>
    public ReasoningEffort? ReasoningEffort { get; set; }

    /// <summary>
    /// Cache responses on disk (spec 02 §6). Only calls with temperature 0 are cached: at a higher temperature a
    /// second call is meant to give another answer.
    /// </summary>
    public bool CacheResponses { get; set; }

    /// <summary>Context window of the model, for budgets and long-context runs (I10). Informational.</summary>
    public int? ContextTokens { get; set; }

    /// <summary>
    /// Top-level fields added to every request body, values as JSON text: provider options the SDK does not know, e.g.
    /// <c>"reasoning": "{ \"effort\": \"none\" }"</c> for OpenRouter, which switches Claude's thinking off where
    /// <c>reasoning_effort</c> does not (I08). Part of the response cache key.
    /// </summary>
    public Dictionary<string, string> ExtraBody { get; set; } = [];
}

public sealed class EmbeddingProfileOptions : ModelProfileOptions
{
    /// <summary>Vector length the model returns; checked on every call.</summary>
    public int Dimensions { get; set; }

    /// <summary>
    /// Ask the provider for <see cref="Dimensions"/> (the <c>dimensions</c> request field) instead of the model's full
    /// length: Matryoshka truncation on the server (OpenAI text-embedding-3, Qwen3-Embedding on some providers).
    /// </summary>
    public bool RequestDimensions { get; set; }

    /// <summary>
    /// The model is trained with Matryoshka representation learning: the first n dimensions of a vector are a usable
    /// vector of their own once renormalized, so an index may keep fewer dimensions (<c>index.dimensions</c>).
    /// Models without it (BGE-M3, e5) lose most of their quality when cut; nomic v1.5 needs a layer norm before the cut,
    /// which an OpenAI-compatible endpoint does not do, so it is not marked either.
    /// </summary>
    public bool Matryoshka { get; set; }

    /// <summary>Text put before a search query. Many embedding models are trained with task prefixes.</summary>
    public string QueryPrefix { get; set; } = "";

    /// <summary>Text put before a document (a chunk) when it is embedded.</summary>
    public string DocumentPrefix { get; set; } = "";

    /// <summary>Most input tokens of the model (longer texts are cut or refused). Informational; chunkers check it.</summary>
    public int? MaxInputTokens { get; set; }

    /// <summary>Texts per request when many are embedded (index builds).</summary>
    public int BatchSize { get; set; } = 32;

    public string FormatQuery(string query) => QueryPrefix + query;

    public string FormatDocument(string document) => DocumentPrefix + document;
}

public sealed class RerankProfileOptions : ModelProfileOptions
{
    /// <summary>Path of the rerank endpoint relative to the provider endpoint (llama.cpp: <c>/rerank</c>).</summary>
    public string RerankPath { get; set; } = "/rerank";

    /// <summary>Documents per request; more are sent in several requests.</summary>
    public int BatchSize { get; set; } = 64;
}

/// <summary>USD per million tokens.</summary>
public sealed class ModelPricing
{
    public decimal InputPerMTokUsd { get; set; }

    public decimal OutputPerMTokUsd { get; set; }

    /// <summary>Price of input tokens read from the provider's prompt cache; null: the full input price.</summary>
    public decimal? CachedInputPerMTokUsd { get; set; }

    /// <param name="inputTokens">All input tokens, cached ones included.</param>
    /// <param name="outputTokens">Output tokens (reasoning included).</param>
    /// <param name="cachedInputTokens">The part of the input the provider read from its prompt cache.</param>
    public decimal Estimate(long inputTokens, long outputTokens, long cachedInputTokens = 0) =>
        (((inputTokens - cachedInputTokens) * InputPerMTokUsd)
            + (cachedInputTokens * (CachedInputPerMTokUsd ?? InputPerMTokUsd))
            + (outputTokens * OutputPerMTokUsd)) / 1_000_000m;
}
