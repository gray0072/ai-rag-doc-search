using System.Security.Cryptography;
using DocSearch.AI.Caching;
using DocSearch.AI.Chat;
using Microsoft.Extensions.AI;

namespace DocSearch.UnitTests.AI;

/// <summary>Offline mode and the CI cache (I20, ADR-0014): cache-only runs, recorded keys, a reproducible export.</summary>
public sealed class OfflineCacheTests : IDisposable
{
    private readonly TempDirectory _folder = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _folder.Dispose();

    private static ChatMessage[] Messages(string question) =>
        [new(ChatRole.System, "Answer briefly."), new(ChatRole.User, question)];

    [Fact]
    public async Task Offline_a_cached_response_is_served_and_a_miss_fails_without_a_request()
    {
        var fake = new FakeOpenAIProvider();
        var path = _folder.File("cache.db");
        using (var cache = SqliteAiCache.Open(path))
        using (var online = TestAi.Providers(fake, cache))
        {
            await online.CreateChatClient().GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
            await online.CreateEmbedder().EmbedDocumentsAsync(["Dorothy lived in Kansas."], Ct);
        }

        var requests = fake.Requests.Count;
        var options = TestAi.Options();
        options.Offline = true;
        using (var cache = SqliteAiCache.Open(path))
        using (var offline = TestAi.Providers(fake, cache, options))
        {
            var hit = await offline.CreateChatClient().GetResponseAsync(Messages("Who is Dorothy?"), cancellationToken: Ct);
            hit.IsFromCache().ShouldBeTrue();
            (await offline.CreateEmbedder().EmbedDocumentsAsync(["Dorothy lived in Kansas."], Ct)).ShouldHaveSingleItem();

            var chatMiss = await Should.ThrowAsync<Exception>(() => offline.CreateChatClient().GetResponseAsync(Messages("Who is Toto?"), cancellationToken: Ct));
            Unwrap(chatMiss).ShouldBeOfType<AiCacheMissException>().Message.ShouldContain("offline mode");
            await Should.ThrowAsync<Exception>(() => offline.CreateEmbedder().EmbedDocumentsAsync(["Toto is a dog."], Ct));

            offline.CacheMisses.Count.ShouldBe(2);
            var miss = offline.CacheMisses.All[0];
            (miss.Method, miss.Url, miss.Model).ShouldBe(("POST", "http://fake/v1/chat/completions", "fake-chat"));
            miss.Input.ShouldBe("Who is Toto?");
            offline.CacheMisses.All[1].Input.ShouldBe("passage: Toto is a dog.");
        }

        fake.Requests.Count.ShouldBe(requests); // offline, nothing reached the provider
    }

    [Fact]
    public void Offline_a_cloud_profile_needs_no_api_key()
    {
        using var cache = SqliteAiCache.Open(":memory:");
        using var online = TestAi.Providers(new FakeOpenAIProvider(), cache);
        Should.Throw<InvalidOperationException>(() => online.CreateChatClient("cloud-chat")).Message.ShouldContain("ApiKey is not set");

        var options = TestAi.Options();
        options.Offline = true;
        using var offline = TestAi.Providers(new FakeOpenAIProvider(), cache, options);
        offline.CreateChatClient("cloud-chat").ShouldNotBeNull();
    }

    [Theory]
    [InlineData("""{"model":"m","messages":[{"role":"system","content":"s"},{"role":"user","content":"Who   is\nToto?"}]}""", "m", "Who is Toto?")]
    [InlineData("""{"model":"e","input":["a","b","c"]}""", "e", "a (+2 more)")]
    [InlineData("""{"model":"r","query":"q","documents":["d"]}""", "r", "q")]
    [InlineData("not json", null, null)]
    public void A_miss_names_the_model_and_a_short_input(string body, string? model, string? input) =>
        OfflineHandler.Describe(body).ShouldBe((model, input));

    [Fact]
    public async Task The_entries_a_run_read_or_wrote_are_exported_to_a_reproducible_file()
    {
        var fake = new FakeOpenAIProvider();
        var path = _folder.File("full.db");
        using (var cache = SqliteAiCache.Open(path))
        using (var providers = TestAi.Providers(fake, cache))
        {
            // Entries of an earlier run that the recorded run does not need.
            await providers.CreateChatClient().GetResponseAsync(Messages("Unrelated?"), cancellationToken: Ct);
            await providers.CreateEmbedder().EmbedDocumentsAsync(["unrelated text"], Ct);
            await providers.CreateChatClient().GetResponseAsync(Messages("Cached before?"), cancellationToken: Ct);
        }

        string first, second;
        using (var cache = SqliteAiCache.Open(path))
        using (var providers = TestAi.Providers(fake, cache))
        {
            cache.RecordedKeys.ShouldBeEmpty();
            cache.StartRecording();
            await providers.CreateChatClient().GetResponseAsync(Messages("Cached before?"), cancellationToken: Ct); // a hit
            await providers.CreateChatClient().GetResponseAsync(Messages("New question?"), cancellationToken: Ct); // a write
            await providers.CreateEmbedder().EmbedDocumentsAsync(["one", "two"], Ct);
            cache.RecordedKeys.Count.ShouldBe(4);

            first = _folder.File("ci-1.db.gz");
            var counts = await cache.ExportAsync(first, cache.RecordedKeys, Ct);
            counts.ShouldBe([("chat", "fake-chat", 2L), ("embedding", "fake-embed", 2L)]);
            second = _folder.File("ci-2.db.gz");
            await cache.ExportAsync(second, cache.RecordedKeys.Reverse(), Ct);
        }

        Hash(first).ShouldBe(Hash(second)); // the same entries give the same bytes
        File.Exists(_folder.File("ci-1.db.tmp")).ShouldBeFalse();

        var unpacked = _folder.File("ci.db");
        await SqliteAiCache.UnpackAsync(first, unpacked, Ct);
        var options = TestAi.Options();
        options.Offline = true;
        using (var cache = SqliteAiCache.Open(unpacked))
        using (var offline = TestAi.Providers(fake, cache, options))
        {
            (await cache.CountAsync(Ct)).Sum(c => c.Count).ShouldBe(4);
            (await offline.CreateChatClient().GetResponseAsync(Messages("New question?"), cancellationToken: Ct)).IsFromCache().ShouldBeTrue();
            await Should.ThrowAsync<Exception>(() => offline.CreateChatClient().GetResponseAsync(Messages("Unrelated?"), cancellationToken: Ct));
        }
    }

    private static string Hash(string path) => Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));

    private static Exception Unwrap(Exception ex)
    {
        while (ex is not AiCacheMissException && ex.InnerException is { } inner)
        {
            ex = inner;
        }

        return ex;
    }
}
