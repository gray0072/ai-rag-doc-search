using System.Net;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using Microsoft.Extensions.AI;

namespace DocSearch.UnitTests.AI;

/// <summary>Retries of transient failures (NFR-3), configuration checks, model lists.</summary>
public sealed class ProviderTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.BadGateway)]
    public async Task A_transient_failure_is_retried(HttpStatusCode status)
    {
        var fake = new FakeOpenAIProvider();
        fake.Failures.Enqueue(status);
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);

        var vectors = await providers.CreateEmbedder().EmbedDocumentsAsync(["x"], Ct);

        vectors.Count.ShouldBe(1);
        fake.Count("/embeddings").ShouldBe(2);
    }

    [Fact]
    public async Task Clients_created_from_many_threads_are_all_disposed_with_the_providers()
    {
        // The service builds its answerers at first use, from concurrent requests: every client must be tracked.
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        var providers = TestAi.Providers(fake, cache);
        var clients = new IChatClient[64];
        Parallel.For(0, clients.Length, i => clients[i] = providers.CreateChatClient("chat", cacheResponses: false));

        providers.Dispose();

        foreach (var client in clients)
        {
            await Should.ThrowAsync<Exception>(() => client.GetResponseAsync("Hello?", cancellationToken: Ct));
        }

        fake.Count("/chat/completions").ShouldBe(0);
    }

    [Fact]
    public async Task An_internal_error_is_not_retried()
    {
        // A local model that failed or timed out may still be working; a second request would double the load.
        var fake = new FakeOpenAIProvider();
        fake.Failures.Enqueue(HttpStatusCode.InternalServerError);
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);

        await Should.ThrowAsync<Exception>(() => providers.CreateEmbedder().EmbedDocumentsAsync(["x"], Ct));

        fake.Count("/embeddings").ShouldBe(1);
    }

    [Fact]
    public async Task Retries_stop_after_MaxRetries()
    {
        var fake = new FakeOpenAIProvider();
        for (var i = 0; i < 5; i++)
        {
            fake.Failures.Enqueue(HttpStatusCode.ServiceUnavailable);
        }

        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);

        await Should.ThrowAsync<Exception>(() => providers.CreateEmbedder().EmbedDocumentsAsync(["x"], Ct));

        fake.Count("/embeddings").ShouldBe(1 + 2);
    }

    [Fact]
    public void A_cloud_profile_without_a_key_fails_when_used_and_names_the_user_secret()
    {
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(new FakeOpenAIProvider(), cache);

        var error = Should.Throw<InvalidOperationException>(() => providers.CreateChatClient("cloud-chat"));

        error.Message.ShouldContain("dotnet user-secrets set AI:Providers:cloud:ApiKey");
    }

    [Fact]
    public void The_validator_reports_unknown_providers_and_profiles()
    {
        var options = TestAi.Options();
        options.DefaultEmbeddingProfile = "missing";
        options.ChatProfiles["chat"].Provider = "nowhere";
        options.EmbeddingProfiles["embed"].Dimensions = 0;

        var errors = AiOptionsValidator.Validate(options);

        errors.ShouldContain(e => e.Contains("AI:DefaultEmbeddingProfile 'missing'", StringComparison.Ordinal));
        errors.ShouldContain(e => e.Contains("AI:ChatProfiles:chat:Provider 'nowhere'", StringComparison.Ordinal));
        errors.ShouldContain(e => e.Contains("AI:EmbeddingProfiles:embed:Dimensions", StringComparison.Ordinal));
        Should.Throw<InvalidOperationException>(() => TestAi.Providers(new FakeOpenAIProvider(), SqliteAiCache.Open(":memory:"), options));
    }

    [Fact]
    public async Task Model_lists_are_read_from_every_list_path()
    {
        var fake = new FakeOpenAIProvider();
        var options = TestAi.Options();
        options.Providers["local"].ModelsPaths = ["/models", "/../api/v0/models"];
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache, options);

        var models = await providers.ListModelsAsync("LOCAL", Ct);

        fake.Requests.Select(r => r.Path).ShouldBe(["/v1/models", "/api/v0/models"]);
        models.Count.ShouldBe(4);
        models[0].ShouldBe(new ProviderModel("fake-embed", "/models", "embeddings", "loaded", null, 2048, null, null));
    }

    [Fact]
    public void OpenRouter_prices_per_token_become_prices_per_million()
    {
        const string json = """
            {"data":[
              {"id":"openai/text-embedding-3-small","context_length":8192,"pricing":{"prompt":"0.00000002","completion":"0"}},
              {"id":"openrouter/auto","pricing":{"prompt":"-1","completion":"-1"}},
              {"name":"no id"}
            ]}
            """;

        var models = ProviderModel.ParseList(json, "/embeddings/models");

        models.Count.ShouldBe(2);
        models[0].ContextLength.ShouldBe(8192);
        models[0].InputPerMTokUsd.ShouldBe(0.02m);
        models[0].OutputPerMTokUsd.ShouldBe(0m);
        models[1].InputPerMTokUsd.ShouldBeNull();
    }
}
