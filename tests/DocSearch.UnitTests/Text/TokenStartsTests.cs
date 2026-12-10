using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Text;

public sealed class TokenStartsTests
{
    [Theory]
    [InlineData("Dorothy lived in the midst of the great Kansas prairies.")]
    [InlineData("— Ой! — воскликнула Алиса. Fågelskrämman 🦁 sa.")]
    public void Starts_are_increasing_begin_at_zero_and_count_the_tokens(string text)
    {
        var starts = O200kTokenCounter.Instance.GetTokenStarts(text);

        starts[0].ShouldBe(0);
        starts.Zip(starts.Skip(1)).ShouldAllBe(p => p.First < p.Second);
        starts[^1].ShouldBeLessThan(text.Length);
        starts.Count.ShouldBeLessThanOrEqualTo(O200kTokenCounter.Instance.CountTokens(text));
    }

    [Fact]
    public void Empty_text_has_no_tokens() => O200kTokenCounter.Instance.GetTokenStarts("").ShouldBeEmpty();
}
