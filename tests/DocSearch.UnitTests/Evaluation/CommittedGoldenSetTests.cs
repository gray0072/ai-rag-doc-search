using DocSearch.Core.Evaluation;
using DocSearch.Pipeline;

namespace DocSearch.UnitTests.Evaluation;

/// <summary>
/// The committed <c>evals/datasets/golden.jsonl</c> (FR-E1, I03 acceptance): valid against the corpus, about 150
/// questions, the type mix within ±5 points of the target, and the stored split equal to the computed one. A rebuild of
/// the corpus that moves or changes a quoted text fails here.
/// </summary>
public sealed class CommittedGoldenSetTests
{
    [Fact]
    public async Task The_golden_set_is_valid_against_the_corpus()
    {
        var set = await LoadAsync();

        var result = GoldenSetValidator.Validate(set.Questions, await TestCorpus.GetAsync());

        result.Errors.Select(e => e.ToString()).ShouldBeEmpty();
        result.Evidence.Count.ShouldBe(set.Questions.Sum(q => q.Evidence.Count));
    }

    [Fact]
    public async Task The_golden_set_has_about_150_questions_with_the_target_mix()
    {
        var stats = GoldenSetStats.Compute((await LoadAsync()).Questions);

        stats.Count.ShouldBeInRange(140, 160);
        stats.Types.Where(t => Math.Abs(t.DeviationPoints) > GoldenSetStats.MaxDeviationPoints).ShouldBeEmpty();
        foreach (var (book, target) in GoldenSetStats.BookTargets)
        {
            stats.Books.GetValueOrDefault(book).ShouldBeInRange(target - 5, target + 5, book);
        }
    }

    [Fact]
    public async Task The_stored_split_is_the_computed_one()
    {
        var questions = (await LoadAsync()).Questions;

        GoldenSplit.Assign(questions).Select(q => q.Split).ShouldBe(questions.Select(q => q.Split));
        questions.Count(q => q.Split == Splits.Dev).ShouldBeInRange((int)(questions.Count * 0.35), (int)(questions.Count * 0.45));
    }

    private static Task<GoldenSet> LoadAsync() =>
        GoldenSet.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), GoldenSet.DefaultRelativePath), TestContext.Current.CancellationToken);
}
