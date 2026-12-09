using DocSearch.Core.Corpus;

namespace DocSearch.UnitTests.Corpus;

public sealed class ParagraphIdTests
{
    [Theory]
    [InlineData("oz/en/c02/p001", "oz", "en", 2, 1)]
    [InlineData("jungle-book/sv/c14/p156", "jungle-book", "sv", 14, 156)]
    public void Parse_and_ToString_round_trip(string value, string book, string language, int chapter, int paragraph)
    {
        var id = ParagraphId.Parse(value);

        id.ShouldBe(new ParagraphId(book, language, chapter, paragraph));
        id.ToString().ShouldBe(value);
    }

    [Fact]
    public void Edition_and_chapter_ids_are_prefixes()
    {
        var id = ParagraphId.Parse("alice/ru/c03/p012");

        id.Edition.ShouldBe("alice/ru");
        id.ChapterId.ShouldBe("alice/ru/c03");
    }

    [Theory]
    [InlineData("")]
    [InlineData("oz/en/c02")]
    [InlineData("oz/en/c2/p001")]
    [InlineData("oz/eng/c02/p001")]
    [InlineData("Oz/en/c02/p001")]
    [InlineData("oz/en/c00/p001")]
    [InlineData("oz/en/c02/p000")]
    public void TryParse_rejects_malformed_ids(string value) => ParagraphId.TryParse(value, out _).ShouldBeFalse();
}
