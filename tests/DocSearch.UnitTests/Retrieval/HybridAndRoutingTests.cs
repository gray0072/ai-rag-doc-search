using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.UnitTests.Evaluation;
using static DocSearch.UnitTests.Retrieval.RetrieverTests;

namespace DocSearch.UnitTests.Retrieval;

/// <summary>Fusion, the hybrid retriever, the book filter, routers and the reranking pipeline (I07, spec 05 §4–7).</summary>
public sealed class HybridAndRoutingTests
{
    private static readonly Chunk A = Chunk("oz/en/c01#001", "Dorothy lived in Kansas with Toto.");
    private static readonly Chunk B = Chunk("oz/en/c01#002", "The cyclone carried the house away.", start: 100);
    private static readonly Chunk C = Chunk("alice/en/c01#001", "Alice followed the White Rabbit down the hole.", edition: "alice/en");
    private static readonly Chunk D = Chunk("alice/en/c02#001", "The Queen of Hearts shouted: off with her head!", start: 200, edition: "alice/en");

    [Fact]
    public void Rrf_adds_weighted_reciprocal_ranks_and_counts_a_span_once()
    {
        IReadOnlyList<SearchHit> dense = [new(A, 0.9), new(B, 0.8), new(C, 0.1)];
        // The same span as B found through another index entry: merged with B.
        var sameAsB = Chunk("oz/en/c01#002.01", B.Text, start: B.Start);
        IReadOnlyList<SearchHit> keyword = [new(C, 12), new(sameAsB, 3)];

        var fused = Fusion.Rrf([dense, keyword], [1, 1], 60, 10);

        // C: 1/63 + 1/61 = 0.032266; B: 1/62 + 1/62 = 0.032258; A: 1/61.
        fused.Select(h => h.Chunk.Id).ShouldBe(["alice/en/c01#001", "oz/en/c01#002", "oz/en/c01#001"]);
        fused[0].Score.ShouldBe((1.0 / 63) + (1.0 / 61), 1e-12);
        fused[1].Score.ShouldBe((1.0 / 62) + (1.0 / 62), 1e-12);
        fused[2].Score.ShouldBe(1.0 / 61, 1e-12);

        // A dense weight of 1 ignores the keyword list; depth cuts the list.
        Fusion.Rrf([dense, keyword], new FusionSettings(FusionMethod.Rrf, 60, 1, 50).Weights, 60, 2).Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#001", "oz/en/c01#002"]);
        Should.Throw<ArgumentException>(() => Fusion.Rrf([dense], [1, 1], 60, 10));
    }

    [Fact]
    public void Weighted_fusion_normalizes_each_list_to_its_own_range()
    {
        IReadOnlyList<SearchHit> dense = [new(A, 0.90), new(B, 0.85), new(C, 0.50)];
        IReadOnlyList<SearchHit> keyword = [new(C, 20), new(D, 10)];

        var fused = Fusion.Weighted([dense, keyword], [0.5, 0.5], 10);

        // dense 0.5..0.9: A 1, B 0.875, C 0; keyword 10..20: C 1, D 0. A and C tie at 0.5: both are first of a list, A came first.
        fused.Select(h => (h.Chunk.Id, Math.Round(h.Score, 4))).ShouldBe(
            [("oz/en/c01#001", 0.5), ("alice/en/c01#001", 0.5), ("oz/en/c01#002", 0.4375), ("alice/en/c02#001", 0)]);
        Fusion.Weighted([[new(A, 3), new(B, 3)]], [1], 10).ShouldAllBe(h => h.Score == 1);
    }

    [Fact]
    public async Task Hybrid_retriever_reports_the_stages_of_both_lists_and_the_fusion()
    {
        Chunk[] chunks = [A, B, C, D];
        ReadOnlyMemory<float>[] vectors = [new[] { 1f, 0f }, new[] { 0.9f, 0.1f }, new[] { 0f, 1f }, new[] { 0.1f, 0.9f }];
        var dense = new DenseRetriever("dense", new DenseIndex(chunks, vectors), new Encoder([1f, 0f]), TimeProvider.System);
        var bm25 = new Bm25Retriever("bm25", chunks, 1.2, 0.75, TimeProvider.System);
        var hybrid = new HybridRetriever("hybrid", dense, bm25, new FusionSettings(FusionMethod.Rrf, 60, 0.5, 3), TimeProvider.System);

        var result = await hybrid.SearchAsync(new SearchQuery("q/en", "the White Rabbit", "en"), 4, TestContext.Current.CancellationToken);

        result.Timings.Select(t => t.Stage).ShouldBe(["embed", "search", "bm25", "fusion"]);
        // Dense top 3: A, B, D; BM25 ("the" is a stop word): C only. A and C share the best RRF score; A came first.
        result.Hits.Select(h => h.Chunk).ShouldBe([A, C, B, D]);
    }

    [Fact]
    public async Task The_book_filter_is_applied_before_the_top_k()
    {
        Chunk[] chunks = [A, B, C, D];
        ReadOnlyMemory<float>[] vectors = [new[] { 1f, 0f }, new[] { 0.9f, 0.1f }, new[] { 0.8f, 0.2f }, new[] { 0f, 1f }];
        var index = new DenseIndex(chunks, vectors);
        var alice = new HashSet<string>(["alice"], StringComparer.Ordinal);

        index.Search([1f, 0f], 2, new SearchQuery("q/en", "x", "en", alice)).Select(h => h.Chunk).ShouldBe([C, D]);

        var bm25 = new Bm25Retriever("bm25", chunks, 1.2, 0.75, TimeProvider.System);
        var found = await bm25.SearchAsync(new SearchQuery("q/en", "Dorothy Alice Queen", "en", alice), 10, TestContext.Current.CancellationToken);
        found.Hits.Select(h => h.Chunk).ShouldBe([C, D], ignoreOrder: true);
        var random = await new RandomRetriever("random", chunks, 1).SearchAsync(new SearchQuery("q/en", "x", "en", alice), 10, TestContext.Current.CancellationToken);
        random.Hits.ShouldAllBe(h => h.Chunk.Book == "alice");
    }

    [Fact]
    public void A_vote_keeps_the_leading_book_only_with_enough_of_the_votes()
    {
        VoteBookRouter.Vote([new(A, 1), new(B, 1), new(C, 1)], 0.6).Books.ShouldBe(["oz"]);
        VoteBookRouter.Vote([new(A, 1), new(C, 1), new(D, 1)], 0.7).Books.ShouldBeNull();
        VoteBookRouter.Vote([new(A, 1), new(C, 1)], 0.5).Books.ShouldBeNull(); // a tie
        VoteBookRouter.Vote([], 0.5).Books.ShouldBeNull();
    }

    [Fact]
    public void The_gold_books_of_a_question_are_those_of_its_quotes()
    {
        var question = GoldenSetValidatorTests.Question();
        OracleBookRouter.GoldBooks(question with { Evidence = [new EvidenceQuote { Edition = "alice/en", Quote = "x" }, new EvidenceQuote { Edition = "oz/en", Quote = "y" }] })
            .ShouldBe(["alice", "oz"], ignoreOrder: true);
        OracleBookRouter.GoldBooks(question with { Evidence = [] }).ShouldBe(["oz"]);
    }

    [Fact]
    public async Task The_pipeline_routes_searches_and_reranks_only_the_top_candidates()
    {
        Chunk[] chunks = [A, B, C, D];
        var candidates = new RandomRetriever("random", chunks, 3);
        var reranker = new ReverseReranker();
        var pipeline = new RetrievalPipeline("p", candidates, new FixedRouter("alice"), reranker, 1, TimeProvider.System);

        var plain = await candidates.SearchAsync(new SearchQuery("q/en", "x", "en", new HashSet<string>(["alice"])), 10, TestContext.Current.CancellationToken);
        var result = await pipeline.SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);

        result.Books.ShouldBe(["alice"]);
        result.Hits.Select(h => h.Chunk).ShouldBe(plain.Hits.Select(h => h.Chunk)); // depth 1: the reversed head is the head
        reranker.Seen.ShouldBe(1);
        result.Timings.Select(t => t.Stage).ShouldBe(["route", "rerank"]);
        result.Problems.ShouldBe(["rerank: reversed"]);

        var deep = new RetrievalPipeline("p", candidates, null, new ReverseReranker(), 2, TimeProvider.System);
        var all = await candidates.SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);
        var reranked = await deep.SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);
        reranked.Hits.Select(h => h.Chunk).ShouldBe([all.Hits[1].Chunk, all.Hits[0].Chunk, .. all.Hits.Skip(2).Select(h => h.Chunk)]);
        reranked.Books.ShouldBeNull();
    }

    [Fact]
    public async Task The_pipeline_result_keeps_the_candidates_before_the_reranker()
    {
        Chunk[] chunks = [A, B, C, D];
        var candidates = new RandomRetriever("random", chunks, 3);
        var all = await candidates.SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);
        all.Candidates.ShouldBeNull(); // a bare retriever: its hits are the candidates

        var pipeline = new RetrievalPipeline("p", candidates, null, new ReverseReranker(), 3, TimeProvider.System);
        var result = await pipeline.SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);

        result.Hits.Select(h => h.Chunk).ShouldBe([all.Hits[2].Chunk, all.Hits[1].Chunk, all.Hits[0].Chunk, all.Hits[3].Chunk]);
        result.Candidates.ShouldNotBeNull();
        result.Candidates.Select(h => h.Chunk).ShouldBe(all.Hits.Select(h => h.Chunk)); // the candidate order and scores
        result.Candidates.Select(h => h.Score).ShouldBe(all.Hits.Select(h => h.Score));

        var plain = await new RetrievalPipeline("p", candidates, new FixedRouter("alice"), null, 0, TimeProvider.System)
            .SearchAsync(new SearchQuery("q/en", "x", "en"), 10, TestContext.Current.CancellationToken);
        plain.Candidates.ShouldBe(plain.Hits); // no reranker: the same list
    }

    private sealed class Encoder(float[] vector) : IQueryEncoder
    {
        public Task<ReadOnlyMemory<float>> EncodeQueryAsync(string query, CancellationToken cancellationToken) => Task.FromResult<ReadOnlyMemory<float>>(vector);
    }

    private sealed class FixedRouter(string book) : IBookRouter
    {
        public string Name => "fixed";

        public Task<BookRoute> RouteAsync(SearchQuery query, CancellationToken cancellationToken) =>
            Task.FromResult(new BookRoute(new HashSet<string>([book], StringComparer.Ordinal)));
    }

    private sealed class ReverseReranker : IReranker
    {
        public int Seen { get; private set; }

        public string Name => "reverse";

        public Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken)
        {
            Seen = candidates.Count;
            return Task.FromResult(new RerankResult([.. candidates.Reverse()], "reversed"));
        }
    }
}
