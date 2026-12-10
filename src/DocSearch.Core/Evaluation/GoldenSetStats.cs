namespace DocSearch.Core.Evaluation;

/// <summary>A row of the type mix: how many questions of a type there are, against the target share.</summary>
public sealed record TypeShare(string Type, int Count, double Share, double Target)
{
    /// <summary>Difference to the target in percentage points.</summary>
    public double DeviationPoints => (Share - Target) * 100;
}

/// <summary>The composition of the golden set: type mix against the target (spec 07 §1), books, splits, review state.</summary>
public sealed record GoldenSetStats(
    int Count,
    IReadOnlyList<TypeShare> Types,
    IReadOnlyDictionary<string, int> Books,
    IReadOnlyDictionary<(string Book, string Split), int> BookSplits,
    IReadOnlyDictionary<(string Type, string Split), int> TypeSplits,
    IReadOnlyDictionary<string, int> Origins,
    int Reviewed,
    int EvidenceSpans)
{
    /// <summary>Target number of questions per book (spec 07 §1): 60 Oz, 45 Alice, 45 Jungle Book.</summary>
    public static IReadOnlyDictionary<string, int> BookTargets { get; } = new Dictionary<string, int>(StringComparer.Ordinal)
    {
        ["oz"] = 60,
        ["alice"] = 45,
        ["jungle-book"] = 45,
    };

    /// <summary>Allowed difference of a type's share to its target, in percentage points (I03 acceptance).</summary>
    public const double MaxDeviationPoints = 5;

    public bool MixWithinTolerance => Types.All(t => Math.Abs(t.DeviationPoints) <= MaxDeviationPoints);

    public static GoldenSetStats Compute(IReadOnlyList<GoldenQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(questions);
        var n = questions.Count;
        var types = QuestionTypes.TargetMix
            .Select(t =>
            {
                var count = questions.Count(q => q.Type == t.Type);
                return new TypeShare(t.Type, count, n == 0 ? 0 : (double)count / n, t.Share);
            })
            .ToList();

        return new GoldenSetStats(
            n,
            types,
            questions.GroupBy(q => q.Book).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            questions.GroupBy(q => (q.Book, q.Split)).ToDictionary(g => g.Key, g => g.Count()),
            questions.GroupBy(q => (q.Type, q.Split)).ToDictionary(g => g.Key, g => g.Count()),
            questions.GroupBy(q => q.Origin).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal),
            questions.Count(q => q.Reviewed),
            questions.Sum(q => q.Evidence.Count));
    }
}
