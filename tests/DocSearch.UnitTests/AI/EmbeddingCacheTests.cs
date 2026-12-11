using DocSearch.AI.Caching;
using DocSearch.AI.Embeddings;
using DocSearch.AI.Usage;

namespace DocSearch.UnitTests.AI;

/// <summary>The embedding cache of spec 02 §6: key = model identity + prefix + text; batching; persistence.</summary>
public sealed class EmbeddingCacheTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Same_text_twice_calls_the_provider_once()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var embedder = providers.CreateEmbedder();

        var first = await embedder.EmbedDocumentsAsync(["Dorothy lived in Kansas."], Ct);
        var second = await embedder.EmbedDocumentsAsync(["Dorothy lived in Kansas."], Ct);

        fake.Count("/embeddings").ShouldBe(1);
        second[0].ToArray().ShouldBe(first[0].ToArray());
        first[0].ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("passage: Dorothy lived in Kansas.", 8));
    }

    [Fact]
    public async Task Query_and_document_prefixes_are_different_entries()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var embedder = providers.CreateEmbedder();

        var document = await embedder.EmbedDocumentsAsync(["silver shoes"], Ct);
        var query = await embedder.EmbedQueryAsync("silver shoes", Ct);

        fake.Count("/embeddings").ShouldBe(2);
        fake.Requests.Select(r => r.Body).ShouldContain(b => b.Contains("passage: silver shoes", StringComparison.Ordinal));
        fake.Requests.Select(r => r.Body).ShouldContain(b => b.Contains("query: silver shoes", StringComparison.Ordinal));
        query.ToArray().ShouldNotBe(document[0].ToArray());
    }

    [Fact]
    public async Task Misses_are_deduplicated_and_sent_in_batches_in_input_order()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var embedder = providers.CreateEmbedder();
        await embedder.EmbedDocumentsAsync(["b"], Ct);

        // BatchSize 2: "a", "c", "d" are new ("a" twice), "b" is cached → 2 requests.
        var vectors = await embedder.EmbedDocumentsAsync(["a", "b", "c", "a", "d"], Ct);

        fake.Count("/embeddings").ShouldBe(1 + 2);
        vectors.Count.ShouldBe(5);
        string[] texts = ["a", "b", "c", "a", "d"];
        for (var i = 0; i < texts.Length; i++)
        {
            vectors[i].ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("passage: " + texts[i], 8));
        }

        var totals = providers.Ledger.Totals().ShouldHaveSingleItem();
        totals.Operation.ShouldBe(AiOperation.Embedding);
        totals.Items.ShouldBe(1 + 5);
        totals.CachedItems.ShouldBe(2);
        totals.Requests.ShouldBe(3);
        totals.InputTokens.ShouldBeGreaterThan(0);
    }

    [Fact]
    public async Task Without_prefixes_the_bare_texts_are_embedded()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        var embedder = providers.CreateEmbedder().WithoutPrefixes();

        var document = await embedder.EmbedDocumentsAsync(["silver shoes"], Ct);
        var query = await embedder.EmbedQueryAsync("silver shoes?", Ct);

        embedder.Prefixes.ShouldBeFalse();
        embedder.FormatQuery("x").ShouldBe("x");
        document[0].ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("silver shoes", 8));
        query.ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("silver shoes?", 8));
        fake.Requests.Select(r => r.Body).ShouldAllBe(b => !b.Contains("passage: ", StringComparison.Ordinal) && !b.Contains("query: ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_cold_embedder_sends_every_text_and_refreshes_the_cache()
    {
        var fake = new FakeOpenAIProvider();
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache);
        await providers.CreateEmbedder().EmbedDocumentsAsync(["a", "b"], Ct);
        var requests = fake.Count("/embeddings");

        await providers.CreateEmbedder(readCache: false).EmbedDocumentsAsync(["a", "b", "c"], Ct);
        fake.Count("/embeddings").ShouldBe(requests + 2); // BatchSize 2: a, b | c

        await providers.CreateEmbedder().EmbedDocumentsAsync(["a", "b", "c"], Ct);
        fake.Count("/embeddings").ShouldBe(requests + 2); // all three cached now
    }

    [Fact]
    public async Task Vectors_survive_reopening_the_cache_file()
    {
        using var folder = new TempDirectory();
        var fake = new FakeOpenAIProvider();

        for (var run = 0; run < 2; run++)
        {
            using var cache = SqliteAiCache.Open(folder.File("ai-cache.db"));
            using var providers = TestAi.Providers(fake, cache);
            await providers.CreateEmbedder().EmbedDocumentsAsync(["The Cheshire Cat grinned."], Ct);
        }

        fake.Count("/embeddings").ShouldBe(1);
        using var reopened = SqliteAiCache.Open(folder.File("ai-cache.db"));
        (await reopened.CountAsync(Ct)).ShouldBe([(AiCacheKinds.Embedding, "fake-embed", 1L)]);
    }

    [Fact]
    public async Task Vectors_of_the_wrong_length_fail_and_are_not_cached()
    {
        var fake = new FakeOpenAIProvider { Dimensions = 8 };
        using var cache = SqliteAiCache.Open(":memory:");
        using var providers = TestAi.Providers(fake, cache, TestAi.Options(dimensions: 16));

        var error = await Should.ThrowAsync<InvalidOperationException>(() => providers.CreateEmbedder().EmbedDocumentsAsync(["x"], Ct));

        error.Message.ShouldContain("returned 8 dimensions");
        (await cache.CountAsync(Ct)).ShouldBeEmpty();
    }

    [Fact]
    public void Key_depends_on_endpoint_model_dimensions_and_the_full_input()
    {
        var key = CachingEmbeddingGenerator.Key("http://localhost:1234/v1", "m", 768, "query: x");

        key.ShouldBe(CachingEmbeddingGenerator.Key("http://localhost:1234/v1", "m", 768, "query: x"));
        key.Length.ShouldBe(64);
        key.ShouldNotBe(CachingEmbeddingGenerator.Key("http://localhost:8012/v1", "m", 768, "query: x"));
        key.ShouldNotBe(CachingEmbeddingGenerator.Key("http://localhost:1234/v1", "m2", 768, "query: x"));
        key.ShouldNotBe(CachingEmbeddingGenerator.Key("http://localhost:1234/v1", "m", 256, "query: x"));
        key.ShouldNotBe(CachingEmbeddingGenerator.Key("http://localhost:1234/v1", "m", 768, "passage: x"));
    }
}
