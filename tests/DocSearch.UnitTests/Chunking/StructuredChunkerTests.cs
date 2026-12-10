using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Chunking;

/// <summary>The structure-aware strategies of I05 on the real Oz text (spec 04 §1: spans, ids, chapters, determinism).</summary>
public sealed class StructuredChunkerTests
{
    private static readonly O200kTokenCounter Tokens = O200kTokenCounter.Instance;

    private static readonly float[] Diagonal = [1f, 1f];

    public static TheoryData<string> Strategies => ["sentence-pack", "paragraph-pack", "paragraph", "sentence-window", "parent-child", "semantic"];

    [Theory]
    [MemberData(nameof(Strategies))]
    public async Task Chunks_agree_with_their_span_stay_in_their_chapter_and_have_unique_ids(string strategy)
    {
        var oz = await OzAsync();
        var chunks = Create(strategy).Split(oz);

        chunks.Count.ShouldBeGreaterThan(30);
        chunks.Select(c => c.Id).ShouldBeUnique();
        foreach (var chunk in chunks)
        {
            var chapter = oz.Chapters[chunk.Chapter - 1];
            chunk.Id.ShouldStartWith(chapter.Id + "#");
            chunk.Start.ShouldBeGreaterThanOrEqualTo(chapter.Start);
            chunk.End.ShouldBeLessThanOrEqualTo(chapter.End);
            chunk.Text.ShouldBe(oz.Text[chunk.Start..chunk.End]);
            chunk.Tokens.ShouldBe(Tokens.CountTokens(chunk.Text));
            chunk.MatchText.ShouldBe(oz.Text[chunk.MatchStart..chunk.MatchEnd]);
            chunk.MatchStart.ShouldBeGreaterThanOrEqualTo(chunk.Start);
            chunk.MatchEnd.ShouldBeLessThanOrEqualTo(chunk.End);
            chunk.Paragraphs.ShouldBe(oz.Paragraphs.Where(p => p.Start < chunk.End && p.End > chunk.Start).Select(p => p.Id));
            char.IsWhiteSpace(chunk.Text[0]).ShouldBeFalse();
            char.IsWhiteSpace(chunk.Text[^1]).ShouldBeFalse();
        }

        Create(strategy).Split(oz).Select(c => (c.Id, c.Start, c.End, c.MatchStart, c.MatchEnd))
            .ShouldBe(chunks.Select(c => (c.Id, c.Start, c.End, c.MatchStart, c.MatchEnd)));
    }

    [Theory]
    [InlineData("sentence-pack")]
    [InlineData("paragraph-pack")]
    [InlineData("paragraph")]
    [InlineData("semantic")]
    public async Task Packing_strategies_cover_each_chapter_in_order_without_gaps_or_overlap(string strategy)
    {
        var oz = await OzAsync();
        var chunks = Create(strategy).Split(oz);

        foreach (var chapter in oz.Chapters)
        {
            var own = chunks.Where(c => c.Chapter == chapter.Number).ToList();
            own[0].Text.ShouldStartWith(chapter.Title);
            own[^1].End.ShouldBe(chapter.End);
            foreach (var (left, right) in own.Zip(own.Skip(1)))
            {
                right.Start.ShouldBeGreaterThan(left.Start);
                right.Start.ShouldBeGreaterThanOrEqualTo(left.End);
                string.IsNullOrWhiteSpace(oz.Text[left.End..right.Start]).ShouldBeTrue();
            }
        }

        chunks.ShouldAllBe(c => !c.IsExpanded);
    }

    [Fact]
    public async Task Sentence_packs_end_at_sentence_ends_and_respect_the_size()
    {
        var oz = await OzAsync();
        var chunks = new SentencePackChunker(128, 0, Tokens).Split(oz);
        var sentenceEnds = ChapterLayout.Of(oz, Tokens).SelectMany(l => l.Sentences).Select(s => s.End).ToHashSet();
        var single = ChapterLayout.Of(oz, Tokens).SelectMany(l => l.Sentences).Where(s => s.Tokens > 128).Select(s => s.Start).ToHashSet();

        chunks.ShouldAllBe(c => sentenceEnds.Contains(c.End));
        chunks.Where(c => !single.Contains(c.Start)).ShouldAllBe(c => c.Tokens <= 128);
        chunks.Average(c => c.Tokens).ShouldBeGreaterThan(90);
    }

    [Fact]
    public async Task Paragraph_packs_cut_at_paragraph_ends_unless_a_paragraph_is_too_long()
    {
        var oz = await OzAsync();
        var chunks = new ParagraphPackChunker(128, 0, Tokens).Split(oz);
        var layouts = ChapterLayout.Of(oz, Tokens);
        var paragraphEnds = layouts.SelectMany(l => l.Blocks.Select(b => l.Sentences[b.End.Value - 1].End)).ToHashSet(); // paragraphs and headings
        var longOnes = oz.Paragraphs.Where(p => Tokens.CountTokens(p.Text) > 128).ToList();
        var sentences = ChapterLayout.Of(oz, Tokens).SelectMany(l => l.Sentences).Select(s => (s.Start, s.End)).ToHashSet();

        longOnes.ShouldNotBeEmpty();
        chunks.Where(c => c.Tokens > 128 && !sentences.Contains((c.Start, c.End))).ShouldBeEmpty();
        foreach (var chunk in chunks.Where(c => !paragraphEnds.Contains(c.End)))
        {
            // Only a long paragraph is cut inside, by sentences.
            longOnes.ShouldContain(p => p.Start < chunk.End && chunk.End < p.End);
        }
    }

    [Fact]
    public async Task Overlap_shares_whole_units_with_the_previous_chunk()
    {
        var oz = await OzAsync();
        var paragraphs = new ParagraphPackChunker(256, 1, Tokens).Split(oz);
        var sentences = new SentencePackChunker(256, 2, Tokens).Split(oz);

        new ParagraphPackChunker(256, 1, Tokens).Name.ShouldBe("paragraph-pack-256-o1");
        new SentencePackChunker(256, 2, Tokens).Name.ShouldBe("sentence-pack-256-o2");
        Shared(paragraphs).ShouldBeGreaterThan(0.8);
        Shared(sentences).ShouldBeGreaterThan(0.8);

        static double Shared(IReadOnlyList<Chunk> chunks)
        {
            var pairs = chunks.Zip(chunks.Skip(1)).Where(p => p.First.Chapter == p.Second.Chapter).ToList();
            return (double)pairs.Count(p => p.Second.Start < p.First.End && p.Second.Start > p.First.Start) / pairs.Count;
        }
    }

    [Fact]
    public async Task Paragraph_chunks_merge_short_paragraphs_up_to_the_minimum()
    {
        var oz = await OzAsync();
        var chunks = new ParagraphChunker(64, 512, Tokens).Split(oz);
        var paragraphStarts = oz.Paragraphs.Select(p => p.Start).ToHashSet();

        new ParagraphChunker(64, 512, Tokens).Name.ShouldBe("paragraph-64-512");
        chunks.Count.ShouldBeGreaterThan(oz.Chapters.Count * 5);
        chunks.Count.ShouldBeLessThan(oz.Paragraphs.Count);
        chunks.Where(c => c.Paragraphs.Count > 1).ShouldNotBeEmpty();
        chunks.Where(c => c.Tokens > 512).ShouldBeEmpty();

        // Every chunk below the minimum ends its chapter (nothing left to merge with) or is followed by a paragraph that
        // would not fit.
        var lastOfChapter = oz.Chapters.Select(c => c.End).ToHashSet();
        chunks.Where(c => c.Tokens < 64 && !lastOfChapter.Contains(c.End)).ShouldBeEmpty();
        chunks.Where(c => c.Start != oz.Chapters[c.Chapter - 1].Start && !paragraphStarts.Contains(c.Start)).ShouldAllBe(c => c.Paragraphs.Count == 1);
    }

    [Fact]
    public async Task Sentence_windows_index_one_sentence_and_return_its_neighbors()
    {
        var oz = await OzAsync();
        var layouts = ChapterLayout.Of(oz, Tokens);
        var chunks = new SentenceWindowChunker(1, Tokens).Split(oz);

        chunks.Count.ShouldBe(layouts.Sum(l => l.Sentences.Count));
        chunks.ShouldAllBe(c => c.IsExpanded || c.Start == c.MatchStart && c.End == c.MatchEnd);
        var chapter = layouts[4];
        var own = chunks.Where(c => c.Chapter == chapter.Chapter.Number).ToList();
        own[0].MatchText.ShouldBe(chapter.Chapter.Title);
        own[0].End.ShouldBe(chapter.Sentences[1].End);
        own[5].Start.ShouldBe(chapter.Sentences[4].Start);
        own[5].MatchStart.ShouldBe(chapter.Sentences[5].Start);
        own[5].End.ShouldBe(chapter.Sentences[6].End);
        own[^1].End.ShouldBe(chapter.Chapter.End);
        own[5].Id.ShouldBe(chapter.Chapter.Id + "#006");
    }

    [Fact]
    public async Task Children_lie_inside_their_parent_and_cover_it()
    {
        var oz = await OzAsync();
        var chunks = new ParentChildChunker(128, 512, Tokens).Split(oz);
        var parents = new ParagraphPackChunker(512, 0, Tokens).Split(oz);

        chunks.Select(c => (c.Start, c.End)).Distinct().ShouldBe(parents.Select(p => (p.Start, p.End)));
        foreach (var group in chunks.GroupBy(c => (c.Start, c.End)))
        {
            var children = group.ToList();
            children.Count.ShouldBeGreaterThanOrEqualTo(1);
            children[0].MatchStart.ShouldBe(group.Key.Start);
            children[^1].MatchEnd.ShouldBe(group.Key.End);
            foreach (var (left, right) in children.Zip(children.Skip(1)))
            {
                right.MatchStart.ShouldBeGreaterThanOrEqualTo(left.MatchEnd);
                string.IsNullOrWhiteSpace(oz.Text[left.MatchEnd..right.MatchStart]).ShouldBeTrue();
            }

            children.Select(c => c.Id[..c.Id.LastIndexOf('.')]).Distinct().Count().ShouldBe(1);
        }

        chunks.Count.ShouldBeGreaterThan(parents.Count * 3);
        chunks[1].Id.ShouldBe("oz/en/c01#001.02");
    }

    [Fact]
    public async Task Semantic_chunks_break_where_neighboring_sentences_differ_most()
    {
        var oz = await OzAsync();
        var chapter = ChapterLayout.Of(oz, Tokens)[4];
        var texts = chapter.Sentences.Select(s => oz.Text[s.Start..s.End]).ToList();

        // Two "topics": the first 20 sentences point one way, the rest another; inside a topic, vectors barely differ.
        var vectors = new Dictionary<string, ReadOnlyMemory<float>>(StringComparer.Ordinal);
        for (var i = 0; i < texts.Count; i++)
        {
            vectors.TryAdd(texts[i], i < 20 ? new[] { 1f, 0.01f * (i % 3) } : new[] { 0.01f * (i % 3), 1f });
        }

        var chunker = new SemanticChunker(99, 0, 4000, Tokens, t => vectors.TryGetValue(t, out var v) ? v : Diagonal);
        var chunks = chunker.Split(oz).Where(c => c.Chapter == chapter.Chapter.Number).ToList();

        chunker.Name.ShouldBe("semantic-p99-0-4000");
        chunks.Count.ShouldBe(2);
        chunks[1].Start.ShouldBe(chapter.Sentences[20].Start);
        SemanticChunker.SentenceTexts([oz], Tokens).ShouldContain(texts[3]);
    }

    [Fact]
    public void Percentiles_interpolate_between_ranks() =>
        SemanticChunker.Percentile([4, 1, 3, 2], 50).ShouldBe(2.5);

    [Fact]
    public void Packing_starts_the_next_pack_after_the_previous_start()
    {
        int[] sizes = [50, 50, 50, 300, 50];
        var packs = ChapterLayout.Pack(sizes.Length, 120, 5, i => sizes[i], (f, c) => sizes.Skip(f).Take(c).Sum() + c - 1);

        packs.ShouldBe([0..2, 1..3, 2..3, 3..4, 4..5]);
    }

    private static IChunker Create(string strategy) => strategy switch
    {
        "sentence-pack" => new SentencePackChunker(256, 0, Tokens),
        "paragraph-pack" => new ParagraphPackChunker(512, 0, Tokens),
        "paragraph" => new ParagraphChunker(64, 512, Tokens),
        "sentence-window" => new SentenceWindowChunker(2, Tokens),
        "parent-child" => new ParentChildChunker(128, 1024, Tokens),
        "semantic" => new SemanticChunker(90, 64, 512, Tokens, FakeVector),
        _ => throw new ArgumentException(strategy),
    };

    /// <summary>A deterministic vector per text: a few character statistics, enough to make distances vary.</summary>
    private static ReadOnlyMemory<float> FakeVector(string text) =>
        new[] { text.Length % 17, text.Count(char.IsUpper), text.Count(c => c == ','), text.Count(c => c == '“') + 1f };

    private static async Task<Edition> OzAsync() => (await TestCorpus.GetAsync()).FindEdition("oz/en")!;
}
