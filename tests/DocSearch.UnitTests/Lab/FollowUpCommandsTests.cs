using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.Core.Evaluation;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary>
/// <c>lab eval followups</c> (I15): the follow-up set and its checks, the rewrites with the service's condenser, the three
/// retrieval runs scored by the golden evidence, and the report. A fake chat model, BM25 (no embeddings), temp files.
/// </summary>
public sealed class FollowUpCommandsTests : IDisposable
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
    public async Task The_command_rewrites_each_follow_up_and_scores_raw_rewrite_and_golden_retrieval()
    {
        var golden = await WriteGoldenSetAsync(Splits.Dev);
        var followUps = WriteFollowUps(FollowUpLine("fu-01", "oz-001"));
        var config = WriteConfig();
        var questions = GoldenSetValidatorTests.Question().Question;

        // The rewrite returns the golden question in en and ru and keeps the Swedish follow-up.
        _fake.ChatResponder = request =>
        {
            var user = request["messages"]![1]!["content"]!.GetValue<string>();
            return user.Contains("language=\"English\"", StringComparison.Ordinal) ? Standalone(questions.En)
                : user.Contains("language=\"Russian\"", StringComparison.Ordinal) ? Standalone(questions.Ru)
                : Standalone("Vad gav han dem?");
        };

        var code = await RunAsync(
            "eval", "followups", "-c", config, "--file", golden, "--followups", followUps, "--reports", _folder.Path, "-e", "EXP-00", "--label", "fu smoke");

        code.ShouldBe(0, _error.ToString());
        _output.ToString().ShouldContain("3 follow-ups rewritten (2 changed, 0 with problems)");

        // One rewrite call per language, with the history in that language.
        var bodies = _fake.Requests.Select(r => JsonNode.Parse(r.Body)!["messages"]![1]!["content"]!.GetValue<string>()).ToList();
        bodies.Count.ShouldBe(3);
        bodies[1].ShouldContain("<question>Кто такой Волшебник?</question>");
        bodies[1].ShouldContain("<follow-up language=\"Russian\">Что он им дал?</follow-up>");

        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_fu-smoke.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = JsonSerializer.Deserialize<FollowUpReport>(await File.ReadAllTextAsync(stem + ".json", TestContext.Current.CancellationToken), RetrievalReport.JsonOptions)!;
        report.Runs.Select(r => r.Name).ShouldBe(["raw", "rewrite", "golden"]);
        report.Rewrites.Select(w => (w.Language, w.Rewritten, w.Rewrite)).ShouldBe(
            [("en", true, questions.En), ("ru", true, questions.Ru), ("sv", false, "Vad gav han dem?")]);
        report.Rewrites.ShouldAllBe(w => w.GoldenQuestion == questions.Get(w.Language));
        report.RewriteProfile.ShouldBe("chat");
        report.RewritePrompt.ShouldBe("query-condense.v1");
        report.FollowUps.Count.ShouldBe(1);

        // The rewrite run searched the rewritten texts: equal to the golden run where the rewrite is the golden question.
        var rewrite = report.GetRun("rewrite");
        var goldenRun = report.GetRun("golden");
        rewrite.Queries.Select(q => q.Query).ShouldBe(["oz-001/en", "oz-001/ru", "oz-001/sv"]);
        rewrite.Queries[0].Hits.ShouldBe(goldenRun.Queries[0].Hits);
        rewrite.Summary.Keys.ShouldBe(["all", "en", "ru", "sv"]);
        rewrite.Summary["en"].Keys.ShouldBe(FollowUpCommands.Metrics);

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("## Hypothesis\n\nWritten before the run");
        markdown.ShouldContain("| fu-01 (oz-001) | sv | Vad gav han dem? | *kept* |");
        markdown.ShouldContain("## Hypothesis check");
        markdown.ShouldContain("| rewrite calls | chat | chat | `fake-chat` | 3 | 0 | 3 |");
    }

    [Fact]
    public async Task A_follow_up_on_a_test_question_or_an_unknown_question_is_refused()
    {
        var golden = await WriteGoldenSetAsync(Splits.Test);
        var followUps = WriteFollowUps(FollowUpLine("fu-01", "oz-001"), FollowUpLine("fu-02", "oz-404"), FollowUpLine("fu-02", "oz-001"));

        var code = await RunAsync("eval", "followups", "-c", WriteConfig(), "--file", golden, "--followups", followUps);

        code.ShouldBe(2);
        var message = _error.ToString();
        message.ShouldContain("fu-02: the id is used 2 times.");
        message.ShouldContain("fu-01, fu-02: one follow-up per golden question (oz-001).");
        message.ShouldContain("fu-01: the golden question oz-001 must be answerable and in dev (it is aggregation, test).");
        message.ShouldContain("fu-02: no golden question 'oz-404'.");
        _fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_committed_follow_up_set_is_valid_against_the_golden_set()
    {
        var root = RepositoryPaths.FindRoot();
        var set = await FollowUpSet.LoadAsync(Path.Combine(root, FollowUpSet.DefaultRelativePath), TestContext.Current.CancellationToken);
        var golden = await GoldenSet.LoadAsync(Path.Combine(root, GoldenSet.DefaultRelativePath), TestContext.Current.CancellationToken);

        set.Validate(golden).ShouldBeEmpty();
        set.FollowUps.Count.ShouldBeInRange(12, 20);
        set.FollowUps.Select(f => golden.Questions.Single(q => q.Id == f.Golden).Type).Distinct().Count().ShouldBeGreaterThanOrEqualTo(4);
    }

    private static string Standalone(string question) => new JsonObject { ["question"] = question }.ToJsonString();

    private static string FollowUpLine(string id, string golden) =>
        new JsonObject
        {
            ["id"] = id,
            ["golden"] = golden,
            ["history"] = new JsonArray(new JsonObject
            {
                ["question"] = Text("Who is the Wizard?", "Кто такой Волшебник?", "Vem är trollkarlen?"),
                ["answer"] = Text("The ruler of the Emerald City [oz/en/c10/p001].", "Правитель Изумрудного города.", "Härskaren i Smaragdstaden."),
            }),
            ["followUp"] = Text("What did he give them?", "Что он им дал?", "Vad gav han dem?"),
        }.ToJsonString();

    private static JsonObject Text(string en, string ru, string sv) => new() { ["en"] = en, ["ru"] = ru, ["sv"] = sv };

    private string WriteFollowUps(params string[] lines)
    {
        var path = _folder.File("followups.jsonl");
        File.WriteAllText(path, string.Join("\n", lines) + "\n");
        return path;
    }

    private async Task<string> WriteGoldenSetAsync(string split)
    {
        var path = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(path, [GoldenSetValidatorTests.Question() with { Split = split }], TestContext.Current.CancellationToken);
        return path;
    }

    /// <summary>BM25 over oz/en (no embeddings), the answer profile <c>chat</c> (the rewrite's default).</summary>
    private string WriteConfig()
    {
        var path = _folder.File("followups-config.json");
        File.WriteAllText(path, """
            {
              "name": "fu",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 },
              "answer": { "profile": "chat" }
            }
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
