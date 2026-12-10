using System.Security.Cryptography;
using System.Text;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// The dev/test split (spec 07 §1): about 40% dev, 60% test, stratified by book and type. Within each (book, type)
/// group the questions are ordered by a hash of their id and the first <c>round(n × 0.4)</c> go to dev, so the split
/// does not depend on the order of the file or on who wrote a question, and each group keeps the target share.
/// </summary>
public static class GoldenSplit
{
    public const double DevShare = 0.4;

    public static IReadOnlyList<GoldenQuestion> Assign(IReadOnlyList<GoldenQuestion> questions)
    {
        ArgumentNullException.ThrowIfNull(questions);

        var dev = new HashSet<string>(StringComparer.Ordinal);
        foreach (var group in questions.GroupBy(q => (q.Book, q.Type)))
        {
            var ordered = group.OrderBy(q => Hash(q.Id), StringComparer.Ordinal).ToList();
            var devCount = (int)Math.Round(ordered.Count * DevShare, MidpointRounding.AwayFromZero);
            dev.UnionWith(ordered.Take(devCount).Select(q => q.Id));
        }

        return [.. questions.Select(q => q with { Split = dev.Contains(q.Id) ? Splits.Dev : Splits.Test })];
    }

    /// <summary>SHA-256 of the id, hex: stable across runs and platforms (unlike <see cref="string.GetHashCode()"/>).</summary>
    public static string Hash(string id) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(id)));
}
