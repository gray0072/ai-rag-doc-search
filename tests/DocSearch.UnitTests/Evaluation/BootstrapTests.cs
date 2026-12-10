using DocSearch.Core.Evaluation;

namespace DocSearch.UnitTests.Evaluation;

public sealed class BootstrapTests
{
    [Fact]
    public void Constant_values_have_a_zero_width_interval()
    {
        var e = Bootstrap.Mean([0.5, 0.5, 0.5]);
        e.ShouldBe(new Estimate(0.5, 0.5, 0.5, 3));
    }

    [Fact]
    public void The_interval_contains_the_mean_and_is_reproducible()
    {
        double[] values = [.. Enumerable.Range(0, 90).Select(i => i % 3 == 0 ? 1.0 : 0.0)];

        var e = Bootstrap.Mean(values);

        e.Mean.ShouldBe(1.0 / 3, 1e-9);
        e.Low.ShouldBeLessThan(e.Mean);
        e.High.ShouldBeGreaterThan(e.Mean);
        (e.High - e.Low).ShouldBeInRange(0.12, 0.26); // ± about 1.96 · sqrt(p(1−p)/n) ≈ ±0.10
        Bootstrap.Mean(values).ShouldBe(e);
        Bootstrap.Mean([]).Count.ShouldBe(0);
    }

    [Fact]
    public void A_paired_difference_decides_better_worse_or_no_difference()
    {
        var better = Bootstrap.Difference([.. Enumerable.Range(0, 50).Select(i => (0.4, i % 10 == 0 ? 0.4 : 0.6))]);
        better.Verdict.ShouldBe("better");
        better.Mean.ShouldBe(0.18, 1e-9);

        Bootstrap.Difference([.. Enumerable.Range(0, 50).Select(_ => (0.6, 0.4))]).Verdict.ShouldBe("worse");
        Bootstrap.Difference([.. Enumerable.Range(0, 50).Select(i => (0.5, i % 2 == 0 ? 0.0 : 1.0))]).Verdict.ShouldBe("no difference");
    }

    [Fact]
    public void Outcomes_average_the_languages_of_a_question_before_the_bootstrap()
    {
        QueryOutcome[] outcomes =
        [
            Outcome("oz-001", "en", 1), Outcome("oz-001", "ru", 0), Outcome("oz-001", "sv", 0.5),
            Outcome("oz-002", "en", 1), Outcome("oz-003", "en", null),
        ];

        var perQuestion = Outcomes.PerQuestion(outcomes, "recall@10");

        perQuestion.Count.ShouldBe(2);
        perQuestion["oz-001"].ShouldBe(0.5);
        Outcomes.Estimate(outcomes, "recall@10").Mean.ShouldBe(0.75);
    }

    internal static QueryOutcome Outcome(string question, string language, double? recall) => new()
    {
        Query = $"{question}/{language}",
        Question = question,
        Language = language,
        Type = "fact",
        Book = "oz",
        Split = "dev",
        Metrics = recall is { } r ? new Dictionary<string, double> { ["recall@10"] = r } : null,
        Hits = [],
        TimingsMs = new Dictionary<string, double>(),
    };
}
