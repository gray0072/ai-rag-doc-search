namespace DocSearch.Core.Text;

/// <summary>
/// The Snowball Swedish stemmer (snowballstem.org, the classic algorithm), for BM25 over Swedish text (spec 05 §3,
/// EXP-11). R1 is the region after the first non-vowel that follows a vowel, but at least three letters in. Step 1
/// removes the longest main suffix in R1 (<c>-arna</c>, <c>-heten</c>, …) or an <c>s</c> after a valid s-ending, step 2
/// shortens a final double consonant pair in R1, step 3 removes <c>-lig</c>, <c>-ig</c>, <c>-els</c> and shortens
/// <c>-löst</c> and <c>-fullt</c>. Input: one lower-case word.
/// </summary>
public static class SwedishStemmer
{
    private const string Vowels = "aeiouyäåö";
    private const string SEndings = "bcdfghjklmnoprtvy";

    // Longest first, so the first match is the longest.
    private static readonly string[] MainSuffixes =
    [
        "heterna", "hetens", "anden", "andes", "andet", "arens", "arnas", "ernas", "heten", "heter", "ornas",
        "ande", "ades", "arna", "arne", "aren", "aste", "erna", "erns", "orna",
        "ade", "are", "ast", "ens", "ern", "het",
        "ad", "ar", "as", "at", "en", "er", "es", "or",
        "a", "e", "s",
    ];

    private static readonly string[] ConsonantPairs = ["dd", "gd", "nn", "dt", "gt", "kt", "tt"];

    public static string Stem(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        var p1 = R1(word);
        var w = word;

        // Step 1: main suffixes.
        foreach (var suffix in MainSuffixes)
        {
            if (EndsInRegion(w, suffix, p1))
            {
                if (suffix != "s")
                {
                    w = w[..^suffix.Length];
                }
                else if (w.Length >= 2 && SEndings.Contains(w[^2], StringComparison.Ordinal))
                {
                    w = w[..^1];
                }

                break;
            }
        }

        // Step 2: a final consonant pair loses its last letter.
        if (ConsonantPairs.Any(pair => EndsInRegion(w, pair, p1)))
        {
            w = w[..^1];
        }

        // Step 3: other suffixes.
        if (EndsInRegion(w, "fullt", p1))
        {
            w = w[..^1];
        }
        else if (EndsInRegion(w, "löst", p1))
        {
            w = w[..^1];
        }
        else if (EndsInRegion(w, "lig", p1) || EndsInRegion(w, "els", p1))
        {
            w = w[..^3];
        }
        else if (EndsInRegion(w, "ig", p1))
        {
            w = w[..^2];
        }

        return w;
    }

    private static bool EndsInRegion(string w, string suffix, int region) =>
        w.EndsWith(suffix, StringComparison.Ordinal) && w.Length - suffix.Length >= region;

    private static int R1(string w)
    {
        if (w.Length < 3)
        {
            return w.Length;
        }

        for (var i = 1; i < w.Length; i++)
        {
            if (!IsVowel(w[i]) && IsVowel(w[i - 1]))
            {
                return Math.Max(i + 1, 3);
            }
        }

        return w.Length;
    }

    private static bool IsVowel(char c) => Vowels.Contains(c, StringComparison.Ordinal);
}
