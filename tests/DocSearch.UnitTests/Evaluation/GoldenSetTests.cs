using System.Text;
using System.Text.Json;
using DocSearch.Core.Evaluation;
using DocSearch.UnitTests.AI;

namespace DocSearch.UnitTests.Evaluation;

/// <summary>The JSONL format, the split, the stats and the wording check.</summary>
public sealed class GoldenSetTests
{
    [Fact]
    public async Task Save_and_load_round_trip_keeps_non_ascii_text_readable()
    {
        using var folder = new TempDirectory();
        var path = folder.File("golden.jsonl");
        var question = GoldenSetValidatorTests.Question() with { Notes = "Chapter XVI." };

        await GoldenSet.SaveAsync(path, [question, question with { Id = "oz-002", Notes = null }], TestContext.Current.CancellationToken);
        var set = await GoldenSet.LoadAsync(path, TestContext.Current.CancellationToken);

        set.Questions.Count.ShouldBe(2);
        JsonSerializer.Serialize(set.Questions[0], GoldenSet.JsonOptions).ShouldBe(JsonSerializer.Serialize(question, GoldenSet.JsonOptions));
        set.Hash.Length.ShouldBe(12);
        var text = await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken);
        text.ShouldContain("Страшиле");
        text.ShouldContain("Fågelskrämman");
        text.ShouldNotContain("\"notes\":null");
        text.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length.ShouldBe(2);
    }

    [Fact]
    public void A_misspelled_or_missing_field_is_an_error_with_the_line_number()
    {
        const string Line1 = """{"id":"oz-001","book":"oz","type":"fact","split":"dev","answerable":true,"question":{"en":"a","ru":"б","sv":"c"},"answer":"x","origin":"hand"}""";
        var misspelled = Line1.Replace("\"answer\"", "\"anwser\"", StringComparison.Ordinal);

        GoldenSet.Parse("golden.jsonl", Encoding.UTF8.GetBytes(Line1)).Questions.ShouldHaveSingleItem().Evidence.ShouldBeEmpty();
        Should.Throw<InvalidDataException>(() => GoldenSet.Parse("golden.jsonl", Encoding.UTF8.GetBytes(Line1 + "\n\n" + misspelled)))
            .Message.ShouldStartWith("golden.jsonl:3:");
    }

    [Fact]
    public void The_split_puts_40_percent_of_each_book_and_type_into_dev_whatever_the_order()
    {
        var questions = Enumerable.Range(1, 20).Select(i => Q($"oz-{i:000}", "oz", QuestionTypes.Fact))
            .Concat(Enumerable.Range(1, 5).Select(i => Q($"alice-{i:000}", "alice", QuestionTypes.Detail)))
            .ToList();

        var split = GoldenSplit.Assign(questions);
        var reversed = GoldenSplit.Assign([.. Enumerable.Reverse(questions)]);

        split.Count(q => q.Book == "oz" && q.Split == Splits.Dev).ShouldBe(8);
        split.Count(q => q.Book == "alice" && q.Split == Splits.Dev).ShouldBe(2);
        split.OrderBy(q => q.Id, StringComparer.Ordinal).Select(q => q.Split).ShouldBe(reversed.OrderBy(q => q.Id, StringComparer.Ordinal).Select(q => q.Split));
    }

    [Fact]
    public void Stats_compare_the_type_mix_with_the_target()
    {
        var questions = Enumerable.Range(1, 10).Select(i => Q($"oz-{i:000}", "oz", i <= 5 ? QuestionTypes.Fact : QuestionTypes.Detail)).ToList();

        var stats = GoldenSetStats.Compute(questions);

        stats.Types.Single(t => t.Type == QuestionTypes.Fact).DeviationPoints.ShouldBe(15, tolerance: 1e-9);
        stats.Types.Single(t => t.Type == QuestionTypes.Detail).DeviationPoints.ShouldBe(40, tolerance: 1e-9);
        stats.MixWithinTolerance.ShouldBeFalse();
        stats.Books["oz"].ShouldBe(10);
    }

    [Theory]
    [InlineData("Who was made of silk?", "a heart made entirely of silk", "of silk")]
    [InlineData("What did Dorothy’s dog do?", "Dorothy's dog barked", "dorothy's dog")]
    [InlineData("Why?", "Because.", "")]
    public void Wording_overlap_finds_the_longest_shared_run(string question, string quote, string expected) =>
        string.Join(' ', WordingOverlap.LongestSharedRun(question, quote)).ShouldBe(expected);

    private static GoldenQuestion Q(string id, string book, string type) =>
        GoldenSetValidatorTests.Question(type, book, id) with { Split = Splits.Test };
}
