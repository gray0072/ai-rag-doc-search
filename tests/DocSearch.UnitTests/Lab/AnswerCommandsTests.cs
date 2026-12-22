using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.Core.Answering;
using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.Lab;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Answering;
using DocSearch.Lab.Eval;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using DocSearch.UnitTests.AI;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Lab;

/// <summary>The answerer, the judge, the answer configuration and <c>lab ask</c>, <c>lab eval answers|labels|judge-agreement</c> (I08) with a fake provider.</summary>
public sealed class AnswerCommandsTests : IDisposable
{
    private const string Bran = "oz/en/c17/p010";

    /// <summary>One answer that parses as every structured type of I08: an answer, a grade and a claim list.</summary>
    private const string UniversalAnswer =
        """{"answerable":true,"answer":"He gave him bran brains [oz/en/c17/p010].","citations":["oz/en/c17/p010"],"language":"en","reason":"Matches in part.","grade":1,"claims":[{"claim":"bran brains","supported":true,"paragraphs":["oz/en/c17/p010","oz/en/c99/p001"]}]}""";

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
    public async Task The_answerer_sends_delimited_passages_and_falls_back_after_one_retry()
    {
        using var session = Session();
        var context = await ContextAsync();
        var answerer = new LlmAnswerer(session.Providers.CreateChatClient("chat"), session.Prompts.Get("answer"), "chat", AnswerMethods.Rag, TimeProvider.System);

        _fake.ChatAnswers.Enqueue(UniversalAnswer);
        var good = await answerer.AnswerAsync("What brains?", context, TestContext.Current.CancellationToken);
        good.Answer.Answerable.ShouldBeTrue();
        good.Answer.Citations.ShouldBe([Bran]);
        (good.Attempts, good.Failed, good.InputTokens, good.OutputTokens).ShouldBe((1, false, 40, 10));
        var body = _fake.Requests.Last().Body;
        body.ShouldContain("<passages>\\nPassage 1: The Wonderful Wizard of Oz");
        body.ShouldContain("</passages>\\n\\nQuestion: What brains?");
        body.ShouldContain("json_schema");

        _fake.ChatAnswers.Enqueue("""{"answerable":true,"answer":" ","citations":[],"language":"english"}""");
        _fake.ChatAnswers.Enqueue("not json");
        var failed = await answerer.AnswerAsync("Other question?", context, TestContext.Current.CancellationToken);
        failed.Failed.ShouldBeTrue();
        failed.Answer.Answerable.ShouldBeFalse();
        failed.Answer.Answer.ShouldBe(LlmAnswerer.FallbackAnswer);
        failed.Attempts.ShouldBe(2);
        failed.Problems.ShouldHaveSingleItem().ShouldStartWith("answer: The answer is not valid JSON");
        _fake.Requests.Last().Body.ShouldContain("is empty");
        _fake.Requests.Last().Body.ShouldContain("must be one of en, ru, sv");

        LlmAnswerer.UserMessage("Who?", context, AnswerMethods.ClosedBook).ShouldBe("Question: Who?");
    }

    [Fact]
    public void Faithfulness_kappa_is_not_reported_when_the_hand_labels_have_one_class()
    {
        AnswerLabel Label(string id) => new() { Id = id, Source = "r#a", Query = id, Type = "fact", Question = "Q?", Answer = "A.", Faithful = true, Correctness = 2 };
        var agreement = new JudgeAgreement(
            "judge",
            "judge-model",
            "judge-correctness.v1",
            [(Label("q1"), 2, 2), (Label("q2"), 1, 2)],
            [(Label("q1"), true, true), (Label("q2"), true, false)],
            [])
        { Usd = 0.25m };

        double.IsNaN(agreement.FaithfulKappa).ShouldBeTrue();
        agreement.FaithfulAccuracy.ShouldBe(0.5);
        var markdown = JudgeAgreement.Write([agreement], "labels.jsonl", [Label("q1"), Label("q2")]);
        markdown.ShouldContain("| 0.50 | n/a | 0 | 0.25");
    }

    [Fact]
    public async Task The_judge_grades_against_the_reference_and_checks_claims_against_the_passages()
    {
        using var session = Session();
        var context = await ContextAsync();
        var judge = AnswerCommands.CreateJudge(session, "chat", TimeProvider.System);

        _fake.ChatAnswers.Enqueue("""{"reason":"Half of it.","grade":1}""");
        _fake.ChatAnswers.Enqueue("""{"claims":[{"claim":"bran","supported":true,"paragraphs":["oz/en/c17/p010","oz/en/c99/p001"]},{"claim":"a heart","supported":false}]}""");
        var result = await judge.JudgeAsync("Что дал Волшебник?", "Bran brains.", context, $"Bran [{Bran}].", TestContext.Current.CancellationToken);

        result.Verdict.Grade.ShouldBe(1);
        result.Verdict.GradeReason.ShouldBe("Half of it.");
        result.Verdict.Claims.ShouldNotBeNull().Select(c => (c.Supported, c.Paragraphs.Count)).ShouldBe([(true, 1), (false, 0)]);
        result.Problems.ShouldBeEmpty();
        var requests = _fake.Requests.TakeLast(2).Select(r => r.Body).ToList();
        requests[0].ShouldContain("Reference answer: Bran brains.");
        requests[0].ShouldContain("Answer: Bran.");
        requests[1].ShouldContain("<passages>");

        _fake.ChatAnswers.Enqueue("""{"reason":"?","grade":5}""");
        _fake.ChatAnswers.Enqueue("""{"reason":"?","grade":3}""");
        var invalid = await judge.JudgeAsync("Q?", "R.", null, "A.", TestContext.Current.CancellationToken);
        invalid.Verdict.Grade.ShouldBeNull();
        invalid.Problems.ShouldHaveSingleItem().ShouldContain("\"grade\" must be 0, 1 or 2, not 3");
    }

    [Theory]
    [InlineData("""{ "profile": "chat", "method": "poem" }""", "Unknown answer method 'poem'")]
    [InlineData("""{ "profile": "" }""", "The answer needs 'profile'")]
    [InlineData("""{ "profile": "chat", "method": "closed-book", "contextBudget": 1000 }""", "'contextBudget' belongs to the 'rag' and 'agent' answer methods.")]
    [InlineData("""{ "profile": "chat", "method": "agent", "order": "book" }""", "'order' and 'neighbors' belong to the 'rag' answer method.")]
    [InlineData("""{ "profile": "chat", "method": "agent", "steps": 0 }""", "'steps' must be 1..12.")]
    [InlineData("""{ "profile": "chat", "steps": 3 }""", "'steps' belongs to the 'agent' answer method.")]
    [InlineData("""{ "profile": "chat", "contextBudget": 10 }""", "'contextBudget' must be ≥ 100 tokens.")]
    [InlineData("""{ "profile": "chat", "order": "random" }""", "Unknown passage order 'random'")]
    [InlineData("""{ "profile": "chat", "method": "long-context" }""", "The 'long-context' answer method needs 'scope'")]
    [InlineData("""{ "profile": "chat", "method": "long-context", "scope": "shelf" }""", "Unknown long-context scope 'shelf'")]
    [InlineData("""{ "profile": "chat", "scope": "book" }""", "'scope' belongs to the 'long-context' answer method.")]
    [InlineData("""{ "profile": "chat", "method": "long-context", "scope": "book", "contextBudget": 1000 }""", "'contextBudget' belongs to the 'rag' and 'agent' answer methods.")]
    [InlineData("""{ "profile": "chat", "method": "long-context", "scope": "routed-book" }""", "The long-context scope 'routed-book' needs a book router")]
    public void Invalid_answer_sections_are_refused(string answer, string message)
    {
        var path = WriteConfig("bad", answer);
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path)).Message.ShouldContain(message);
    }

    [Fact]
    public void An_answer_section_gets_its_defaults_and_another_method_replaces_the_base_object()
    {
        var rag = PipelineConfigLoader.Load(WriteConfig("rag", """{ "profile": "chat" }"""));
        rag.Answer.ShouldBe(new AnswerConfig { Method = "rag", Profile = "chat", Prompt = "answer.v1", ContextBudget = 2000, Order = "rank", Neighbors = 0 });

        var child = _folder.File("closed.json");
        File.WriteAllText(child, """{ "base": "rag-config.json", "name": "closed", "answer": { "method": "closed-book", "profile": "chat" } }""");
        PipelineConfigLoader.Load(child).Answer.ShouldBe(new AnswerConfig { Method = "closed-book", Profile = "chat", Prompt = "answer-closed-book.v1" });
        PipelineConfigLoader.Load(WriteConfig("plain", null)).Answer.ShouldBeNull();
    }

    [Fact]
    public void Every_experiment_07_configuration_loads_and_answers_on_the_baseline_retrieval()
    {
        var folder = Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "exp-07");
        var configs = Directory.GetFiles(folder, "*.json").Select(f => PipelineConfigLoader.Load(f)).ToList();

        configs.Count.ShouldBeGreaterThan(10);
        configs.ShouldAllBe(c => c.Answer != null);
        configs.Where(c => c.Answer!.Method == AnswerMethods.Rag && c.Retrieval.Mode == "dense" && c.Name != "deepseek-flash-no-rerank")
            .ShouldAllBe(c => c.Retrieval.Rerank != null && c.Retrieval.Rerank.Profile == "deepseek-flash" && c.Retrieval.Rerank.Depth == 20);
        configs.Where(c => c.Answer!.ContextBudget > 2000).ShouldAllBe(c => c.Retrieval.K >= 20);
    }

    [Fact]
    public void Every_experiment_10_configuration_loads_with_the_rag_retrieval_pinned()
    {
        var folder = Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "exp-10");
        var configs = Directory.GetFiles(folder, "*.json").Select(f => PipelineConfigLoader.Load(f)).ToList();

        configs.Select(c => c.Answer!.Scope ?? c.Answer.Method).Order(StringComparer.Ordinal).ShouldBe(["all", "book", "oracle-chapter", "rag", "retrieved-chapter"]);
        configs.ShouldAllBe(c => c.Answer!.Profile == "deepseek-flash" && c.Answer.Prompt == "answer.v1" && c.Index.Embedding == "gemini-embedding" && c.Retrieval.Rerank!.Depth == 20);
        configs.Where(c => c.Answer!.Method == AnswerMethods.LongContext).ShouldAllBe(c => c.Answer!.ContextBudget == null && c.Answer.Order == null);
    }

    [Fact]
    public async Task Ask_renders_citations_as_numbers_with_their_sources_and_flags_unknown_ids()
    {
        var context = await ContextAsync();
        var answer = new GroundedAnswer
        {
            Answerable = true,
            Answer = $"Bran and pins [{Bran}]. Straw [oz/en/c99/p001]. Again bran [{Bran}].",
            Citations = [Bran],
            Language = "en",
        };
        var result = new AskResult(null, context, new AnswerResult(answer, [], 1, 1, 1, TimeSpan.Zero), AnswerChecks.Check(answer, context, "en"));

        AnswerCommands.WriteAnswer(result, _output);

        var text = _output.ToString();
        text.ShouldStartWith("Bran and pins [1]. Straw [?]. Again bran [1].");
        text.ShouldContain($"[1] The Wonderful Wizard of Oz, Chapter XVI. The Magic Art of the Great Humbug ({Bran}): \"");
        text.ShouldContain("Not in the passages (removed): oz/en/c99/p001");
    }

    [Fact]
    public async Task Answers_eval_scores_every_run_and_labels_feed_the_judge_agreement()
    {
        var golden = await WriteGoldenSetAsync();
        var rag = WriteConfig("rag", """{ "profile": "chat" }""");
        var closed = WriteConfig("closed", """{ "method": "closed-book", "profile": "chat" }""");
        _fake.ChatAnswer = UniversalAnswer;

        var code = await RunAsync("eval", "answers", "-c", rag, "-c", closed, "--file", golden, "--reports", _folder.Path, "-s", "test", "-j", "judge", "-e", "EXP-00", "--label", "answers smoke");

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_answers-smoke.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await AnswerReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        report.Judge.ShouldBe(new JudgeInfo("judge", "fake-chat", "judge-correctness.v1, judge-faithfulness.v1"));
        var run = report.GetRun("rag");
        run.Queries.Count.ShouldBe(9);
        run.Summary[AnswerMetrics.Correctness].Mean.ShouldBe(0.5);
        run.Summary[AnswerMetrics.RefusedUnanswerable].Mean.ShouldBe(0);
        run.Summary[AnswerMetrics.Language].Mean.ShouldBe(1.0 / 3, 1e-4);
        run.Queries.ShouldAllBe(q => q.TimingsMs.ContainsKey("answer") && q.TimingsMs.ContainsKey("search"));
        run.Queries.Where(q => q.Language == "en").ShouldAllBe(q => q.Passages.Count > 0 && q.ContextTokens > 0); // BM25 finds nothing for ru, sv
        run.AnswerUsd.ShouldNotBeNull().ShouldBeGreaterThan(0);
        var closedRun = report.GetRun("closed");
        closedRun.Queries.ShouldAllBe(q => q.Passages.Count == 0 && !q.Metrics.ContainsKey(AnswerMetrics.Faithfulness));
        closedRun.Prompt.ShouldBe("answer-closed-book.v1");

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("# EXP-00 — answers smoke");
        markdown.ShouldContain("| Judge | judge (`fake-chat`), prompts `judge-correctness.v1, judge-faithfulness.v1`, temperature 0 |");
        markdown.ShouldContain("| `rag` | rag | chat (`fake-chat`) | `answer.v1` | 10 / 2,000 / rank |");
        markdown.ShouldContain("## Paired comparison with `rag`");
        markdown.ShouldContain("### Worst answerable questions of `rag`");
        markdown.ShouldContain("### Unanswerable questions that `rag` answered (3 of 3 queries)");
        (await File.ReadAllTextAsync(Path.Combine(_folder.Path, "test-runs.md"), TestContext.Current.CancellationToken)).ShouldContain("| EXP-00 | test | `rag`, `closed` |");

        var labels = _folder.File("labels.jsonl");
        _output.GetStringBuilder().Clear();
        (await RunAsync("eval", "labels", "-r", stem + ".json#rag", "-n", "5", "-o", labels, "--file", golden)).ShouldBe(0, _error.ToString());
        var drawn = await AnswerLabels.LoadAsync(labels, TestContext.Current.CancellationToken);
        drawn.Count.ShouldBe(3); // one answer per question
        drawn.Select(d => d.Query[..6]).ShouldBeUnique();
        drawn.Where(d => d.Query.StartsWith("oz-003", StringComparison.Ordinal)).ShouldAllBe(d => d.Reference == null);
        drawn.Where(d => !d.Query.StartsWith("oz-003", StringComparison.Ordinal)).ShouldAllBe(d => d.Reference != null);
        drawn.ShouldAllBe(d => d.Query.EndsWith("/en", StringComparison.Ordinal) ? d.Context!.Contains("\n[oz/en/c", StringComparison.Ordinal) : d.Context == null);
        (await RunAsync("eval", "labels", "-r", stem + ".json#rag", "-o", labels, "--file", golden)).ShouldBe(2);

        await AnswerLabels.SaveAsync(labels, drawn.Select(d => d with { Correctness = d.Reference is null ? null : 2, Faithful = d.Context is null ? null : true, Labeler = "test" }), TestContext.Current.CancellationToken);
        _output.GetStringBuilder().Clear();
        (await RunAsync("eval", "judge-agreement", "--labels", labels, "-j", "judge", "-e", "EXP-00", "--reports", _folder.Path)).ShouldBe(0, _error.ToString());
        var agreement = _output.ToString();
        agreement.ShouldContain("labeled by test");
        agreement.ShouldContain("| judge | `fake-chat` |");
        agreement.ShouldContain("- correctness oz-00");
        Directory.GetFiles(_folder.Path, "*_EXP-00_judge-agreement.md").ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Long_context_runs_read_chapters_or_books_and_the_judge_reads_the_cited_chapters()
    {
        var golden = await WriteGoldenSetAsync();
        string[] scopes = [LongContextScopes.OracleChapter, LongContextScopes.RetrievedChapter, LongContextScopes.Book, LongContextScopes.All];
        var configs = scopes.SelectMany(scope => new[] { "-c", WriteConfig(scope, $$"""{ "method": "long-context", "scope": "{{scope}}", "profile": "chat" }""") }).ToList();
        _fake.ChatAnswer = UniversalAnswer;
        _fake.CachedPromptTokens = 30;

        var code = await RunAsync(["eval", "answers", .. configs, "--file", golden, "--reports", _folder.Path, "-s", "test", "-j", "judge", "-e", "EXP-00", "--label", "long"]);

        code.ShouldBe(0, _error.ToString());
        var stem = Directory.GetFiles(_folder.Path, "*_EXP-00_long.json").ShouldHaveSingleItem()[..^".json".Length];
        var report = await AnswerReport.LoadAsync(stem + ".json", TestContext.Current.CancellationToken);
        var oracle = report.GetRun(LongContextScopes.OracleChapter);
        oracle.Queries.Where(q => q.Answerable).ShouldAllBe(q => q.Passages.Count == 1 && q.Passages[0] == "oz/en/c17" && q.EvidenceDepth == null && q.Metrics[AnswerMetrics.ContextRecall] == 1);
        oracle.Queries.Single(q => q.Query == "oz-003/en").Passages.ShouldHaveSingleItem(); // no evidence: the chapter of the top hit
        oracle.Queries.Single(q => q.Query == "oz-003/en").TimingsMs.ShouldContainKey("search");
        report.GetRun(LongContextScopes.RetrievedChapter).Queries.Where(q => q.Language == "en").ShouldAllBe(q => q.Passages.Count == 1 && q.TimingsMs.ContainsKey("search"));
        var book = report.GetRun(LongContextScopes.Book);
        book.Queries.ShouldAllBe(q => q.Passages.Count == 25 && q.ContextTokens > 40_000 && !q.TimingsMs.ContainsKey("search"));
        book.Queries.Where(q => q.Answerable).ShouldAllBe(q => q.EvidenceDepth > 0.5 && q.EvidenceDepth < 0.8);
        book.Queries.ShouldAllBe(q => q.CachedInputTokens == 30 && (q.Hallucinated == null || q.Hallucinated.Count == 0));
        book.AnswerCachedInputTokens.ShouldBe(30 * book.Queries.Count);
        book.AnswerUsdWithProviderCache.ShouldNotBeNull();
        report.GetRun(LongContextScopes.All).Queries.ShouldAllBe(q => q.Passages.Count == 25);

        var bodies = _fake.Requests.Select(r => r.Body).ToList();
        bodies.ShouldContain(b => b.Contains("[oz/en/c01/p001]", StringComparison.Ordinal)); // the answer model reads the whole book
        var faithfulness = bodies.Where(b => b.Contains("\"name\":\"claims\"", StringComparison.Ordinal)).ToList();
        faithfulness.ShouldNotBeEmpty();
        faithfulness.ShouldAllBe(b => !b.Contains("[oz/en/c01/p001]", StringComparison.Ordinal) && b.Contains("[oz/en/c17/p010]", StringComparison.Ordinal)); // the judge, only the cited chapter

        var markdown = await File.ReadAllTextAsync(stem + ".md", TestContext.Current.CancellationToken);
        markdown.ShouldContain("| `book` | long-context | chat (`fake-chat`) | `answer.v1` | scope `book` | — |");
        markdown.ShouldContain("| `oracle-chapter` | long-context | chat (`fake-chat`) | `answer.v1` | scope `oracle-chapter` | bm25");
        markdown.ShouldContain("## Evidence position in a long context");
        markdown.ShouldContain("(75%)");

        _output.GetStringBuilder().Clear();
        (await RunAsync("ask", "Who?", "-c", WriteConfig("ask-book", """{ "method": "long-context", "scope": "book", "profile": "chat" }"""))).ShouldBe(2);
        _error.ToString().ShouldContain("answers golden questions only");
    }

    [Fact]
    public async Task The_routed_book_scope_reads_the_book_the_router_names_and_all_books_when_it_names_none()
    {
        var path = _folder.File("routed-config.json");
        File.WriteAllText(path, """
            {
              "name": "routed",
              "editions": ["oz/en", "alice/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10, "books": { "filter": "router", "profile": "chat" } },
              "answer": { "method": "long-context", "scope": "routed-book", "profile": "chat" }
            }
            """);

        _fake.ChatAnswers.Enqueue("""{"book":"oz"}""");
        _fake.ChatAnswers.Enqueue(UniversalAnswer);
        (await RunAsync("ask", "What brains did the Wizard give?", "-c", path)).ShouldBe(0, _error.ToString());
        var answer = _fake.Requests.Last().Body;
        answer.ShouldContain("[oz/en/c01/p001]");
        answer.ShouldNotContain("[alice/en/c01/p001]");
        _fake.Requests.Count(r => r.Body.Contains("\"name\":\"book\"", StringComparison.Ordinal)).ShouldBe(1);

        _fake.ChatAnswers.Enqueue("""{"book":"narnia"}""");
        _fake.ChatAnswers.Enqueue("""{"book":"narnia"}""");
        _fake.ChatAnswers.Enqueue(UniversalAnswer);
        (await RunAsync("ask", "Who is Aslan?", "-c", path)).ShouldBe(0, _error.ToString());
        var all = _fake.Requests.Last().Body;
        all.ShouldContain("[oz/en/c01/p001]");
        all.ShouldContain("[alice/en/c01/p001]");
    }

    private static async Task<AnswerContext> ContextAsync()
    {
        var corpus = await TestCorpus.GetAsync();
        var chunks = new ParagraphPackChunker(256, 1, O200kTokenCounter.Instance).Split(corpus.FindEdition("oz/en")!)
            .Where(c => c.Paragraphs.Any(p => p.ToString() == Bran))
            .ToList();
        return ContextAssembler.Assemble(chunks, corpus.FindEdition, 10, 4000, PassageOrders.Rank, O200kTokenCounter.Instance);
    }

    private async Task<string> WriteGoldenSetAsync()
    {
        var path = _folder.File("golden.jsonl");
        await GoldenSet.SaveAsync(
            path,
            [
                GoldenSetValidatorTests.Question(),
                GoldenSetValidatorTests.Question(QuestionTypes.Fact, "oz", "oz-002"),
                GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-003") with { Evidence = [] },
            ],
            TestContext.Current.CancellationToken);
        return path;
    }

    /// <summary>A bm25 configuration over oz/en (no embeddings) with the given answer section, or none.</summary>
    private string WriteConfig(string name, string? answer)
    {
        var path = _folder.File($"{name}-config.json");
        File.WriteAllText(path, $$"""
            {
              "name": "{{name}}",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256, "overlapParagraphs": 1 } },
              "retrieval": { "mode": "bm25", "k": 10 }{{(answer is null ? "" : $",\n  \"answer\": {answer}")}}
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
        return LabCli.Create(_output, _error, factory).Parse(args).InvokeAsync(cancellationToken: TestContext.Current.CancellationToken);
    }
}
