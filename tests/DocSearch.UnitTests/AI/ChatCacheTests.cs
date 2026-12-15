using DocSearch.AI.Caching;
using DocSearch.AI.Chat;
using Microsoft.Extensions.AI;

namespace DocSearch.UnitTests.AI;

/// <summary>The opt-in chat cache (spec 02 §6): temperature 0 only, keyed by model, messages and options.</summary>
public sealed class ChatCacheTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static ChatMessage[] Messages(string question) =>
        [new(ChatRole.System, "Answer briefly."), new(ChatRole.User, question)];

    [Fact]
    public async Task A_temperature_zero_response_comes_from_the_cache_the_second_time()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var client = providers.CreateChatClient();

        var first = await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        var second = await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        fake.Count("/chat/completions").ShouldBe(1);
        first.IsFromCache().ShouldBeFalse();
        second.IsFromCache().ShouldBeTrue();
        second.Text.ShouldBe(first.Text);

        var total = providers.Ledger.Totals().ShouldHaveSingleItem();
        (total.Items, total.CachedItems, total.Requests).ShouldBe((2, 1, 1));
        (total.InputTokens, total.OutputTokens).ShouldBe((40L, 10L));
        total.CostUsd.ShouldBe(((40 * 1m) + (10 * 2m)) / 1_000_000m);
    }

    [Fact]
    public async Task Input_tokens_from_the_providers_prompt_cache_are_counted_at_their_price()
    {
        var fake = new FakeOpenAIProvider { CachedPromptTokens = 30 };
        using var cache = SqliteAiCache.Open(":memory:");
        var options = TestAi.Options();
        options.Pricing["fake-chat"].CachedInputPerMTokUsd = 0.1m;
        using var providers = TestAi.Providers(fake, cache, options);

        await providers.CreateChatClient().GetResponseAsync(Messages("Who is Toto?"), cancellationToken: Ct);

        var total = providers.Ledger.Totals().ShouldHaveSingleItem();
        (total.InputTokens, total.CachedInputTokens).ShouldBe((40L, 30L));
        total.CostUsd.ShouldBe(((10 * 1m) + (30 * 0.1m) + (10 * 2m)) / 1_000_000m);
        new DocSearch.AI.Providers.ModelPricing { InputPerMTokUsd = 1, OutputPerMTokUsd = 2 }.Estimate(40, 10, 30).ShouldBe(60m / 1_000_000m);
    }

    [Fact]
    public async Task Extra_body_fields_are_sent_and_are_part_of_the_cache_key()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        var options = TestAi.Options();
        options.ChatProfiles["plain"] = new DocSearch.AI.Providers.ChatProfileOptions { Provider = "local", Model = "fake-chat", Temperature = 0, CacheResponses = true };
        options.ChatProfiles["no-thinking"] = new DocSearch.AI.Providers.ChatProfileOptions
        {
            Provider = "local",
            Model = "fake-chat",
            Temperature = 0,
            CacheResponses = true,
            ExtraBody = { ["reasoning"] = """{ "effort": "none" }""" },
        };
        using var providers = TestAi.Providers(fake, cache, options);

        await providers.CreateChatClient("plain").GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        fake.Requests.Last().Body.ShouldNotContain("reasoning");
        var response = await providers.CreateChatClient("no-thinking").GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        response.IsFromCache().ShouldBeFalse();
        fake.Count("/chat/completions").ShouldBe(2);
        fake.Requests.Last().Body.ShouldContain("\"reasoning\":{\"effort\":\"none\"}");
        fake.Requests.Last().Body.ShouldContain("\"messages\":");

        options.ChatProfiles["bad"] = new DocSearch.AI.Providers.ChatProfileOptions { Provider = "local", Model = "fake-chat", ExtraBody = { ["reasoning"] = "{ effort" } };
        Should.Throw<InvalidOperationException>(() => TestAi.Providers(fake, cache, options)).Message.ShouldContain("AI:ChatProfiles:bad:ExtraBody:reasoning must be JSON text");
    }

    [Fact]
    public async Task Another_question_or_temperature_is_another_entry()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var client = providers.CreateChatClient();

        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        await client.GetResponseAsync(Messages("Who is Toto?"), cancellationToken: Ct);
        await client.GetResponseAsync(Messages("Who is Toto?"), new ChatOptions { MaxOutputTokens = 50 }, Ct);

        fake.Count("/chat/completions").ShouldBe(3);
    }

    [Fact]
    public async Task A_response_at_a_higher_temperature_is_never_cached()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var client = providers.CreateChatClient();

        await client.GetResponseAsync(Messages("Who is Dorothy?"), new ChatOptions { Temperature = 0.7f }, Ct);
        await client.GetResponseAsync(Messages("Who is Dorothy?"), new ChatOptions { Temperature = 0.7f }, Ct);

        fake.Count("/chat/completions").ShouldBe(2);
        (await cache.CountAsync(Ct)).ShouldBeEmpty();
    }

    [Fact]
    public async Task Caching_can_be_switched_off_per_client()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var client = providers.CreateChatClient(cacheResponses: false);

        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
        await client.GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        fake.Count("/chat/completions").ShouldBe(2);
    }

    [Fact]
    public async Task Profile_defaults_are_sent_to_the_provider()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        var options = TestAi.Options();
        options.ChatProfiles["chat"].ReasoningEffort = ReasoningEffort.None;
        options.ChatProfiles["chat"].MaxOutputTokens = 321;
        using var providers = TestAi.Providers(fake, cache, options);

        await providers.CreateChatClient().GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);

        var body = fake.Requests.ShouldHaveSingleItem().Body;
        body.ShouldContain("\"model\":\"fake-chat\"");
        body.ShouldContain("\"temperature\":0");
        body.ShouldContain("321");
        body.ShouldContain("\"reasoning_effort\":\"none\"");
    }
}
