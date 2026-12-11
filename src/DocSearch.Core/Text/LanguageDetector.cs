namespace DocSearch.Core.Text;

/// <summary>
/// Tells the three languages of the project apart (spec 07 §5, metric <c>language</c>): Russian by its alphabet,
/// Swedish from English by frequent function words and the letters å, ä, ö. Enough for answers of a sentence or more;
/// names, ids and quotes are shared by all three and count for neither.
/// </summary>
public static class LanguageDetector
{
    private static readonly HashSet<string> English = new(StringComparer.Ordinal)
    {
        "the", "and", "of", "to", "a", "in", "is", "was", "he", "she", "it", "that", "with", "his", "her", "for", "on",
        "they", "not", "but", "at", "as", "had", "be", "by", "from", "this", "are", "were", "which", "who", "what",
        "does", "did", "passages", "book", "there", "their", "has", "have", "an", "when", "him",
    };

    private static readonly HashSet<string> Swedish = new(StringComparer.Ordinal)
    {
        "och", "att", "det", "som", "en", "är", "på", "för", "med", "har", "inte", "av", "till", "den", "var", "hon",
        "han", "de", "om", "ett", "så", "men", "sig", "hade", "hans", "hennes", "från", "vid", "eller", "när", "vad",
        "vem", "boken", "texten", "avsnitten", "finns", "inga", "ingen", "säger", "också", "efter", "under", "blev",
    };

    /// <summary><c>ru</c>, <c>sv</c> or <c>en</c>; <c>en</c> when there is nothing to tell by.</summary>
    public static string Detect(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        int cyrillic = 0, latin = 0;
        foreach (var c in text)
        {
            if (c is >= 'Ѐ' and <= 'ӿ')
            {
                cyrillic++;
            }
            else if (char.IsAsciiLetter(c) || c is 'å' or 'ä' or 'ö' or 'Å' or 'Ä' or 'Ö')
            {
                latin++;
            }
        }

        if (cyrillic > 0 && cyrillic >= latin)
        {
            return "ru";
        }

        // Paragraph ids (oz/en/c04/p015) are not words: their "en" would count for Swedish.
        var words = text.ToLowerInvariant().Split(Separators, StringSplitOptions.RemoveEmptyEntries).Where(w => !w.Contains('/', StringComparison.Ordinal)).ToList();
        var en = words.Count(English.Contains);
        var sv = words.Count(Swedish.Contains) + words.Count(w => w.IndexOfAny(SwedishLetters) >= 0);
        return sv > en ? "sv" : "en";
    }

    private static readonly char[] SwedishLetters = ['å', 'ä', 'ö'];

    private static readonly char[] Separators = [.. " \t\r\n.,;:!?\"'«»“”„()[]—–-".ToCharArray()];
}
