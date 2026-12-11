using DocSearch.Core.Answering;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;
using DocSearch.UnitTests.Evaluation;

namespace DocSearch.UnitTests.Answering;

/// <summary>Context assembly, citation checks, language detection, answer metrics and agreement (I08, spec 06–07).</summary>
public sealed class AnswerCoreTests
{
    /// <summary>The chunks of chapter c17 (the Wizard's gifts) of oz/en, paragraph-pack 256 with one paragraph of overlap.</summary>
    private static async Task<(BookCorpus Corpus, List<Chunk> Chunks)> ChapterAsync()
    {
        var corpus = await TestCorpus.GetAsync();
        var chunks = new ParagraphPackChunker(256, 1, O200kTokenCounter.Instance).Split(corpus.FindEdition("oz/en")!).Where(c => c.Chapter == 17).ToList();
        return (corpus, chunks);
    }

    private static AnswerContext Assemble(BookCorpus corpus, IReadOnlyList<Chunk> ranked, int budget = 100_000, string order = PassageOrders.Rank, int k = 10) =>
        ContextAssembler.Assemble(ranked, corpus.FindEdition, k, budget, order, O200kTokenCounter.Instance);

    [Fact]
    public async Task Passages_carry_their_paragraph_ids_and_chapter_and_overlaps_are_not_repeated()
    {
        var (corpus, chunks) = await ChapterAsync();
        var context = Assemble(corpus, [chunks[2], chunks[0], chunks[1]]);

        context.Passages.Select(p => p.Chunk).ShouldBe([chunks[2], chunks[0], chunks[1]]);
        context.Passages.Select(p => p.Rank).ShouldBe([1, 2, 3]);
        var first = context.Passages[0].Text;
        first.ShouldStartWith("Passage 1: The Wonderful Wizard of Oz, Chapter XVI. The Magic Art of the Great Humbug\n[oz/en/c17/p");
        var segments = context.Passages.SelectMany(p => p.Segments).ToList();
        segments.Select(s => s.Paragraph).ShouldBeUnique();
        context.ParagraphIds.Count.ShouldBe(segments.Count);
        chunks.Take(3).SelectMany(c => c.Paragraphs).Distinct().Count().ShouldBe(segments.Count);
        context.Tokens.ShouldBe(context.Passages.Sum(p => p.Tokens));
        context.Render().ShouldBe(string.Join("\n\n", context.Passages.Select(p => p.Text)));
        context.TextOf(segments[0].Paragraph.ToString()).ShouldBe(segments[0].Text);
        context.TextOf("oz/en/c01/p001").ShouldBeNull();
    }

    [Fact]
    public async Task The_budget_ends_the_list_at_the_first_passage_that_does_not_fit_and_k_limits_it()
    {
        var (corpus, chunks) = await ChapterAsync();
        var one = Assemble(corpus, chunks, budget: 0);
        one.Passages.ShouldBeEmpty();

        var all = Assemble(corpus, chunks);
        var budget = all.Passages[0].Tokens + all.Passages[1].Tokens + 1;
        var cut = Assemble(corpus, chunks, budget);
        cut.Passages.Count.ShouldBe(2);
        cut.Tokens.ShouldBeLessThanOrEqualTo(budget);
        Assemble(corpus, chunks, k: 3).Passages.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Book_order_sorts_the_selected_passages_by_position_and_renumbers_them()
    {
        var (corpus, chunks) = await ChapterAsync();
        var context = Assemble(corpus, [chunks[4], chunks[0], chunks[2]], order: PassageOrders.Book);

        context.Passages.Select(p => p.Chunk).ShouldBe([chunks[0], chunks[2], chunks[4]]);
        context.Passages.Select(p => p.Rank).ShouldBe([2, 3, 1]);
        context.Passages.Select(p => p.Number).ShouldBe([1, 2, 3]);
        context.Passages[0].Text.ShouldStartWith("Passage 1: ");
    }

    [Fact]
    public async Task Citations_are_split_into_valid_and_hallucinated_and_quotes_are_checked_in_english()
    {
        var (corpus, chunks) = await ChapterAsync();
        var context = Assemble(corpus, [chunks[0]]);
        var segment = context.Passages[0].Segments[^1];
        var id = segment.Paragraph.ToString();
        var words = string.Join(' ', segment.Text.Split(' ').Take(6));
        var answer = new GroundedAnswer
        {
            Answerable = true,
            Answer = $"It says \"{words}\" [{id}]. Also \"these words are not in the book at all\" [{id}, oz/en/c99/p001].",
            Citations = [id, "oz/en/c01/p001"],
            Language = "en",
        };

        var checkedEn = AnswerChecks.Check(answer, context, "en");
        checkedEn.Citations.ShouldBe([id]);
        checkedEn.Hallucinated.ShouldBe(["oz/en/c99/p001", "oz/en/c01/p001"]);
        checkedEn.Uncited.ShouldBeFalse();
        checkedEn.Misquotes.ShouldBe(["these words are not in the book at all"]);
        AnswerChecks.Check(answer, context, "sv").Misquotes.ShouldBeEmpty();

        var uncited = AnswerChecks.Check(answer with { Answer = "Bran.", Citations = ["oz/en/c99/p001"] }, context, "en");
        uncited.Uncited.ShouldBeTrue();
        AnswerChecks.Check(answer with { Answerable = false, Answer = "Not said.", Citations = [] }, context, "en").Uncited.ShouldBeFalse();
    }

    [Fact]
    public void Citations_are_removed_from_the_text_a_judge_or_reader_compares()
    {
        AnswerChecks.WithoutCitations("Bran and pins [oz/en/c17/p010, oz/en/c17/p011]. A silk heart [oz/en/c17/p020].")
            .ShouldBe("Bran and pins. A silk heart.");
        AnswerChecks.Quotes("He said \"so\" and «это очень длинная цитата»").ShouldBe(["это очень длинная цитата"]);
    }

    [Theory]
    [InlineData("The Wizard gave the Scarecrow brains made of bran [oz/en/c17/p010].", "en")]
    [InlineData("Волшебник дал Страшиле мозги из отрубей [oz/en/c17/p010].", "ru")]
    [InlineData("Trollkarlen gav Fågelskrämman hjärnor av kli och nålar [oz/en/c17/p010].", "sv")]
    [InlineData("Avsnitten säger inte vad hon hette.", "sv")]
    [InlineData("The passages do not say.", "en")]
    [InlineData("", "en")]
    public void The_language_of_an_answer_is_detected(string text, string language) =>
        LanguageDetector.Detect(text).ShouldBe(language);

    [Fact]
    public async Task Answer_metrics_follow_the_refusal_citations_and_the_judge()
    {
        var (corpus, chunks) = await ChapterAsync();
        var question = GoldenSetValidatorTests.Question();
        var validation = GoldenSetValidator.Validate([question], corpus);
        var spans = new EvidenceSpans(validation.Evidence).For(question.Id);
        spans.Count.ShouldBe(3);
        var holding = chunks.Where(c => spans.Any(s => s.IsCoveredBy(c))).ToList();
        var context = Assemble(corpus, holding);
        var bran = corpus.FindEdition("oz/en")!.Paragraphs.First(p => spans[0].Start >= p.Start && spans[0].End <= p.End).Id.ToString();
        var other = context.ParagraphIds.First(id => id != bran && !spans.Any(s => Overlap(corpus, id, s)));
        var answer = new GroundedAnswer { Answerable = true, Answer = $"Bran brains [{bran}].", Citations = [bran, other], Language = "en" };
        var verdict = new JudgeVerdict
        {
            Grade = 1,
            Claims = [new JudgedClaim("bran brains", true, [bran]), new JudgedClaim("a heart", false, [])],
        };

        var m = AnswerMetrics.Compute(question, "en", spans, context, AnswerChecks.Check(answer, context, "en"), verdict, corpus);

        m[AnswerMetrics.Correctness].ShouldBe(0.5);
        m[AnswerMetrics.Correct].ShouldBe(0);
        m[AnswerMetrics.Faithfulness].ShouldBe(0.5);
        m[AnswerMetrics.CitationRecall].ShouldBe(1.0 / 3, 1e-9);
        m[AnswerMetrics.CitationPrecision].ShouldBe(0.5);
        m[AnswerMetrics.ContextRecall].ShouldBe(1);
        m[AnswerMetrics.RefusedAnswerable].ShouldBe(0);
        m[AnswerMetrics.Language].ShouldBe(1);
        m.ShouldNotContainKey(AnswerMetrics.RefusedUnanswerable);

        // A refusal of an answerable question: correctness 0 without a judge, no citation metrics.
        var refusal = answer with { Answerable = false, Answer = "Пассажи этого не говорят." };
        var r = AnswerMetrics.Compute(question, "en", spans, context, AnswerChecks.Check(refusal, context, "en"), new JudgeVerdict(), corpus);
        (r[AnswerMetrics.Correctness], r[AnswerMetrics.RefusedAnswerable], r[AnswerMetrics.Language]).ShouldBe((0, 1, 0));
        r.ShouldNotContainKey(AnswerMetrics.CitationRecall);
        r.ShouldNotContainKey(AnswerMetrics.Faithfulness);

        // A run without a judge has no correctness, also not for a refusal.
        var unjudged = AnswerMetrics.Compute(question, "en", spans, context, AnswerChecks.Check(refusal, context, "en"), null, corpus);
        unjudged.ShouldNotContainKey(AnswerMetrics.Correctness);
        unjudged[AnswerMetrics.RefusedAnswerable].ShouldBe(1);

        // An unanswerable question, refused; closed-book has no context metrics.
        var unanswerable = GoldenSetValidatorTests.Question(QuestionTypes.Unanswerable, "oz", "oz-003") with { Evidence = [] };
        var u = AnswerMetrics.Compute(unanswerable, "en", [], null, AnswerChecks.Check(refusal with { Answer = "Not said." }, AnswerContext.Empty, "en"), new JudgeVerdict(), corpus);
        u.Keys.Order(StringComparer.Ordinal).ShouldBe([AnswerMetrics.Language, AnswerMetrics.RefusedUnanswerable]);
        u[AnswerMetrics.RefusedUnanswerable].ShouldBe(1);
    }

    [Fact]
    public void Answer_outcomes_average_a_metric_over_the_queries_it_applies_to()
    {
        AnswerOutcome Outcome(string question, string language, params (string Metric, double Value)[] metrics) => new()
        {
            Query = $"{question}/{language}",
            Question = question,
            Language = language,
            Type = "fact",
            Book = "oz",
            Split = "dev",
            Answerable = true,
            Passages = [],
            Refused = false,
            Answer = "",
            Citations = [],
            TimingsMs = new Dictionary<string, double>(),
            Metrics = metrics.ToDictionary(m => m.Metric, m => m.Value),
        };

        AnswerOutcome[] outcomes =
        [
            Outcome("a", "en", ("correctness", 1), ("faithfulness", 1)),
            Outcome("a", "ru", ("correctness", 0)),
            Outcome("b", "en", ("correctness", 1)),
        ];

        AnswerOutcomes.PerQuestion(outcomes, "correctness").ShouldBe(new Dictionary<string, double> { ["a"] = 0.5, ["b"] = 1 });
        AnswerOutcomes.PerQuestion(outcomes, "faithfulness").ShouldBe(new Dictionary<string, double> { ["a"] = 1 });
        AnswerOutcomes.Estimate(outcomes, "correctness").Mean.ShouldBe(0.75);
        AnswerOutcomes.Estimate(outcomes, "citation-recall").Count.ShouldBe(0);
    }

    [Fact]
    public void Cohens_kappa_corrects_agreement_for_chance()
    {
        Agreement.CohensKappa([(0, 0), (1, 1), (2, 2), (2, 2)]).ShouldBe(1);
        Agreement.Accuracy([(0, 0), (1, 2)]).ShouldBe(0.5);

        // 50 pairs: observed 0.70; chance 0.5·0.6 + 0.5·0.4 = 0.50; kappa (0.70 − 0.50) / 0.50 = 0.40.
        List<(bool, bool)> pairs =
        [
            .. Enumerable.Repeat((true, true), 20), .. Enumerable.Repeat((true, false), 5),
            .. Enumerable.Repeat((false, true), 10), .. Enumerable.Repeat((false, false), 15),
        ];
        Agreement.CohensKappa(pairs).ShouldBe(0.4, 1e-9);
        Agreement.CohensKappa<int>([(2, 2), (2, 2)]).ShouldBe(1);
        double.IsNaN(Agreement.CohensKappa<int>([])).ShouldBeTrue();
    }

    private static bool Overlap(BookCorpus corpus, string id, EvidenceSpan span)
    {
        var p = corpus.FindParagraph(ParagraphId.Parse(id))!;
        return p.Start < span.End && span.Start < p.End;
    }
}
