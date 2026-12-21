using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Pipeline;

namespace DocSearch.UnitTests.Retrieval;

/// <summary>Indexes with translations (EXP-11): BM25 per language, the edition language filter, chapter-level matching.</summary>
public sealed class CrossLingualTests
{
    private static readonly Chunk[] Chunks =
    [
        Chunk("alice/en/c01#001", "alice/en", 1, "Alice saw the White Rabbit run past her."),
        Chunk("alice/ru/c01#001", "alice/ru", 1, "Алиса увидела, как мимо неё пробежал Белый Кролик."),
        Chunk("alice/ru/c02#001", "alice/ru", 2, "Алиса плакала, и слёзы превратились в пруд."),
        Chunk("alice/sv/c01#001", "alice/sv", 1, "Alice såg den vita kaninen springa förbi."),
    ];

    [Fact]
    public async Task Bm25_scores_each_chunk_with_the_analyzer_of_its_language()
    {
        var bm25 = new Bm25Retriever("bm25", Chunks, 1.2, 0.75, TimeProvider.System);

        (await Ids(bm25, new SearchQuery("q/ru", "Куда бежал кролик?", "ru"))).ShouldBe(["alice/ru/c01#001"]); // кролик = Кролик
        (await Ids(bm25, new SearchQuery("q/sv", "kaninens", "sv"))).ShouldBe(["alice/sv/c01#001"]);
        (await Ids(bm25, new SearchQuery("q/en", "rabbits", "en"))).ShouldBe(["alice/en/c01#001"]);

        // "Alice" is a term of the English and the Swedish chunks; the filter keeps only the languages asked for.
        var alice = new SearchQuery("q/sv", "Alice", "sv") { Editions = EditionLanguages.For(EditionLanguages.Question, "sv") };
        (await Ids(bm25, alice)).ShouldBe(["alice/sv/c01#001"]);
        bm25.TermCount.ShouldBeGreaterThan(10);
    }

    [Fact]
    public async Task The_pipeline_limits_the_search_to_the_editions_of_the_question_language()
    {
        var bm25 = new Bm25Retriever("bm25", Chunks, 1.2, 0.75, TimeProvider.System);
        var question = new RetrievalPipeline("p", bm25, null, null, 0, TimeProvider.System, editionLanguages: EditionLanguages.Question);
        var withEnglish = new RetrievalPipeline("p", bm25, null, null, 0, TimeProvider.System, editionLanguages: EditionLanguages.QuestionAndEnglish);
        var any = new RetrievalPipeline("p", bm25, null, null, 0, TimeProvider.System);
        var query = new SearchQuery("q/ru", "Alice Алиса", "ru");

        (await Ids(question, query)).Order(StringComparer.Ordinal).ShouldBe(["alice/ru/c01#001", "alice/ru/c02#001"]);
        (await Ids(withEnglish, query)).Order(StringComparer.Ordinal).ShouldBe(["alice/en/c01#001", "alice/ru/c01#001", "alice/ru/c02#001"]);
        (await Ids(any, query)).Count.ShouldBe(4);
        EditionLanguages.For(EditionLanguages.Any, "ru").ShouldBeNull();
        Should.Throw<ArgumentException>(() => EditionLanguages.For("other", "ru"));
    }

    [Fact]
    public async Task The_chapter_map_of_the_repository_maps_translated_chapters_to_the_original()
    {
        var corpus = await TestCorpus.GetAsync();
        var map = await ChapterMap.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), ChapterMap.DefaultRelativePath), corpus, TestContext.Current.CancellationToken);

        map.ToOriginal("jungle-book/ru", 1).ShouldBeNull(); // the preface
        map.ToOriginal("jungle-book/ru", 2).ShouldBe(1);
        map.ToOriginal("jungle-book/ru", 6).ShouldBe(7); // The White Seal
        map.ToOriginal("alice/sv", 13).ShouldBeNull(); // the afterword
        map.ToOriginal("alice/ru", 5).ShouldBe(5);
        map.ToOriginal("oz/en", 17).ShouldBe(17);
        corpus.FindEdition("jungle-book/ru")!.Chapters[5].Title.ShouldBe("Белый котик");
        corpus.FindEdition("jungle-book/en")!.Chapters[6].Title.ShouldBe("The White Seal");
    }

    [Fact]
    public async Task A_chapter_map_that_does_not_fit_the_corpus_is_refused()
    {
        var corpus = await TestCorpus.GetAsync();
        var path = Path.Combine(Path.GetTempPath(), $"chapter-map-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(path, """{ "alice/ru": [1, 2], "alice/sv": [], "jungle-book/sv": [], "oz/en": [] }""", TestContext.Current.CancellationToken);
        try
        {
            var message = (await Should.ThrowAsync<InvalidDataException>(() => ChapterMap.LoadAsync(path, corpus, TestContext.Current.CancellationToken))).Message;
            message.ShouldContain("alice/ru has 12 chapters, the map 2");
            message.ShouldContain("jungle-book/ru is missing");
            message.ShouldContain("oz/en is not a translation in the corpus");
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Chapter_level_matching_counts_any_chunk_of_the_mapped_chapter()
    {
        var map = new ChapterMap(new Dictionary<string, IReadOnlyList<int?>> { ["alice/ru"] = [1, 2], ["alice/sv"] = [1, null] }, ["alice/en"]);
        var span = new EvidenceSpan("alice/en", 1000, 40, Chapter: 2);
        Chunk[] ranked = [Chunks[1], Chunks[3], Chunks[2]];

        var metrics = RetrievalMetrics.Compute(ranked, [span], out var firstHit, map.Covers);

        firstHit.ShouldBe(3);
        metrics["recall@1"].ShouldBe(0);
        metrics["recall@3"].ShouldBe(1);
        RetrievalMetrics.Compute(ranked, [span], out _)["recall@20"].ShouldBe(0); // by characters, a translation never covers
        map.Covers(span, Chunk("oz/en/c02#001", "oz/en", 2, "x")).ShouldBeFalse(); // another book
        Should.Throw<ArgumentException>(() => map.ToOriginal("jungle-book/ru", 1));
    }

    [Fact]
    public void Names_measures_the_share_of_the_question_names_the_answer_keeps()
    {
        var names = new NameForms(new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>
        {
            ["alice"] =
            [
                new Dictionary<string, string> { ["en"] = "Mock Turtle", ["ru"] = "Черепаха Квази", ["sv"] = "Falska sköldpaddan" },
                new Dictionary<string, string> { ["en"] = "White Rabbit", ["ru"] = "Белый Кролик", ["sv"] = "Vita Kaninen" },
            ],
        });

        names.Find("alice", "ru", "Что сказал Белого Кролика Черепахе Квази?").ShouldBe(["Черепаха Квази", "Белый Кролик"]);
        names.Kept("alice", "ru", "Что рассказала Черепаха Квази Белому Кролику?", "Фальшивая черепаха рассказала Белому Кролику о школе.").ShouldBe(0.5);
        names.Kept("alice", "sv", "Vad gjorde den vita kaninen?", "Vita kaninen sprang.").ShouldBe(1);
        names.Kept("alice", "ru", "Что делала Алиса?", "Плакала.").ShouldBeNull();
        names.Kept("oz", "en", "Who is Toto?", "A dog.").ShouldBeNull();
    }

    private static Chunk Chunk(string id, string edition, int chapter, string text) => new(id, edition, chapter, 0, text.Length, text, text.Length / 4, []);

    private static async Task<IReadOnlyList<string>> Ids(IRetriever retriever, SearchQuery query) =>
        [.. (await retriever.SearchAsync(query, 10, TestContext.Current.CancellationToken)).Hits.Select(h => h.Chunk.Id)];
}
