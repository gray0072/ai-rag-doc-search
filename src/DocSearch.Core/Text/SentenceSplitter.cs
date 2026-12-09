namespace DocSearch.Core.Text;

/// <summary>A range of characters in a string: <c>text[Start..End]</c>.</summary>
public readonly record struct TextSpan(int Start, int Length)
{
    public int End => Start + Length;

    public string Of(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return text.Substring(Start, Length);
    }
}

/// <summary>
/// Rule-based sentence splitter for English, Russian and Swedish (spec 03 §3). A sentence ends after <c>. ! ? …</c>
/// (and closing quotes or brackets) when the next sentence starts with a capital letter or a digit, also behind an
/// opening quote or a dialogue dash. Dialogue stays in one sentence when the author's words follow in lower case:
/// <c>“Oh!” cried Dorothy.</c>, <c>— Ой! — воскликнула Алиса.</c>, <c>”Vad?” frågade hon.</c>. A period after a known
/// abbreviation or a single capital letter (an initial) does not end a sentence.
/// </summary>
/// <remarks>
/// This is deliberately simple: splitting quality is measured by the chunking experiments (EXP-02), not assumed.
/// Known limits: <c>“Oh!” Dorothy cried.</c> is split after <c>“Oh!”</c>; a lower-case sentence start is not a boundary.
/// </remarks>
public sealed class SentenceSplitter
{
    private static readonly SentenceSplitter English = new(["mr", "mrs", "ms", "dr", "st", "jr", "sr", "prof", "mt", "vs", "e.g", "i.e", "cf"]);

    private static readonly SentenceSplitter Russian = new(["г", "гг", "т.е", "т.д", "т.п", "т.к", "см", "стр", "проф", "ул", "тов", "св", "др", "пр", "ст"]);

    private static readonly SentenceSplitter Swedish = new(["t.ex", "ex", "d.v.s", "bl.a", "o.s.v", "s.k", "f.d", "hr", "fr", "dr", "nr", "jfr", "resp", "ca", "st"]);

    private readonly HashSet<string> _abbreviations;

    private SentenceSplitter(IEnumerable<string> abbreviations) =>
        _abbreviations = new HashSet<string>(abbreviations, StringComparer.Ordinal);

    /// <summary>The splitter of a language code (<c>en</c>, <c>ru</c>, <c>sv</c>).</summary>
    public static SentenceSplitter ForLanguage(string language) => language switch
    {
        "en" => English,
        "ru" => Russian,
        "sv" => Swedish,
        _ => throw new ArgumentException($"No sentence splitter for language '{language}'.", nameof(language)),
    };

    /// <summary>Sentence spans in <paramref name="text"/>, without surrounding whitespace.</summary>
    public IReadOnlyList<TextSpan> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var spans = new List<TextSpan>();
        var start = SkipWhitespace(text, 0);
        for (var i = start; i < text.Length; i++)
        {
            if (!IsTerminal(text[i]))
            {
                continue;
            }

            var punctuationEnd = i + 1;
            while (punctuationEnd < text.Length && IsTerminal(text[punctuationEnd]))
            {
                punctuationEnd++;
            }

            var end = punctuationEnd;
            while (end < text.Length && IsCloser(text[end]))
            {
                end++;
            }

            if (end >= text.Length || !char.IsWhiteSpace(text[end]))
            {
                i = punctuationEnd - 1;
                continue;
            }

            var next = SkipWhitespace(text, end);
            var isSinglePeriod = text[i] == '.' && punctuationEnd == i + 1;
            if (next < text.Length && StartsSentence(text, next) && !(isSinglePeriod && IsAbbreviation(text, i)))
            {
                spans.Add(new TextSpan(start, end - start));
                start = next;
            }

            i = next - 1;
        }

        var last = text.Length;
        while (last > start && char.IsWhiteSpace(text[last - 1]))
        {
            last--;
        }

        if (last > start)
        {
            spans.Add(new TextSpan(start, last - start));
        }

        return spans;
    }

    /// <summary>The sentences as strings.</summary>
    public IReadOnlyList<string> SplitToStrings(string text) => [.. Split(text).Select(s => s.Of(text))];

    private static bool StartsSentence(string text, int index)
    {
        var i = index;
        if (IsDash(text[i]))
        {
            // A dialogue dash: a new speaker starts with a capital ("— Куда? — Домой."); the author's words continue
            // in lower case ("— Куда? — спросила Алиса.").
            i = SkipWhitespace(text, i + 1);
        }

        while (i < text.Length && IsOpener(text[i]))
        {
            i++;
        }

        return i < text.Length && (char.IsUpper(text[i]) || char.IsDigit(text[i]));
    }

    private bool IsAbbreviation(string text, int period)
    {
        var start = period;
        while (start > 0 && (char.IsLetter(text[start - 1]) || (text[start - 1] == '.' && start - 1 > 0 && char.IsLetter(text[start - 2]))))
        {
            start--;
        }

        var word = text[start..period];
        if (word.Length == 0)
        {
            return false;
        }

        // An initial: "L. Frank Baum", "А. Д’Актиль".
        if (word.Length == 1 && char.IsUpper(word[0]))
        {
            return true;
        }

        return _abbreviations.Contains(word.ToLowerInvariant());
    }

    private static int SkipWhitespace(string text, int index)
    {
        while (index < text.Length && char.IsWhiteSpace(text[index]))
        {
            index++;
        }

        return index;
    }

    private static bool IsTerminal(char c) => c is '.' or '!' or '?' or '…';

    private static bool IsCloser(char c) => c is '”' or '’' or '"' or '\'' or '»' or ')' or ']';

    private static bool IsOpener(char c) => c is '“' or '”' or '‘' or '’' or '"' or '\'' or '«' or '»' or '„' or '(' or '[';

    private static bool IsDash(char c) => c is '—' or '–' or '-';
}
