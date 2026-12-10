using System.Text.RegularExpressions;

namespace DocSearch.Core.Text;

/// <summary>
/// Turns English text into search terms for BM25 (spec 05 §3): words of letters and digits, lower case, the possessive
/// <c>’s</c> removed (<c>Mowgli’s</c> → <c>mowgli</c>), other apostrophes dropped (<c>don’t</c> → <c>dont</c>), the 33
/// stop words of Lucene's English analyzer removed, and the rest Porter-stemmed. Words in other alphabets pass through
/// lower-cased but unstemmed, so a Russian question finds only what is spelled the same.
/// </summary>
public static partial class EnglishAnalyzer
{
    public const string Name = "english-porter";

    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "a", "an", "and", "are", "as", "at", "be", "but", "by", "for", "if", "in", "into", "is", "it", "no", "not", "of",
        "on", "or", "such", "that", "the", "their", "then", "there", "these", "they", "this", "to", "was", "will", "with",
    };

    public static IReadOnlyList<string> Analyze(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var terms = new List<string>();
        foreach (Match match in WordPattern().Matches(text))
        {
            var word = match.Value.ToLowerInvariant().Replace('’', '\'');
            if (word.EndsWith("'s", StringComparison.Ordinal))
            {
                word = word[..^2];
            }

            word = word.Replace("'", string.Empty, StringComparison.Ordinal);
            if (word.Length > 0 && !StopWords.Contains(word))
            {
                terms.Add(PorterStemmer.Stem(word));
            }
        }

        return terms;
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:['’][\p{L}]+)*")]
    private static partial Regex WordPattern();
}
