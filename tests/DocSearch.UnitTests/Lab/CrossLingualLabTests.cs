using DocSearch.AI.Caching;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary>Query translation, edition languages and chapter-level evaluation in the lab (I11, EXP-11) with a fake provider.</summary>
public sealed class CrossLingualLabTests : IDisposable
{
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
    public async Task Translate_to_en_translates_ru_and_sv_questions_and_passes_english_through()
    {
        var corpus = await TestCorpus.GetAsync();
        using var session = LabAi.Open(TestAi.Options(), SqliteAiCache.Open(":memory:"), TextWriter.Null, _fake.CreateHandler);
        var translate = new LlmQueryTransformer(
            session.Providers.CreateChatClient("chat"), session.Prompts.Get("query-translate-to-en"), corpus.Editions, QueryMethods.TranslateToEn, "chat", 1);
        translate.Name.ShouldBe("translate-to-en chat query-translate-to-en.v1");

        var english = await translate.TransformAsync(new SearchQuery("q/en", "Who is Toto?", "en"), TestContext.Current.CancellationToken);
        english.Texts.ShouldBe(["Who is Toto?"]);
        _fake.Count("/chat/completions").ShouldBe(0);

        _fake.ChatAnswers.Enqueue("""{"texts":["Who is Toto?"]}""");
        var russian = await translate.TransformAsync(new SearchQuery("q/ru", "Кто такой Тото?", "ru"), TestContext.Current.CancellationToken);
        russian.Texts.ShouldBe(["Who is Toto?"]);
        var body = _fake.Requests.Last().Body;
        body.ShouldContain("Translate it into natural English");
        body.ShouldContain("Кто такой Тото?");
    }

    [Fact]
    public void The_loader_fills_translate_to_en_and_checks_the_edition_languages()
    {
        var config = PipelineConfigLoader.Load(WriteConfig("translate", """{ "mode": "hybrid", "editionLanguages": "question+en", "query": { "method": "translate-to-en", "profile": "chat" } }"""));
        config.Retrieval.Query.ShouldBe(new QueryConfig { Method = "translate-to-en", Profile = "chat", Prompt = "query-translate-to-en.v1", Count = 1, Original = false });
        config.Retrieval.EditionLanguages.ShouldBe("question+en");
        var run = new RunResult
        {
            Name = "t",
            Config = System.Text.Json.Nodes.JsonNode.Parse(PipelineConfigLoader.ToJson(config))!.AsObject(),
            Index = new IndexStats("x", 0, 0, 0, 0, 0, 0, 0, null, null),
            Usage = [],
            QuerySeconds = 0,
            Summary = new Dictionary<string, Estimate>(),
            Queries = [],
        };
        run.Pipeline.ShouldContain("query translate-to-en chat query-translate-to-en.v1; editions question+en");

        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(WriteConfig("bad", """{ "mode": "bm25", "editionLanguages": "ru" }""")))
            .Message.ShouldContain("Unknown 'retrieval.editionLanguages' 'ru'");
    }

    [Fact]
    public async Task Retrieval_eval_matches_by_chapter_and_keeps_the_books_asked_for()
    {
        var golden = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            golden,
            [
                GoldenSetValidatorTests.Question(),
                GoldenSetValidatorTests.Question(QuestionTypes.Aggregation, "oz", "oz-002"),
            ],
            TestContext.Current.CancellationToken);
        var bm25 = WriteConfig("bm25", """{ "mode": "bm25", "editionLanguages": "question" }""");

        var code = await RunAsync("eval", "retrieval", "-c", bm25, "--file", golden, "--reports", _folder.Path, "--split", "test",
            "--match", "chapter", "--book", "oz", "--exp", "EXP-00", "--label", "chapters");

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_chapters.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await RetrievalReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        report.Match.ShouldBe(EvidenceMatching.Chapter);
        report.Books.ShouldBe(["oz"]);
        // Only English editions are indexed, so ru and sv questions find nothing with the "question" filter.
        report.GetRun("bm25").Queries.Where(q => q.Language != "en").ShouldAllBe(q => q.Hits.Count == 0);
        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("| Matching | **chapter level**");
        markdown.ShouldContain("| Books | questions of oz only |");

        (await RunAsync("eval", "retrieval", "-c", bm25, "--file", golden, "--book", "alice")).ShouldBe(2);
        _error.ToString().ShouldContain("No questions of the book(s) alice");
    }

    private string WriteConfig(string name, string retrieval)
    {
        var path = _folder.File($"{name}.json");
        File.WriteAllText(path, $$"""
            { "name": "{{name}}", "editions": ["oz/en"], "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256 }, "embedding": "embed" }, "retrieval": {{retrieval}} }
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
