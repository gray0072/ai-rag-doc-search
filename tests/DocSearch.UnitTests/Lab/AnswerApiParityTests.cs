using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Core.Answering;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary>
/// <c>lab eval answers --api</c> (spec 09 §6, I15) against a fake <c>POST /api/ask</c>: the fake service answers with
/// the lab's own pipeline over the same AI cache (as the real service does) and returns the response JSON of spec 09 §4.
/// No network, no service.
/// </summary>
public sealed class AnswerApiParityTests : IDisposable
{
    private const string Api = "http://127.0.0.1:5999/";

    /// <summary>One answer that parses as an answer and as a judge grade.</summary>
    private const string UniversalAnswer =
        """{"answerable":true,"answer":"He gave him bran brains [oz/en/c17/p010].","citations":["oz/en/c17/p010"],"language":"en","reason":"Matches in part.","grade":1,"claims":[{"claim":"bran brains","supported":true,"paragraphs":["oz/en/c17/p010"]}]}""";

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new() { ChatAnswer = UniversalAnswer };
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly List<JsonObject> _requests = [];
    private readonly Dictionary<string, AnswerPipeline> _services = new(StringComparer.Ordinal);
    private LabAiSession? _serviceAi;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _serviceAi?.Dispose();
        _output.Dispose();
        _error.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_api_runs_rebuild_the_context_and_trace_and_match_the_in_memory_runs()
    {
        var golden = await WriteGoldenSetAsync();
        var agent = await WriteConfigAsync("agent", """{ "method": "agent", "profile": "chat", "steps": 3 }""");
        var rag = await WriteConfigAsync("rag", """{ "profile": "chat", "order": "book", "neighbors": 1 }""");
        _fake.ChatAnswers.Enqueue(FakeOpenAIProvider.ToolCalls(("search", """{"query":"Scarecrow brains"}"""), ("read", """{"id":"oz/en/c01/p002","n":2}""")));

        var code = await RunAsync(Serve(), "eval", "answers", "-c", agent, "-c", rag, "--api", Api, "--file", golden, "--reports", _folder.Path,
            "-s", "test", "-l", "en", "ru", "-p", "1", "-j", "judge", "-e", "EXP-M5", "--label", "parity");

        code.ShouldBe(0, _error.ToString());
        _requests.Count.ShouldBe(8); // 2 configurations × 2 questions × en, ru
        _requests.Take(4).ShouldAllBe(r => r["method"]!.GetValue<string>() == "agent" && r["books"] == null && r["conversationId"] == null);
        _requests.Skip(4).ShouldAllBe(r => r["method"]!.GetValue<string>() == "rag");
        _requests.Select(r => r["language"]!.GetValue<string>()).ShouldBe(["en", "ru", "en", "ru", "en", "ru", "en", "ru"]);

        var stem = Directory.GetFiles(_folder.Path, "*_EXP-M5_parity.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await AnswerReport.LoadAsync(stem + ".json", Ct);
        report.Runs.Select(r => r.Name).ShouldBe(["agent", "agent@api", "rag", "rag@api"]);
        report.GetRun("agent").Api.ShouldBeNull();
        report.GetRun("agent@api").Api.ShouldBe(new ApiAnswerRun(Api, "agent", new ApiAnswerConfiguration(
            "agent", "evals/configs/agent.json", "paragraph-pack-256-o1", "embed", "chat", "agent.v1")));
        report.GetRun("rag@api").Api!.Configuration.Prompt.ShouldBe("answer.v1");

        foreach (var name in new[] { "agent", "rag" })
        {
            var local = report.GetRun(name).Queries;
            var remote = report.GetRun(name + "@api").Queries;
            remote.Count.ShouldBe(local.Count);
            for (var i = 0; i < local.Count; i++)
            {
                AnswerReportWriter.Differences(local[i], remote[i]).ShouldBeEmpty($"{name} {local[i].Query}");
                remote[i].ContextHash.ShouldBe(local[i].ContextHash);
                remote[i].Passages.ShouldBe(local[i].Passages);
                remote[i].TimingsMs.ShouldContainKey("http");
            }
        }

        var first = report.GetRun("agent@api").Queries.First(q => q.Query == "oz-001/en");
        first.ContextHash.ShouldNotBeNull();
        var trace = first.Agent.ShouldNotBeNull();
        trace.ToolCalls.Select(c => c.Tool).ShouldBe(["search", "read"]);
        first.Passages.ShouldContain(p => p.StartsWith("read:", StringComparison.Ordinal));
        (trace.Steps, trace.LimitHit).ShouldBe((1, false));
        trace.ModelCalls.Select(c => (c.Step, c.Kind)).ShouldBe([(1, "tools"), (2, "tools")]);
        first.TimingsMs.ShouldContainKey("tools");
        report.GetRun("rag@api").Queries.ShouldAllBe(q => q.Agent == null && q.TimingsMs.ContainsKey("retrieve"));
        report.GetRun("agent@api").Usage.ShouldAllBe(u => u.Profile == "judge"); // the lab's own calls: the judge, all cached

        var markdown = await File.ReadAllTextAsync(stem + ".md", Ct);
        markdown.ShouldContain("| API | `agent@api`: `POST http://127.0.0.1:5999/api/ask` (JSON, method `agent`, the golden language, no book filter); the service reported configuration `agent`");
        markdown.ShouldContain("## API parity: `agent@api` against `agent`");
        markdown.ShouldContain("| 4 | 4 | 4 | 4 | 4 | 4 | 0 |");
        markdown.ShouldContain("## API parity: `rag@api` against `rag`");
    }

    [Fact]
    public async Task A_different_answer_is_listed_with_what_differs()
    {
        var golden = await WriteGoldenSetAsync();
        var rag = await WriteConfigAsync("rag", """{ "profile": "chat" }""");

        var code = await RunAsync(Serve(body =>
        {
            if (body["language"]!.GetValue<string>() == "en")
            {
                body["answer"]!["text"] = "Something else [oz/en/c99/p001].";
                body["citations"] = new JsonArray();
                body["invalidCitations"] = new JsonArray("oz/en/c99/p001");
            }
        }), "eval", "answers", "-c", rag, "--api", Api, "--file", golden, "--reports", _folder.Path, "-s", "test", "-l", "en", "ru", "-p", "1", "--no-judge", "-e", "EXP-M5", "--label", "diff");

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-M5_diff.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await AnswerReport.LoadAsync(stem + ".json", Ct);
        var en = report.GetRun("rag@api").Queries.First(q => q.Query == "oz-001/en");
        en.Hallucinated.ShouldBe(["oz/en/c99/p001"]);
        en.Citations.ShouldBeEmpty();
        var markdown = await File.ReadAllTextAsync(stem + ".md", Ct);
        markdown.ShouldContain("| 4 | 2 | 2 | 4 | 4 |");
        markdown.ShouldContain("| oz-001/en | answer, citations");
        markdown.ShouldContain("| He gave him bran brains [oz/en/c17/p010]. | Something else [oz/en/c99/p001]. |");
    }

    [Fact]
    public async Task A_service_with_another_configuration_or_other_passages_is_refused()
    {
        var golden = await WriteGoldenSetAsync();
        var rag = await WriteConfigAsync("rag", """{ "profile": "chat" }""");

        (await RunAsync(Serve(body => body["configuration"]!["prompt"] = "answer.v2"), "eval", "answers", "-c", rag, "--api", Api, "--file", golden, "-s", "test", "-l", "en", "-p", "1", "--no-judge")).ShouldBe(2);
        _error.ToString().ShouldContain("answers 'rag' with another configuration (evals/configs/rag.json): prompt 'answer.v2', expected 'answer.v1'.");

        _error.GetStringBuilder().Clear();
        (await RunAsync(Serve(body => body["passages"]![0]!["text"] = "Passage 1: changed"), "eval", "answers", "-c", rag, "--api", Api, "--file", golden, "-s", "test", "-l", "en", "-p", "1", "--no-judge")).ShouldBe(2);
        _error.ToString().ShouldContain("is not the text the lab renders from its paragraphs");

        _error.GetStringBuilder().Clear();
        (await RunAsync(Serve(body => body["passages"]![0]!["chunkId"] = "oz/en/c99#001"), "eval", "answers", "-c", rag, "--api", Api, "--file", golden, "-s", "test", "-l", "en", "-p", "1", "--no-judge")).ShouldBe(2);
        _error.ToString().ShouldContain("The API returned chunk oz/en/c99#001");
    }

    [Fact]
    public async Task An_error_of_the_service_stops_the_run_busy_answers_are_asked_again_and_bad_options_are_refused()
    {
        var golden = await WriteGoldenSetAsync();
        var rag = await WriteConfigAsync("rag", """{ "profile": "chat" }""");
        var closedBook = await WriteConfigAsync("closed", """{ "profile": "chat", "method": "closed-book" }""");
        var serve = Serve();
        var busy = 1;
        Task<HttpResponseMessage> Answer(JsonObject request)
        {
            if (busy-- > 0)
            {
                return Task.FromResult(Problem(HttpStatusCode.TooManyRequests, "tooManyRequests"));
            }

            return request["question"]!.GetValue<string>().StartsWith("Что", StringComparison.Ordinal)
                ? Task.FromResult(Problem(HttpStatusCode.ServiceUnavailable, "indexNotReady"))
                : serve(request);
        }

        (await RunAsync(Answer, "eval", "answers", "-c", rag, "--api", Api, "--file", golden, "-s", "test", "-l", "en", "ru", "-p", "1", "--no-judge")).ShouldBe(3, _error.ToString());
        _error.ToString().ShouldContain("503 Service Unavailable: {\"title\":\"indexNotReady\",\"code\":\"indexNotReady\"}");
        _requests.Count.ShouldBe(3); // 429, then en, then ru

        (await RunAsync(serve, "eval", "answers", "-c", rag, "--api", Api, "--cold", "--file", golden)).ShouldBe(2);
        (await RunAsync(serve, "eval", "answers", "-c", rag, "--api", "127.0.0.1:5190", "--file", golden)).ShouldBe(2);
        (await RunAsync(serve, "eval", "answers", "-c", closedBook, "--api", Api, "--file", golden)).ShouldBe(2);
        _error.ToString().ShouldContain("The service answers with 'rag' or 'agent', not 'closed-book' (closed).");
    }

    /// <summary>
    /// The fake service: answers each request with the lab's pipeline of the configuration the request's method names
    /// (over the test's AI cache, so the in-memory run's answers are cache hits), as JSON of spec 09 §4; <paramref name="change"/>
    /// edits the body before it is sent.
    /// </summary>
    private Func<JsonObject, Task<HttpResponseMessage>> Serve(Action<JsonObject>? change = null) => async request =>
    {
        var method = request["method"]!.GetValue<string>();
        var service = _services[method];
        var language = request["language"]!.GetValue<string>();
        var asked = await service.AskAsync(new SearchQuery("api", request["question"]!.GetValue<string>(), language), Ct);
        var config = service.Config;
        var steps = asked.Agent?.ToolCalls
            ?? [new AgentToolCall(1, AgentTools.Search, "{}", [.. asked.Context.Passages.Select(p => p.Chunk.Id)], asked.Context.Tokens, 1)];
        var body = JsonSerializer.SerializeToNode(
            new
            {
                question = request["question"]!.GetValue<string>(),
                language,
                method,
                configuration = new
                {
                    name = config.Name,
                    file = $"evals/configs/{config.Name}.json",
                    chunking = service.Index!.Stats.Chunker,
                    embedding = config.Index.Embedding,
                    answerProfile = config.Answer!.Profile,
                    prompt = config.Answer.Prompt,
                },
                answer = new { answerable = asked.Answer.Answer.Answerable, text = asked.Answer.Answer.Answer, language = asked.Answer.Answer.Language, failed = asked.Answer.Failed },
                citations = asked.Checked.Citations.Select(id => new { id }),
                invalidCitations = asked.Checked.Hallucinated,
                uncited = asked.Checked.Uncited,
                misquotes = asked.Checked.Misquotes,
                passages = asked.Context.Passages.Select(p => new
                {
                    number = p.Number,
                    chunkId = p.Chunk.Id,
                    edition = p.Chunk.Edition,
                    paragraphIds = p.Segments.Select(s => s.Paragraph.ToString()).Distinct(),
                    start = p.Chunk.Start,
                    end = p.Chunk.End,
                    tokens = p.Tokens,
                    text = p.Text,
                }),
                steps = steps.Select(s => new { step = s.Step, tool = s.Tool, arguments = s.Arguments, passages = s.Passages, tokens = s.Tokens, ms = s.Ms, error = s.Error }),
                usage = new
                {
                    modelCalls = asked.Agent?.ModelCalls.Count ?? asked.Answer.Attempts,
                    inputTokens = asked.Answer.InputTokens,
                    outputTokens = asked.Answer.OutputTokens,
                    cachedInputTokens = asked.Answer.CachedInputTokens,
                    costUsd = (decimal?)null,
                },
                timings = asked.Agent is null
                    ? new[] { new { stage = "retrieve", ms = 1.0 }, new { stage = "answer", ms = 2.0 } }
                    : [new { stage = "model", ms = 2.0 }, new { stage = "tools", ms = 1.0 }],
                totalMs = 4.0,
                problems = asked.Answer.Problems.Count > 0 ? asked.Answer.Problems : null,
            },
            JsonSerializerOptions.Web)!.AsObject();
        change?.Invoke(body);
        return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
    };

    private static HttpResponseMessage Problem(HttpStatusCode status, string code) => new(status)
    {
        Content = new StringContent($$"""{"title":"{{code}}","code":"{{code}}"}""", Encoding.UTF8, "application/problem+json"),
    };

    private async Task<string> WriteGoldenSetAsync()
    {
        var path = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(path, [GoldenSetValidatorTests.Question(), GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", "oz-002")], Ct);
        return path;
    }

    /// <summary>A bm25 configuration over oz/en (no embedding calls) with the given answer section; the service of its method answers with it.</summary>
    private async Task<string> WriteConfigAsync(string name, string answer)
    {
        var path = _folder.File($"{name}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "{{name}}",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 }, "embedding": "embed" },
              "retrieval": { "mode": "bm25", "k": 10 },
              "answer": {{answer}}
            }
            """);
        var config = PipelineConfigLoader.Load(path);
        if (config.Answer!.Method is "rag" or "agent")
        {
            _serviceAi ??= Session();
            _services[config.Answer.Method] = await AnswerPipeline.BuildAsync(config, await TestCorpus.GetAsync(), null, _serviceAi, TimeProvider.System, Ct);
        }

        return path;
    }

    private static AiOptions Options()
    {
        var options = TestAi.Options();
        options.ChatProfiles["judge"] = new ChatProfileOptions { Provider = "local", Model = "fake-chat", Temperature = 0 };
        return options;
    }

    private LabAiSession Session() => LabAi.Open(Options(), SqliteAiCache.Open(_folder.File("ai-cache.db")), TextWriter.Null, _fake.CreateHandler);

    private Task<int> RunAsync(Func<JsonObject, Task<HttpResponseMessage>> api, params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory, apiTransport: () => new FakeApi(this, api))
            .Parse(args).InvokeAsync(cancellationToken: Ct);
    }

    /// <summary>Answers <c>POST /api/ask</c> and records each request body.</summary>
    private sealed class FakeApi(AnswerApiParityTests test, Func<JsonObject, Task<HttpResponseMessage>> respond) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Method.ShouldBe(HttpMethod.Post);
            request.RequestUri!.AbsolutePath.ShouldBe("/api/ask");
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
            test._requests.Add(body);
            return await respond(body);
        }
    }
}
