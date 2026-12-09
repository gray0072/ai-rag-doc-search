using DocSearch.Core.Corpus;

namespace DocSearch.UnitTests.Corpus;

public sealed class QuoteFinderTests
{
    private const string Br = "  ";

    private static readonly Edition Fixture = EditionParser.Parse(
        $"""
        # Fixture

        ## One

        “I’m going home,” said Dorothy—and she went.

        > Twinkle, twinkle,{Br}
        > little bat

        ## Two

        Ещё раз сказала Алиса: «ёлка».
        """,
        "fix",
        "en",
        "fix/en.md");

    [Theory]
    [InlineData("I'm going home", "fix/en/c01/p001")]
    [InlineData("\"i’M GOING HOME,\" SAID", "fix/en/c01/p001")]
    [InlineData("Dorothy-and she", "fix/en/c01/p001")]
    [InlineData("twinkle,   little bat", "fix/en/c01/p002")]
    [InlineData("еще раз", "fix/en/c02/p001")]
    [InlineData("\"елка\"", "fix/en/c02/p001")]
    public void Find_folds_case_quotes_dashes_yo_and_whitespace(string quote, string id)
    {
        var match = QuoteFinder.Find([Fixture], quote).ShouldHaveSingleItem();

        match.Paragraph.Id.ToString().ShouldBe(id);
    }

    [Fact]
    public void Find_returns_offsets_into_the_edition_text()
    {
        var match = QuoteFinder.Find([Fixture], "going home").ShouldHaveSingleItem();

        Fixture.Text.Substring(match.Start, match.Length).ShouldBe("going home");
    }

    [Fact]
    public void Find_returns_every_occurrence_and_nothing_for_blank_quotes()
    {
        QuoteFinder.Find([Fixture], "twinkle").Count.ShouldBe(2);
        QuoteFinder.Find([Fixture], "   ").ShouldBeEmpty();
        QuoteFinder.Find([Fixture], "not in the book").ShouldBeEmpty();
    }

    [Fact]
    public async Task Find_silver_shoes_lists_paragraphs_of_oz()
    {
        var corpus = await TestCorpus.GetAsync();

        var matches = QuoteFinder.Find(corpus.Editions, "silver shoes");

        matches.ShouldNotBeEmpty();
        matches.ShouldAllBe(m => m.Edition.Id == "oz/en");
    }
}
