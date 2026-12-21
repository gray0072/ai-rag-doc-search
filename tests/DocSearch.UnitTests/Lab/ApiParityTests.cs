using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary><c>lab eval retrieval --api</c> (spec 09 §6) against a fake <c>POST /api/search</c>: no network, no service.</summary>
public sealed class ApiParityTests : IDisposable
{
    private const string Api = "http://127.0.0.1:5999/";

    private static readonly string[] OzOnly = ["oz/en"];

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();
    private readonly StringWriter _output = new();
    private readonly StringWriter _error = new();
    private readonly List<JsonObject> _requests = [];

    public void Dispose()
    {
        _output.Dispose();
        _error.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_api_run_scores_the_service_hits_with_the_lab_chunks_and_names_the_service()
    {
        var chunks = await OzChunksAsync();
        var golden = await WriteGoldenSetAsync();

        var code = await RunAsync(Respond(chunks), "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api,
            "--file", golden, "--reports", _folder.Path, "--exp", "EXP-M5", "--label", "parity");

        code.ShouldBe(0, _error.ToString());
        _requests.Count.ShouldBe(6); // 2 questions × en, ru, sv
        _requests.ShouldAllBe(r => r["k"]!.GetValue<int>() == 100 && r["books"] == null);
        _requests.Select(r => r["question"]!.GetValue<string>()).ShouldContain("Что Волшебник дал Страшиле, Железному Дровосеку и Льву?");

        var stem = Directory.GetFiles(_folder.Path, "*_EXP-M5_parity.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await RetrievalReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        report.Runs.Select(r => r.Name).ShouldBe(["dense", "dense@api"]);
        var api = report.GetRun("dense@api");
        api.Api.ShouldBe(new ApiRun(Api, new ApiConfiguration("dense", "evals/configs/dense.json", "fixed-512", "embed")));
        report.GetRun("dense").Api.ShouldBeNull();
        api.Queries.ShouldAllBe(q => q.Hits.SequenceEqual(chunks.Take(10).Select(c => c.Id)));
        api.Queries.ShouldAllBe(q => q.TimingsMs["embed"] == 1.5 && q.TimingsMs.ContainsKey("http"));
        api.Queries.First(q => q.Metrics is not null).Metrics!.ShouldContainKey("mrr");
        api.Usage.ShouldBeEmpty();

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("| API | `dense@api`: `POST http://127.0.0.1:5999/api/search` with k = depth; the service reported configuration `dense`");
        markdown.ShouldContain("## API parity: `dense@api` against `dense`");
    }

    [Fact]
    public async Task A_service_with_another_configuration_is_refused()
    {
        var chunks = await OzChunksAsync();
        var golden = await WriteGoldenSetAsync();

        var code = await RunAsync(Respond(chunks, name: "recommended", chunking: "paragraph-pack-256-o1"), "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api, "--file", golden);

        code.ShouldBe(2);
        _error.ToString().ShouldContain("runs another configuration (evals/configs/dense.json): name 'recommended', expected 'dense'; chunking 'paragraph-pack-256-o1', expected 'fixed-512'");
        _requests.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task A_chunk_the_lab_does_not_have_or_other_offsets_are_refused()
    {
        var chunks = await OzChunksAsync();
        var golden = await WriteGoldenSetAsync();

        (await RunAsync(Respond(chunks, hitId: "oz/en/c99#001"), "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api, "--file", golden)).ShouldBe(2);
        _error.ToString().ShouldContain("The API returned chunk oz/en/c99#001");

        _error.GetStringBuilder().Clear();
        (await RunAsync(Respond(chunks, shift: 1), "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api, "--file", golden)).ShouldBe(2);
        _error.ToString().ShouldContain("the API's index differs");
    }

    [Fact]
    public async Task An_error_of_the_service_stops_the_run_and_cold_runs_are_refused()
    {
        var golden = await WriteGoldenSetAsync();
        HttpResponseMessage Unavailable(JsonObject _) => new(HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent("""{"title":"Index not ready","code":"indexNotReady"}""", Encoding.UTF8, "application/problem+json"),
        };

        (await RunAsync(Unavailable, "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api, "--file", golden)).ShouldBe(3);
        _error.ToString().ShouldContain("503 Service Unavailable: {\"title\":\"Index not ready\",\"code\":\"indexNotReady\"}");

        (await RunAsync(Unavailable, "eval", "retrieval", "-c", WriteConfig("dense"), "--api", Api, "--cold", "--file", golden)).ShouldBe(2);
        (await RunAsync(Unavailable, "eval", "retrieval", "-c", WriteConfig("dense"), "--api", "127.0.0.1:5190", "--file", golden)).ShouldBe(2);
    }

    /// <summary>The service's answer: the given chunks in order (first 100), as <c>POST /api/search</c> returns them.</summary>
    private static Func<JsonObject, HttpResponseMessage> Respond(
        IReadOnlyList<Chunk> chunks, string name = "dense", string chunking = "fixed-512", string? hitId = null, int shift = 0) => request =>
    {
        var hits = chunks.Take(request["k"]!.GetValue<int>()).Select((c, i) => new
        {
            rank = i + 1,
            candidateRank = i + 1,
            similarity = 0.5,
            score = 1.0 / (i + 1),
            reranked = false,
            chunkId = i == 0 && hitId is not null ? hitId : c.Id,
            book = c.Book,
            edition = c.Edition,
            chapter = new { number = c.Chapter, title = "T" },
            paragraphIds = c.Paragraphs.Select(p => p.ToString()),
            start = c.Start + shift,
            end = c.End + shift,
            tokens = c.Tokens,
            text = c.Text,
        });
        var body = new
        {
            question = request["question"]!.GetValue<string>(),
            language = "en",
            configuration = new { name, file = "evals/configs/dense.json", chunking, embedding = "embed" },
            books = (string[]?)null,
            hits,
            timings = new[] { new { stage = "embed", ms = 1.5 }, new { stage = "search", ms = 2.0 } },
            totalMs = 4.0,
            problems = (string[]?)null,
        };
        return new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(JsonSerializer.Serialize(body, JsonSerializerOptions.Web), Encoding.UTF8, "application/json"),
        };
    };

    private static async Task<IReadOnlyList<Chunk>> OzChunksAsync()
    {
        var oz = (await TestCorpus.GetAsync()).FindEdition("oz/en")!;
        return [.. new FixedTokenChunker(512, 0, O200kTokenCounter.Instance).Split(oz).Reverse()];
    }

    private async Task<string> WriteGoldenSetAsync()
    {
        var path = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            path,
            [
                GoldenSetValidatorTests.Question() with { Split = Splits.Dev },
                GoldenSetValidatorTests.Question(QuestionTypes.Aggregation, "oz", "oz-002") with { Split = Splits.Dev },
            ],
            TestContext.Current.CancellationToken);
        return path;
    }

    private string WriteConfig(string name)
    {
        var path = _folder.File($"{name}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            name,
            editions = OzOnly,
            index = new { chunking = new { strategy = "fixed", size = 512 }, embedding = "embed" },
            retrieval = new { mode = "dense" },
        }));
        return path;
    }

    private Task<int> RunAsync(Func<JsonObject, HttpResponseMessage> api, params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory, apiTransport: () => new FakeApi(this, api))
            .Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }

    /// <summary>Answers <c>POST /api/search</c> and records each request body.</summary>
    private sealed class FakeApi(ApiParityTests test, Func<JsonObject, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            request.Method.ShouldBe(HttpMethod.Post);
            request.RequestUri!.AbsolutePath.ShouldBe("/api/search");
            var body = JsonNode.Parse(await request.Content!.ReadAsStringAsync(cancellationToken))!.AsObject();
            test._requests.Add(body);
            return respond(body);
        }
    }
}
