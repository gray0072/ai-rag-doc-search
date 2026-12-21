using DocSearch.AI.Caching;
using DocSearch.Core.Answering;
using DocSearch.Core.Chunking;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using static DocSearch.UnitTests.Retrieval.RetrieverTests;

namespace DocSearch.UnitTests.Lab;

/// <summary>Chunk enrichment, query transformations and neighbor paragraphs (I09, EXP-08/09) with a fake provider.</summary>
public sealed class EnrichmentAndQueryTests : IDisposable
{
    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void An_index_prefix_is_indexed_before_the_match_and_survives_a_smaller_match()
    {
        var chunk = Chunk("oz/en/c01#001", "Dorothy lived in Kansas.", tokens: 6);
        chunk.IndexText.ShouldBe(chunk.MatchText);

        var enriched = chunk.WithIndexPrefix("  The Wonderful Wizard of Oz › Chapter I. The Cyclone ", 12);
        enriched.IndexText.ShouldBe("The Wonderful Wizard of Oz › Chapter I. The Cyclone\n\nDorothy lived in Kansas.");
        enriched.IndexTokens.ShouldBe(18);
        (enriched.Text, enriched.Tokens, enriched.Id).ShouldBe((chunk.Text, chunk.Tokens, chunk.Id));

        var matched = enriched.WithMatch(0, "Dorothy", 2);
        matched.IndexText.ShouldBe("The Wonderful Wizard of Oz › Chapter I. The Cyclone\n\nDorothy");
        enriched.WithIndexPrefix(" ", 5).IndexText.ShouldBe(chunk.MatchText);
        enriched.WithIndexPrefix(" ", 5).IndexTokens.ShouldBe(6);
    }

    [Fact]
    public async Task Book_chapter_headers_name_the_book_and_the_chapter_and_bm25_finds_them()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var chunk = PipelineFactory.CreateChunker(new ChunkingConfig { Strategy = "paragraph-pack", MaxTokens = 256 }).Split(oz).First(c => c.Chapter == 16);
        ChunkHeaders.For("book-chapter", oz, chunk).ShouldBe("The Wonderful Wizard of Oz › Chapter XV. The Discovery of Oz, the Terrible");
        ChunkHeaders.For("none", oz, chunk).ShouldBeEmpty();
        Should.Throw<ArgumentException>(() => ChunkHeaders.For("title", oz, chunk));

        var config = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "bm25" }""", index: """ "headers": "book-chapter" """));
        var index = await IndexBuilder.BuildAsync(config, corpus, null, null, TimeProvider.System, TestContext.Current.CancellationToken);
        index.Chunks.ShouldAllBe(c => c.IndexText.StartsWith("The Wonderful Wizard of Oz › ", StringComparison.Ordinal));
        index.Stats.Enrichment.ShouldBe("book-chapter");
        index.Stats.IndexedTokens.ShouldBe(index.Chunks.Sum(c => c.MatchTokens + c.IndexPrefixTokens));
        index.Stats.IndexedTokens.ShouldBeGreaterThan(index.Stats.Tokens);

        // The header makes every chunk of the chapter findable by the words of its title.
        var hits = (await index.Retriever.SearchAsync(new SearchQuery("q/en", "discovery", "en"), 500, TestContext.Current.CancellationToken)).Hits;
        index.Chunks.Where(c => c.Chapter == 16).Select(c => c.Id).Except(hits.Select(h => h.Chunk.Id)).ShouldBeEmpty();
    }

    [Fact]
    public async Task The_context_writer_sends_the_chapter_first_and_caches_every_context()
    {
        var corpus = await TestCorpus.GetAsync();
        var config = PipelineConfigLoader.Load(WriteConfig(
            """{ "mode": "dense" }""", index: """ "headers": "book-chapter", "context": { "profile": "chat", "parallel": 3 } """));
        config.Index.Context.ShouldBe(new ContextConfig { Profile = "chat", Prompt = "chunk-context.v1", Parallel = 3, MaxTokens = 160 });
        config.NeedsAi.ShouldBeTrue();
        _fake.ChatAnswer = " Dorothy and Toto are in the farmhouse \n when the cyclone comes. ";
        var path = _folder.File("ai-cache.db");

        using (var session = LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), TextWriter.Null, _fake.CreateHandler))
        {
            var index = await IndexBuilder.BuildAsync(config, corpus, null, session, TimeProvider.System, TestContext.Current.CancellationToken);
            var chunks = index.Chunks;
            _fake.Count("/chat/completions").ShouldBe(chunks.Count);
            chunks.ShouldAllBe(c => c.IndexPrefix.EndsWith("\nDorothy and Toto are in the farmhouse when the cyclone comes.", StringComparison.Ordinal));
            chunks[0].IndexPrefix.ShouldStartWith("The Wonderful Wizard of Oz › ");
            index.Stats.Enrichment.ShouldBe("book-chapter + context chat chunk-context.v1");
            index.Stats.ContextProblems.ShouldBe(0);

            var body = System.Text.Json.Nodes.JsonNode.Parse(_fake.Requests.First(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal)).Body)!;
            body["messages"]![0]!["content"]!.GetValue<string>().ShouldStartWith("You situate a passage of a book within its chapter");
            body["max_completion_tokens"]!.GetValue<int>().ShouldBe(160);
            var user = body["messages"]![1]!["content"]!.GetValue<string>();
            user.ShouldStartWith("<document>\nThe Wonderful Wizard of Oz\n");
            user.IndexOf("</document>", StringComparison.Ordinal).ShouldBeLessThan(user.IndexOf("<chunk>", StringComparison.Ordinal));
            user.ShouldEndWith("</chunk>");
        }

        var calls = _fake.Count("/chat/completions");
        using (var warm = LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), TextWriter.Null, _fake.CreateHandler))
        {
            await IndexBuilder.BuildAsync(config, corpus, null, warm, TimeProvider.System, TestContext.Current.CancellationToken);
            _fake.Count("/chat/completions").ShouldBe(calls);
        }
    }

    [Fact]
    public async Task An_empty_context_leaves_the_chunk_as_it_is_and_is_counted()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var chunks = PipelineFactory.CreateChunker(new ChunkingConfig { Strategy = "paragraph-pack", MaxTokens = 256 }).Split(oz).Where(c => c.Chapter == 2).Take(2).ToList();
        using var session = Session();
        var writer = new ChunkContextWriter(session.Providers.CreateChatClient("chat"), session.Prompts.Get("chunk-context"), 2, 100);
        _fake.ChatAnswers.Enqueue("The Munchkins greet Dorothy.");
        _fake.ChatAnswers.Enqueue("   ");

        var contexts = await writer.WriteAsync([oz], chunks, TestContext.Current.CancellationToken);

        contexts.ById.ShouldBe(new Dictionary<string, string> { [chunks[0].Id] = "The Munchkins greet Dorothy." });
        contexts.Problems.ShouldBe([$"{chunks[1].Id}: empty context"]);
        ChunkContextWriter.Document(oz, 2).ShouldStartWith("The Wonderful Wizard of Oz\nChapter I. The Cyclone\n\nDorothy lived");
    }

    [Fact]
    public async Task A_query_transformer_returns_the_texts_and_falls_back_to_the_question()
    {
        var corpus = await TestCorpus.GetAsync();
        using var session = Session();
        var multi = new LlmQueryTransformer(session.Providers.CreateChatClient("chat"), session.Prompts.Get("query-multi"), corpus.Editions, "multi-query", "chat", 2);
        multi.Name.ShouldBe("multi-query2 chat query-multi.v1");
        var query = new SearchQuery("q/ru", "Кто такой Тото?", "ru");

        _fake.ChatAnswers.Enqueue("""{"texts":["Who is Toto?","Toto, Dorothy's dog"]}""");
        var good = await multi.TransformAsync(query, TestContext.Current.CancellationToken);
        good.Texts.ShouldBe(["Who is Toto?", "Toto, Dorothy's dog"]);
        good.Problem.ShouldBeNull();
        var body = _fake.Requests.Last().Body;
        body.ShouldContain("Write 2 different search queries");
        body.ShouldContain("- oz: The Wonderful Wizard of Oz");
        body.ShouldContain("Кто такой Тото?");

        _fake.ChatAnswers.Enqueue("""{"texts":["Toto"]}""");
        _fake.ChatAnswers.Enqueue("""{"texts":["Toto","Toto",""]}""");
        var repaired = await multi.TransformAsync(query with { Id = "q2/ru", Text = "Тото?" }, TestContext.Current.CancellationToken);
        repaired.Texts.ShouldBe(["Toto"]);
        repaired.Problem.ShouldNotBeNull().ShouldContain("3 texts instead of 2");
        _fake.Requests.Last().Body.ShouldContain("1 texts instead of 2");

        var hyde = new LlmQueryTransformer(session.Providers.CreateChatClient("chat"), session.Prompts.Get("query-hyde"), corpus.Editions, "hyde", "chat", 1);
        _fake.ChatAnswers.Enqueue("not json");
        _fake.ChatAnswers.Enqueue("""{"texts":[]}""");
        var fallback = await hyde.TransformAsync(query with { Id = "q3/ru" }, TestContext.Current.CancellationToken);
        fallback.Texts.ShouldBe([query.Text]);
        fallback.Problem.ShouldNotBeNull().ShouldContain("0 texts instead of 1");
    }

    [Fact]
    public async Task The_pipeline_searches_each_text_fuses_them_and_reranks_with_the_question()
    {
        var a = Chunk("oz/en/c01#001", "A", start: 0);
        var b = Chunk("oz/en/c01#002", "B", start: 10);
        var c = Chunk("oz/en/c01#003", "C", start: 20);
        var candidates = new ScriptedRetriever(new Dictionary<string, SearchHit[]>
        {
            ["question"] = [new(a, 1), new(b, 0.5)],
            ["text 1"] = [new(c, 1), new(b, 0.5)],
            ["text 2"] = [new(b, 1)],
        });
        var reranker = new RecordingReranker();
        var stage = new QueryStage(new FixedTransformer(["text 1", "text 2", "question"], "partial"), Original: true);
        var pipeline = new RetrievalPipeline("p", candidates, null, reranker, 2, TimeProvider.System, stage);

        var result = await pipeline.SearchAsync(new SearchQuery("q/en", "question", "en"), 10, TestContext.Current.CancellationToken);

        candidates.Searched.Order(StringComparer.Ordinal).ShouldBe(["question", "text 1", "text 2"]); // the question once
        result.Hits.Select(h => h.Chunk).ShouldBe([b, a, c]); // b is in all three lists; the reranker keeps the order
        reranker.Questions.ShouldBe(["question"]);
        result.Timings.Select(t => t.Stage).ShouldBe(["transform", "search", "rerank"]);
        result.Problems.ShouldBe(["transform: partial"]);

        candidates.Searched.Clear();
        var replace = new RetrievalPipeline("p", candidates, null, null, 0, TimeProvider.System, new QueryStage(new FixedTransformer(["text 2"], null), Original: false));
        (await replace.SearchAsync(new SearchQuery("q/en", "question", "en"), 10, TestContext.Current.CancellationToken)).Hits.Select(h => h.Chunk).ShouldBe([b]);
        candidates.Searched.ShouldBe(["text 2"]);
    }

    [Fact]
    public void The_loader_fills_the_defaults_of_a_query_transformation()
    {
        var hyde = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense", "query": { "method": "hyde", "profile": "chat" } }"""));
        hyde.Retrieval.Query.ShouldBe(new QueryConfig { Method = "hyde", Profile = "chat", Prompt = "query-hyde.v1", Count = 1, Original = false });
        hyde.NeedsAi.ShouldBeTrue();
        var multi = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "bm25", "query": { "method": "multi-query", "profile": "chat", "count": 5 } }"""));
        multi.Retrieval.Query.ShouldBe(new QueryConfig { Method = "multi-query", Profile = "chat", Prompt = "query-multi.v1", Count = 5, Original = true });
        multi.NeedsAi.ShouldBeTrue();
        PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense", "query": { "method": "step-back", "profile": "chat" } }""")).Retrieval.Query!.Original.ShouldBe(true);
        var none = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "bm25", "query": { "method": "none" } }"""));
        none.Retrieval.Query.ShouldBeNull();
        none.NeedsAi.ShouldBeFalse();

        var run = new RunResult
        {
            Name = "m",
            Config = System.Text.Json.Nodes.JsonNode.Parse(PipelineConfigLoader.ToJson(multi))!.AsObject(),
            Index = new IndexStats("x", 0, 0, 0, 0, 0, 0, 0, null, null),
            Usage = [],
            QuerySeconds = 0,
            Summary = new Dictionary<string, Core.Evaluation.Estimate>(),
            Queries = [],
        };
        run.Pipeline.ShouldBe("bm25 (bm25 k1 1.2, b 0.75); query multi-query 5 chat query-multi.v1 +original");
    }

    [Theory]
    [InlineData("""{ "mode": "dense", "query": { "method": "magic", "profile": "chat" } }""", "", "Unknown query method 'magic'")]
    [InlineData("""{ "mode": "dense", "query": { "method": "hyde" } }""", "", "The 'hyde' query transformation needs 'profile'")]
    [InlineData("""{ "mode": "dense", "query": { "method": "rewrite", "profile": "chat", "count": 2 } }""", "", "'count' belongs to the 'multi-query' transformation.")]
    [InlineData("""{ "mode": "dense", "query": { "method": "multi-query", "profile": "chat", "count": 20 } }""", "", "'count' must be 1..10.")]
    [InlineData("""{ "mode": "dense" }""", """ "headers": "title" """, "Unknown headers 'title'")]
    [InlineData("""{ "mode": "dense" }""", """ "context": { "profile": "" } """, "'index.context' needs 'profile'")]
    [InlineData("""{ "mode": "dense" }""", """ "context": { "profile": "chat", "parallel": 0 } """, "'index.context' needs parallel ≥ 1")]
    public void Invalid_enrichment_and_query_settings_are_refused(string retrieval, string index, string error)
    {
        var path = WriteConfig(retrieval, index: index);
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path)).Message.ShouldContain(error);
    }

    [Fact]
    public void Neighbors_belong_to_rag_answers()
    {
        var path = WriteConfig("""{ "mode": "dense" }""", answer: """{ "profile": "chat", "neighbors": 2 }""");
        PipelineConfigLoader.Load(path).Answer!.Neighbors.ShouldBe(2);
        PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense" }""", answer: """{ "profile": "chat" }""")).Answer!.Neighbors.ShouldBe(0);
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense" }""", answer: """{ "method": "closed-book", "profile": "chat", "neighbors": 1 }""")))
            .Message.ShouldContain("'neighbors' belong to the 'rag' answer method");
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense" }""", answer: """{ "profile": "chat", "neighbors": -1 }""")))
            .Message.ShouldContain("'neighbors' must be 0..10.");
    }

    [Fact]
    public async Task Neighbors_add_whole_paragraphs_of_the_chapter_around_a_passage()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var chunks = new ParagraphPackChunker(256, 0, O200kTokenCounter.Instance).Split(oz).Where(c => c.Chapter == 17).ToList();
        var middle = chunks[2];
        var chapter = oz.Chapters[16].Paragraphs;
        var first = chapter.ToList().FindIndex(p => p.Id == middle.Paragraphs[0]);
        var last = chapter.ToList().FindIndex(p => p.Id == middle.Paragraphs[^1]);

        var plain = ContextAssembler.Segments(middle, oz);
        var wide = ContextAssembler.Segments(middle, oz, 2);
        wide.Select(s => s.Paragraph).ShouldBe([chapter[first - 2].Id, chapter[first - 1].Id, .. plain.Select(s => s.Paragraph), chapter[last + 1].Id, chapter[last + 2].Id]);
        wide[0].Text.ShouldBe(chapter[first - 2].Text.Trim());

        // At the start of the chapter there is nothing before; the neighbors count against the budget.
        ContextAssembler.Segments(chunks[0], oz, 3)[0].Paragraph.ShouldBe(chunks[0].Paragraphs[0]);
        var context = ContextAssembler.Assemble([middle], corpus.FindEdition, 10, 100_000, PassageOrders.Rank, O200kTokenCounter.Instance, 1);
        context.ParagraphIds.Count.ShouldBe(plain.Count + 2);
        context.Tokens.ShouldBeGreaterThan(ContextAssembler.Assemble([middle], corpus.FindEdition, 10, 100_000, PassageOrders.Rank, O200kTokenCounter.Instance).Tokens);
    }

    private LabAiSession Session() => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(":memory:"), TextWriter.Null, _fake.CreateHandler);

    private string WriteConfig(string retrieval, string index = "", string? answer = null)
    {
        var path = _folder.File($"c{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "c",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256 }, "embedding": "embed"{{(index.Length > 0 ? ", " + index : "")}} },
              "retrieval": {{retrieval}}{{(answer is null ? "" : $", \"answer\": {answer}")}}
            }
            """);
        return path;
    }

    private sealed class ScriptedRetriever(Dictionary<string, SearchHit[]> lists) : IRetriever
    {
        public System.Collections.Concurrent.ConcurrentBag<string> Searched { get; } = [];

        public string Name => "scripted";

        public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
        {
            Searched.Add(query.Text);
            return Task.FromResult(new RetrievalResult(lists[query.Text], [new StageTiming("search", TimeSpan.FromMilliseconds(query.Text.Length))]));
        }
    }

    private sealed class FixedTransformer(IReadOnlyList<string> texts, string? problem) : IQueryTransformer
    {
        public string Name => "fixed";

        public Task<QueryExpansion> TransformAsync(SearchQuery query, CancellationToken cancellationToken) => Task.FromResult(new QueryExpansion(texts, problem));
    }

    private sealed class RecordingReranker : IReranker
    {
        public List<string> Questions { get; } = [];

        public string Name => "recording";

        public Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken)
        {
            Questions.Add(query.Text);
            return Task.FromResult(new RerankResult(candidates));
        }
    }
}
