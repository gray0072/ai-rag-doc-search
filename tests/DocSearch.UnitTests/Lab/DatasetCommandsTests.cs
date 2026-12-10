using System.Text.Json;
using DocSearch.AI.Caching;
using DocSearch.Core.Evaluation;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Dataset;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary><c>lab dataset validate|stats|split|review|draft|translate</c> on temp files with a fake chat model.</summary>
public sealed class DatasetCommandsTests : IDisposable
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
    public async Task Validate_returns_0_for_a_valid_set_and_1_with_the_errors()
    {
        var file = await WriteSetAsync(GoldenSetValidatorTests.Question());
        (await RunAsync("dataset", "validate", "--file", file)).ShouldBe(0);
        _output.ToString().ShouldContain("1 questions, 3 evidence spans resolved, 0 errors, 0 warnings");

        var bad = await WriteSetAsync(GoldenSetValidatorTests.Question() with { Evidence = [new EvidenceQuote { Edition = "oz/en", Quote = "a pink elephant in the Emerald City" }] });
        (await RunAsync("dataset", "validate", "--file", bad)).ShouldBe(1);
        _output.ToString().ShouldContain("error oz-001: Evidence \"a pink elephant in the Emerald City\" is not found in oz/en.");
    }

    [Fact]
    public async Task Validate_of_a_missing_file_is_exit_code_2()
    {
        (await RunAsync("dataset", "validate", "--file", _folder.File("none.jsonl"))).ShouldBe(2);
    }

    [Fact]
    public async Task Split_rewrites_the_file_and_stats_print_the_mix()
    {
        var questions = Enumerable.Range(1, 10).Select(i => GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", $"oz-{i:000}")).ToArray();
        var file = await WriteSetAsync(questions);

        (await RunAsync("dataset", "split", "--file", file)).ShouldBe(0);
        (await RunAsync("dataset", "stats", "--file", file)).ShouldBe(0);

        var output = _output.ToString();
        output.ShouldContain("4 dev, 6 test; 4 changed.");
        output.ShouldContain("| fact | 10 | 100% | 35% | +65.0 pt ! | 4 | 6 |");
        output.ShouldContain("| oz | 10 | 60 | 4 | 6 |");
        output.ShouldContain("Type mix NOT within ±5 points");
    }

    [Fact]
    public async Task Review_writes_the_evidence_paragraphs_with_the_quote_in_bold()
    {
        var file = await WriteSetAsync(GoldenSetValidatorTests.Question());
        var sheet = _folder.File("review.md");

        (await RunAsync("dataset", "review", "--file", file, "--out", sheet)).ShouldBe(0);

        var text = await File.ReadAllTextAsync(sheet, TestContext.Current.CancellationToken);
        text.ShouldContain("### oz-001 · aggregation · test · hand");
        text.ShouldContain("**" + GoldenSetValidatorTests.Bran + "**");
        text.ShouldContain("> `oz/en/c17/");
    }

    [Fact]
    public async Task Draft_checks_quotes_retries_once_and_keeps_the_problems_for_the_reviewer()
    {
        var bad = Draft(("fact", "What was the Scarecrow's new head filled with?", "Bran.", ["a measure of bran mixed with nails"]));
        var good = Draft(
            ("detail", "What was the Scarecrow's new head filled with?", "Bran with pins and needles.", [GoldenSetValidatorTests.Bran]),
            ("aggregation", "What did the Wizard give the Lion?", "Courage.", [GoldenSetValidatorTests.Dish]));
        _fake.ChatAnswers.Enqueue(bad);
        _fake.ChatAnswers.Enqueue(good);
        var drafts = _folder.File("drafts.jsonl");

        (await RunAsync("dataset", "draft", "--book", "oz", "--chapters", "17", "--count", "2", "--out", drafts)).ShouldBe(0);

        _fake.Count("/chat/completions").ShouldBe(2);
        var retry = _fake.Requests.Last().Body;
        retry.ShouldContain("is not in the text word for word");
        var lines = await File.ReadAllLinesAsync(drafts, TestContext.Current.CancellationToken);
        lines.Length.ShouldBe(2);
        var first = JsonSerializer.Deserialize<DraftQuestion>(lines[0], GoldenSet.JsonOptions)!;
        first.DraftId.ShouldBe("oz-c17-01");
        first.Problems.ShouldBeEmpty();
        first.Evidence.ShouldHaveSingleItem().Paragraph.ShouldStartWith("oz/en/c17/");
        first.Prompt.ShouldBe("dataset-draft.v2");
        JsonSerializer.Deserialize<DraftQuestion>(lines[1], GoldenSet.JsonOptions)!.Problems.ShouldBe(["a aggregation question needs at least two quotes"]);
        _output.ToString().ShouldContain("oz/en/c17 Chapter XVI. The Magic Art of the Great Humbug: 2 drafts, 1 clean");
    }

    [Fact]
    public async Task Translate_fills_ru_and_sv_and_sends_the_glossary_names_of_the_question()
    {
        var question = GoldenSetValidatorTests.Question() with { Question = new QuestionText { En = "What did the Wizard give the Scarecrow?", Ru = "", Sv = "" } };
        var file = await WriteSetAsync(question);
        var glossary = _folder.File("glossary.json");
        await File.WriteAllTextAsync(glossary, """{"oz":[{"en":"Scarecrow","ru":"Страшила","sv":"Fågelskrämman"},{"en":"Kalidah","ru":"Калидах","sv":"Kalidah"}]}""", TestContext.Current.CancellationToken);
        _fake.ChatAnswer = """{"translations":[{"id":"oz-001","ru":"Что Волшебник дал Страшиле?","sv":"Vad gav trollkarlen Fågelskrämman?"}]}""";

        (await RunAsync("dataset", "translate", "--file", file, "--glossary", glossary)).ShouldBe(0);

        var set = await GoldenSet.LoadAsync(file, TestContext.Current.CancellationToken);
        set.Questions.Single().Question.Ru.ShouldBe("Что Волшебник дал Страшиле?");
        set.Questions.Single().Question.Sv.ShouldBe("Vad gav trollkarlen Fågelskrämman?");
        var request = _fake.Requests.Single(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal)).Body;
        request.ShouldContain("Scarecrow");
        request.ShouldNotContain("Kalidah");
        request.ShouldContain("json_schema");
    }

    [Fact]
    public async Task Translate_keeps_questions_whose_answer_is_invalid_untranslated()
    {
        var file = await WriteSetAsync(GoldenSetValidatorTests.Question() with { Question = new QuestionText { En = "Who?", Ru = "", Sv = "" } });
        var glossary = _folder.File("glossary.json");
        await File.WriteAllTextAsync(glossary, "{}", TestContext.Current.CancellationToken);
        _fake.ChatAnswer = """{"translations":[{"id":"oz-001","ru":"Kto?","sv":"Vem?"}]}""";

        (await RunAsync("dataset", "translate", "--file", file, "--glossary", glossary)).ShouldBe(1);

        _fake.Count("/chat/completions").ShouldBe(2);
        _error.ToString().ShouldContain("oz-001: the Russian text is empty or not in Cyrillic");
        (await GoldenSet.LoadAsync(file, TestContext.Current.CancellationToken)).Questions.Single().Question.Ru.ShouldBeEmpty();
    }

    [Fact]
    public async Task Chapters_are_selected_by_ranges()
    {
        var oz = (await TestCorpus.GetAsync()).FindEdition("oz/en")!;

        DatasetCommands.SelectChapters(oz, "2-4,7").Select(c => c.Number).ShouldBe([2, 3, 4, 7]);
        DatasetCommands.SelectChapters(oz, null).Count.ShouldBe(25);
        Should.Throw<ArgumentException>(() => DatasetCommands.SelectChapters(oz, "24-27")).Message.ShouldContain("no 26, 27");
    }

    private static string Draft(params (string Type, string Question, string Answer, string[] Quotes)[] questions) =>
        JsonSerializer.Serialize(new { questions = questions.Select(q => new { type = q.Type, question = q.Question, answer = q.Answer, quotes = q.Quotes }) });

    private async Task<string> WriteSetAsync(params GoldenQuestion[] questions)
    {
        var path = _folder.File($"golden-{Guid.NewGuid():N}.jsonl");
        await GoldenSet.SaveAsync(path, questions, TestContext.Current.CancellationToken);
        return path;
    }

    private Task<int> RunAsync(params string[] args)
    {
        var path = _folder.File("ai-cache.db");
        LabAiFactory factory = log => LabAi.Open(TestAi.Options(), SqliteAiCache.Open(path), log, _fake.CreateHandler);
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }
}
