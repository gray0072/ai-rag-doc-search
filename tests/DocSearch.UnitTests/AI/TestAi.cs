using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.AI.Usage;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocSearch.UnitTests.AI;

/// <summary>A configuration with one fake local provider and a fake cloud provider, as appsettings.json would bind it.</summary>
internal static class TestAi
{
    public static AiOptions Options(int dimensions = 8) => new()
    {
        DefaultChatProfile = "chat",
        DefaultEmbeddingProfile = "embed",
        Providers =
        {
            ["local"] = new ProviderOptions { Endpoint = "http://fake/v1", MaxRetries = 2, RetryDelayMs = 1, TimeoutSeconds = 5 },
            ["cloud"] = new ProviderOptions { Endpoint = "https://cloud.fake/api/v1", RequiresApiKey = true, RetryDelayMs = 1 },
        },
        ChatProfiles =
        {
            ["chat"] = new ChatProfileOptions { Provider = "local", Model = "fake-chat", Temperature = 0, CacheResponses = true },
            ["cloud-chat"] = new ChatProfileOptions { Provider = "cloud", Model = "vendor/chat" },
        },
        EmbeddingProfiles =
        {
            ["embed"] = new EmbeddingProfileOptions
            {
                Provider = "local", Model = "fake-embed", Dimensions = dimensions, QueryPrefix = "query: ", DocumentPrefix = "passage: ", BatchSize = 2,
            },
        },
        RerankProfiles =
        {
            ["rerank"] = new RerankProfileOptions { Provider = "local", Model = "fake-rerank", BatchSize = 3 },
        },
        Pricing = { ["fake-chat"] = new ModelPricing { InputPerMTokUsd = 1, OutputPerMTokUsd = 2 } },
    };

    public static AiProviders Providers(FakeOpenAIProvider fake, SqliteAiCache cache, AiOptions? options = null) =>
        new(options ?? Options(fake.Dimensions), cache, new AiUsageLedger(), NullLoggerFactory.Instance, TimeProvider.System, fake.CreateHandler);
}
