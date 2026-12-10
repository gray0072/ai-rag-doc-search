namespace DocSearch.Core.Evaluation;

/// <summary>A mean with its 95% confidence interval over <see cref="Count"/> units (questions).</summary>
public sealed record Estimate(double Mean, double Low, double High, int Count)
{
    /// <summary>For a paired difference: <c>better</c> when the whole interval is above zero, <c>worse</c> below, else <c>no difference</c>.</summary>
    public string Verdict => Low > 0 ? "better" : High < 0 ? "worse" : "no difference";
}

/// <summary>
/// Percentile bootstrap (spec 07 §6): resample the questions with replacement 1000 times, take the 2.5% and 97.5%
/// quantiles of the resampled means. The seed is fixed, so a report is reproducible. With about 90 questions an interval
/// is often ±5–10 points wide: differences inside it are noise.
/// </summary>
public static class Bootstrap
{
    public const int Resamples = 1000;

    private const int Seed = 20261210;

    public static Estimate Mean(IReadOnlyList<double> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        if (values.Count == 0)
        {
            return new Estimate(double.NaN, double.NaN, double.NaN, 0);
        }

        var mean = values.Average();
        var random = new Random(Seed);
        var means = new double[Resamples];
        for (var r = 0; r < Resamples; r++)
        {
            double sum = 0;
            for (var i = 0; i < values.Count; i++)
            {
                sum += values[random.Next(values.Count)];
            }

            means[r] = sum / values.Count;
        }

        Array.Sort(means);
        return new Estimate(mean, means[(int)(0.025 * Resamples)], means[(int)Math.Ceiling(0.975 * Resamples) - 1], values.Count);
    }

    /// <summary>The paired difference <c>b − a</c> over the same units: positive means <c>b</c> is higher.</summary>
    public static Estimate Difference(IReadOnlyList<(double A, double B)> pairs)
    {
        ArgumentNullException.ThrowIfNull(pairs);
        return Mean([.. pairs.Select(p => p.B - p.A)]);
    }
}
