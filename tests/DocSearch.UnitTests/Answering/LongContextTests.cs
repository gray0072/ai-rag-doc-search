using DocSearch.Core.Answering;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Answering;

/// <summary>Context of the long-context mode: whole chapters with paragraph ids, and where the evidence sits (I10, spec 06 §5).</summary>
public sealed class LongContextTests
{
    [Fact]
    public async Task A_whole_book_is_one_passage_per_chapter_with_every_paragraph_id()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var assembler = new LongContextAssembler(O200kTokenCounter.Instance);

        var context = assembler.Assemble(LongContextAssembler.AllChapters([oz]));

        context.Passages.Count.ShouldBe(oz.Chapters.Count(c => c.Paragraphs.Count > 0));
        context.ParagraphIds.Count.ShouldBe(oz.Paragraphs.Count);
        context.Passages.Select(p => p.Number).ShouldBe(Enumerable.Range(1, context.Passages.Count));
        context.Passages[0].Text.ShouldStartWith($"Passage 1: The Wonderful Wizard of Oz, {oz.Chapters[0].Title}\n[oz/en/c01/p001] ");
        foreach (var p in context.Passages)
        {
            p.Chunk.Text.ShouldBe(oz.Text[p.Chunk.Start..p.Chunk.End]);
            p.Chunk.Id.ShouldBe($"oz/en/c{p.Chunk.Chapter:00}");
        }

        context.Tokens.ShouldBe(context.Passages.Sum(p => p.Tokens));
        context.Tokens.ShouldBeGreaterThan(oz.Paragraphs.Count * 10);
        context.Order.ShouldBe(PassageOrders.Book);
        assembler.Assemble(LongContextAssembler.AllChapters([oz])).ShouldBeSameAs(context);
    }

    [Fact]
    public async Task Chapters_are_found_by_evidence_and_by_cited_ids_and_numbered_by_their_place()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var c17 = oz.Chapters[16];
        var span = new EvidenceSpan("oz/en", c17.Paragraphs[9].Start, 20);

        LongContextAssembler.ChaptersOf([oz], [span]).Select(c => c.Chapter.Id).ShouldBe(["oz/en/c17"]);
        LongContextAssembler.ChaptersOf([oz], [new EvidenceSpan("alice/en", 0, 10)]).ShouldBeEmpty();
        LongContextAssembler.ChaptersOf([oz], ["oz/en/c17/p010", "oz/en/c02/p001", "oz/en/c17/p011", "not an id"]).Select(c => c.Chapter.Id)
            .ShouldBe(["oz/en/c02", "oz/en/c17"]);

        var assembler = new LongContextAssembler(O200kTokenCounter.Instance);
        var two = assembler.Assemble(LongContextAssembler.ChaptersOf([oz], ["oz/en/c02/p001", "oz/en/c17/p010"]));
        two.Passages[1].Text.ShouldStartWith("Passage 2: ");
        assembler.Assemble([(oz, c17)]).Passages.ShouldHaveSingleItem().Text.ShouldStartWith("Passage 1: ");
    }

    [Fact]
    public async Task The_evidence_depth_is_where_the_evidence_sits_in_the_passage_block()
    {
        var corpus = await TestCorpus.GetAsync();
        var oz = corpus.FindEdition("oz/en")!;
        var context = new LongContextAssembler(O200kTokenCounter.Instance).Assemble(LongContextAssembler.AllChapters([oz]));
        EvidenceSpan At(int chapter) => new("oz/en", oz.Chapters[chapter - 1].Paragraphs[0].Start, 10);

        EvidencePosition.Depth(context, [At(1)]).ShouldBe(0);
        EvidencePosition.Depth(context, [At(13)]).ShouldNotBeNull().ShouldBeInRange(0.3, 0.7);
        EvidencePosition.Depth(context, [At(25)]).ShouldNotBeNull().ShouldBeGreaterThan(0.9);
        EvidencePosition.Depth(context, [At(1), At(25)]).ShouldNotBeNull().ShouldBeInRange(0.45, 0.55);
        EvidencePosition.Depth(context, [new EvidenceSpan("alice/en", 0, 10)]).ShouldBeNull();
        EvidencePosition.Depth(context, []).ShouldBeNull();
    }
}
