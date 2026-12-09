using System.Text;

namespace DocSearch.Core.Corpus;

/// <summary>A quote found in a paragraph. <see cref="Start"/> is an offset into <see cref="Edition.Text"/>.</summary>
public sealed record QuoteMatch(Edition Edition, Paragraph Paragraph, int Start, int Length);

/// <summary>
/// Finds the paragraphs that contain a quote (FR-C4), for writing the evidence of golden questions. Matching is
/// case-insensitive and folds typographic quotes, apostrophes and dashes, <c>ё</c> to <c>е</c> and runs of whitespace
/// (verse line breaks), so a quote typed on a plain keyboard finds the typographic text. A quote does not span
/// paragraphs.
/// </summary>
public static class QuoteFinder
{
    public static IReadOnlyList<QuoteMatch> Find(IEnumerable<Edition> editions, string quote)
    {
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(quote);

        var needle = FoldQuery(quote);
        if (needle.Length == 0)
        {
            return [];
        }

        var matches = new List<QuoteMatch>();
        foreach (var edition in editions)
        {
            foreach (var paragraph in edition.Paragraphs)
            {
                var haystack = Fold(paragraph.Text);
                for (var at = haystack.IndexOf(needle, StringComparison.Ordinal); at >= 0; at = haystack.IndexOf(needle, at + needle.Length, StringComparison.Ordinal))
                {
                    matches.Add(new QuoteMatch(edition, paragraph, paragraph.Start + at, needle.Length));
                }
            }
        }

        return matches;
    }

    /// <summary>Folds the text character by character, so offsets in the result are offsets in the input.</summary>
    internal static string Fold(string text) =>
        string.Create(text.Length, text, static (span, source) =>
        {
            for (var i = 0; i < source.Length; i++)
            {
                span[i] = Fold(source[i]);
            }
        });

    private static string FoldQuery(string quote)
    {
        var folded = Fold(quote.Normalize(NormalizationForm.FormC).Trim());
        var builder = new StringBuilder(folded.Length);
        foreach (var c in folded)
        {
            if (c == ' ' && builder.Length > 0 && builder[^1] == ' ')
            {
                continue;
            }

            builder.Append(c);
        }

        return builder.ToString();
    }

    private static char Fold(char c) => c switch
    {
        '’' or '‘' or '‛' or '`' or '´' or 'ʼ' => '\'',
        '“' or '”' or '„' or '«' or '»' or '″' => '"',
        '—' or '–' or '‒' or '−' or '‐' or '‑' => '-',
        'ё' or 'Ё' => 'е',
        _ when char.IsWhiteSpace(c) => ' ',
        _ => char.ToLowerInvariant(c),
    };
}
