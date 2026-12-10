using DocSearch.Core.Evaluation;

namespace DocSearch.UnitTests.Evaluation;

/// <summary>FR-E1 on the real corpus: what the validator accepts and what it rejects.</summary>
public sealed class GoldenSetValidatorTests
{
    internal const string Bran = "took up a measure of bran, which he mixed with a great many pins and needles";
    internal const string Heart = "a pretty heart, made entirely of silk and stuffed with sawdust";
    internal const string Dish = "poured into a green-gold dish, beautifully carved";

    [Fact]
    public async Task A_valid_question_has_no_issues_and_its_evidence_is_resolved()
    {
        var result = await ValidateAsync(Question());

        result.Issues.ShouldBeEmpty();
        result.IsValid.ShouldBeTrue();
        result.Evidence.Count.ShouldBe(3);
        result.Evidence[0].Match.Paragraph.Id.ChapterId.ShouldBe("oz/en/c17");
        result.Evidence[0].Match.Length.ShouldBe(Bran.Length);
    }

    [Fact]
    public async Task A_quote_that_is_not_in_the_edition_is_an_error()
    {
        var result = await ValidateAsync(Question() with { Evidence = [Oz(Bran), Oz("mixed the bran with a great many nails and screws")] });

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("is not found in oz/en");
    }

    [Fact]
    public async Task A_quote_that_occurs_twice_is_an_error_that_lists_the_paragraphs()
    {
        var result = await ValidateAsync(Question() with { Evidence = [Oz(Bran), Oz("said the Scarecrow")] });

        var error = result.Errors.ShouldHaveSingleItem();
        error.Message.ShouldContain("times in oz/en");
        error.Message.ShouldContain("make it longer");
    }

    [Fact]
    public async Task Quotes_match_with_plain_quotes_and_any_case()
    {
        // The book has a typographic apostrophe (farmer’s); the quote is typed with a plain one and in capitals.
        var result = await ValidateAsync(Question(type: QuestionTypes.Fact) with { Evidence = [Oz("AUNT EM, WHO WAS THE FARMER'S WIFE")] });

        result.Errors.ShouldBeEmpty();
    }

    [Fact]
    public async Task Every_language_variant_is_required_and_ru_is_cyrillic()
    {
        var missing = await ValidateAsync(Question() with { Question = new QuestionText { En = "What did the Wizard give them?", Ru = "", Sv = "Vad gav trollkarlen dem?" } });
        missing.Errors.ShouldHaveSingleItem().Message.ShouldBe("The ru question is empty.");

        var latin = await ValidateAsync(Question() with { Question = new QuestionText { En = "What did the Wizard give them?", Ru = "Chto dal Volshebnik?", Sv = "Что дал?" } });
        latin.Errors.Select(e => e.Message).ShouldBe(["The ru question has no Cyrillic letters.", "The sv question contains Cyrillic letters."], ignoreOrder: true);
    }

    [Fact]
    public async Task Unanswerable_questions_have_no_evidence_and_answerable_ones_need_it()
    {
        var unanswerable = Question(type: QuestionTypes.Unanswerable) with { Answerable = false, Evidence = [] };
        (await ValidateAsync(unanswerable)).Errors.ShouldBeEmpty();

        (await ValidateAsync(unanswerable with { Evidence = [Oz(Bran)] })).Errors.ShouldHaveSingleItem().Message.ShouldBe("An unanswerable question has no evidence.");
        (await ValidateAsync(Question() with { Evidence = [] })).Errors.Select(e => e.Message).ShouldContain("An answerable question needs evidence.");
        (await ValidateAsync(unanswerable with { Answerable = true })).Errors.Select(e => e.Message)
            .ShouldContain("An unanswerable-type question must have answerable: false.");
    }

    [Fact]
    public async Task Aggregation_and_multi_hop_need_two_spans()
    {
        var result = await ValidateAsync(Question(type: QuestionTypes.MultiHop) with { Evidence = [Oz(Bran)] });

        result.Errors.ShouldHaveSingleItem().Message.ShouldBe("A multi-hop question needs at least two evidence spans.");
    }

    [Fact]
    public async Task Ids_must_be_unique_and_start_with_the_book()
    {
        var result = await ValidateAsync(Question(), Question(), Question(id: "alice-001"));

        result.Errors.Select(e => e.ToString()).ShouldBe(
        [
            "error oz-001: The id is used 2 times.",
            "error alice-001: The id must be '<book>-NNN' with the book 'oz'.",
        ], ignoreOrder: true);
    }

    [Fact]
    public async Task Unknown_types_splits_books_and_origins_are_errors()
    {
        var result = await ValidateAsync(Question() with { Type = "trivia", Split = "train", Origin = "copied" });

        result.Errors.Count().ShouldBe(3);
        result.Errors.ShouldContain(e => e.Message.StartsWith("Unknown type 'trivia'", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Evidence_from_another_book_is_allowed_only_for_cross_book_questions()
    {
        var alice = new EvidenceQuote { Edition = "alice/en", Quote = "The Queen of Hearts, she made some tarts" };

        (await ValidateAsync(Question(type: QuestionTypes.Fact) with { Evidence = [alice] })).Errors.ShouldHaveSingleItem().Message.ShouldContain("only cross-book");
        (await ValidateAsync(Question(type: QuestionTypes.CrossBook) with { Evidence = [Oz(Bran), alice] })).Errors.ShouldBeEmpty();
    }

    [Fact]
    public async Task Evidence_must_quote_an_english_edition()
    {
        var result = await ValidateAsync(Question(type: QuestionTypes.Fact, book: "alice", id: "alice-001") with
        {
            Evidence = [new EvidenceQuote { Edition = "alice/sv", Quote = "Alice började bli mycket trött" }],
        });

        result.Errors.ShouldContain(e => e.Message.Contains("must quote an English edition", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Overlapping_spans_are_an_error()
    {
        var result = await ValidateAsync(Question() with { Evidence = [Oz(Bran), Oz("a measure of bran, which he mixed")] });

        result.Errors.ShouldHaveSingleItem().Message.ShouldContain("overlaps another evidence span");
    }

    [Fact]
    public async Task A_paraphrase_that_copies_four_words_of_its_evidence_gets_a_warning()
    {
        var copied = Question(type: QuestionTypes.Paraphrase) with
        {
            Question = new QuestionText { En = "Who was made entirely of silk and stuffed?", Ru = "Кто?", Sv = "Vem?" },
            Evidence = [Oz(Heart)],
        };

        var result = await ValidateAsync(copied);

        result.Errors.ShouldBeEmpty();
        result.Warnings.ShouldHaveSingleItem().Message.ShouldBe("The question copies 6 words of its evidence: \"made entirely of silk and stuffed\".");
    }

    [Fact]
    public async Task Reviewed_is_required_only_when_asked()
    {
        var corpus = await TestCorpus.GetAsync();

        GoldenSetValidator.Validate([Question()], corpus).IsValid.ShouldBeTrue();
        GoldenSetValidator.Validate([Question()], corpus, requireReviewed: true).Errors.ShouldHaveSingleItem().Message.ShouldBe("Not reviewed by the owner.");
    }

    internal static GoldenQuestion Question(string type = QuestionTypes.Aggregation, string book = "oz", string id = "oz-001") => new()
    {
        Id = id,
        Book = book,
        Type = type,
        Split = Splits.Test,
        Answerable = type != QuestionTypes.Unanswerable,
        Question = new QuestionText
        {
            En = "What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?",
            Ru = "Что Волшебник дал Страшиле, Железному Дровосеку и Льву?",
            Sv = "Vad gav trollkarlen Fågelskrämman, Plåtmannen och Lejonet?",
        },
        Answer = "Brains of bran, pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.",
        Evidence = [Oz(Bran), Oz(Heart), Oz(Dish)],
        Origin = Origins.Hand,
    };

    private static EvidenceQuote Oz(string quote) => new() { Edition = "oz/en", Quote = quote };

    private static async Task<ValidationResult> ValidateAsync(params GoldenQuestion[] questions) =>
        GoldenSetValidator.Validate(questions, await TestCorpus.GetAsync());
}
