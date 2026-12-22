using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocSearch.Api.Modules.Answers;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Search;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using Microsoft.Extensions.DependencyInjection;

namespace DocSearch.IntegrationTests;

/// <summary>
/// One database with the imported books (fake 3072-dimension vectors) for the answer tests, and a fake provider that
/// tells the calls apart: a listwise rerank call gets the 20 passages reversed (as in <see cref="SearchApiFixture"/>), an
/// answer call (agent or RAG) the next step of the script of its question, and the refusal below when the question has
/// no script. A follow-up rewrite (<c>query-condense</c>) gets the next scripted rewrite of its follow-up, or the follow-up
/// unchanged. Switches make embeddings, chat calls or only rewrite calls fail, chat calls wait, or wait at a gate.
/// </summary>
public sealed partial class AnswersApiFixture(PostgresFixture postgres) : IAsyncLifetime
{
    public const int Dimensions = 3072;

    public const string Refusal = """{"answerable":false,"answer":"The passages do not say.","citations":[],"language":"en"}""";

    public FakeOpenAIProvider Fake { get; } = new() { Dimensions = Dimensions, ChatAnswer = Refusal };

    /// <summary>The scripted replies of the answer model per question, in order.</summary>
    public ConcurrentDictionary<string, ConcurrentQueue<Func<JsonNode, string>>> Scripts { get; } = new(StringComparer.Ordinal);

    public bool FailEmbeddings { get; set; }

    public bool FailChat { get; set; }

    /// <summary>The scripted replies of the rewrite model per follow-up, in order.</summary>
    public ConcurrentDictionary<string, ConcurrentQueue<string>> Rewrites { get; } = new(StringComparer.Ordinal);

    /// <summary>Rewrite calls (<c>query-condense</c>) get HTTP 500; the other chat calls are answered.</summary>
    public bool FailRewrite { get; set; }

    /// <summary>Every chat call waits this long first (it honors the request's cancellation).</summary>
    public TimeSpan ChatDelay { get; set; }

    /// <summary>When set, every chat call signals <see cref="ChatEntered"/> and waits for this task.</summary>
    public Task? ChatGate { get; set; }

    public TaskCompletionSource ChatEntered { get; set; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public DocSearchApiFactory Factory { get; private set; } = null!;

    public string ConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        Fake.ChatResponder = Respond;
        ConnectionString = await postgres.CreateDatabaseAsync($"answers_{Guid.NewGuid():N}");
        Factory = CreateFactory();
        using var client = await Factory.CreateAdminClientAsync();
        var import = await client.PostAsync("/api/admin/import", null, TestContext.Current.CancellationToken);
        import.StatusCode.ShouldBe(HttpStatusCode.OK, await import.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    /// <summary>Another API over the same database and fake provider, with other settings (and its own AI cache) and services.</summary>
    public DocSearchApiFactory CreateFactory(IReadOnlyDictionary<string, string?>? settings = null, Action<IServiceCollection>? configureServices = null) =>
        new(postgres, ConnectionString, settings, configureServices) { Transport = () => new SwitchHandler(this) { InnerHandler = Fake.CreateHandler() } };

    public void Script(string question, params Func<JsonNode, string>[] replies) => Scripts[question] = new ConcurrentQueue<Func<JsonNode, string>>(replies);

    public void Script(string question, params string[] replies) => Script(question, [.. replies.Select(r => (Func<JsonNode, string>)(_ => r))]);

    /// <summary>Scripts the rewrite of a follow-up: each reply is the raw text the model returns.</summary>
    public void ScriptRewrite(string followUp, params string[] replies) => Rewrites[followUp] = new ConcurrentQueue<string>(replies);

    /// <summary>The reply of the rewrite model that returns <paramref name="question"/>.</summary>
    public static string Standalone(string question) => new JsonObject { ["question"] = question }.ToJsonString();

    /// <summary>Whether a chat request is a follow-up rewrite (its response format is the standalone question).</summary>
    public static bool IsRewrite(JsonNode request) =>
        request["response_format"]?["json_schema"]?["name"]?.GetValue<string>() == "standalone_question";

    /// <summary>The follow-up of a rewrite request: the text inside its <c>&lt;follow-up&gt;</c> tag.</summary>
    public static string? FollowUpOf(JsonNode request)
    {
        var match = FollowUpPattern().Match(UserContent(request));
        return match.Success ? match.Groups["text"].Value : null;
    }

    /// <summary>The content of the first user message, as text.</summary>
    public static string UserContent(JsonNode request) =>
        request["messages"]!.AsArray().First(m => m?["role"]?.GetValue<string>() == "user")!["content"] switch
        {
            JsonValue value => value.GetValue<string>(),
            JsonArray parts => string.Concat(parts.Select(p => p?["text"]?.GetValue<string>())),
            _ => "",
        };

    /// <summary>The question of an answer call: after the last <c>Question: </c> of its first user message.</summary>
    public static string? QuestionOf(JsonNode request)
    {
        if (request["messages"]?.AsArray().Any(m => m?["role"]?.GetValue<string>() == "user") != true)
        {
            return null;
        }

        var content = UserContent(request);
        var at = content.LastIndexOf("Question: ", StringComparison.Ordinal);
        return at < 0 ? null : content[(at + "Question: ".Length)..].Trim();
    }

    /// <summary>The text of the first user message of a request.</summary>
    public static string UserText(JsonNode request) =>
        request["messages"]!.AsArray().First(m => m?["role"]?.GetValue<string>() == "user")!["content"]!.ToJsonString();

    /// <summary>The paragraph ids a request shows, in order.</summary>
    public static IReadOnlyList<string> ParagraphIds(string text) => [.. IdPattern().Matches(text).Select(m => m.Groups["id"].Value).Distinct(StringComparer.Ordinal)];

    public static string Answer(string text, string language = "en", params string[] citations) =>
        new JsonObject { ["answerable"] = true, ["answer"] = text, ["citations"] = new JsonArray([.. citations.Select(c => (JsonNode)c)]), ["language"] = language }
            .ToJsonString();

    public async ValueTask DisposeAsync() => await Factory.DisposeAsync();

    private string? Respond(JsonNode request)
    {
        if (request["response_format"]?["json_schema"]?["name"]?.GetValue<string>() == "ranking")
        {
            return $$"""{"ranking":[{{string.Join(",", Enumerable.Range(1, 20).Reverse())}}]}""";
        }

        if (IsRewrite(request))
        {
            var followUp = FollowUpOf(request) ?? "";
            return Rewrites.TryGetValue(followUp, out var rewrites) && rewrites.TryDequeue(out var rewrite) ? rewrite : Standalone(followUp);
        }

        return QuestionOf(request) is { } question && Scripts.TryGetValue(question, out var script) && script.TryDequeue(out var reply)
            ? reply(request)
            : null;
    }

    [GeneratedRegex(@"\[(?<id>[a-z-]+/[a-z]{2}/c\d+/p\d+)\]")]
    private static partial Regex IdPattern();

    [GeneratedRegex("""<follow-up language="[^"]*">(?<text>.*)</follow-up>""", RegexOptions.Singleline)]
    private static partial Regex FollowUpPattern();

    private sealed class SwitchHandler(AnswersApiFixture fixture) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var chat = path.EndsWith("/chat/completions", StringComparison.Ordinal);
            var failRewrite = false;
            if (chat && fixture.FailRewrite && request.Content is { } content)
            {
                // The body is buffered, so the inner handler reads it again.
                await content.LoadIntoBufferAsync(cancellationToken);
                failRewrite = IsRewrite(JsonNode.Parse(await content.ReadAsStringAsync(cancellationToken))!);
            }

            if ((fixture.FailEmbeddings && path.EndsWith("/embeddings", StringComparison.Ordinal)) || (fixture.FailChat && chat) || failRewrite)
            {
                return new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("""{"error":{"message":"down"}}""") };
            }

            if (chat && fixture.ChatGate is { } gate)
            {
                fixture.ChatEntered.TrySetResult();
                await gate.WaitAsync(cancellationToken);
            }

            if (chat && fixture.ChatDelay > TimeSpan.Zero)
            {
                await Task.Delay(fixture.ChatDelay, cancellationToken);
            }

            return await base.SendAsync(request, cancellationToken);
        }
    }
}

/// <summary>
/// <c>POST /api/ask</c> (spec 09 §4) over the imported books with scripted models: the agent's tool calls and answer,
/// RAG, the JSON response and the event stream, resolved citations, the guardrails (step cap, token budget, timeout,
/// concurrency), the errors, and the parity with the lab's way of building the answerers (cache hits). No network.
/// </summary>
public sealed class AnswersTests(AnswersApiFixture fixture, PostgresFixture postgres) : IClassFixture<AnswersApiFixture>
{
    private const string SearchJungle = """{"query":"Mowgli and the wolves","book":"jungle-book"}""";
    private const string ReadOz = """{"id":"oz/en/c01/p001","n":1}""";
    private const string Valid = "oz/en/c01/p001";
    private const string Hallucinated = "oz/en/c99/p999";

    private static readonly string[] Alice = ["alice"];

    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_agent_answers_with_resolved_citations_passages_steps_and_usage()
    {
        const string question = "Where did Dorothy live before the cyclone came?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", SearchJungle), ("read", ReadOz)),
            AnswersApiFixture.Answer($"Dorothy lived in Kansas [{Valid}]. A wizard lived there too [{Hallucinated}].", "en", Valid));

        var response = await AskAsync(new { question });

        response.Question.ShouldBe(question);
        response.Language.ShouldBe("en");
        response.Method.ShouldBe("agent");
        response.StandaloneQuestion.ShouldBeNull();
        Guid.TryParse(response.ConversationId, out _).ShouldBeTrue();
        Guid.TryParse(response.TurnId, out _).ShouldBeTrue();
        response.Configuration.ShouldBe(new AskConfiguration(
            "recommended", "evals/configs/recommended.json", "paragraph-pack-256-o1", "gemini-embedding", "deepseek-flash", "agent.v2"));
        response.Answer.ShouldBe(new AskAnswer(true, $"Dorothy lived in Kansas [{Valid}]. A wizard lived there too [{Hallucinated}].", "en", false));

        // The valid citation, resolved from the books folder; the id outside the context is listed apart.
        var corpus = await BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books"), Ct);
        var edition = corpus.FindEdition("oz/en")!;
        var paragraph = edition.FindParagraph(ParagraphId.Parse(Valid))!;
        var citation = response.Citations.ShouldHaveSingleItem();
        citation.ShouldBe(new AskCitation(
            Valid, "oz", "oz/en", edition.Title, new AskChapter("oz/en/c01", 1, edition.Chapters[0].Title), paragraph.Start, paragraph.End, paragraph.Text));
        response.InvalidCitations.ShouldBe([Hallucinated]);
        response.Uncited.ShouldBeFalse();

        // The search showed jungle-book passages, the read the first two paragraphs of Oz.
        response.Steps.Select(s => (s.Step, s.Tool, s.Arguments)).ShouldBe([(1, "search", SearchJungle), (1, "read", ReadOz)]);
        response.Steps[0].Passages.ShouldNotBeEmpty();
        response.Steps[0].Passages.ShouldAllBe(p => p.StartsWith("jungle-book/en/", StringComparison.Ordinal));
        response.Steps[1].Passages.ShouldBe(["read:oz/en/c01/p001..oz/en/c01/p002"]);
        response.Steps.ShouldAllBe(s => s.Error == null);
        response.Passages.Select(p => p.Number).ShouldBe(Enumerable.Range(1, response.Passages.Count));
        response.Passages.Select(p => p.ChunkId).ShouldBe([.. response.Steps.SelectMany(s => s.Passages)]);
        var read = response.Passages[^1];
        read.ParagraphIds.ShouldBe(["oz/en/c01/p001", "oz/en/c01/p002"]);
        read.Edition.ShouldBe("oz/en");
        read.Text.ShouldStartWith($"Passage {read.Number}: {edition.Title}, {edition.Chapters[0].Title}\n[{Valid}] ");
        read.Tokens.ShouldBeGreaterThan(0);
        foreach (var passage in response.Passages.SkipLast(1))
        {
            var chunkEdition = corpus.FindEdition(passage.Edition)!;
            passage.Text.ShouldContain(passage.ParagraphIds[0]);
            chunkEdition.Text[passage.Start..passage.End].ShouldNotBeEmpty();
        }

        // Two answer-model calls of 40 + 10 tokens (the fake), priced as deepseek-flash; the rerank call is not counted.
        response.Usage.ShouldBe(new AskUsage(2, 80, 20, 0, Math.Round((80 * 0.036m + 20 * 0.5m) / 1_000_000m, 6)));
        response.Timings.Select(t => t.Stage).ShouldBe(["model", "tools"]);
        response.TotalMs.ShouldBeGreaterThan(0);
        response.Problems.ShouldBeNull();
    }

    [Fact]
    public async Task The_stream_sends_the_agent_progress_then_the_answer_and_done_last()
    {
        const string question = "What did the Munchkins wear when Dorothy arrived?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", SearchJungle), ("read", ReadOz)),
            AnswersApiFixture.Answer($"They wore blue [{Valid}].", "en", Valid));

        var (response, events) = await StreamAsync(new { question });

        response.Content.Headers.ContentType!.MediaType.ShouldBe("text/event-stream");
        response.Headers.CacheControl!.NoCache.ShouldBeTrue();
        events.Select(e => e.Name).ShouldBe(["started", "model", "search", "read", "model", "answer", "citations", "usage", "done"]);
        var started = events[0].Data.Deserialize<AskStartedEvent>(Json)!;
        (started.Question, started.Language, started.Method).ShouldBe((question, "en", "agent"));
        Guid.TryParse(started.ConversationId, out _).ShouldBeTrue();
        Guid.TryParse(started.TurnId, out _).ShouldBeTrue();
        var model = events[1].Data;
        model["step"]!.GetValue<int>().ShouldBe(1);
        model["kind"]!.GetValue<string>().ShouldBe("tools");
        model["inputTokens"]!.GetValue<long>().ShouldBe(40);
        var search = events[2].Data;
        search["query"]!.GetValue<string>().ShouldBe("Mowgli and the wolves");
        search["book"]!.GetValue<string>().ShouldBe("jungle-book");
        search["passages"]!.AsArray().Count.ShouldBeGreaterThan(0);
        var read = events[3].Data;
        read["id"]!.GetValue<string>().ShouldBe(Valid);
        read["n"]!.GetValue<int>().ShouldBe(1);
        read["passages"]!.AsArray().Select(p => p!.GetValue<string>()).ShouldBe(["read:oz/en/c01/p001..oz/en/c01/p002"]);
        events[4].Data["step"]!.GetValue<int>().ShouldBe(2);
        events[4].Data["text"]!.GetValue<string>().ShouldContain(Valid);
        events[5].Data.Deserialize<AskAnswer>(Json).ShouldBe(new AskAnswer(true, $"They wore blue [{Valid}].", "en", false));
        var citations = events[6].Data.Deserialize<AskCitationsEvent>(Json)!;
        citations.Citations.ShouldHaveSingleItem().Id.ShouldBe(Valid);
        citations.InvalidCitations.ShouldBeEmpty();
        var usage = events[7].Data.Deserialize<AskUsageEvent>(Json)!;
        usage.ModelCalls.ShouldBe(2);
        usage.Timings.Select(t => t.Stage).ShouldBe(["model", "tools"]);
        usage.Problems.ShouldBeNull();
        events[8].Data.ToJsonString().ShouldBe("{}");
    }

    [Fact]
    public async Task Rag_answers_from_the_retrieved_passages_with_the_rag_configuration()
    {
        const string question = "Who did Dorothy meet first on the yellow brick road?";
        fixture.Script(question, request =>
        {
            var first = AnswersApiFixture.ParagraphIds(AnswersApiFixture.UserText(request))[0];
            return AnswersApiFixture.Answer($"She met someone [{first}].", "en", first);
        });

        var response = await AskAsync(new { question, method = "rag" });

        response.Method.ShouldBe("rag");
        response.Configuration.ShouldBe(new AskConfiguration(
            "baseline", "evals/configs/baseline.json", "paragraph-pack-256-o1", "gemini-embedding", "deepseek-flash", "answer.v1"));
        var step = response.Steps.ShouldHaveSingleItem();
        step.Tool.ShouldBe("search");
        JsonNode.Parse(step.Arguments)!["query"]!.GetValue<string>().ShouldBe(question);
        step.Passages.ShouldBe([.. response.Passages.Select(p => p.ChunkId)]);
        step.Tokens.ShouldBe(response.Passages.Sum(p => p.Tokens));
        response.Passages.Count.ShouldBeInRange(1, 10);
        response.Passages.Sum(p => p.Tokens).ShouldBeLessThanOrEqualTo(2000);
        var citation = response.Citations.ShouldHaveSingleItem();
        response.Passages[0].ParagraphIds.ShouldContain(citation.Id);
        response.Answer.Text.ShouldBe($"She met someone [{citation.Id}].");
        response.Usage.ModelCalls.ShouldBe(1);
        response.Timings.Select(t => t.Stage).ShouldBe(["retrieve", "answer"]);

        // The stream of RAG: its retrieval is the one search event, no model events.
        const string streamed = "Who did Dorothy meet second on the yellow brick road?";
        fixture.Script(streamed, request =>
        {
            var first = AnswersApiFixture.ParagraphIds(AnswersApiFixture.UserText(request))[0];
            return AnswersApiFixture.Answer($"She met someone [{first}].", "en", first);
        });
        var (_, events) = await StreamAsync(new { question = streamed, method = "rag" });
        events.Select(e => e.Name).ShouldBe(["started", "search", "answer", "citations", "usage", "done"]);
        events[1].Data["query"]!.GetValue<string>().ShouldBe(streamed);
    }

    [Fact]
    public async Task The_agent_run_is_a_cache_hit_of_the_agent_the_lab_builds()
    {
        // Parity (FR-S10): the lab builds its agent with AnswerFactory.CreateAgent (no step cap, no observer, no
        // budget, its own query ids). The service's run of the same question must send exactly the same requests:
        // every agent call and every rerank call of its searches is then read from the cache.
        const string question = "What did the Tin Woodman ask the Wizard for?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"Tin Woodman heart"}""")),
            FakeOpenAIProvider.ToolCalls(("read", ReadOz)),
            AnswersApiFixture.Answer($"A heart [{Valid}].", "en", Valid));
        var services = fixture.Factory.Services;
        var pipeline = services.GetRequiredService<ServicePipeline>();
        var search = services.GetRequiredService<SearchService>();
        var built = await search.GetPipelineAsync(await search.ReadableAsync(AccessScope.Anonymous, Ct), Ct);
        var lab = AnswerFactory.CreateAgent(pipeline.Config, services.GetRequiredService<IPipelineAi>(), built.Retriever, built.Editions, TimeProvider.System);
        var labResult = await lab.AnswerAsync(new SearchQuery("oz-042/en", question, "en"), Ct);
        var chatCalls = fixture.Fake.Count("/chat/completions");
        var embeddings = fixture.Fake.Count("/embeddings");

        var response = await AskAsync(new { question, language = "en" });

        fixture.Fake.Count("/chat/completions").ShouldBe(chatCalls);
        fixture.Fake.Count("/embeddings").ShouldBe(embeddings);
        response.Answer.Text.ShouldBe(labResult.Answer.Answer.Answer);
        response.Passages.Select(p => p.ChunkId).ShouldBe(labResult.Context.Passages.Select(p => p.Chunk.Id));
        response.Passages.Select(p => p.Text).ShouldBe(labResult.Context.Passages.Select(p => p.Text));
        response.Steps.Select(s => (s.Tool, s.Arguments)).ShouldBe(labResult.Trace.ToolCalls.Select(c => (c.Tool, c.Arguments)));
    }

    [Fact]
    public async Task The_rag_answer_is_a_cache_hit_of_the_lab_rag()
    {
        // The lab's AnswerPipeline: retrieval over the full depth, ContextAssembler, the answerer of AnswerFactory.
        const string question = "Why did the Cowardly Lion want courage?";
        fixture.Script(question, request =>
        {
            var first = AnswersApiFixture.ParagraphIds(AnswersApiFixture.UserText(request))[0];
            return AnswersApiFixture.Answer($"To be king [{first}].", "en", first);
        });
        var services = fixture.Factory.Services;
        var rag = services.GetRequiredService<ServicePipeline>().RagConfig;
        var search = services.GetRequiredService<SearchService>();
        var built = await search.GetPipelineAsync(await search.ReadableAsync(AccessScope.Anonymous, Ct), Ct);
        var editions = built.Editions.ToDictionary(e => e.Id);
        var retrieval = await built.Retriever.SearchAsync(new SearchQuery("oz-043/en", question, "en"), rag.Retrieval.Depth, Ct);
        var context = ContextAssembler.Assemble(
            [.. retrieval.Hits.Select(h => h.Chunk)], editions.GetValueOrDefault, rag.Retrieval.K, rag.Answer!.ContextBudget!.Value, rag.Answer.Order!,
            O200kTokenCounter.Instance, rag.Answer.Neighbors ?? 0);
        var labAnswer = await AnswerFactory.CreateAnswerer(rag, services.GetRequiredService<IPipelineAi>(), TimeProvider.System).AnswerAsync(question, context, Ct);
        var chatCalls = fixture.Fake.Count("/chat/completions");

        var response = await AskAsync(new { question, method = "rag", language = "en" });

        fixture.Fake.Count("/chat/completions").ShouldBe(chatCalls);
        response.Answer.Text.ShouldBe(labAnswer.Answer.Answer);
        response.Passages.Select(p => p.Text).ShouldBe(context.Passages.Select(p => p.Text));
    }

    [Fact]
    public async Task A_book_filter_limits_the_agent_tools_to_those_books()
    {
        const string question = "Who is the White Rabbit?";

        var response = await AskAsync(new { question, books = Alice });

        response.Answer.Answerable.ShouldBeFalse();
        var request = fixture.Fake.Requests
            .Where(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal))
            .Select(r => JsonNode.Parse(r.Body)!)
            .Last(r => AnswersApiFixture.QuestionOf(r) == question && r["tools"] is not null);
        var search = request["tools"]!.AsArray().Single(t => t!["function"]!["name"]!.GetValue<string>() == "search")!;
        search["function"]!["parameters"]!["properties"]!["book"]!["enum"]!.AsArray().Select(b => b!.GetValue<string>()).ShouldBe(["alice"]);
    }

    [Fact]
    public async Task The_token_budget_stops_the_tool_calls_and_is_a_problem()
    {
        // Each fake call reports 40 input tokens: after two rounds (80 >= 50) the agent must answer.
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Answers:MaxInputTokens"] = "50" });
        const string question = "How did the Scarecrow get his brains?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"Scarecrow brains"}""")),
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"Oz bran pins needles"}""")),
            AnswersApiFixture.Answer("The Wizard gave them to him.", "en"));

        var (_, events) = await StreamAsync(new { question }, factory);

        events.Select(e => e.Name).ShouldBe(["started", "model", "search", "model", "search", "model", "answer", "citations", "usage", "done"]);
        events[5].Data["kind"]!.GetValue<string>().ShouldBe("answer");
        events[8].Data["problems"]!.AsArray().Select(p => p!.GetValue<string>()).ShouldContain(AgentAnswerer.BudgetProblem);
        LastAnswerRequest(question).ShouldContain("The token budget is reached");
    }

    [Fact]
    public async Task The_step_cap_lowers_the_rounds_of_the_agent()
    {
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Answers:MaxSteps"] = "1" });
        const string question = "What did the Wicked Witch of the West fear?";
        fixture.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"Wicked Witch water"}""")),
            AnswersApiFixture.Answer("Water.", "en"));

        var (_, events) = await StreamAsync(new { question }, factory);

        // One round of tools, then the answer asked for without tools (the step limit), which is not a problem.
        events.Select(e => e.Name).ShouldBe(["started", "model", "search", "model", "answer", "citations", "usage", "done"]);
        events[3].Data["kind"]!.GetValue<string>().ShouldBe("answer");
        events[3].Data["step"]!.GetValue<int>().ShouldBe(2);
        events[6].Data["problems"].ShouldBeNull();
        LastAnswerRequest(question).ShouldContain("The step limit is reached");
    }

    [Fact]
    public async Task A_model_failure_is_503_or_an_error_event()
    {
        fixture.FailChat = true;
        try
        {
            using var client = fixture.Factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/ask", new { question = "Why was the Emerald City green?" }, Ct);
            await ShouldBeProblemAsync(response, HttpStatusCode.ServiceUnavailable, AnswersModule.Codes.AnswerModelUnavailable);

            var (_, events) = await StreamAsync(new { question = "Why did everyone in the Emerald City wear glasses?" });
            events.Select(e => e.Name).ShouldBe(["started", "error"]);
            events[1].Data["code"]!.GetValue<string>().ShouldBe(AnswersModule.Codes.AnswerFailed);
            events[1].Data["message"]!.GetValue<string>().ShouldContain("deepseek-flash");

            var (_, rag) = await StreamAsync(new { question = "Who ruled the Emerald City?", method = "rag" });
            rag.Select(e => e.Name).ShouldBe(["started", "search", "error"]);
        }
        finally
        {
            fixture.FailChat = false;
        }
    }

    [Fact]
    public async Task An_embedding_failure_in_a_search_is_503_embedding_unavailable()
    {
        const string question = "Where did the Winkies live?";
        const string streamed = "What colour did the Winkies like?";
        fixture.Script(question, FakeOpenAIProvider.ToolCalls(("search", """{"query":"Winkies country"}""")));
        fixture.Script(streamed, FakeOpenAIProvider.ToolCalls(("search", """{"query":"Winkies yellow"}""")));
        fixture.FailEmbeddings = true;
        try
        {
            using var client = fixture.Factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/ask", new { question }, Ct);
            await ShouldBeProblemAsync(response, HttpStatusCode.ServiceUnavailable, AnswersModule.Codes.EmbeddingUnavailable);

            var (_, events) = await StreamAsync(new { question = streamed });
            events.Select(e => e.Name).ShouldBe(["started", "model", "error"]);
            events[2].Data["code"]!.GetValue<string>().ShouldBe(AnswersModule.Codes.EmbeddingUnavailable);
        }
        finally
        {
            fixture.FailEmbeddings = false;
        }
    }

    [Fact]
    public async Task A_request_over_the_time_limit_is_504_or_a_timeout_event()
    {
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Answers:TimeoutSeconds"] = "1" });
        fixture.ChatDelay = TimeSpan.FromSeconds(30);
        try
        {
            using var client = factory.CreateClient();
            var response = await client.PostAsJsonAsync("/api/ask", new { question = "How long was the road to the Emerald City?" }, Ct);
            await ShouldBeProblemAsync(response, HttpStatusCode.GatewayTimeout, AnswersModule.Codes.AnswerTimeout);

            var (_, events) = await StreamAsync(new { question = "How many days did they walk to the Emerald City?" }, factory);
            events.Select(e => e.Name).ShouldBe(["started", "error"]);
            events[1].Data["code"]!.GetValue<string>().ShouldBe(AnswersModule.Codes.Timeout);
        }
        finally
        {
            fixture.ChatDelay = TimeSpan.Zero;
        }
    }

    [Fact]
    public async Task More_answers_than_max_concurrent_get_429()
    {
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Answers:MaxConcurrent"] = "1" });
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.ChatEntered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.ChatGate = gate.Task;
        try
        {
            using var client = factory.CreateClient();
            var first = client.PostAsJsonAsync("/api/ask", new { question = "Who was the Queen of the Field Mice?" }, Ct);
            await fixture.ChatEntered.Task.WaitAsync(TimeSpan.FromSeconds(30), Ct);

            var second = await client.PostAsJsonAsync("/api/ask", new { question = "Who saved the Queen of the Field Mice?" }, Ct);
            await ShouldBeProblemAsync(second, HttpStatusCode.TooManyRequests, AnswersModule.Codes.TooManyRequests);

            fixture.ChatGate = null;
            gate.SetResult();
            (await first).StatusCode.ShouldBe(HttpStatusCode.OK);

            // The slot is free again.
            (await client.PostAsJsonAsync("/api/ask", new { question = "What did the Field Mice pull?" }, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        }
        finally
        {
            fixture.ChatGate = null;
            gate.TrySetResult();
        }
    }

    [Theory]
    [InlineData("""{"question":""}""", "question", AnswersModule.Codes.QuestionRequired)]
    [InlineData("""{"method":"agent"}""", "question", AnswersModule.Codes.QuestionRequired)]
    [InlineData("""{"question":"Who is Toto?","method":"long-context"}""", "method", AnswersModule.Codes.UnknownMethod)]
    [InlineData("""{"question":"Who is Toto?","method":"closed-book"}""", "method", AnswersModule.Codes.UnknownMethod)]
    [InlineData("""{"question":"Who is Toto?","books":["oz","narnia"]}""", "books", AnswersModule.Codes.UnknownBook)]
    [InlineData("""{"question":"Who is Toto?","language":"de"}""", "language", AnswersModule.Codes.UnknownLanguage)]
    public async Task Invalid_requests_are_400_with_a_code_also_for_the_stream(string body, string field, string code)
    {
        using var client = fixture.Factory.CreateClient();
        var requests = fixture.Fake.Requests.Count;

        foreach (var stream in new[] { false, true })
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = new StringContent(body, Encoding.UTF8, "application/json") };
            if (stream)
            {
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            }

            var response = await client.SendAsync(request, Ct);

            var problem = await ShouldBeProblemAsync(response, HttpStatusCode.BadRequest, code);
            problem["errors"]![field].ShouldNotBeNull();
        }

        fixture.Fake.Requests.Count.ShouldBe(requests);
    }

    [Fact]
    public async Task A_too_long_question_is_400_and_an_unknown_conversation_is_404()
    {
        using var client = fixture.Factory.CreateClient();

        var tooLong = await client.PostAsJsonAsync("/api/ask", new { question = new string('a', 1001) }, Ct);
        var conversation = await client.PostAsJsonAsync("/api/ask", new { question = "Who is Toto?", conversationId = "0193-unknown" }, Ct);

        await ShouldBeProblemAsync(tooLong, HttpStatusCode.BadRequest, AnswersModule.Codes.QuestionTooLong);
        await ShouldBeProblemAsync(conversation, HttpStatusCode.NotFound, AnswersModule.Codes.ConversationNotFound);
    }

    [Fact]
    public async Task Ask_is_503_while_the_index_is_not_ready_also_for_the_stream()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"empty_{Guid.NewGuid():N}");
        var fake = new FakeOpenAIProvider { Dimensions = AnswersApiFixture.Dimensions };
        await using var factory = new DocSearchApiFactory(postgres, connectionString) { Transport = fake.CreateHandler };
        using var client = factory.CreateClient();

        var json = await client.PostAsJsonAsync("/api/ask", new { question = "Who is Toto?" }, Ct);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(new { question = "Who is Toto?" }) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var stream = await client.SendAsync(request, Ct);

        await ShouldBeProblemAsync(json, HttpStatusCode.ServiceUnavailable, AnswersModule.Codes.IndexNotReady);
        await ShouldBeProblemAsync(stream, HttpStatusCode.ServiceUnavailable, AnswersModule.Codes.IndexNotReady);
        fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_language_is_detected_or_taken_from_the_request()
    {
        var detected = await AskAsync(new { question = "Кто такой Тото?" });
        var given = await AskAsync(new { question = "Vem är Toto?", language = "sv" });

        detected.Language.ShouldBe("ru");
        given.Language.ShouldBe("sv");
    }

    [Fact]
    public async Task The_openapi_document_describes_both_response_forms()
    {
        using var client = fixture.Factory.CreateClient();

        var document = JsonNode.Parse(await client.GetStringAsync("/openapi/v1.json", Ct))!;

        var ask = document["paths"]!["/api/ask"]!["post"]!;
        var ok = ask["responses"]!["200"]!["content"]!.AsObject();
        ok.Select(c => c.Key).ShouldBe(["application/json", "text/event-stream"], ignoreOrder: true);
        ok["application/json"]!["schema"]!["$ref"]!.GetValue<string>().ShouldEndWith("AskResponse");
        ok["text/event-stream"]!["schema"]!["type"]!.GetValue<string>().ShouldBe("string");
        ask["responses"]!.AsObject().Select(r => r.Key).ShouldBe(["200", "400", "403", "404", "429", "503", "504"], ignoreOrder: true);
    }

    private string LastAnswerRequest(string question) =>
        fixture.Fake.Requests
            .Where(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal))
            .Select(r => JsonNode.Parse(r.Body)!)
            .Last(r => AnswersApiFixture.QuestionOf(r) == question)
            .ToJsonString();

    private static async Task<JsonNode> ShouldBeProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(status, body);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = JsonNode.Parse(body)!;
        problem["code"]!.GetValue<string>().ShouldBe(code);
        return problem;
    }

    private async Task<AskResponse> AskAsync(object body)
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/ask", body, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<AskResponse>(Json, Ct)).ShouldNotBeNull();
    }

    private async Task<(HttpResponseMessage Response, List<(string Name, JsonNode Data)> Events)> StreamAsync(object body, DocSearchApiFactory? factory = null)
    {
        using var client = (factory ?? fixture.Factory).CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(body) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var text = await response.Content.ReadAsStringAsync(Ct);
        return (response, ParseEvents(text));
    }

    /// <summary>Events of an SSE body: each block an <c>event:</c> line and one <c>data:</c> line.</summary>
    private static List<(string Name, JsonNode Data)> ParseEvents(string body)
    {
        body.ShouldEndWith("\n\n");
        var events = new List<(string, JsonNode)>();
        foreach (var block in body.Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split('\n');
            lines.Length.ShouldBe(2, block);
            lines[0].ShouldStartWith("event: ");
            lines[1].ShouldStartWith("data: ");
            events.Add((lines[0]["event: ".Length..], JsonNode.Parse(lines[1]["data: ".Length..])!));
        }

        return events;
    }
}
