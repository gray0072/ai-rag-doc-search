namespace DocSearch.Core.Retrieval;

/// <summary>
/// Which editions a question searches when an index holds several languages of a book (EXP-11): <c>any</c> (all
/// editions), <c>question</c> (only editions in the language of the question: a Russian question searches the Russian
/// translations) or <c>question+en</c> (those and the English originals, fused in one ranking).
/// </summary>
public static class EditionLanguages
{
    public const string Any = "any";
    public const string Question = "question";
    public const string QuestionAndEnglish = "question+en";

    public static IReadOnlyList<string> All { get; } = [Any, Question, QuestionAndEnglish];

    /// <summary>The edition languages a query in <paramref name="language"/> may search; null: all.</summary>
    public static IReadOnlySet<string>? For(string filter, string language) => filter switch
    {
        Any => null,
        Question => new HashSet<string>([language], StringComparer.Ordinal),
        QuestionAndEnglish => new HashSet<string>([language, "en"], StringComparer.Ordinal),
        _ => throw new ArgumentException($"Unknown edition language filter '{filter}'; filters: {string.Join(", ", All)}.", nameof(filter)),
    };
}
