namespace DocSearch.Core.Text;

/// <summary>
/// The Snowball Russian stemmer (snowballstem.org), for BM25 over Russian text (spec 05 §3, EXP-11). All steps work in
/// RV, the part after the first vowel. Step 1 removes a perfective gerund, or else a reflexive ending and then an
/// adjectival (adjective, maybe after a participle), verb or noun ending; step 2 a final <c>и</c>; step 3 the
/// derivational <c>-ост(ь)</c> in R2; step 4 a superlative <c>-ейш(е)</c>, a double <c>н</c> or a final <c>ь</c>.
/// Endings of "group 1" must follow <c>а</c> or <c>я</c>, which stays. Input: one lower-case word; <c>ё</c> is read as
/// <c>е</c>.
/// </summary>
public static class RussianStemmer
{
    private const string Vowels = "аеиоуыэюя";

    private static readonly Ending[] PerfectiveGerund = Endings(["в", "вши", "вшись"], ["ив", "ивши", "ившись", "ыв", "ывши", "ывшись"]);

    private static readonly Ending[] Adjective = Endings(
        [],
        ["ее", "ие", "ые", "ое", "ими", "ыми", "ей", "ий", "ый", "ой", "ем", "им", "ым", "ом", "его", "ого", "ему", "ому", "их", "ых", "ую", "юю", "ая", "яя", "ою", "ею"]);

    private static readonly Ending[] Participle = Endings(["ем", "нн", "вш", "ющ", "щ"], ["ивш", "ывш", "ующ"]);

    private static readonly Ending[] Reflexive = Endings([], ["ся", "сь"]);

    private static readonly Ending[] Verb = Endings(
        ["ла", "на", "ете", "йте", "ли", "й", "л", "ем", "н", "ло", "но", "ет", "ют", "ны", "ть", "ешь", "нно"],
        ["ила", "ыла", "ена", "ейте", "уйте", "ите", "или", "ыли", "ей", "уй", "ил", "ыл", "им", "ым", "ен", "ило", "ыло", "ено", "ят", "ует", "уют", "ит", "ыт", "ены", "ить", "ыть", "ишь", "ую", "ю"]);

    private static readonly Ending[] Noun = Endings(
        [],
        ["а", "ев", "ов", "ие", "ье", "е", "иями", "ями", "ами", "еи", "ии", "и", "ией", "ей", "ой", "ий", "й", "иям", "ям", "ием", "ем", "ам", "ом", "о", "у", "ах", "иях", "ях", "ы", "ь", "ию", "ью", "ю", "ия", "ья", "я"]);

    private static readonly Ending[] Derivational = Endings([], ["ост", "ость"]);

    public static string Stem(string word)
    {
        ArgumentNullException.ThrowIfNull(word);
        var w = word.Replace('ё', 'е');
        var (rv, r2) = Regions(w);

        // Step 1.
        if (!TryRemove(ref w, PerfectiveGerund, rv))
        {
            TryRemove(ref w, Reflexive, rv);
            if (TryRemove(ref w, Adjective, rv))
            {
                TryRemove(ref w, Participle, rv);
            }
            else if (!TryRemove(ref w, Verb, rv))
            {
                TryRemove(ref w, Noun, rv);
            }
        }

        // Step 2.
        if (EndsInRegion(w, "и", rv))
        {
            w = w[..^1];
        }

        // Step 3.
        TryRemove(ref w, Derivational, Math.Max(rv, r2));

        // Step 4.
        if (EndsInRegion(w, "ейше", rv) || EndsInRegion(w, "ейш", rv))
        {
            w = w[..^(w.EndsWith('е') ? 4 : 3)];
            if (EndsInRegion(w, "нн", rv))
            {
                w = w[..^1];
            }
        }
        else if (EndsInRegion(w, "нн", rv))
        {
            w = w[..^1];
        }
        else if (EndsInRegion(w, "ь", rv))
        {
            w = w[..^1];
        }

        return w;
    }

    /// <summary>
    /// Removes the longest ending of the list that lies in the region. Like Snowball's <c>among</c>, only the longest
    /// match is tried: when it belongs to group 1 and does not follow <c>а</c> or <c>я</c> (also in the region), nothing
    /// is removed and the step fails.
    /// </summary>
    private static bool TryRemove(ref string w, Ending[] endings, int region)
    {
        foreach (var ending in endings)
        {
            if (!EndsInRegion(w, ending.Text, region))
            {
                continue;
            }

            if (ending.AfterAYa)
            {
                var before = w.Length - ending.Text.Length - 1;
                if (before < region || w[before] is not ('а' or 'я'))
                {
                    return false;
                }
            }

            w = w[..^ending.Text.Length];
            return true;
        }

        return false;
    }

    private static bool EndsInRegion(string w, string suffix, int region) =>
        w.EndsWith(suffix, StringComparison.Ordinal) && w.Length - suffix.Length >= region;

    /// <summary>RV: after the first vowel; R2: after the second vowel–non-vowel pair (R1 is not used).</summary>
    private static (int Rv, int R2) Regions(string w)
    {
        var rv = w.Length;
        var r2 = w.Length;
        var i = 0;
        while (i < w.Length && !IsVowel(w[i]))
        {
            i++;
        }

        if (i == w.Length)
        {
            return (rv, r2);
        }

        rv = i + 1;
        var pairs = 0;
        for (var j = rv; j < w.Length; j++)
        {
            if (!IsVowel(w[j]) && IsVowel(w[j - 1]) && ++pairs == 2)
            {
                r2 = j + 1;
                break;
            }
        }

        return (rv, r2);
    }

    private static bool IsVowel(char c) => Vowels.Contains(c, StringComparison.Ordinal);

    private static Ending[] Endings(string[] afterAYa, string[] plain) =>
        [.. afterAYa.Select(e => new Ending(e, true)).Concat(plain.Select(e => new Ending(e, false))).OrderByDescending(e => e.Text.Length)];

    private readonly record struct Ending(string Text, bool AfterAYa);
}
