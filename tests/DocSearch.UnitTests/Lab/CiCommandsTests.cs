using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Core.Evaluation;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary><c>lab eval ci</c> (gates, reference, CI cache, offline replay) and <c>lab eval live</c> (I20, spec 14).</summary>
public sealed class CiCommandsTests : IDisposable
{
    /// <summary>One answer that parses as an answer, a grade (1: partly) and a claim list.</summary>
    private const string UniversalAnswer =
        """{"answerable":true,"answer":"He gave him bran brains [oz/en/c17/p010].","citations":["oz/en/c17/p010"],"language":"en","reason":"Matches in part.","grade":1,"claims":[{"claim":"bran brains","supported":true,"paragraphs":["oz/en/c17/p010"]}]}""";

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
    public void A_gate_fails_only_when_the_paired_interval_is_wholly_worse()
    {
        var questions = Enumerable.Range(1, 40).ToDictionary(i => $"q{i:00}", _ => 1.0);
        var reference = CiGates.Measure(questions);

        CiGates.Compare("r", "recall@10", reference, questions).ShouldSatisfyAllConditions(
            g => g.Verdict.ShouldBe("same"),
            g => g.Failed.ShouldBeFalse(),
            g => g.Difference.ShouldBe(new Estimate(0, 0, 0, 40)));

        var oneLost = new Dictionary<string, double>(questions) { ["q01"] = 0 };
        CiGates.Compare("r", "recall@10", reference, oneLost).ShouldSatisfyAllConditions(
            g => g.Verdict.ShouldBe("no difference"),
            g => g.Failed.ShouldBeFalse(),
            g => g.Changed.ShouldBe(1));

        var manyLost = questions.ToDictionary(p => p.Key, p => string.CompareOrdinal(p.Key, "q11") < 0 ? 0.0 : 1.0);
        CiGates.Compare("r", "recall@10", reference, manyLost).ShouldSatisfyAllConditions(
            g => g.Verdict.ShouldBe("worse"),
            g => g.Failed.ShouldBeTrue(),
            g => g.Now.ShouldBe(0.75),
            g => g.Difference!.High.ShouldBeLessThan(0));

        // Lower is better: more refusals of answerable questions is worse, fewer is better.
        var none = CiGates.Measure(questions.ToDictionary(p => p.Key, _ => 0.0));
        CiGates.Compare("a", AnswerMetrics.RefusedAnswerable, none, manyLost.ToDictionary(p => p.Key, p => 1 - p.Value)).Verdict.ShouldBe("worse");
        CiGates.Compare("a", AnswerMetrics.RefusedAnswerable, reference, manyLost).ShouldSatisfyAllConditions(
            g => g.Verdict.ShouldBe("better"),
            g => g.HigherIsBetter.ShouldBeFalse());

        CiGates.Compare("r", "mrr", null, questions).ShouldSatisfyAllConditions(g => g.Verdict.ShouldBe("no reference"), g => g.Failed.ShouldBeTrue());
        CiGates.Compare("r", "mrr", reference, questions.Skip(1).ToDictionary()).ShouldSatisfyAllConditions(g => g.Verdict.ShouldBe("other questions"), g => g.Failed.ShouldBeTrue());
        CiGates.HigherIsBetter(RetrievalMetrics.Tokens(10)).ShouldBeFalse();
    }

    [Theory]
    [InlineData("""{ "split": "test", "runs": [ { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["mrr"] } ] }""", "'split' must be 'dev'")]
    [InlineData("""{ "runs": [] }""", "'runs' is empty")]
    [InlineData("""{ "runs": [ { "name": "r", "kind": "ranking", "config": "c.json", "gates": ["mrr"] } ] }""", "'kind' must be")]
    [InlineData("""{ "runs": [ { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["correctness"] } ] }""", "unknown retrieval metric 'correctness'")]
    [InlineData("""{ "runs": [ { "name": "r", "kind": "answers", "config": "c.json", "gates": [] } ] }""", "has no 'gates'")]
    [InlineData("""{ "languages": ["de"], "runs": [ { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["mrr"] } ] }""", "'languages' must be")]
    [InlineData("""{ "runs": [ { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["mrr"] }, { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["mrr"] } ] }""", "Two runs are named 'r'")]
    [InlineData("""{ "runs": [ { "name": "r", "kind": "retrieval", "config": "c.json", "gates": ["mrr"], "depth": 3 } ] }""", "depth")]
    public async Task Invalid_suites_are_refused(string json, string message)
    {
        var path = _folder.File("suite.json");
        await File.WriteAllTextAsync(path, json, Ct);
        (await Should.ThrowAsync<InvalidDataException>(() => CiSuite.LoadAsync(path, Ct))).Message.ShouldContain(message);
    }

    [Fact]
    public async Task The_committed_suite_reference_and_manifest_agree()
    {
        var root = DocSearch.Pipeline.RepositoryPaths.FindRoot();
        var suite = await CiSuite.LoadAsync(Path.Combine(root, CiSuite.DefaultRelativePath), Ct);
        var reference = (await CiReference.LoadAsync(Path.Combine(root, CiReference.DefaultRelativePath), Ct)).ShouldNotBeNull();
        foreach (var run in suite.Runs)
        {
            File.Exists(Path.Combine(root, run.Config)).ShouldBeTrue(run.Config);
            foreach (var gate in run.Gates)
            {
                reference.Find(run.Name, gate).ShouldNotBeNull($"{run.Name} {gate}: the reference has no value; run lab eval ci --update-reference");
            }
        }

        var manifest = JsonSerializer.Deserialize<CiCacheManifest>(
            await File.ReadAllTextAsync(Path.Combine(root, "evals", "ci", CiCacheManifest.FileName), Ct), CiReference.Json).ShouldNotBeNull();
        manifest.File.ShouldBe($"ai-cache-ci-{manifest.Sha256[..12]}.db.gz");
        manifest.Release.ShouldBe(CiCacheManifest.DefaultRelease);
    }

    [Fact]
    public async Task A_run_writes_the_reference_and_the_ci_cache_and_replays_offline_from_it()
    {
        var (suite, reference, golden, config) = await WriteSuiteAsync();
        var reports = _folder.File("reports");
        var exported = _folder.File("ci");

        // The paid run: online against the full cache, new reference and CI cache.
        var code = await RunAsync(OnlineFactory(), "eval", "ci", "--suite", suite, "--reference", reference, "--file", golden, "--reports", reports, "--update-reference", "--export-cache", exported);
        code.ShouldBe(0, _error.ToString());
        _output.ToString().ShouldContain("**Reference updated** with 6 gate(s)"); // the first reference: no gate had one
        _output.ToString().ShouldContain("| `rag` | correctness | — | 0.500 | — | 0 | **no reference** |");
        var written = (await CiReference.LoadAsync(reference, Ct)).ShouldNotBeNull();
        written.Runs.Select(r => r.Name).ShouldBe(["retrieval", "rag"]);
        written.Find("rag", AnswerMetrics.Correctness)!.Questions.ShouldBe(new Dictionary<string, double> { ["oz-001"] = 0.5, ["oz-002"] = 0.5 });
        written.Judge!.Profile.ShouldBe("judge");
        (await File.ReadAllTextAsync(reference, Ct)).ShouldNotContain('\r'); // committed files: LF on every platform
        (await File.ReadAllTextAsync(_folder.File(CiCacheManifest.FileName), Ct)).ShouldNotContain('\r');
        File.Exists(Path.Combine(reports, "ci-rag.md")).ShouldBeTrue();
        File.Exists(Path.Combine(reports, "ci-retrieval.json")).ShouldBeTrue();

        var manifest = JsonSerializer.Deserialize<CiCacheManifest>(await File.ReadAllTextAsync(_folder.File(CiCacheManifest.FileName), Ct), CiReference.Json)!;
        var gz = Path.Combine(exported, manifest.File);
        new FileInfo(gz).Length.ShouldBe(manifest.Bytes);
        manifest.Entries.ShouldContain(e => e.Kind == "chat" && e.Model == "fake-chat");

        // The CI run: offline, only the CI cache, no provider call; the replay is the reference.
        var cache = _folder.File("ci.db");
        await SqliteAiCache.UnpackAsync(gz, cache, Ct);
        var requests = _fake.Requests.Count;
        _output.GetStringBuilder().Clear();
        var summary = _folder.File("summary.md");
        code = await RunAsync(OfflineFactory(cache), "eval", "ci", "--suite", suite, "--reference", reference, "--file", golden, "--reports", reports, "--summary", summary);
        code.ShouldBe(0, _error.ToString());
        _fake.Requests.Count.ShouldBe(requests);
        var output = _output.ToString();
        output.ShouldContain("offline (cache only)");
        output.ShouldContain("**Passed**");
        output.ShouldContain("| `rag` | correctness | 0.500 | 0.500 | 0.000 [0.000, 0.000] | 0 | same |");
        output.ShouldContain("| `rag` | refused-answerable (lower is better) |");
        (await File.ReadAllTextAsync(summary, Ct)).ShouldContain("## AI evaluation (lab eval ci)");

        // A regression: the reference expected correct answers.
        var correct = new CiReferenceMetric(1, 1, 1, 2, new Dictionary<string, double> { ["oz-001"] = 1, ["oz-002"] = 1 });
        var expected = written with
        {
            Runs = [.. written.Runs.Select(r => r.Name != "rag" ? r : r with { Metrics = new Dictionary<string, CiReferenceMetric>(r.Metrics) { [AnswerMetrics.Correctness] = correct } })],
        };
        await File.WriteAllTextAsync(reference, JsonSerializer.Serialize(expected, CiReference.Json), Ct);
        _output.GetStringBuilder().Clear();
        code = await RunAsync(OfflineFactory(cache), "eval", "ci", "--suite", suite, "--reference", reference, "--file", golden, "--reports", reports);
        code.ShouldBe(CiCommands.Regression);
        _output.ToString().ShouldContain("| `rag` | correctness | 1.000 | 0.500 | -0.500 [-0.500, -0.500] | 2 | **worse** |");

        // A changed prompt input: a cache miss stops the offline run with its own exit code.
        await File.WriteAllTextAsync(config, (await File.ReadAllTextAsync(config, Ct)).Replace("\"contextBudget\": 2000", "\"contextBudget\": 1500", StringComparison.Ordinal), Ct);
        code = await RunAsync(OfflineFactory(cache), "eval", "ci", "--suite", suite, "--reference", reference, "--file", golden, "--reports", reports);
        code.ShouldBe(CiCommands.CacheMiss);
        _error.ToString().ShouldContain("Offline run stopped");
        _error.ToString().ShouldContain("POST http://fake/v1/chat/completions model fake-chat");
        _fake.Requests.Count.ShouldBe(requests);
    }

    [Fact]
    public async Task Live_answers_are_sampled_from_the_conversations_and_judged_against_their_citations()
    {
        var now = DateTimeOffset.UtcNow;
        var citation = new { id = "oz/en/c17/p010", book = "oz", edition = "oz/en", bookTitle = "The Wonderful Wizard of Oz", chapter = new { id = "oz/en/c17", number = 17, title = "How the Balloon Was Launched" }, start = 0, end = 10, text = "He took up a measure of bran." };
        object Turn(string id, int seq, string question, string language, bool answerable, string text, object[] citations, int daysAgo, string? standalone = null) => new
        {
            id,
            seq,
            question,
            standaloneQuestion = standalone,
            language,
            method = "agent",
            answer = new { answerable, text },
            citations,
            usage = new { inputTokens = 100, outputTokens = 20, costUsd = 0.0002m },
            createdAt = now.AddDays(-daysAgo),
        };
        var conversations = new Dictionary<string, object>
        {
            ["c1"] = new
            {
                id = "c1",
                title = "Brains",
                createdAt = now.AddDays(-3),
                updatedAt = now.AddDays(-1),
                turns = new[]
                {
                    Turn("t1", 1, "What did the Wizard give the Scarecrow?", "en", true, "Brains of bran [oz/en/c17/p010], and a silk heart.", [citation], 3),
                    Turn("t2", 2, "А дровосеку?", "ru", false, "В книгах нет ответа на этот вопрос.", [], 2, "Что Волшебник дал Железному Дровосеку?"),
                    Turn("t3", 3, "Who is Toto?", "en", true, "Toto is a small black dog.", [], 1),
                    Turn("t0", 0, "Old question?", "en", true, "Old answer.", [], 20),
                },
            },
            ["c2"] = new { id = "c2", title = "Old", createdAt = now.AddDays(-30), updatedAt = now.AddDays(-30), turns = Array.Empty<object>() },
        };
        var api = new FakeConversationsApi(conversations, [new { id = "c1", title = "Brains", turns = 4, updatedAt = now.AddDays(-1) }, new { id = "c2", title = "Old", turns = 0, updatedAt = now.AddDays(-30) }]);
        _fake.ChatAnswer = """{"claims":[{"claim":"brains of bran","supported":true,"paragraphs":["oz/en/c17/p010"]},{"claim":"a silk heart","supported":false,"paragraphs":[]}]}""";

        // I18: the lab signs in as an administrator (password from an environment variable) and reads every user's conversations.
        var passwordVariable = $"DOCSEARCH_TEST_PASSWORD_{Guid.NewGuid():N}";
        Environment.SetEnvironmentVariable(passwordVariable, "admin-password");
        string[] live = ["eval", "live", "--api", "http://127.0.0.1:5190/", "--days", "7", "-n", "10", "-j", "judge", "--reports", _folder.Path, "--label", "weekly", "--email", "admin@example.com", "--password-env", passwordVariable];
        int code;
        try
        {
            code = await RunAsync(OnlineFactory(), () => api, live);
        }
        finally
        {
            Environment.SetEnvironmentVariable(passwordVariable, null);
        }

        code.ShouldBe(0, _error.ToString());
        api.Paths.ShouldBe(["/api/auth/login", "/api/admin/conversations", "/api/admin/conversations/c1"]); // c2 is older than the window
        var output = _output.ToString();
        output.ShouldContain("2 conversations listed");
        output.ShouldContain("3 turns since");
        output.ShouldContain("| refused | 0.33 [");
        output.ShouldContain("| faithfulness | 0.50 [0.50, 0.50] | 1 |");
        output.ShouldContain("| uncited | 0.50 [");
        output.ShouldContain("## Unsupported claims (1)");
        output.ShouldContain("\"a silk heart\"");
        output.ShouldContain("А дровосеку? → Что Волшебник дал Железному Дровосеку?");
        _fake.Count("/chat/completions").ShouldBe(1); // only the answer with a citation is judged
        _fake.Requests.Last().Body.ShouldContain("[oz/en/c17/p010] He took up a measure of bran.");

        var report = Directory.GetFiles(_folder.Path, "*_weekly.json").ShouldHaveSingleItem();
        var parsed = JsonSerializer.Deserialize<LiveReport>(await File.ReadAllTextAsync(report, Ct), RetrievalReport.JsonOptions)!;
        parsed.Turns.Count.ShouldBe(3);
        parsed.Summary[LiveCommands.FollowUp].Mean.ShouldBe(1.0 / 3, 1e-9);
        parsed.Summary[LiveCommands.Language].Mean.ShouldBe(1);

        (await RunAsync(OnlineFactory(), () => api, "eval", "live", "--api", "ftp://x")).ShouldBe(2);

        // Without the administrator's password the run stops before any call.
        (await RunAsync(OnlineFactory(), () => api, "eval", "live", "--api", "http://127.0.0.1:5190/", "--email", "admin@example.com", "--password-env", passwordVariable)).ShouldBe(2);
        api.Paths.Count.ShouldBe(3);
    }

    private async Task<(string Suite, string Reference, string Golden, string Config)> WriteSuiteAsync()
    {
        var golden = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            golden,
            [
                GoldenSetValidatorTests.Question() with { Split = Splits.Dev },
                GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", "oz-002") with { Split = Splits.Dev },
                GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-003") with { Split = Splits.Dev, Evidence = [] },
                GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", "oz-004"), // test: never read
            ],
            Ct);

        var config = _folder.File("rag-config.json");
        await File.WriteAllTextAsync(config, """
            {
              "name": "rag",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 },
              "answer": { "method": "rag", "profile": "chat", "contextBudget": 2000 }
            }
            """, Ct);
        var suite = _folder.File("suite.json");
        await File.WriteAllTextAsync(suite, $$"""
            {
              // A test suite: bm25 retrieval and RAG answers.
              "languages": ["en", "sv"],
              "judge": "judge",
              "runs": [
                { "name": "retrieval", "kind": "retrieval", "config": {{JsonSerializer.Serialize(config)}}, "gates": ["recall@10", "mrr"] },
                { "name": "rag", "kind": "answers", "config": {{JsonSerializer.Serialize(config)}}, "gates": ["correctness", "faithfulness", "refused-unanswerable", "refused-answerable"] }
              ]
            }
            """, Ct);
        return (suite, _folder.File("reference.json"), golden, config);
    }

    private static AiOptions Options()
    {
        var options = TestAi.Options();
        options.ChatProfiles["judge"] = new ChatProfileOptions { Provider = "local", Model = "fake-chat", Temperature = 0 };
        return options;
    }

    private LabAiFactory OnlineFactory()
    {
        var path = _folder.File("full-cache.db");
        return log => LabAi.Open(Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
    }

    private LabAiFactory OfflineFactory(string cache)
    {
        var options = Options();
        options.Offline = true;
        options.CachePath = cache;
        return log => LabAi.Open(options, SqliteAiCache.Open(cache), log, _fake.CreateHandler);
    }

    private Task<int> RunAsync(LabAiFactory factory, params string[] args) => RunAsync(factory, null, args);

    private Task<int> RunAsync(LabAiFactory factory, Func<HttpMessageHandler>? api, params string[] args) =>
        LabCli.Create(_output, _error, factory, apiTransport: api).Parse(args).InvokeAsync(cancellationToken: Ct);

    /// <summary>
    /// Answers the sign-in and the admin conversation endpoints of the service from fixed objects and records the paths;
    /// the admin endpoints need the cookie of the sign-in.
    /// </summary>
    private sealed class FakeConversationsApi(Dictionary<string, object> conversations, object[] list) : HttpMessageHandler
    {
        public List<string> Paths { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            lock (Paths)
            {
                Paths.Add(path);
            }

            if (path == "/api/auth/login")
            {
                request.Method.ShouldBe(HttpMethod.Post);
                var login = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!;
                if (login["password"]!.GetValue<string>() != "admin-password")
                {
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized);
                }

                var ok = new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
                ok.Headers.Add("Set-Cookie", "ds_auth=signed-in; path=/; secure; samesite=lax; httponly");
                return ok;
            }

            request.Method.ShouldBe(HttpMethod.Get);
            if (!request.Headers.TryGetValues("Cookie", out var cookies) || !cookies.Contains("ds_auth=signed-in"))
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }

            object? body = path == "/api/admin/conversations" ? list : conversations.GetValueOrDefault(path["/api/admin/conversations/".Length..]);
            return body is null
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(body, JsonSerializerOptions.Web), Encoding.UTF8, "application/json") };
        }
    }
}
