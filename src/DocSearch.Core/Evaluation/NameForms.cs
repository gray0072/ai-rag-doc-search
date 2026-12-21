using DocSearch.Core.Text;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// The name forms of each book in each language (<c>evals/datasets/glossary.json</c>, the forms the golden questions use)
/// and the answer metric <c>names</c> (EXP-11): of the glossary names a question uses, the share the answer repeats in the
/// same form. An answer written from the English text translates the names itself, an answer from a translation may take
/// the translator's names ("Фальшивая черепаха" for the glossary's "Черепаха Квази"). Names are matched by the stems of
/// the language's BM25 analyzer, so inflected forms count ("Белого Кролика" is "Белый Кролик").
/// </summary>
public sealed class NameForms
{
    private readonly Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> _byBook;

    /// <param name="byBook">For each book, its names: a form per language (<c>en</c>, <c>ru</c>, <c>sv</c>).</param>
    public NameForms(IReadOnlyDictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>> byBook)
    {
        ArgumentNullException.ThrowIfNull(byBook);
        _byBook = new Dictionary<string, IReadOnlyList<IReadOnlyDictionary<string, string>>>(byBook, StringComparer.Ordinal);
    }

    /// <summary>The forms in <paramref name="language"/> of the names of <paramref name="book"/> that occur in <paramref name="text"/>.</summary>
    public IReadOnlyList<string> Find(string book, string language, string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var terms = TextAnalyzers.Analyze(language, text).ToHashSet(StringComparer.Ordinal);
        return
        [
            .. (_byBook.GetValueOrDefault(book) ?? [])
                .Select(n => n.GetValueOrDefault(language))
                .OfType<string>()
                .Distinct(StringComparer.Ordinal)
                .Where(form => TextAnalyzers.Analyze(language, form) is { Count: > 0 } stems && stems.All(terms.Contains)),
        ];
    }

    /// <summary>Share of the names of the question that the answer repeats in the same form; null when the question uses none.</summary>
    public double? Kept(string book, string language, string question, string answer)
    {
        var asked = Find(book, language, question);
        if (asked.Count == 0)
        {
            return null;
        }

        var kept = Find(book, language, answer).ToHashSet(StringComparer.Ordinal);
        return (double)asked.Count(kept.Contains) / asked.Count;
    }
}
