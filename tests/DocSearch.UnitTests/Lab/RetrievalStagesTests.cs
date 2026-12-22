using DocSearch.AI.Caching;
using DocSearch.AI.Rerank;
using DocSearch.AI.Usage;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;
using static DocSearch.UnitTests.Retrieval.RetrieverTests;

namespace DocSearch.UnitTests.Lab;

/// <summary>The LLM book router, the rerankers and their configuration (I07) with a fake provider.</summary>
public sealed class RetrievalStagesTests : IDisposable
{
    private static readonly string[] AllStages = ["route", "embed", "search", "bm25", "fusion", "rerank"];
    private static readonly string[] Oz = ["oz"];

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_cross_encoder_scores_every_pair_once_and_sorts_by_score()
    {
        using var session = Session();
        var client = session.Providers.CreateReranker("rerank");
        var reranker = new CrossEncoderReranker(client);
        SearchHit[] candidates =
        [
            new(Chunk("oz/en/c01#001", "Dorothy lived in Kansas."), 0.9),
            new(Chunk("oz/en/c01#002", "The silver shoes were on her feet.", start: 50), 0.8),
            new(Chunk("oz/en/c01#003", "The silver shoes of the Witch of the East.", start: 100), 0.7),
            new(Chunk("oz/en/c01#004", "Toto barked.", start: 200), 0.6),
        ];
        var query = new SearchQuery("q/en", "Where were the silver shoes?", "en");

        var result = await reranker.RerankAsync(query, candidates, TestContext.Current.CancellationToken);

        result.Hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#002", "oz/en/c01#003", "oz/en/c01#001", "oz/en/c01#004"]);
        result.Problem.ShouldBeNull();
        _fake.Count("/rerank").ShouldBe(2); // batch size 3

        // A subset in another order: every pair comes from the cache.
        await reranker.RerankAsync(query, [candidates[3], candidates[1]], TestContext.Current.CancellationToken);
        _fake.Count("/rerank").ShouldBe(2);
        var usage = session.Ledger.Totals().ShouldHaveSingleItem();
        usage.Operation.ShouldBe(AiOperation.Rerank);
        (usage.Items, usage.CachedItems, usage.Requests).ShouldBe((6, 2, 2));
        usage.InputTokens.ShouldBeGreaterThan(0);
        (await session.Cache.CountAsync(TestContext.Current.CancellationToken)).ShouldContain((AiCacheKinds.Rerank, "fake-rerank", 4L));
    }

    [Fact]
    public void A_rerank_response_is_read_in_input_order_with_the_providers_cost()
    {
        var (scores, tokens, cost) = RerankClient.Parse(
            """{"results":[{"index":1,"relevance_score":0.9,"document":{"text":"b"}},{"index":0,"relevance_score":0.1}],"usage":{"total_tokens":53,"cost":0.00000106}}""", 2);

        scores.ShouldBe([0.1, 0.9]);
        tokens.ShouldBe(53);
        cost.ShouldBe(0.00000106m);
        RerankClient.Parse("""{"results":[{"index":0,"relevance_score":-3.5}],"usage":{"prompt_tokens":12}}""", 1).Tokens.ShouldBe(12);
        Should.Throw<InvalidDataException>(() => RerankClient.Parse("""{"results":[{"index":0,"relevance_score":1}]}""", 2));
        Should.Throw<InvalidDataException>(() => RerankClient.Parse("""{"results":[{"index":5,"relevance_score":1}]}""", 2));
    }

    [Fact]
    public async Task The_listwise_reranker_follows_the_model_and_repairs_an_incomplete_answer()
    {
        using var session = Session();
        var reranker = new LlmListwiseReranker(session.Providers.CreateChatClient("chat"), session.Prompts.Get("rerank-listwise"), "chat");
        SearchHit[] candidates = [.. Enumerable.Range(1, 4).Select(i => new SearchHit(Chunk($"oz/en/c01#00{i}", $"Passage {i}.", start: i * 20), 1))];
        var query = new SearchQuery("q/en", "Which passage?", "en");

        _fake.ChatAnswers.Enqueue("""{"ranking":[3,1,4,2]}""");
        var good = await reranker.RerankAsync(query, candidates, TestContext.Current.CancellationToken);
        good.Hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#003", "oz/en/c01#001", "oz/en/c01#004", "oz/en/c01#002"]);
        good.Problem.ShouldBeNull();
        var prompt = _fake.Requests.Last().Body;
        prompt.ShouldContain("Question: Which passage?");
        prompt.ShouldContain("[4] (oz, chapter 1) Passage 4.");
        // CRLF on every platform: the measured and cached text (Windows); Linux must send the same bytes (I21).
        prompt.ShouldContain(@"Question: Which passage?\r\n\r\nPassages:\r\n\r\n[1] (oz, chapter 1) Passage 1.\r\n\r\n[2]");

        _fake.ChatAnswers.Enqueue("""{"ranking":[2,2,9]}""");
        _fake.ChatAnswers.Enqueue("""{"ranking":[4,2]}""");
        var repaired = await reranker.RerankAsync(new SearchQuery("q2/en", "Another?", "en"), candidates, TestContext.Current.CancellationToken);
        repaired.Hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#004", "oz/en/c01#002", "oz/en/c01#001", "oz/en/c01#003"]);
        repaired.Problem.ShouldBe("numbers missing: 1, 3");
        _fake.Requests.Last().Body.ShouldContain("numbers given twice: 2");

        _fake.ChatAnswers.Enqueue("not json");
        _fake.ChatAnswers.Enqueue("still not json");
        var fallback = await reranker.RerankAsync(new SearchQuery("q3/en", "Third?", "en"), candidates, TestContext.Current.CancellationToken);
        fallback.Hits.Select(h => h.Chunk).ShouldBe(candidates.Select(c => c.Chunk));
        fallback.Problem.ShouldNotBeNull().ShouldContain("not valid JSON");
    }

    [Fact]
    public void A_ranking_keeps_the_first_valid_numbers_and_appends_the_missing()
    {
        LlmListwiseReranker.Order([3, 3, 0, 7, 1], 4).ShouldBe([2, 0, 1, 3]);
        LlmListwiseReranker.Order([], 2).ShouldBe([0, 1]);
    }

    [Fact]
    public async Task The_book_router_names_a_book_or_falls_back_to_all()
    {
        using var session = Session();
        var corpus = await TestCorpus.GetAsync();
        var router = new LlmBookRouter(session.Providers.CreateChatClient("chat"), session.Prompts.Get("book-router"), corpus.Editions, "chat");

        _fake.ChatAnswers.Enqueue("""{"book":"oz"}""");
        (await router.RouteAsync(new SearchQuery("a/en", "Who is Toto?", "en"), TestContext.Current.CancellationToken)).Books.ShouldBe(["oz"]);
        _fake.Requests.Last().Body.ShouldContain("- oz: The Wonderful Wizard of Oz");

        _fake.ChatAnswers.Enqueue("""{"book":"all"}""");
        (await router.RouteAsync(new SearchQuery("b/en", "Who is the queen?", "en"), TestContext.Current.CancellationToken)).ShouldBe(BookRoute.All);

        _fake.ChatAnswers.Enqueue("""{"book":"narnia"}""");
        _fake.ChatAnswers.Enqueue("""{"book":"narnia"}""");
        var wrong = await router.RouteAsync(new SearchQuery("c/en", "Who is Aslan?", "en"), TestContext.Current.CancellationToken);
        wrong.Books.ShouldBeNull();
        wrong.Problem.ShouldNotBeNull().ShouldContain("'narnia' is not a book id");
    }

    [Theory]
    [InlineData("""{ "mode": "dense", "fusion": { "k": 10 } }""", "'retrieval.fusion' belongs to the hybrid mode.")]
    [InlineData("""{ "mode": "hybrid", "fusion": { "method": "max" } }""", "Fusion needs method 'rrf' or 'weighted'")]
    [InlineData("""{ "mode": "dense", "books": { "filter": "oracle", "votes": 3 } }""", "'votes' and 'share' belong to the 'vote' book filter.")]
    [InlineData("""{ "mode": "dense", "books": { "filter": "router" } }""", "The 'router' book filter needs 'profile'")]
    [InlineData("""{ "mode": "dense", "books": { "filter": "magic" } }""", "Unknown book filter 'magic'")]
    [InlineData("""{ "mode": "dense", "rerank": { "method": "cross-encoder" } }""", "The 'cross-encoder' reranker needs 'profile'.")]
    [InlineData("""{ "mode": "dense", "rerank": { "method": "cross-encoder", "profile": "x", "prompt": "a.v1" } }""", "'prompt' belongs to the 'llm' reranker.")]
    [InlineData("""{ "mode": "dense", "rerank": { "method": "llm", "profile": "x", "depth": 0 } }""", "The rerank depth must be ≥ 1.")]
    public void Invalid_retrieval_stages_are_refused(string retrieval, string error)
    {
        var path = WriteConfig(retrieval);
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path)).Message.ShouldContain(error);
    }

    [Fact]
    public void The_loader_fills_the_defaults_of_each_stage_and_drops_none()
    {
        var hybrid = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "hybrid", "books": { "filter": "vote" }, "rerank": { "method": "llm", "profile": "chat" } }"""));
        hybrid.Retrieval.Fusion.ShouldBe(new FusionConfig { Method = "rrf", K = 60, DenseWeight = 0.5, Candidates = 50 });
        hybrid.Retrieval.Books.ShouldBe(new BooksConfig { Filter = "vote", Votes = 5, Share = 0.6 });
        hybrid.Retrieval.Rerank.ShouldBe(new RerankConfig { Method = "llm", Profile = "chat", Depth = 20, Prompt = "rerank-listwise.v1" });
        hybrid.NeedsAi.ShouldBeTrue();

        var plain = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "bm25", "books": { "filter": "none" }, "rerank": { "method": "none" } }"""));
        (plain.Retrieval.Fusion, plain.Retrieval.Books, plain.Retrieval.Rerank).ShouldBe((null, null, null));
        plain.NeedsAi.ShouldBeFalse();
        PipelineConfigLoader.ToJson(plain).ShouldNotContain("rerank");
        PipelineConfigLoader.Load(WriteConfig("""{ "mode": "bm25", "books": { "filter": "router", "profile": "chat" } }""")).NeedsAi.ShouldBeTrue();
    }

    [Fact]
    public async Task An_evaluation_runs_every_stage_and_reports_routing_latency_and_fallbacks()
    {
        var golden = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(golden, [GoldenSetValidatorTests.Question(), GoldenSetValidatorTests.Question(id: "oz-002")], TestContext.Current.CancellationToken);
        var hybrid = WriteConfig("""{ "mode": "hybrid", "fusion": { "method": "weighted", "candidates": 5 }, "books": { "filter": "oracle" }, "rerank": { "method": "cross-encoder", "profile": "rerank", "depth": 3 } }""", "hybrid");
        var routed = WriteConfig("""{ "mode": "bm25", "books": { "filter": "router", "profile": "chat" }, "rerank": { "method": "llm", "profile": "chat", "depth": 2 } }""", "routed");
        _fake.ChatAnswer = """{"book":"oz"}"""; // the listwise reranker gets it too: invalid, so it falls back (English: BM25 finds candidates)

        var code = await RunAsync("eval", "retrieval", "-c", hybrid, "-c", routed, "--file", golden, "--reports", _folder.Path, "-l", "en", "-s", "all", "-e", "EXP-00", "--label", "stages", "--cold");

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_stages.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await RetrievalReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        report.ColdQueries.ShouldBeTrue();
        var h = report.GetRun("hybrid");
        h.Queries.ShouldAllBe(q => q.TimingsMs.Keys.SequenceEqual(AllStages));
        h.Queries.ShouldAllBe(q => q.Books!.SequenceEqual(Oz));
        h.Pipeline.ShouldBe("hybrid weighted w0.5 n5 (bm25 k1 1.2, b 0.75); books oracle; rerank cross-encoder rerank @3");
        h.Queries.Count.ShouldBe(2);
        h.Usage.ShouldContain(u => u.Operation == "rerank" && u.Profile == "rerank");
        var r = report.GetRun("routed");
        r.Queries.ShouldAllBe(q => q.Books!.SequenceEqual(Oz) && q.Problems!.Single().StartsWith("rerank: ", StringComparison.Ordinal));
        r.Usage.ShouldContain(u => u.Operation == "chat" && u.OutputTokens > 0);

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("## Book routing");
        markdown.ShouldContain("| `routed` | all | 2 | 100 % | 0 % | 0 % |");
        markdown.ShouldContain("## Latency per stage");
        markdown.ShouldContain("| Run | route | embed | search | bm25 | fusion | rerank | total |");
        markdown.ShouldContain("## Fallbacks");
        markdown.ShouldContain("- `routed`: 2 of 2 queries.");
        markdown.ShouldContain("| Latency | cold:");
    }

    private LabAiSession Session() => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(":memory:"), TextWriter.Null, _fake.CreateHandler);

    private string WriteConfig(string retrieval, string name = "c")
    {
        var path = _folder.File($"{name}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "{{name}}",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256 }, "embedding": "embed" },
              "retrieval": {{retrieval}}
            }
            """);
        return path;
    }

    private Task<int> RunAsync(params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }
}
