using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Text;

public sealed class WordAndTokenCounterTests
{
    [Theory]
    [InlineData("", 0)]
    [InlineData("Dorothy lived in the midst", 5)]
    [InlineData("“I don’t know,” said the Scarecrow—sadly.", 7)]
    [InlineData("— Кое-что, — сказала Алиса.", 3)]
    [InlineData("Mowgli's wolf-brothers, 1894", 3)]
    [InlineData("*      *      *", 0)]
    public void WordCounter_counts_runs_of_letters_and_digits(string text, int words) => WordCounter.Count(text).ShouldBe(words);

    [Fact]
    public void O200k_counts_tokens_and_cyrillic_costs_more_than_latin()
    {
        var tokens = O200kTokenCounter.Instance;

        tokens.Name.ShouldBe("o200k_base");
        tokens.CountTokens("").ShouldBe(0);
        tokens.CountTokens("Hello world").ShouldBe(2);
        tokens.CountTokens("Девочка Элли жила в канзасской степи").ShouldBeGreaterThan(tokens.CountTokens("Dorothy lived in the Kansas prairies"));
    }
}
