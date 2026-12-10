using DocSearch.Core.Chunking;
using DocSearch.Core.Retrieval;

namespace DocSearch.UnitTests.Retrieval;

public sealed class RetrieverTests
{
    private static readonly Chunk[] Chunks =
    [
        Chunk("oz/en/c01#001", "Dorothy lived in the midst of the great Kansas prairies with Uncle Henry and Aunt Em."),
        Chunk("oz/en/c01#002", "The cyclone carried the house of Dorothy far away to the country of the Munchkins."),
        Chunk("oz/en/c02#001", "The Wicked Witch of the East was killed when the house fell on her; only her silver shoes remained."),
        Chunk("oz/en/c03#001", "The Scarecrow wanted brains, and the Tin Woodman wanted a heart."),
    ];

    [Fact]
    public void Dense_index_ranks_by_cosine_and_breaks_ties_by_position()
    {
        ReadOnlyMemory<float>[] vectors = [new[] { 1f, 0f }, new[] { 0f, 2f }, new[] { 1f, 1f }, new[] { 3f, 0f }];
        var index = new DenseIndex(Chunks, vectors);

        var hits = index.Search([2f, 0f], 3);

        hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#001", "oz/en/c03#001", "oz/en/c02#001"]);
        hits[0].Score.ShouldBe(1, 1e-6);
        hits[2].Score.ShouldBe(Math.Sqrt(0.5), 1e-6);
        Should.Throw<ArgumentException>(() => index.Search([1f, 0f, 0f], 1));
    }

    [Fact]
    public async Task Dense_retriever_embeds_the_query_and_times_both_stages()
    {
        ReadOnlyMemory<float>[] vectors = [new[] { 1f, 0f }, new[] { 0f, 1f }, new[] { 1f, 1f }, new[] { -1f, 0f }];
        var retriever = new DenseRetriever("dense", new DenseIndex(Chunks, vectors), new FixedEncoder([0f, 1f]), TimeProvider.System);

        var result = await retriever.SearchAsync(new SearchQuery("q/en", "anything", "en"), 2, TestContext.Current.CancellationToken);

        result.Hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#002", "oz/en/c02#001"]);
        result.Timings.Select(t => t.Stage).ShouldBe(["embed", "search"]);
    }

    [Fact]
    public async Task Bm25_finds_the_rare_word_and_ignores_chunks_without_query_terms()
    {
        var retriever = new Bm25Retriever("bm25", Chunks, 1.2, 0.75, TimeProvider.System);

        var shoes = await SearchAsync(retriever, "What remained of the witch? Her silver shoe.");
        shoes[0].Chunk.Id.ShouldBe("oz/en/c02#001");
        shoes.Count.ShouldBe(1);

        var dorothy = await SearchAsync(retriever, "Where did Dorothy's house land?");
        dorothy.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#002", "oz/en/c01#001", "oz/en/c02#001"], ignoreOrder: true);
        dorothy[0].Chunk.Id.ShouldBe("oz/en/c01#002");

        (await SearchAsync(retriever, "Где жила Дороти?")).ShouldBeEmpty();
    }

    [Fact]
    public async Task Random_draws_distinct_chunks_reproducibly_per_query()
    {
        var retriever = new RandomRetriever("random", Chunks, 7);
        var first = await retriever.SearchAsync(new SearchQuery("oz-001/en", "x", "en"), 3, TestContext.Current.CancellationToken);
        var again = await retriever.SearchAsync(new SearchQuery("oz-001/en", "y", "en"), 3, TestContext.Current.CancellationToken);
        var all = await retriever.SearchAsync(new SearchQuery("oz-002/en", "x", "en"), 10, TestContext.Current.CancellationToken);

        first.Hits.Select(h => h.Chunk.Id).ShouldBeUnique();
        again.Hits.Select(h => h.Chunk.Id).ShouldBe(first.Hits.Select(h => h.Chunk.Id));
        all.Hits.Count.ShouldBe(4);
    }

    /// <summary>A chunk of oz/en with the given id and text; tokens are a quarter of the characters.</summary>
    internal static Chunk Chunk(string id, string text, int start = 0, int? tokens = null, string edition = "oz/en") =>
        new(id, edition, 1, start, start + text.Length, text, tokens ?? text.Length / 4, []);

    private static async Task<IReadOnlyList<SearchHit>> SearchAsync(Bm25Retriever retriever, string text) =>
        (await retriever.SearchAsync(new SearchQuery("q/en", text, "en"), 10, TestContext.Current.CancellationToken)).Hits;

    private sealed class FixedEncoder(float[] vector) : IQueryEncoder
    {
        public Task<ReadOnlyMemory<float>> EncodeQueryAsync(string query, CancellationToken cancellationToken) => Task.FromResult<ReadOnlyMemory<float>>(vector);
    }
}
