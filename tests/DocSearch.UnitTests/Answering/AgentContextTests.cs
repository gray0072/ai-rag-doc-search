using DocSearch.Core.Answering;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Answering;

/// <summary>What the agent's tools show (I12, spec 06 §6): passages without repeats, reads around a paragraph, refused ids.</summary>
public sealed class AgentContextTests
{
    private static async Task<(BookCorpus Corpus, AgentContext Context, List<Chunk> Chunks)> ChapterAsync()
    {
        var corpus = await TestCorpus.GetAsync();
        var chunks = new ParagraphPackChunker(256, 1, O200kTokenCounter.Instance).Split(corpus.FindEdition("oz/en")!).Where(c => c.Chapter == 17).ToList();
        return (corpus, new AgentContext(corpus.FindEdition, O200kTokenCounter.Instance), chunks);
    }

    [Fact]
    public async Task A_search_shows_new_passages_within_k_and_the_budget_and_never_repeats_them()
    {
        var (_, context, chunks) = await ChapterAsync();

        var first = context.AddSearch([chunks[0], chunks[1]], k: 10, budget: 100_000);
        first.Passages.ShouldBe([chunks[0].Id, chunks[1].Id]);
        first.Error.ShouldBeNull();
        first.Text.ShouldStartWith("Passage 1: The Wonderful Wizard of Oz, Chapter XVI. The Magic Art of the Great Humbug\n[oz/en/c17/p");
        first.Text.ShouldContain("\n\nPassage 2: ");
        first.Tokens.ShouldBe(context.Passages.Sum(p => p.Tokens));

        var second = context.AddSearch([chunks[1], chunks[0], chunks[2], chunks[3]], k: 3, budget: 100_000);
        second.Passages.ShouldBe([chunks[2].Id]); // k counts the repeats too
        second.Text.ShouldStartWith("Passage 3: ");
        second.Text.ShouldEndWith("(2 more matches were shown before.)");
        second.Text.ShouldNotContain($"[{chunks[1].Paragraphs[^1]}]"); // the overlap paragraph of chunk 1 and 2 is not repeated

        var none = context.AddSearch([chunks[0], chunks[2]], k: 10, budget: 100_000);
        none.Passages.ShouldBeEmpty();
        none.Text.ShouldBe("No new passages: the 2 best matches were shown before.");
        context.AddSearch([], 10, 100).Text.ShouldBe("No passages found.");
        context.AddSearch([chunks[5]], 10, budget: 10).Passages.ShouldBeEmpty();

        var answer = context.ToAnswerContext();
        answer.Passages.Select(p => p.Number).ShouldBe([1, 2, 3]);
        answer.Tokens.ShouldBe(answer.Passages.Sum(p => p.Tokens));
        answer.ParagraphIds.ShouldBe(context.ParagraphIds, ignoreOrder: true);
        chunks.Take(3).SelectMany(c => c.Paragraphs).Select(p => p.ToString()).Distinct().ShouldBe(answer.ParagraphIds, ignoreOrder: true);
    }

    [Fact]
    public async Task A_read_shows_the_paragraph_and_its_neighbors_once_and_refuses_unknown_ids()
    {
        var (corpus, context, _) = await ChapterAsync();
        var chapter = corpus.FindEdition("oz/en")!.Chapters[16];

        var after = context.AddRead("oz/en/c17/p010", 2);
        after.Passages.ShouldBe(["read:oz/en/c17/p010..oz/en/c17/p012"]);
        after.Text.ShouldStartWith("Passage 1: The Wonderful Wizard of Oz, Chapter XVI. The Magic Art of the Great Humbug\n[oz/en/c17/p010] So the Wizard");
        after.Text.ShouldContain("\n[oz/en/c17/p012] ");

        var before = context.AddRead(" oz/en/c17/p011 ", -3);
        before.Passages.ShouldBe(["read:oz/en/c17/p008..oz/en/c17/p009"]);
        before.Text.ShouldEndWith("(2 of the 4 paragraphs were shown before.)");

        context.AddRead("oz/en/c17/p009", -1).Text.ShouldBe("Nothing new: oz/en/c17/p008..oz/en/c17/p009 were shown before.");
        var last = chapter.Paragraphs[^1].Id.ToString();
        context.AddRead(last, 50).Text.ShouldEndWith("(End of the chapter.)");
        context.AddRead(chapter.Paragraphs[^20].Id.ToString(), 50).Passages.ShouldHaveSingleItem().ShouldEndWith(chapter.Paragraphs[^10].Id.ToString()); // at most 10 after

        context.AddRead("p010", 1).Error.ShouldBe("'p010' is not a paragraph id; ids look like oz/en/c04/p015.");
        context.AddRead("oz/en/c17/p999", 1).Error.ShouldBe("There is no paragraph oz/en/c17/p999: use an id that a passage showed.");
        context.AddRead("oz/en/c99/p001", 1).Text.ShouldStartWith("Error: There is no paragraph oz/en/c99/p001");
        context.ToAnswerContext().ParagraphIds.ShouldContain("oz/en/c17/p008");
    }

    [Fact]
    public async Task A_paragraph_a_chunk_showed_in_part_is_read_whole()
    {
        var corpus = await TestCorpus.GetAsync();
        var edition = corpus.FindEdition("oz/en")!;
        var paragraph = edition.FindParagraph(ParagraphId.Parse("oz/en/c17/p010"))!;
        var half = paragraph.Text.Length / 2;
        var piece = new Chunk("oz/en/c17#piece", "oz/en", 17, paragraph.Start, paragraph.Start + half, paragraph.Text[..half], 10, [paragraph.Id]);
        var context = new AgentContext(corpus.FindEdition, O200kTokenCounter.Instance);

        context.AddSearch([piece], 10, 1000).Passages.ShouldBe([piece.Id]);
        var read = context.AddRead("oz/en/c17/p010", 0);

        read.Passages.ShouldHaveSingleItem();
        read.Text.ShouldEndWith(paragraph.Text.Trim());
    }
}
