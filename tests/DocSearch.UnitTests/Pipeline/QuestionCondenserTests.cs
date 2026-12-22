using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.AI.Prompts;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using DocSearch.UnitTests.AI;

namespace DocSearch.UnitTests.Pipeline;

/// <summary>
/// The follow-up rewrite of a conversation (I15, <c>query-condense.v1</c>), shared by the service and
/// <c>lab eval followups</c>: what it sends, what it returns, how it fails.
/// </summary>
public sealed class QuestionCondenserTests : IDisposable
{
    private const string FollowUp = "Why did his axe cut him?";
    private const string Standalone = "Why did the Tin Woodman's axe cut off parts of his body?";

    private static readonly ConversationTurn[] History =
    [
        new("Who is Toto?", "Dorothy's little black dog [oz/en/c01/p004]."),
        new("Whom did Dorothy find rusted in the forest?", "The Tin Woodman [oz/en/c05/p010, oz/en/c05/p011]. He held an axe [oz/en/c05/p012]."),
    ];

    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();
    private readonly SqliteAiCache _cache;

    public QuestionCondenserTests() => _cache = SqliteAiCache.Open(_folder.File("ai-cache.db"));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _cache.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_rewrite_sends_the_history_without_citations_and_the_follow_up_with_its_language()
    {
        using var providers = TestAi.Providers(_fake, _cache);
        var condenser = AnswerFactory.CreateCondenser(Config("chat"), new PipelineAi(providers, new PromptLibrary()), TimeProvider.System);
        _fake.ChatAnswer = $$"""{"question":"  {{Standalone}} "}""";

        var result = await condenser.CondenseAsync(History, $" {FollowUp} ", "sv", Ct);

        result.ShouldBe(new CondensedQuestion(Standalone, true, null, 1, 40, 10, 0, result.Elapsed));
        condenser.Name.ShouldBe("condense chat query-condense.v1");
        var request = JsonNode.Parse(_fake.Requests.Single().Body)!;
        request["temperature"]!.GetValue<double>().ShouldBe(0);
        request["response_format"]!["json_schema"]!["name"]!.GetValue<string>().ShouldBe("standalone_question");
        var messages = request["messages"]!.AsArray();
        messages[0]!["content"]!.GetValue<string>().ShouldBe(new PromptLibrary().Get("query-condense").Text);
        messages[1]!["content"]!.GetValue<string>().ShouldBe(
            "<history>\n"
            + "<turn>\n<question>Who is Toto?</question>\n<answer>Dorothy's little black dog.</answer>\n</turn>\n"
            + "<turn>\n<question>Whom did Dorothy find rusted in the forest?</question>\n<answer>The Tin Woodman. He held an axe.</answer>\n</turn>\n"
            + "</history>\n\n"
            + $"<follow-up language=\"Swedish\">{FollowUp}</follow-up>");

        // Temperature 0 and cached: the same rewrite is read from the cache.
        (await condenser.CondenseAsync(History, FollowUp, "sv", Ct)).Question.ShouldBe(Standalone);
        _fake.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task A_kept_question_is_not_a_rewrite_and_no_history_needs_no_call()
    {
        using var providers = TestAi.Providers(_fake, _cache);
        var condenser = AnswerFactory.CreateCondenser(Config("chat"), new PipelineAi(providers, new PromptLibrary()), TimeProvider.System);
        _fake.ChatAnswer = $$"""{"question":"{{FollowUp}}"}""";

        var kept = await condenser.CondenseAsync(History, FollowUp, "en", Ct);
        var alone = await condenser.CondenseAsync([], FollowUp, "en", Ct);

        (kept.Question, kept.Rewritten, kept.Problem, kept.Attempts).ShouldBe((FollowUp, false, null, 1));
        alone.ShouldBe(new CondensedQuestion(FollowUp, false, null, 0, 0, 0, 0, TimeSpan.Zero));
        _fake.Requests.Count.ShouldBe(1);
    }

    [Fact]
    public async Task An_invalid_answer_is_retried_once_then_the_follow_up_is_kept_with_a_problem()
    {
        using var providers = TestAi.Providers(_fake, _cache);
        var condenser = AnswerFactory.CreateCondenser(Config("chat"), new PipelineAi(providers, new PromptLibrary()), TimeProvider.System);
        _fake.ChatAnswers.Enqueue("not json");
        _fake.ChatAnswers.Enqueue($$"""{"question":"{{new string('a', QuestionCondenser.MaxLength + 1)}}"}""");

        var result = await condenser.CondenseAsync(History, FollowUp, "en", Ct);

        (result.Question, result.Rewritten, result.Attempts).ShouldBe((FollowUp, false, 2));
        result.Problem.ShouldBe($"\"question\" has {QuestionCondenser.MaxLength + 1} characters; at most {QuestionCondenser.MaxLength} are allowed");
        _fake.Requests.Last().Body.ShouldContain("The answer is not valid JSON");
    }

    [Fact]
    public void The_profile_is_the_configuration_answer_profile_unless_one_is_named()
    {
        using var providers = TestAi.Providers(_fake, _cache);
        var ai = new PipelineAi(providers, new PromptLibrary());

        AnswerFactory.CreateCondenser(Config("chat"), ai, TimeProvider.System).Profile.ShouldBe("chat");
        AnswerFactory.CreateCondenser(Config(null), ai, TimeProvider.System, "chat").Profile.ShouldBe("chat");
        Should.Throw<ArgumentException>(() => AnswerFactory.CreateCondenser(Config(null), ai, TimeProvider.System)).Message.ShouldContain("no 'answer' section");
    }

    [Theory]
    [InlineData("He wanted brains [oz/en/c03/p040].", "He wanted brains.")]
    [InlineData("A heart [oz/en/c05/p010, oz/en/c05/p011] and courage [jungle-book/en/c01/p002].", "A heart and courage.")]
    [InlineData("The passages do not say.", "The passages do not say.")]
    [InlineData("Keep [this] and [oz/en] as they are.", "Keep [this] and [oz/en] as they are.")]
    public void Citation_brackets_are_removed_from_the_history_answers(string answer, string expected) =>
        QuestionCondenser.StripCitations(answer).ShouldBe(expected);

    private PipelineConfig Config(string? answerProfile)
    {
        var path = _folder.File($"config-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "condense",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 }{{(answerProfile is null ? "" : $$""", "answer": { "profile": "{{answerProfile}}" }""")}}
            }
            """);
        return PipelineConfigLoader.Load(path);
    }
}
