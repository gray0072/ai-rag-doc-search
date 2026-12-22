using System.ClientModel;
using System.ClientModel.Primitives;
using DocSearch.AI.Caching;
using DocSearch.AI.Chat;
using DocSearch.AI.Embeddings;
using DocSearch.AI.Rerank;
using DocSearch.AI.Telemetry;
using DocSearch.AI.Usage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using OpenAI;

namespace DocSearch.AI.Providers;

/// <summary>
/// Builds chat clients and embedders from named profiles. This is the only place that knows the provider SDK: the
/// OpenAI .NET client pointed at the provider endpoint, which works for LM Studio, OpenRouter and llama.cpp server
/// (ADR-0001). Callers get <see cref="IChatClient"/> and <see cref="TextEmbedder"/> and never see SDK types.
/// <para>
/// Chat pipeline, outermost first: profile defaults (temperature, output limit, reasoning effort) → response cache
/// (opt-in, temperature 0) → OpenTelemetry GenAI span (service only, <see cref="Telemetry"/>) → usage and cost →
/// provider → HTTP client of the profile (attempt timeout, retries).
/// Embedding pipeline: cache and batching → OpenTelemetry GenAI span (service only) → usage and cost → provider → HTTP
/// client.
/// </para>
/// <para>
/// The GenAI middleware sits inside the cache (I19, spec 13): a cache hit makes no GenAI span and no GenAI metric, so
/// these count only calls that reached the provider; the cache writes its own span. It sits after the cache key, so it
/// never changes what is cached.
/// </para>
/// </summary>
public sealed class AiProviders : IDisposable
{
    /// <summary>The SDK's own network timeout is a backstop for reading a body; the handler's attempt timeout fires first.</summary>
    private static readonly TimeSpan SdkTimeoutMargin = TimeSpan.FromSeconds(10);

    private readonly SqliteAiCache _cache;
    private readonly ILoggerFactory _loggerFactory;
    private readonly TimeProvider _timeProvider;
    private readonly Func<HttpMessageHandler>? _transport;
    // Clients are created from concurrent requests in the service (AnswerService builds its answerers at first use).
    private readonly Lock _httpClientsLock = new();
    private readonly List<HttpClient> _httpClients = [];

    /// <summary>
    /// Validates the options; <c>transport</c> creates the innermost HTTP handler of each client (null: the network; tests
    /// pass a fake provider). In offline mode (<see cref="AiOptions.Offline"/>) the transport is
    /// <see cref="OfflineHandler"/> instead: no request leaves the process.
    /// </summary>
    public AiProviders(
        AiOptions options,
        SqliteAiCache cache,
        AiUsageLedger ledger,
        ILoggerFactory loggerFactory,
        TimeProvider? timeProvider = null,
        Func<HttpMessageHandler>? transport = null)
    {
        var errors = AiOptionsValidator.Validate(options);
        if (errors.Count > 0)
        {
            throw new InvalidOperationException("Invalid AI configuration:" + Environment.NewLine + string.Join(Environment.NewLine, errors));
        }

        Options = options;
        Ledger = ledger;
        _cache = cache;
        _loggerFactory = loggerFactory;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _transport = options.Offline ? () => new OfflineHandler(CacheMisses) : transport;
    }

    public AiOptions Options { get; }

    public AiUsageLedger Ledger { get; }

    /// <summary>The requests offline mode refused (empty when not offline).</summary>
    public AiCacheMisses CacheMisses { get; } = new();
    /// <summary>Whether the clients get the OpenTelemetry GenAI middleware and record content in it (I19); the lab leaves it off.</summary>
    public AiTelemetryOptions Telemetry { get; init; } = AiTelemetryOptions.Off;

    /// <summary>
    /// A chat client of a profile (the default chat profile when null). <c>cacheResponses</c> overrides the profile's
    /// <see cref="ChatProfileOptions.CacheResponses"/>; with <paramref name="readCache"/> false a cached response is
    /// not read (but a new one is written): a cold run for timing.
    /// </summary>
    public IChatClient CreateChatClient(string? profileName = null, bool? cacheResponses = null, bool readCache = true)
    {
        profileName = AiOptions.CanonicalName(Options.ChatProfiles, profileName ?? Options.DefaultChatProfile);
        var profile = Options.GetChatProfile(profileName);
        var (providerName, provider) = GetProvider(profile);
        var endpoint = NormalizeEndpoint(provider.Endpoint);

        IChatClient providerClient = CreateOpenAIClient(providerName, provider, profile)
            .GetChatClient(profile.Model).AsIChatClient();

        var builder = new ChatClientBuilder(providerClient)
            .ConfigureOptions(chatOptions =>
            {
                chatOptions.ModelId ??= profile.Model;
                chatOptions.Temperature ??= profile.Temperature;
                chatOptions.MaxOutputTokens ??= profile.MaxOutputTokens;
                if (profile.ReasoningEffort is { } effort)
                {
                    chatOptions.Reasoning ??= new ReasoningOptions { Effort = effort };
                }
            });

        if (cacheResponses ?? profile.CacheResponses)
        {
            // Extra body fields change the output: they are part of the key (profiles without them keep their old keys).
            var keyEndpoint = profile.ExtraBody.Count == 0 ? endpoint : $"{endpoint} {JsonBodyPatchHandler.Describe(profile.ExtraBody)}";
            builder.Use(inner => new ResponseCachingChatClient(
                inner, _cache, profileName, keyEndpoint, profile.Model, Ledger, _loggerFactory.CreateLogger<ResponseCachingChatClient>(), readCache));
        }

        if (Telemetry.Enabled)
        {
            builder.UseOpenTelemetry(sourceName: AiTelemetry.SourceName, configure: otel => otel.EnableSensitiveData = Telemetry.CaptureContent);
        }

        return builder
            .Use(inner => new UsageTrackingChatClient(
                inner, profileName, profile.Model, Options.FindPricing(profile.Model), Ledger, _timeProvider,
                _loggerFactory.CreateLogger<UsageTrackingChatClient>()))
            .Build();
    }

    /// <summary>
    /// An embedder of a profile (the default embedding profile when null). With <paramref name="readCache"/> false every
    /// text is sent to the model and the cache is overwritten: a cold run for timing.
    /// </summary>
    public TextEmbedder CreateEmbedder(string? profileName = null, bool readCache = true)
    {
        profileName = AiOptions.CanonicalName(Options.EmbeddingProfiles, profileName ?? Options.DefaultEmbeddingProfile);
        var profile = Options.GetEmbeddingProfile(profileName);
        var (providerName, provider) = GetProvider(profile);

        var providerGenerator = CreateOpenAIClient(providerName, provider, profile)
            .GetEmbeddingClient(profile.Model)
            .AsIEmbeddingGenerator(profile.RequestDimensions ? profile.Dimensions : null);

        var builder = new EmbeddingGeneratorBuilder<string, Embedding<float>>(providerGenerator)
            .Use(inner => new CachingEmbeddingGenerator(
                inner, _cache, profileName, NormalizeEndpoint(provider.Endpoint), profile.Model, profile.Dimensions, profile.BatchSize, Ledger,
                _loggerFactory.CreateLogger<CachingEmbeddingGenerator>(), readCache));
        if (Telemetry.Enabled)
        {
            builder.UseOpenTelemetry(sourceName: AiTelemetry.SourceName, configure: otel => otel.EnableSensitiveData = Telemetry.CaptureContent);
        }

        var generator = builder
            .Use(inner => new UsageTrackingEmbeddingGenerator(
                inner, profileName, profile.Model, Options.FindPricing(profile.Model), Ledger, _timeProvider,
                _loggerFactory.CreateLogger<UsageTrackingEmbeddingGenerator>()))
            .Build();

        return new TextEmbedder(profileName, profile, generator);
    }

    /// <summary>
    /// A cross-encoder of a rerank profile (<c>AI:RerankProfiles</c>). With <paramref name="readCache"/> false every pair
    /// is sent to the model (and the cache overwritten): a cold run for timing.
    /// </summary>
    public RerankClient CreateReranker(string profileName, bool readCache = true)
    {
        profileName = AiOptions.CanonicalName(Options.RerankProfiles, profileName);
        var profile = Options.GetRerankProfile(profileName);
        var (providerName, provider) = GetProvider(profile);
        var http = CreateHttpClient(providerName, provider, TimeSpan.FromSeconds(profile.TimeoutSeconds ?? provider.TimeoutSeconds));
        return new RerankClient(
            profileName, profile, provider, http, _cache, Ledger, Options.FindPricing(profile.Model), _timeProvider,
            _loggerFactory.CreateLogger<RerankClient>(), readCache);
    }

    /// <summary>The models a provider offers, from each of its <see cref="ProviderOptions.ModelsPaths"/> (no retries of a refused connection: the caller only asks whether it is up).</summary>
    public async Task<IReadOnlyList<ProviderModel>> ListModelsAsync(string providerName, CancellationToken cancellationToken)
    {
        providerName = AiOptions.CanonicalName(Options.Providers, providerName);
        var provider = Options.GetProvider(providerName);
        var http = CreateHttpClient(providerName, provider, TimeSpan.FromSeconds(provider.TimeoutSeconds));

        var models = new List<ProviderModel>();
        foreach (var path in provider.EffectiveModelsPaths)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(NormalizeEndpoint(provider.Endpoint) + path));
            if (!string.IsNullOrWhiteSpace(provider.ApiKey))
            {
                request.Headers.Authorization = new("Bearer", provider.ApiKey);
            }

            using var response = await http.SendAsync(request, cancellationToken).ConfigureAwait(false);
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"GET {request.RequestUri} returned {(int)response.StatusCode}: {Truncate(body, 300)}", null, response.StatusCode);
            }

            models.AddRange(ProviderModel.ParseList(body, path));
        }

        return models;
    }

    public void Dispose()
    {
        lock (_httpClientsLock)
        {
            foreach (var client in _httpClients)
            {
                client.Dispose();
            }

            _httpClients.Clear();
        }
    }

    private (string Name, ProviderOptions Options) GetProvider(ModelProfileOptions profile)
    {
        var name = AiOptions.CanonicalName(Options.Providers, profile.Provider);
        var provider = Options.GetProvider(name);
        if (!Options.Offline)
        {
            // Offline, no request leaves the process: a key is not needed (CI has none).
            AiOptionsValidator.CheckApiKey(name, provider);
        }

        return (name, provider);
    }

    private OpenAIClient CreateOpenAIClient(string providerName, ProviderOptions provider, ModelProfileOptions profile)
    {
        var timeout = TimeSpan.FromSeconds(profile.TimeoutSeconds ?? provider.TimeoutSeconds);
        var clientOptions = new OpenAIClientOptions
        {
            Endpoint = new Uri(NormalizeEndpoint(provider.Endpoint)),
            Transport = new HttpClientPipelineTransport(CreateHttpClient(providerName, provider, timeout, (profile as ChatProfileOptions)?.ExtraBody)),
            // Retries are in TransientRetryHandler, which knows which failures are safe to retry.
            RetryPolicy = new ClientRetryPolicy(0),
            NetworkTimeout = timeout + SdkTimeoutMargin,
        };

        return new OpenAIClient(new ApiKeyCredential(string.IsNullOrWhiteSpace(provider.ApiKey) ? "unused" : provider.ApiKey), clientOptions);
    }

    private HttpClient CreateHttpClient(string providerName, ProviderOptions provider, TimeSpan timeout, IReadOnlyDictionary<string, string>? extraBody = null)
    {
        HttpMessageHandler handler = new TransientRetryHandler(provider, providerName, timeout, _timeProvider, _loggerFactory.CreateLogger<TransientRetryHandler>())
        {
            InnerHandler = _transport?.Invoke() ?? new SocketsHttpHandler
            {
                // A local server needs no proxy, and looking one up (WPAD) cost ~2 s per process on the owner's laptop.
                // "localhost" costs another ~2 s (IPv6 is tried first; LM Studio listens on IPv4): use 127.0.0.1.
                UseProxy = !new Uri(provider.Endpoint).IsLoopback,
            },
        };
        if (extraBody is { Count: > 0 })
        {
            handler = new JsonBodyPatchHandler(extraBody) { InnerHandler = handler };
        }

        var client = new HttpClient(handler, disposeHandler: true) { Timeout = Timeout.InfiniteTimeSpan };
        lock (_httpClientsLock)
        {
            _httpClients.Add(client);
        }

        return client;
    }

    private static string NormalizeEndpoint(string endpoint) => endpoint.TrimEnd('/');

    private static string Truncate(string text, int length) => text.Length <= length ? text : text[..length] + "…";
}
