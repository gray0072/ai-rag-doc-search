using System.Text.RegularExpressions;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// Finds questions that copy the wording of the text they ask about. LLM-drafted questions often reuse a phrase of the
/// passage; such a question tests string matching, not retrieval, so the reviewer rewrites it.
/// </summary>
public static partial class WordingOverlap
{
    /// <summary>The longest run of consecutive words (case-insensitive, punctuation ignored) shared by both texts.</summary>
    public static IReadOnlyList<string> LongestSharedRun(string a, string b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        var x = Words(a);
        var y = Words(b);
        int best = 0, bestEnd = 0;
        var previous = new int[y.Count + 1];
        for (var i = 1; i <= x.Count; i++)
        {
            var current = new int[y.Count + 1];
            for (var j = 1; j <= y.Count; j++)
            {
                if (string.Equals(x[i - 1], y[j - 1], StringComparison.Ordinal))
                {
                    current[j] = previous[j - 1] + 1;
                    if (current[j] > best)
                    {
                        best = current[j];
                        bestEnd = i;
                    }
                }
            }

            previous = current;
        }

        return [.. x.Skip(bestEnd - best).Take(best)];
    }

    internal static List<string> Words(string text) =>
        [.. Word().Matches(text.Replace('’', '\'')).Select(m => m.Value.ToLowerInvariant())];

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:'[\p{L}]+)?")]
    private static partial Regex Word();
}
