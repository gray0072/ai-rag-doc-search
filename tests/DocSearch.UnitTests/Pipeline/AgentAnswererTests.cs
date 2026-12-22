using System.Collections.Concurrent;
using DocSearch.AI.Caching;
using DocSearch.AI.Prompts;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using DocSearch.UnitTests.AI;

namespace DocSearch.UnitTests.Pipeline;

/// <summary>
/// The shared answer side (I15, ADR-0008) over a plain <see cref="PipelineAi"/>, as the service creates it: the answer
/// factory, the agent's observer and its token budget. The lab's agent runs are in <c>Lab/AgentTests</c>.
/// </summary>
public sealed class AgentAnswererTests : IDisposable
{
    private const string Answer =
        """{"answerable":true,"answer":"He gave him bran brains [oz/en/c17/p010].","citations":["oz/en/c17/p010"],"language":"en"}""";

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new() { ChatAnswer = Answer };
    private readonly List<SqliteAiCache> _caches = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        foreach (var cache in _caches)
        {
            cache.Dispose();
        }

        _folder.Dispose();
    }

    [Fact]
    public async Task The_observer_sees_every_model_call_and_tool_call_in_trace_order()
    {
        using var providers = Providers();
        var config = Config("agent", """{ "method": "agent", "profile": "chat", "steps": 3 }""");
        var editions = await EditionsAsync("oz/en");
        var agent = AnswerFactory.CreateAgent(config, Ai(providers), Retriever(editions), editions, TimeProvider.System);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"Wizard bran brains"}"""), ("read", """{"id":"oz/en/c17/p010","n":1}""")));
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("open", "{}")));
        var observer = new RecordingObserver();

        var result = await agent.AnswerAsync(new SearchQuery("q1", "What brains?", "en"), new AgentRunOptions { Observer = observer }, Ct);

        observer.Events.Select(e => e.Label).ShouldBe(["model 1 tools", "tool 1 search", "tool 1 read", "model 2 tools", "tool 2 open", "model 3 tools"]);
        var trace = result.Trace;
        observer.Events.Select(e => e.Call).OfType<AgentModelCall>().ShouldBe(trace.ModelCalls);
        observer.Events.Select(e => e.Call).OfType<AgentToolCall>().ShouldBe(trace.ToolCalls);
        (trace.LimitHit, result.Answer.Failed, result.Answer.Problems.Count).ShouldBe((false, false, 0));
    }

    [Fact]
    public async Task An_observed_run_sends_the_same_requests_as_a_plain_run()
    {
        async Task<IReadOnlyList<string>> RunAsync(AgentRunOptions? options)
        {
            using var providers = Providers(); // a new cache: every call goes to the fake
            var config = Config("agent", """{ "method": "agent", "profile": "chat", "steps": 2 }""");
            var editions = await EditionsAsync("oz/en");
            var agent = AnswerFactory.CreateAgent(config, Ai(providers), Retriever(editions), editions, TimeProvider.System);
            _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"bran"}""")));
            _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"pins"}""")));
            var skip = _fake.Requests.Count;
            var query = new SearchQuery("q", "What brains?", "en");
            _ = options is null ? await agent.AnswerAsync(query, Ct) : await agent.AnswerAsync(query, options, Ct);
            return [.. _fake.Requests.Skip(skip).Select(r => r.Body)];
        }

        var plain = await RunAsync(null);
        var observed = await RunAsync(new AgentRunOptions { Observer = new RecordingObserver(), MaxInputTokens = 1_000_000 });

        plain.Count.ShouldBe(3); // two tool rounds, then the step limit asks for the answer
        observed.ShouldBe(plain);
        plain[^1].ShouldContain("The step limit is reached");
    }

    [Fact]
    public async Task The_token_budget_stops_the_tool_calls_and_asks_for_the_answer()
    {
        using var providers = Providers();
        var config = Config("agent", """{ "method": "agent", "profile": "chat", "steps": 6 }""");
        var editions = await EditionsAsync("oz/en");
        var agent = AnswerFactory.CreateAgent(config, Ai(providers), Retriever(editions), editions, TimeProvider.System);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"bran"}""")));
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"pins"}""")));

        // The fake reports 40 input tokens per call: the budget is reached after the second round.
        var result = await agent.AnswerAsync(new SearchQuery("q", "What brains?", "en"), new AgentRunOptions { MaxInputTokens = 80 }, Ct);

        var trace = result.Trace;
        (trace.Steps, trace.LimitHit, trace.Searches).ShouldBe((2, true, 2));
        trace.ModelCalls.Select(c => (c.Step, c.Kind)).ShouldBe([(1, "tools"), (2, "tools"), (3, "answer")]);
        result.Answer.Problems.ShouldBe([AgentAnswerer.BudgetProblem]);
        result.Answer.Problems[0].ShouldBe("agent: token budget reached");
        (result.Answer.Failed, result.Answer.Attempts, result.Answer.InputTokens).ShouldBe((false, 1, 120L));
        var last = _fake.Requests.Last().Body;
        last.ShouldContain("The token budget is reached: no more tool calls.");
        last.ShouldContain("json_schema");
        last.ShouldNotContain("\"tools\":[");

        await Should.ThrowAsync<ArgumentOutOfRangeException>(() => agent.AnswerAsync(new SearchQuery("q", "What?", "en"), new AgentRunOptions { MaxInputTokens = 0 }, Ct));
    }

    [Fact]
    public async Task A_run_is_an_invoke_agent_span_with_its_rounds_and_tool_calls_and_the_arguments_only_with_content_capture()
    {
        using var providers = Providers();
        var config = Config("agent", """{ "method": "agent", "profile": "chat", "steps": 3 }""");
        var editions = await EditionsAsync("oz/en");
        var agent = AnswerFactory.CreateAgent(config, Ai(providers), Retriever(editions), editions, TimeProvider.System);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"Wizard bran brains"}"""), ("read", """{"id":"oz/en/c17/p010","n":1}""")));
        using var spans = new SpanCollector(PipelineTelemetry.SourceName);

        var result = await agent.AnswerAsync(new SearchQuery("q1", "What brains did he get?", "en"), new AgentRunOptions(), Ct);

        var run = spans.Named("invoke_agent docsearch").ShouldHaveSingleItem();
        run.ParentSpanId.ShouldBe(spans.Root.SpanId);
        (run.GetTagItem("gen_ai.operation.name"), run.GetTagItem("docsearch.agent.model_calls"), run.GetTagItem("docsearch.agent.rounds"))
            .ShouldBe(("invoke_agent", (object)2, (object)1));
        run.GetTagItem("docsearch.answer.answerable").ShouldBe(true);
        run.GetTagItem("gen_ai.usage.input_tokens").ShouldBe(result.Answer.InputTokens);
        var rounds = spans.Named("agent.round").OrderBy(r => (int)r.GetTagItem("docsearch.agent.round")!).ToList();
        rounds.Select(r => r.GetTagItem("docsearch.agent.tool_calls")).ShouldBe([2, 0]);
        rounds.ShouldAllBe(r => r.ParentSpanId == run.SpanId);
        var search = spans.Named("execute_tool search").ShouldHaveSingleItem();
        var read = spans.Named("execute_tool read").ShouldHaveSingleItem();
        search.ParentSpanId.ShouldBe(rounds[0].SpanId);
        read.ParentSpanId.ShouldBe(rounds[0].SpanId);
        (search.GetTagItem("gen_ai.tool.name"), read.GetTagItem("gen_ai.tool.name")).ShouldBe(("search", "read"));
        read.GetTagItem("docsearch.tool.passages").ShouldBe(result.Trace.ToolCalls.Single(c => c.Tool == "read").Passages.Count);
        spans.TagValues.ShouldAllBe(v => !v.Contains("bran brains") && !v.Contains("What brains"));

        // With content capture the tool arguments are on the tool spans.
        using var captured = new SpanCollector(PipelineTelemetry.SourceName);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"needles and pins"}""")));
        await agent.AnswerAsync(new SearchQuery("q2", "What was in his head?", "en"), new AgentRunOptions { CaptureContent = true }, Ct);
        captured.Named("execute_tool search").ShouldHaveSingleItem().GetTagItem("gen_ai.tool.call.arguments").ShouldBe("""{"query":"needles and pins"}""");
    }

    [Fact]
    public async Task The_factory_builds_the_answerer_and_the_agent_of_a_configuration()
    {
        using var providers = Providers();
        var ai = Ai(providers);
        var editions = await EditionsAsync("oz/en", "alice/en");
        var retriever = new RecordingRetriever();
        var agentConfig = Config("agent", """{ "method": "agent", "profile": "chat", "steps": 4 }""", "\"oz/en\", \"alice/en\"");

        var agent = AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System);
        (agent.Name, agent.Steps, agent.PromptId).ShouldBe(("agent chat agent.v1 steps 4", 4, "agent.v1"));
        agent.Books.ShouldBe(["oz", "alice"]);
        AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System, maxSteps: 2).Steps.ShouldBe(2);
        AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System, maxSteps: 9).Steps.ShouldBe(4);
        AnswerFactory.CreateAnswerer(agentConfig, ai, TimeProvider.System).PromptId.ShouldStartWith("answer.v");

        var rag = Config("rag", """{ "profile": "chat" }""");
        var answerer = AnswerFactory.CreateAnswerer(rag, ai, TimeProvider.System);
        (answerer.Name, answerer.PromptId).ShouldBe(("rag chat answer.v1", "answer.v1"));
        Should.Throw<ArgumentException>(() => AnswerFactory.CreateAgent(rag, ai, retriever, editions, TimeProvider.System));
        Should.Throw<ArgumentException>(() => AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System, books: ["narnia"]));

        // A book filter: the agent names and reads only that book, and a search without a book is limited to it.
        var alice = AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System, books: ["alice"]);
        alice.Books.ShouldBe(["alice"]);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"rabbit"}"""), ("read", """{"id":"oz/en/c17/p010"}""")));
        var result = await alice.AnswerAsync(new SearchQuery("q", "Who is late?", "en"), Ct);
        retriever.Queries.ShouldHaveSingleItem().Books.ShouldNotBeNull().ShouldBe(["alice"]);
        result.Trace.ToolCalls[1].Error.ShouldNotBeNull();

        // All books of the configuration: no filter, as the lab runs it.
        retriever.Queries.Clear();
        var all = AnswerFactory.CreateAgent(agentConfig, ai, retriever, editions, TimeProvider.System, books: ["alice", "oz"]);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"rabbit"}""")));
        await all.AnswerAsync(new SearchQuery("q", "Who is late again?", "en"), Ct);
        retriever.Queries.ShouldHaveSingleItem().Books.ShouldBeNull();
    }

    [Theory]
    [InlineData("{\"a\":1}", "{\"a\":1}")]
    [InlineData("The passages answer it.\n\n```json\n{\"a\":1}\n```", "{\"a\":1}")]
    [InlineData("```json\n{\"a\":1}\n```\nDone.", "{\"a\":1}")]
    [InlineData("Answer: {\"a\":{\"b\":2}} as asked", "{\"a\":{\"b\":2}}")]
    [InlineData("He got bran brains.", "He got bran brains.")]
    public void The_json_of_a_final_reply_is_taken_from_the_text_around_it(string reply, string json) =>
        AgentAnswerer.JsonPart(reply).ShouldBe(json);

    private SqliteAiCache Cache()
    {
        var cache = SqliteAiCache.Open(":memory:");
        _caches.Add(cache);
        return cache;
    }

    private DocSearch.AI.Providers.AiProviders Providers() => TestAi.Providers(_fake, Cache());

    private static PipelineAi Ai(DocSearch.AI.Providers.AiProviders providers) => new(providers, new PromptLibrary());

    private static async Task<IReadOnlyList<Edition>> EditionsAsync(params string[] ids)
    {
        var corpus = await TestCorpus.GetAsync();
        return [.. ids.Select(id => corpus.FindEdition(id).ShouldNotBeNull())];
    }

    /// <summary>BM25 over the editions (no embeddings): the agent's searches find real passages.</summary>
    private static Bm25Retriever Retriever(IReadOnlyList<Edition> editions)
    {
        var chunker = PipelineFactory.CreateChunker(new ChunkingConfig { Strategy = "paragraph-pack", MaxTokens = 256, OverlapParagraphs = 1 });
        return new Bm25Retriever("bm25", [.. editions.SelectMany(chunker.Split)], 1.2, 0.75, TimeProvider.System);
    }

    private PipelineConfig Config(string name, string answer, string editions = "\"oz/en\"")
    {
        var path = _folder.File($"{name}-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "{{name}}",
              "editions": [{{editions}}],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 },
              "answer": {{answer}}
            }
            """);
        return PipelineConfigLoader.Load(path);
    }

    private sealed class RecordingObserver : IAgentObserver
    {
        public ConcurrentQueue<(string Label, object Call)> Events { get; } = new();

        public ValueTask ModelCalledAsync(AgentModelCall modelCall, CancellationToken cancellationToken)
        {
            Events.Enqueue(($"model {modelCall.Step} {modelCall.Kind}", modelCall));
            return ValueTask.CompletedTask;
        }

        public ValueTask ToolCalledAsync(AgentToolCall toolCall, CancellationToken cancellationToken)
        {
            Events.Enqueue(($"tool {toolCall.Step} {toolCall.Tool}", toolCall));
            return ValueTask.CompletedTask;
        }
    }

    private sealed class RecordingRetriever : IRetriever
    {
        public ConcurrentQueue<SearchQuery> Queries { get; } = new();

        public string Name => "recording";

        public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
        {
            Queries.Enqueue(query);
            return Task.FromResult(new RetrievalResult([], []));
        }
    }
}
