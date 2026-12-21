using DocSearch.AI.Caching;
using DocSearch.AI.Chat;
using DocSearch.AI.Providers;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Lab.Eval;
using DocSearch.Lab.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;
using Microsoft.Extensions.AI;

namespace DocSearch.UnitTests.Lab;

/// <summary>The agentic answer mode (I12, spec 06 §6, EXP-12) through the OpenAI client of the fake provider.</summary>
public sealed class AgentTests : IDisposable
{
    private const string Bran = "oz/en/c17/p010";

    /// <summary>A final answer that also parses as a judge grade and a claim list.</summary>
    private const string UniversalAnswer =
        """{"answerable":true,"answer":"He gave him bran brains [oz/en/c17/p010].","citations":["oz/en/c17/p010"],"language":"en","reason":"Matches.","grade":2,"claims":[{"claim":"bran brains","supported":true,"paragraphs":["oz/en/c17/p010"]}]}""";

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new() { ChatAnswer = UniversalAnswer };
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_agent_runs_the_tools_of_a_round_and_answers_from_everything_they_showed()
    {
        using var session = Session();
        var pipeline = await PipelineAsync(session, steps: 3);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(
            ("search", """{"query":"Wizard bran brains Scarecrow","book":"oz"}"""),
            ("read", """{"id":"oz/en/c17/p010","n":"2"}"""),
            ("search", """{"query":"  "}"""),
            ("search", """{"query":"Kansas","book":"narnia"}""")));
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("open", "{}"), ("read", """{"id":"p1"}""")));

        var result = await pipeline.AskAsync(new SearchQuery("q1", "What brains did the Wizard give the Scarecrow?", "en"), Ct);

        var trace = result.Agent.ShouldNotBeNull();
        (trace.Steps, trace.LimitHit, trace.Searches, trace.Reads).ShouldBe((2, false, 3, 2));
        trace.ModelCalls.Select(c => c.Kind).ShouldBe(["tools", "tools", "tools"]);
        trace.ModelCalls[^1].Text.ShouldBe(UniversalAnswer);
        var calls = trace.ToolCalls;
        calls.Select(c => (c.Step, c.Tool)).ShouldBe([(1, "search"), (1, "read"), (1, "search"), (1, "search"), (2, "open"), (2, "read")]);
        calls[0].Arguments.ShouldBe("""{"query":"Wizard bran brains Scarecrow","book":"oz"}""");
        calls[0].Passages.ShouldNotBeEmpty();
        calls[0].Error.ShouldBeNull();
        calls[2].Error.ShouldBe("search needs \"query\": the words to search for.");
        calls[3].Error.ShouldBe("there is no book 'narnia'; books: oz (or leave \"book\" out).");
        calls[4].Error.ShouldBe("there is no tool 'open'; the tools are search and read.");
        calls[5].Error.ShouldStartWith("'p1' is not a paragraph id");

        result.Context.ParagraphIds.ShouldContain(Bran);
        result.Context.Passages.Select(p => p.Chunk.Id).ShouldBe(calls.SelectMany(c => c.Passages));
        result.Checked.Citations.ShouldBe([Bran]);
        result.Answer.Answer.Answerable.ShouldBeTrue();
        (result.Answer.Attempts, result.Answer.InputTokens, result.Answer.OutputTokens).ShouldBe((1, 120L, 30L));
        result.ToolTime.ShouldNotBeNull();

        var bodies = _fake.Requests.Where(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal)).Select(r => r.Body).ToList();
        bodies.Count.ShouldBe(3);
        bodies[0].ShouldContain("\"tools\":[");
        bodies[0].ShouldContain("\"name\":\"search\"");
        bodies[0].ShouldContain("Search only this book.");
        bodies[0].ShouldContain("at most 3 rounds");
        bodies[0].ShouldContain("Question: What brains did the Wizard give the Scarecrow?");
        bodies[1].ShouldContain("\"role\":\"tool\"");
        bodies[1].ShouldContain("Passage 1: The Wonderful Wizard of Oz");
        bodies[1].ShouldContain("Error: search needs");
        bodies.ShouldAllBe(b => !b.Contains("json_schema", StringComparison.Ordinal));

        // Every call of the agent, tool rounds included, comes from the cache the second time.
        var again = await pipeline.AskAsync(new SearchQuery("q1", "What brains did the Wizard give the Scarecrow?", "en"), Ct);
        _fake.Count("/chat/completions").ShouldBe(3);
        again.Agent!.ToolCalls.Select(c => c.Passages).ShouldBe(calls.Select(c => c.Passages));
        again.Checked.Citations.ShouldBe([Bran]);
    }

    [Fact]
    public async Task The_step_limit_asks_for_the_answer_without_tools_and_a_bad_answer_ends_in_the_fallback()
    {
        using var session = Session();
        var pipeline = await PipelineAsync(session, steps: 1);
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(
            ("search", """{"query":"bran"}"""), ("search", """{"query":"pins"}"""), ("search", """{"query":"needles"}"""), ("search", """{"query":"head"}"""), ("search", """{"query":"straw"}""")));
        _fake.ChatAnswers.Enqueue("not json");
        _fake.ChatAnswers.Enqueue("""{"answerable":true,"answer":"","citations":[],"language":"en"}""");

        var result = await pipeline.AskAsync(new SearchQuery("q2", "What brains?", "en"), Ct);

        var trace = result.Agent.ShouldNotBeNull();
        (trace.Steps, trace.LimitHit).ShouldBe((1, true));
        trace.ToolCalls.Count.ShouldBe(5);
        trace.ToolCalls[4].Error.ShouldStartWith($"at most {AgentAnswerer.MaxCallsPerStep} tool calls in one round");
        trace.ModelCalls.Select(c => (c.Step, c.Kind)).ShouldBe([(1, "tools"), (2, "answer")]);
        result.Answer.Failed.ShouldBeTrue();
        result.Answer.Answer.Answer.ShouldBe(LlmAnswerer.FallbackAnswer);
        result.Answer.Attempts.ShouldBe(2);
        result.Answer.Problems.ShouldContain(p => p.StartsWith("answer: \"answer\" is empty", StringComparison.Ordinal));

        var last = _fake.Requests.Last().Body;
        last.ShouldContain("The step limit is reached");
        last.ShouldContain("json_schema");
        last.ShouldNotContain("\"tools\":[");
    }

    [Fact]
    public async Task A_reply_that_is_not_an_answer_is_asked_again_with_the_schema()
    {
        using var session = Session();
        var pipeline = await PipelineAsync(session, steps: 6);
        _fake.ChatAnswers.Enqueue("He got bran brains.");

        var result = await pipeline.AskAsync(new SearchQuery("q3", "What brains?", "en"), Ct);

        var trace = result.Agent.ShouldNotBeNull();
        (trace.Steps, trace.LimitHit, trace.ToolCalls.Count).ShouldBe((0, false, 0));
        trace.ModelCalls.Select(c => c.Kind).ShouldBe(["tools", "answer"]);
        result.Answer.Attempts.ShouldBe(2);
        result.Answer.Failed.ShouldBeFalse();
        result.Context.Passages.ShouldBeEmpty();
        result.Checked.Hallucinated.ShouldBe([Bran]); // nothing was shown, so the citation is not valid
        _fake.Requests.Last().Body.ShouldContain("Your answer has problems");
    }

    [Theory]
    [InlineData("{\"a\":1}", "{\"a\":1}")]
    [InlineData("The passages answer it.\n\n```json\n{\"a\":1}\n```", "{\"a\":1}")]
    [InlineData("```json\n{\"a\":1}\n```\nDone.", "{\"a\":1}")]
    [InlineData("Answer: {\"a\":{\"b\":2}} as asked", "{\"a\":{\"b\":2}}")]
    [InlineData("He got bran brains.", "He got bran brains.")]
    public void The_json_of_a_final_reply_is_taken_from_the_text_around_it(string reply, string json) =>
        AgentAnswerer.JsonPart(reply).ShouldBe(json);

    [Fact]
    public void Calls_with_tools_are_cached_under_a_key_that_includes_the_tools()
    {
        ChatMessage[] messages = [new(ChatRole.User, "Q")];
        var plain = new ChatOptions { Temperature = 0 };
        var search = AIFunctionFactory.CreateDeclaration("search", "Search.", System.Text.Json.JsonSerializer.SerializeToElement(new { type = "object" }));
        var read = AIFunctionFactory.CreateDeclaration("read", "Read.", System.Text.Json.JsonSerializer.SerializeToElement(new { type = "object" }));
        var withTools = new ChatOptions { Temperature = 0, Tools = [search] };

        ResponseCachingChatClient.IsCacheable(withTools).ShouldBeTrue();
        ResponseCachingChatClient.IsCacheable(new ChatOptions { Temperature = 0, Tools = [AIFunctionFactory.Create(() => 1, "f")] }).ShouldBeTrue();
        var key = ResponseCachingChatClient.Key("e", "m", messages, plain);
        key.ShouldBe(ResponseCachingChatClient.Key("e", "m", messages, new ChatOptions { Temperature = 0, Tools = [] }));
        ResponseCachingChatClient.Key("e", "m", messages, withTools).ShouldNotBe(key);
        ResponseCachingChatClient.Key("e", "m", messages, withTools).ShouldNotBe(ResponseCachingChatClient.Key("e", "m", messages, new ChatOptions { Temperature = 0, Tools = [search, read] }));
        ResponseCachingChatClient.Key("e", "m", messages, withTools)
            .ShouldNotBe(ResponseCachingChatClient.Key("e", "m", messages, new ChatOptions { Temperature = 0, Tools = [search], ToolMode = ChatToolMode.RequireAny }));
    }

    [Fact]
    public async Task Ask_prints_the_trace_and_the_answers_eval_reports_what_the_agent_did()
    {
        var agent = WriteConfig("agent", """{ "method": "agent", "profile": "chat", "steps": 2 }""");
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"bran brains"}""")));

        (await RunAsync("ask", "What brains?", "-c", agent)).ShouldBe(0, _error.ToString());
        var printed = _output.ToString();
        printed.ShouldContain("He gave him bran brains [1].");
        printed.ShouldContain("agent chat agent.v1 steps 2: ");
        printed.ShouldContain("Agent: rounds 1, searches 1, reads 0");
        printed.ShouldContain("  1. search {\"query\":\"bran brains\"} -> ");

        var golden = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            golden,
            [GoldenSetValidatorTests.Question(), GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-003") with { Evidence = [] }],
            Ct);
        var rag = WriteConfig("rag", """{ "profile": "chat" }""");
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"Scarecrow brains"}"""), ("read", """{"id":"oz/en/c17/p010","n":1}""")));

        var code = await RunAsync("eval", "answers", "-c", agent, "-c", rag, "--file", golden, "--reports", _folder.Path, "-s", "test", "-l", "en", "-p", "1", "-j", "judge", "-e", "EXP-00", "--label", "agent");

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_agent.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await AnswerReport.LoadAsync(stem + ".json", Ct);
        var run = report.GetRun("agent");
        var first = run.Queries.Single(q => q.Query == "oz-001/en");
        first.Agent.ShouldNotBeNull().ToolCalls.Select(c => c.Tool).ShouldBe(["search", "read"]);
        first.TimingsMs.ShouldContainKey("tools");
        first.Metrics[AnswerMetrics.ContextRecall].ShouldBeGreaterThan(0); // the bran paragraph, read; the heart and the dish if the search found them
        first.Metrics[AnswerMetrics.ContextFull].ShouldBe(first.Metrics[AnswerMetrics.ContextRecall] == 1 ? 1 : 0);
        first.Metrics[AnswerMetrics.Correctness].ShouldBe(1);
        run.Prompt.ShouldBe("agent.v1");
        report.GetRun("rag").Queries.ShouldAllBe(q => q.Agent == null);

        var markdown = await File.ReadAllTextAsync(stem + ".md", Ct);
        markdown.ShouldContain("| `agent` | agent | chat (`fake-chat`) | `agent.v1` | ≤ 2 rounds; per search ≤ 10 passages / 2,000 new tokens | bm25");
        markdown.ShouldContain("## Agent");
        markdown.ShouldContain("| `agent` | 1.00 / 1 | 1.00 | 1.00 | 0 | 0 (0%) | 2.00 |"); // oz-003 asks the same text: its agent replays oz-001 from the cache
        markdown.ShouldContain("context-full");
    }

    private async Task<AnswerPipeline> PipelineAsync(LabAiSession session, int steps)
    {
        var config = PipelineConfigLoader.Load(WriteConfig("agent", $$"""{ "method": "agent", "profile": "chat", "steps": {{steps}} }"""));
        return await AnswerPipeline.BuildAsync(config, await TestCorpus.GetAsync(), null, session, TimeProvider.System, Ct);
    }

    /// <summary>A bm25 configuration over oz/en (no embeddings) with the given answer section.</summary>
    private string WriteConfig(string name, string answer)
    {
        var path = _folder.File($"{name}-config.json");
        File.WriteAllText(path, $$"""
            {
              "name": "{{name}}",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 },
              "answer": {{answer}}
            }
            """);
        return path;
    }

    private static AiOptions Options()
    {
        var options = TestAi.Options();
        options.ChatProfiles["judge"] = new ChatProfileOptions { Provider = "local", Model = "fake-chat", Temperature = 0 };
        return options;
    }

    private LabAiSession Session() => LabAi.Open(Options(), SqliteAiCache.Open(_folder.File("ai-cache.db")), _error, _fake.CreateHandler);

    private Task<int> RunAsync(params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: Ct);
    }
}
