using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Chunking;

public sealed class FixedTokenChunkerTests
{
    [Fact]
    public async Task Chunks_stay_in_their_chapter_and_cover_it_without_gaps()
    {
        var oz = await OzAsync();
        var chunks = new FixedTokenChunker(512, 0, O200kTokenCounter.Instance).Split(oz);

        chunks.Count.ShouldBeGreaterThan(50);
        chunks.Select(c => c.Id).ShouldBeUnique();
        foreach (var chapter in oz.Chapters)
        {
            var own = chunks.Where(c => c.Chapter == chapter.Number).ToList();
            own.ShouldNotBeEmpty();
            own[0].Start.ShouldBe(chapter.Start);
            own[^1].End.ShouldBe(chapter.End);
            own[0].Text.ShouldStartWith(chapter.Title);
            foreach (var (left, right) in own.Zip(own.Skip(1)))
            {
                right.Start.ShouldBeGreaterThanOrEqualTo(left.End);
                string.IsNullOrWhiteSpace(oz.Text[left.End..right.Start]).ShouldBeTrue();
            }
        }
    }

    [Fact]
    public async Task Text_tokens_and_paragraphs_agree_with_the_span()
    {
        var oz = await OzAsync();
        var chunks = new FixedTokenChunker(128, 0, O200kTokenCounter.Instance).Split(oz);

        foreach (var chunk in chunks)
        {
            chunk.Edition.ShouldBe("oz/en");
            chunk.Book.ShouldBe("oz");
            chunk.Text.ShouldBe(oz.Text[chunk.Start..chunk.End]);
            chunk.Tokens.ShouldBe(O200kTokenCounter.Instance.CountTokens(chunk.Text));
            chunk.Tokens.ShouldBeLessThanOrEqualTo(128 + 2);
            var expected = oz.Paragraphs.Where(p => p.Start < chunk.End && p.End > chunk.Start).Select(p => p.Id);
            chunk.Paragraphs.ShouldBe(expected);
        }
    }

    [Fact]
    public async Task Overlapping_windows_share_text_and_the_result_is_deterministic()
    {
        var oz = await OzAsync();
        var chunker = new FixedTokenChunker(256, 64, O200kTokenCounter.Instance);
        var chunks = chunker.Split(oz);

        chunker.Name.ShouldBe("fixed-256-o64");
        var sameChapter = chunks.Zip(chunks.Skip(1)).Where(p => p.First.Chapter == p.Second.Chapter && p.Second.End != oz.Chapters[p.Second.Chapter - 1].End).ToList();
        sameChapter.ShouldNotBeEmpty();
        sameChapter.ShouldAllBe(p => p.Second.Start < p.First.End);
        chunker.Split(oz).Select(c => (c.Id, c.Start, c.End)).ShouldBe(chunks.Select(c => (c.Id, c.Start, c.End)));
        new FixedTokenChunker(512, 0, O200kTokenCounter.Instance).Name.ShouldBe("fixed-512");
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(100, 100)]
    [InlineData(100, -1)]
    public void Invalid_sizes_are_refused(int size, int overlap) =>
        Should.Throw<ArgumentOutOfRangeException>(() => new FixedTokenChunker(size, overlap, O200kTokenCounter.Instance));

    private static async Task<Edition> OzAsync() => (await TestCorpus.GetAsync()).FindEdition("oz/en")!;
}
