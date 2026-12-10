using DocSearch.Core.Chunking;
using DocSearch.Core.Evaluation;
using static DocSearch.UnitTests.Retrieval.RetrieverTests;

namespace DocSearch.UnitTests.Evaluation;

public sealed class RetrievalMetricsTests
{
    [Fact]
    public void A_chunk_covers_a_span_when_it_holds_at_least_half_of_it()
    {
        var span = new EvidenceSpan("oz/en", 100, 40);

        span.IsCoveredBy(Chunk("a", new string('x', 40), start: 80)).ShouldBeTrue();   // 100..120: 20 of 40
        span.IsCoveredBy(Chunk("b", new string('x', 38), start: 81)).ShouldBeFalse();  // 100..119: 19 of 40
        span.IsCoveredBy(Chunk("c", new string('x', 19), start: 121)).ShouldBeFalse(); // 121..140: 19 of 40
        span.IsCoveredBy(Chunk("d", new string('x', 500), start: 0)).ShouldBeTrue();
        span.IsCoveredBy(Chunk("e", new string('x', 500), start: 0, edition: "alice/en")).ShouldBeFalse();
    }

    [Fact]
    public void Recall_full_mrr_and_tokens_follow_the_ranks_of_the_covering_chunks()
    {
        // Spans in chunks ranked 2 and 4 of 5; each chunk 100 tokens.
        IReadOnlyList<EvidenceSpan> spans = [new("oz/en", 1010, 20), new("oz/en", 3010, 20)];
        var ranked = Ranked(0, 1000, 2000, 3000, 4000);

        var m = RetrievalMetrics.Compute(ranked, spans, out var firstHit);

        firstHit.ShouldBe(2);
        m["recall@1"].ShouldBe(0);
        m["recall@3"].ShouldBe(0.5);
        m["full@3"].ShouldBe(0);
        m["recall@5"].ShouldBe(1);
        m["full@5"].ShouldBe(1);
        m["mrr"].ShouldBe(0.5);
        m["tokens@3"].ShouldBe(300);
        m["tokens@20"].ShouldBe(500);
        m["recall@B500"].ShouldBe(1);
        m.Keys.ShouldBe(RetrievalMetrics.All, ignoreOrder: true);
    }

    [Fact]
    public void A_budget_takes_chunks_in_rank_order_until_one_does_not_fit()
    {
        var ranked = new List<Chunk>
        {
            Chunk("a", new string('x', 400), start: 0, tokens: 400),
            Chunk("b", new string('x', 400), start: 1000, tokens: 700),
            Chunk("c", new string('x', 400), start: 2000, tokens: 50),
        };

        RetrievalMetrics.FitBudget(ranked, 500).ShouldBe(1);
        RetrievalMetrics.FitBudget(ranked, 1100).ShouldBe(2);
        RetrievalMetrics.FitBudget(ranked, 300).ShouldBe(0);

        var m = RetrievalMetrics.Compute(ranked, [new EvidenceSpan("oz/en", 2010, 20)], out _);
        m["recall@B500"].ShouldBe(0); // c would fit, but b ends the list
        m["recall@B2000"].ShouldBe(1);
    }

    [Fact]
    public void Density_is_evidence_characters_over_retrieved_characters()
    {
        var ranked = new List<Chunk> { Chunk("a", new string('x', 100), start: 0, tokens: 10), Chunk("b", new string('x', 100), start: 50, tokens: 10) };
        IReadOnlyList<EvidenceSpan> spans = [new("oz/en", 40, 20), new("oz/en", 40, 20)];

        var m = RetrievalMetrics.Compute(ranked, spans, out _);

        m["density@B2000"].ShouldBe(20.0 / 200); // the duplicate span counts once, the overlap of a and b twice
    }

    [Fact]
    public void No_covering_chunk_scores_zero_and_no_spans_is_an_error()
    {
        var m = RetrievalMetrics.Compute(Ranked(0), [new EvidenceSpan("oz/en", 5000, 20)], out var firstHit);
        firstHit.ShouldBeNull();
        m["mrr"].ShouldBe(0);
        m["recall@20"].ShouldBe(0);
        Should.Throw<ArgumentException>(() => RetrievalMetrics.Compute(Ranked(0), [], out _));
    }

    private static List<Chunk> Ranked(params int[] starts) =>
        [.. starts.Select((s, i) => Chunk($"oz/en/c01#{i + 1:000}", new string('x', 500), start: s, tokens: 100))];
}
