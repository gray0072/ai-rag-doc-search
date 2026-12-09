using DocSearch.Core.Corpus;

namespace DocSearch.UnitTests.Corpus;

/// <summary>The loader on the real book files (FR-C1, FR-C2). Counts change only when the corpus is rebuilt.</summary>
public sealed class RealCorpusTests
{
    [Fact]
    public async Task Loads_all_seven_editions_with_their_chapters()
    {
        var corpus = await TestCorpus.GetAsync();

        corpus.Editions.Select(e => $"{e.Id}:{e.Chapters.Count}").ShouldBe([
            "alice/en:12", "alice/ru:12", "alice/sv:13",
            "jungle-book/en:14", "jungle-book/ru:9", "jungle-book/sv:14",
            "oz/en:25",
        ]);
        corpus.Editions.ShouldAllBe(e => e.Author != null && e.Source != null && e.License != null);
        corpus.Editions.Where(e => e.Language != "en").ShouldAllBe(e => e.Translator != null);
    }

    [Fact]
    public async Task Offsets_point_at_the_paragraph_text()
    {
        var corpus = await TestCorpus.GetAsync();

        foreach (var edition in corpus.Editions)
        {
            foreach (var paragraph in edition.Paragraphs)
            {
                edition.Text.AsSpan(paragraph.Start, paragraph.Text.Length).SequenceEqual(paragraph.Text).ShouldBeTrue(paragraph.Id.ToString());
                paragraph.Text.ShouldNotBeNullOrWhiteSpace(paragraph.Id.ToString());
            }
        }
    }

    [Fact]
    public async Task Markup_is_removed_from_paragraph_texts()
    {
        var corpus = await TestCorpus.GetAsync();

        var paragraphs = corpus.Editions.SelectMany(e => e.Paragraphs).ToList();
        paragraphs.ShouldNotContain(p => p.Text.Contains('_', StringComparison.Ordinal));
        paragraphs.ShouldNotContain(p => p.Text.StartsWith("> ", StringComparison.Ordinal));
        paragraphs.ShouldNotContain(p => p.Text.Contains("  \n", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Ids_and_offsets_are_stable_across_loads()
    {
        var first = await TestCorpus.LoadAsync();
        var second = await TestCorpus.LoadAsync();

        Snapshot(second).ShouldBe(Snapshot(first));
    }

    [Fact]
    public async Task First_paragraph_of_chapter_one_of_oz_is_the_cyclone()
    {
        var corpus = await TestCorpus.GetAsync();

        var paragraph = corpus.FindParagraph(ParagraphId.Parse("oz/en/c02/p001")).ShouldNotBeNull();

        corpus.FindEdition("oz/en")!.GetChapter(paragraph).Title.ShouldBe("Chapter I. The Cyclone");
        paragraph.Text.ShouldStartWith("Dorothy lived in the midst of the great Kansas prairies");
    }

    [Fact]
    public async Task Verse_blocks_of_the_jungle_book_are_paragraphs_of_their_own()
    {
        var corpus = await TestCorpus.GetAsync();

        var verse = corpus.FindEdition("jungle-book/en")!.Paragraphs.First(p => p.Kind == ParagraphKind.Verse);

        verse.Text.ShouldStartWith("Now Rann the Kite brings home the night\nThat Mang the Bat sets free");
    }

    private static List<string> Snapshot(BookCorpus corpus) =>
        [.. corpus.Editions.SelectMany(e => e.Paragraphs).Select(p => $"{p.Id} {p.Start} {p.End} {p.Text.GetHashCode(StringComparison.Ordinal)}")];
}
