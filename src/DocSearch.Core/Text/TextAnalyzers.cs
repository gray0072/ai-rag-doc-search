using System.Text.RegularExpressions;

namespace DocSearch.Core.Text;

/// <summary>
/// The BM25 analyzer of each language of the corpus (spec 05 §3): English Porter (<see cref="EnglishAnalyzer"/>),
/// Russian and Swedish Snowball (EXP-11). All split words the same way (letters and digits, inner apostrophes), lower-case
/// them, drop stop words and stem.
/// </summary>
public static partial class TextAnalyzers
{
    public static IReadOnlyList<string> Languages { get; } = ["en", "ru", "sv"];

    /// <summary>The terms of <paramref name="text"/> analyzed as <paramref name="language"/>.</summary>
    public static IReadOnlyList<string> Analyze(string language, string text) => language switch
    {
        "en" => EnglishAnalyzer.Analyze(text),
        "ru" => RussianAnalyzer.Analyze(text),
        "sv" => SwedishAnalyzer.Analyze(text),
        _ => throw new ArgumentException($"No BM25 analyzer for the language '{language}'; languages: {string.Join(", ", Languages)}.", nameof(language)),
    };

    /// <summary><c>english-porter</c>, <c>russian-snowball</c>, <c>swedish-snowball</c>.</summary>
    public static string Name(string language) => language switch
    {
        "en" => EnglishAnalyzer.Name,
        "ru" => RussianAnalyzer.Name,
        "sv" => SwedishAnalyzer.Name,
        _ => throw new ArgumentException($"No BM25 analyzer for the language '{language}'.", nameof(language)),
    };

    /// <summary>Lower-case words of letters and digits; an apostrophe inside a word is kept (<c>don’t</c>).</summary>
    internal static IEnumerable<string> Words(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        foreach (Match match in WordPattern().Matches(text))
        {
            yield return match.Value.ToLowerInvariant();
        }
    }

    [GeneratedRegex(@"[\p{L}\p{N}]+(?:['’][\p{L}]+)*")]
    private static partial Regex WordPattern();
}

/// <summary>
/// Russian terms for BM25 (EXP-11): words lower-cased, <c>ё</c> read as <c>е</c>, apostrophes dropped, the Snowball
/// Russian stop words removed, the rest stemmed by <see cref="RussianStemmer"/>. Latin words pass through unstemmed.
/// </summary>
public static class RussianAnalyzer
{
    public const string Name = "russian-snowball";

    // The stop word list of the Snowball Russian stemmer.
    private static readonly HashSet<string> StopWords = new(
        """
        и в во не что он на я с со как а то все она так его но да ты к у же вы за бы по только ее мне было вот от меня еще
        нет о из ему теперь когда даже ну вдруг ли если уже или ни быть был него до вас нибудь опять уж вам ведь там потом
        себя ничего ей может они тут где есть надо ней для мы тебя их чем была сам чтоб без будто чего раз тоже себе под
        будет ж тогда кто этот того потому этого какой совсем ним здесь этом один почти мой тем чтобы нее сейчас были куда
        зачем всех никогда можно при наконец два об другой хоть после над больше тот через эти нас про всего них какая много
        разве три эту моя впрочем хорошо свою этой перед иногда лучше чуть том нельзя такой им более всегда конечно всю между
        """.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries),
        StringComparer.Ordinal);

    public static IReadOnlyList<string> Analyze(string text)
    {
        var terms = new List<string>();
        foreach (var raw in TextAnalyzers.Words(text))
        {
            var word = raw.Replace('ё', 'е').Replace("'", string.Empty, StringComparison.Ordinal).Replace("’", string.Empty, StringComparison.Ordinal);
            if (word.Length > 0 && !StopWords.Contains(word))
            {
                terms.Add(RussianStemmer.Stem(word));
            }
        }

        return terms;
    }
}

/// <summary>
/// Swedish terms for BM25 (EXP-11): words lower-cased, apostrophes dropped, the Snowball Swedish stop words removed, the
/// rest stemmed by <see cref="SwedishStemmer"/>.
/// </summary>
public static class SwedishAnalyzer
{
    public const string Name = "swedish-snowball";

    // The stop word list of the Snowball Swedish stemmer.
    private static readonly HashSet<string> StopWords = new(
        """
        och det att i en jag hon som han på den med var sig för så till är men ett om hade de av icke mig du henne då sin nu
        har inte hans honom skulle hennes där min man ej vid kunde något från ut när efter upp vi dem vara vad över än dig
        kan sina här ha mot alla under någon eller allt mycket sedan ju denna själv detta åt utan varit hur ingen mitt ni
        bli blev oss din dessa några deras blir mina samma vilken er sådan vår blivit dess inom mellan sådant varför varje
        vilka ditt vem vilket sitta sådana vart dina vars vårt våra ert era vilkas
        """.Split((char[])[' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries),
        StringComparer.Ordinal);

    public static IReadOnlyList<string> Analyze(string text)
    {
        var terms = new List<string>();
        foreach (var raw in TextAnalyzers.Words(text))
        {
            var word = raw.Replace("'", string.Empty, StringComparison.Ordinal).Replace("’", string.Empty, StringComparison.Ordinal);
            if (word.Length > 0 && !StopWords.Contains(word))
            {
                terms.Add(SwedishStemmer.Stem(word));
            }
        }

        return terms;
    }
}
