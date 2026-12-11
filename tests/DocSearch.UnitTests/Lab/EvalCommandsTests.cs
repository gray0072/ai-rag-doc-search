using System.Text.Json;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Core.Evaluation;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Lab.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary><c>lab index build</c>, <c>lab search</c>, <c>lab eval retrieval|diff|closed-book</c> on temp files with a fake provider.</summary>
public sealed class EvalCommandsTests : IDisposable
{
    private static readonly string[] OzOnly = ["oz/en"];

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
    public async Task Retrieval_eval_scores_every_run_writes_the_report_and_logs_the_test_run()
    {
        var golden = await WriteGoldenSetAsync();
        var dense = WriteConfig("dense", "dense");
        var bm25 = WriteConfig("bm25", "bm25");
        var oracle = WriteConfig("oracle", "oracle");
        var random = WriteConfig("random", "random");

        var code = await RunAsync("eval", "retrieval", "-c", dense, "-c", bm25, "-c", oracle, "-c", random,
            "--file", golden, "--reports", _folder.Path, "--split", "test", "--exp", "EXP-00", "--label", "smoke test");

        code.ShouldBe(0, _error.ToString());
        var output = _output.ToString();
        output.ShouldContain("| oracle | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |");
        output.ShouldContain("Split test: 2 answerable questions, languages en ru sv");

        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_smoke-test.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await RetrievalReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        report.Runs.Select(r => r.Name).ShouldBe(["dense", "bm25", "oracle", "random"]);
        report.Baseline.ShouldBe("dense");
        report.Dataset.ShouldBe(new DatasetInfo("unknown", report.Dataset.Hash, 3, 2, 9));
        report.GetRun("oracle").Summary["recall@20"].Mean.ShouldBe(1);
        report.GetRun("dense").Queries.Count.ShouldBe(9);
        report.GetRun("dense").Queries.Where(q => q.Metrics is not null).ShouldAllBe(q => q.TimingsMs.ContainsKey("embed"));
        report.GetRun("dense").Usage.ShouldContain(u => u.Profile == "embed" && u.Operation == "embedding");
        report.GetRun("bm25").Usage.ShouldBeEmpty();

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("# EXP-00 — smoke test");
        markdown.ShouldContain("## Paired comparison with `dense`");
        markdown.ShouldContain("## Per type: full@10");
        markdown.ShouldContain("### Worst questions of `dense`");
        markdown.ShouldContain("### Largest losses of `bm25` against `dense`");
        markdown.ShouldNotContain("### Largest losses of `oracle`");
        markdown.ShouldContain("\"mode\": \"oracle\"");

        var log = await File.ReadAllTextAsync(Path.Combine(_folder.Path, "test-runs.md"), TestContext.Current.CancellationToken);
        log.ShouldContain("| EXP-00 | test | `dense`, `bm25`, `oracle`, `random` |");

        _output.GetStringBuilder().Clear();
        (await RunAsync("eval", "diff", stem + ".json#oracle", stem + ".json#random")).ShouldBe(0, _error.ToString());
        _output.ToString().ShouldContain("| recall@10 | 1.000 | ");
        _output.ToString().ShouldContain("worse");
        _output.ToString().ShouldContain("Largest losses (b below a), recall@10 per question:");
    }

    [Fact]
    public async Task A_dev_run_without_an_experiment_writes_nothing()
    {
        var golden = await WriteGoldenSetAsync();
        (await RunAsync("eval", "retrieval", "-c", WriteConfig("bm25", "bm25"), "--file", golden, "--reports", _folder.Path, "--lang", "en")).ShouldBe(0, _error.ToString());

        _output.ToString().ShouldContain("Split dev: 0 answerable questions, languages en");
        Directory.GetFiles(_folder.Path, "*.md").ShouldBeEmpty();
    }

    [Fact]
    public async Task Index_build_and_search_use_the_cached_embeddings()
    {
        var dense = WriteConfig("dense", "dense");
        (await RunAsync("index", "build", "-c", dense)).ShouldBe(0, _error.ToString());
        var requests = _fake.Count("/embeddings");
        (await RunAsync("search", "Where did the silver shoes come from?", "-c", dense, "-k", "3")).ShouldBe(0, _error.ToString());

        _fake.Count("/embeddings").ShouldBe(requests + 1); // only the query
        var output = _output.ToString();
        output.ShouldContain("\"name\": \"dense\"");
        output.ShouldMatch(@"fixed-512: \d+ index entries");
        output.ShouldContain("dense fixed-512 embed: ");
        output.ShouldContain(" 3. ");
        output.ShouldNotContain(" 4. ");
    }

    [Fact]
    public async Task Truncation_needs_a_Matryoshka_profile_and_prefixes_can_be_switched_off()
    {
        var dense = WriteConfig("dense", "dense");
        (await RunAsync("search", "x", "-c", dense, "--set", "index.dimensions=4")).ShouldBe(2);
        _error.ToString().ShouldContain("is not a Matryoshka model");

        var options = TestAi.Options();
        options.EmbeddingProfiles["embed"].Matryoshka = true;
        (await RunAsync(options, "search", "x", "-c", dense, "--set", "index.dimensions=16")).ShouldBe(2);
        _error.ToString().ShouldContain("more than the 8 of profile 'embed'");

        (await RunAsync(options, "search", "Where did the silver shoes come from?", "-c", dense, "-k", "3", "--set", "index.dimensions=4", "--set", "index.prefixes=false"))
            .ShouldBe(0, _error.ToString());
        _output.ToString().ShouldContain("dense fixed-512 embed 4d no-prefixes: ");
        _fake.Requests.Select(r => r.Body).ShouldContain(b => b.Contains("\"Where did the silver shoes come from?\"", StringComparison.Ordinal));
        _fake.Requests.Select(r => r.Body).ShouldAllBe(b => !b.Contains("query: ", StringComparison.Ordinal) && !b.Contains("passage: ", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_index_embedder_keeps_the_first_dimensions_of_queries_and_documents()
    {
        var options = TestAi.Options();
        options.EmbeddingProfiles["embed"].Matryoshka = true;
        using var session = LabAi.Open(options, SqliteAiCache.Open(":memory:"), TextWriter.Null, _fake.CreateHandler);
        var config = PipelineConfigLoader.Load(WriteConfig("dense", "dense"), ["index.dimensions=3"]);

        var embedder = IndexEmbedder.Create(config, session);
        var query = await embedder.EncodeQueryAsync("Dorothy", TestContext.Current.CancellationToken);
        var documents = await embedder.EmbedDocumentsAsync(["Toto"], TestContext.Current.CancellationToken);

        embedder.Label.ShouldBe("embed 3d");
        query.ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("query: Dorothy", 8)[..3]);
        documents[0].ToArray().ShouldBe(FakeOpenAIProvider.VectorFor("passage: Toto", 8)[..3]);
    }

    [Fact]
    public async Task Index_bench_embeds_every_chunk_cold_and_times_single_queries()
    {
        var golden = await WriteGoldenSetAsync();
        var dense = WriteConfig("dense", "dense");
        (await RunAsync("index", "build", "-c", dense)).ShouldBe(0, _error.ToString());
        var build = _fake.Count("/embeddings");
        _output.GetStringBuilder().Clear();

        (await RunAsync("index", "bench", "-c", dense, "--file", golden, "-s", "test", "-n", "4")).ShouldBe(0, _error.ToString());

        _fake.Count("/embeddings").ShouldBe(build + 1 + build + 4); // warm-up, every chunk again (cache not read), 4 queries
        var output = _output.ToString();
        output.ShouldContain("4 queries of the test split");
        output.ShouldContain("| embed | `fake-embed` | local | 8 | ");
        output.ShouldContain(" | local |");
    }

    [Fact]
    public async Task Chunks_inspect_prints_a_chapter_and_groups_children_under_their_parent()
    {
        var config = WriteConfig("bm25", "bm25");
        (await RunAsync("chunks", "inspect", "-c", config, "--chapter", "oz/en/c05", "--set", """index.chunking={"strategy":"paragraph-pack","maxTokens":512}""")).ShouldBe(0, _error.ToString());
        var packs = _output.ToString();
        packs.ShouldStartWith("paragraph-pack-512 — oz/en/c05 Chapter IV. The Road Through the Forest");
        packs.ShouldContain("oz/en/c05#001  ");
        packs.ShouldContain("oz/en/c05/p001 … p");
        packs.ShouldNotContain("indexed");

        _output.GetStringBuilder().Clear();
        (await RunAsync("chunks", "inspect", "-c", config, "--chapter", "oz/en/c05", "-w", "40", "--set", """index.chunking={"strategy":"parent-child","childTokens":128,"parentTokens":512}""")).ShouldBe(0, _error.ToString());
        var parents = _output.ToString();
        parents.ShouldMatch(@"\d+ chunks \(\d+ indexed pieces\)");
        parents.ShouldContain("oz/en/c05#001  ");
        parents.ShouldContain("  > 001.02 indexed (");

        (await RunAsync("chunks", "inspect", "-c", config, "--chapter", "oz/en/c99")).ShouldBe(2);
        _error.ToString().ShouldContain("No chapter 'oz/en/c99'");
    }

    [Fact]
    public async Task Semantic_chunking_embeds_every_sentence_once_through_the_cache()
    {
        var path = _folder.File("semantic.json");
        File.WriteAllText(path, """
            { "name": "semantic", "editions": ["oz/en"], "retrieval": { "mode": "bm25" },
              "index": { "chunking": { "strategy": "semantic", "breakpointPercentile": 90 }, "embedding": "embed" } }
            """);

        (await RunAsync("index", "build", "-c", path)).ShouldBe(0, _error.ToString());
        var requests = _fake.Count("/embeddings");
        requests.ShouldBeGreaterThan(0);
        _output.ToString().ShouldMatch(@"semantic-p90-64-512: \d+ index entries");
        _output.ToString().ShouldContain("Usage embed");

        (await RunAsync("chunks", "inspect", "-c", path, "--chapter", "oz/en/c05", "-w", "40")).ShouldBe(0, _error.ToString());
        _fake.Count("/embeddings").ShouldBe(requests); // the sentences of oz/en are cached
        _output.ToString().ShouldContain("semantic-p90-64-512 — oz/en/c05");
    }

    [Fact]
    public async Task Bad_configurations_and_oracle_search_are_exit_code_2()
    {
        (await RunAsync("search", "x", "-c", WriteConfig("oracle", "oracle"))).ShouldBe(2);
        (await RunAsync("index", "build", "-c", _folder.File("missing.json"))).ShouldBe(2);
        (await RunAsync("eval", "retrieval", "-c", WriteConfig("a", "bm25"), "-c", WriteConfig("a", "random"))).ShouldBe(2);
        _error.ToString().ShouldContain("Two configurations are named 'a'.");
    }

    [Fact]
    public async Task Closed_book_answers_a_sample_and_writes_a_sheet_to_grade()
    {
        var golden = await WriteGoldenSetAsync();
        _fake.ChatAnswer = "He gave them bran brains | a silk heart.";

        (await RunAsync("eval", "closed-book", "--file", golden, "--reports", _folder.Path, "-n", "5")).ShouldBe(0, _error.ToString());

        var sheet = await File.ReadAllTextAsync(Directory.GetFiles(_folder.Path, "*_EXP-01_closed-book-chat.md").ShouldHaveSingleItem(), TestContext.Current.CancellationToken);
        sheet.ShouldContain("| Model | chat (`fake-chat`), prompt `closed-book.v1`");
        sheet.ShouldContain("| oz-001 | aggregation |");
        sheet.ShouldContain("| oz-002 | aggregation |");
        sheet.ShouldContain("He gave them bran brains \\| a silk heart.");
        sheet.ShouldNotContain("oz-003"); // unanswerable
        _fake.Requests.ShouldContain(r => r.Body.Contains("The Wonderful Wizard of Oz", StringComparison.Ordinal));
    }

    [Fact]
    public void The_sample_skips_unanswerable_and_cross_book_questions_and_is_stable()
    {
        GoldenQuestion[] questions =
        [
            .. Enumerable.Range(1, 20).Select(i => GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", $"oz-{i:000}")),
            GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-021"),
            GoldenSetValidatorTests.Question(QuestionTypes.CrossBook, "oz", "oz-022"),
        ];

        var sample = ClosedBook.Sample(questions, "test", 10);

        sample.Count.ShouldBe(10);
        sample.ShouldAllBe(q => q.Type == QuestionTypes.Fact);
        ClosedBook.Sample([.. questions.Reverse()], "test", 10).ShouldBe(sample);
    }

    private async Task<string> WriteGoldenSetAsync()
    {
        var path = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            path,
            [
                GoldenSetValidatorTests.Question(),
                GoldenSetValidatorTests.Question(QuestionTypes.Aggregation, "oz", "oz-002"),
                GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-003") with { Evidence = [] },
            ],
            TestContext.Current.CancellationToken);
        return path;
    }

    private string WriteConfig(string name, string mode)
    {
        var path = _folder.File($"{name}-{mode}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(new
        {
            name,
            editions = OzOnly,
            index = new { chunking = new { strategy = "fixed", size = 512 }, embedding = "embed" },
            retrieval = new { mode },
        }));
        return path;
    }

    private Task<int> RunAsync(params string[] args) => RunAsync(TestAi.Options(), args);

    private Task<int> RunAsync(AiOptions options, params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(options, SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }
}
