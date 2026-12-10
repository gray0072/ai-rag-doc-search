using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;

namespace DocSearch.UnitTests.Evaluation;

/// <summary>The harness check of I04 on the real corpus and the committed golden set: the oracle scores recall 1.0, random near 0.</summary>
public sealed class OracleAndEvaluatorTests
{
    [Theory]
    [InlineData(128, 0)]
    [InlineData(512, 0)]
    [InlineData(1024, 200)]
    public async Task The_oracle_covers_every_evidence_span_of_the_committed_set(int size, int overlap)
    {
        var (questions, evidence, chunks) = await LoadAsync(size, overlap);
        var outcomes = await new RetrievalEvaluator(evidence).RunAsync(
            new OracleRetriever("oracle", chunks, evidence), questions, ["en"], 50, TestContext.Current.CancellationToken);

        outcomes.Count.ShouldBe(questions.Count);
        outcomes.Where(o => o.Metrics is not null).ShouldAllBe(o => o.Metrics!["recall@20"] == 1.0 && o.FirstHit == 1);
        outcomes.Where(o => o.Metrics is null).ShouldAllBe(o => o.Type == QuestionTypes.Unanswerable && o.Hits.Count == 0);
    }

    [Fact]
    public async Task Random_chunks_score_near_zero()
    {
        var (questions, evidence, chunks) = await LoadAsync(512, 0);
        var outcomes = await new RetrievalEvaluator(evidence).RunAsync(
            new RandomRetriever("random", chunks, 1), questions, ["en", "ru"], 50, TestContext.Current.CancellationToken);

        outcomes.Count.ShouldBe(questions.Count * 2);
        Outcomes.Estimate(outcomes, "recall@5").Mean.ShouldBeLessThan(0.05);
        outcomes.ShouldAllBe(o => o.Hits.Count == RetrievalEvaluator.KeptHits);
    }

    private static async Task<(IReadOnlyList<GoldenQuestion> Questions, EvidenceSpans Evidence, IReadOnlyList<Chunk> Chunks)> LoadAsync(int size, int overlap)
    {
        var corpus = await TestCorpus.GetAsync();
        var set = await GoldenSet.LoadAsync(Path.Combine(DocSearch.Lab.RepositoryPaths.FindRoot(), GoldenSet.DefaultRelativePath), TestContext.Current.CancellationToken);
        var validation = GoldenSetValidator.Validate(set.Questions, corpus);
        var chunker = new FixedTokenChunker(size, overlap, O200kTokenCounter.Instance);
        var chunks = corpus.Editions.Where(e => e.Language == "en").SelectMany(chunker.Split).ToList();
        return (set.Questions, new EvidenceSpans(validation.Evidence), chunks);
    }
}
