using System.Text;
using System.Text.RegularExpressions;

namespace DocSearch.Core.Answering;

/// <summary>
/// The structured answer of spec 06 §1. <see cref="Answerable"/> false is a refusal: the passages do not answer the
/// question (or contradict its premise), and <see cref="Answer"/> says so in one sentence.
/// </summary>
public sealed record GroundedAnswer
{
    public required bool Answerable { get; init; }

    /// <summary>The answer; each sentence ends with the ids of its paragraphs in square brackets.</summary>
    public required string Answer { get; init; }

    /// <summary>Every paragraph id the answer cites.</summary>
    public IReadOnlyList<string> Citations { get; init; } = [];

    /// <summary>The language of the answer as the model states it: <c>en</c>, <c>ru</c> or <c>sv</c>.</summary>
    public required string Language { get; init; }
}

/// <summary>
/// An answer after the lab's checks (spec 06 §1): the citations that point into the context, the ones that do not
/// (removed and counted), whether a positive answer cites nothing, and quotes that are not in the cited text.
/// </summary>
public sealed record CheckedAnswer(
    GroundedAnswer Answer,
    IReadOnlyList<string> Citations,
    IReadOnlyList<string> Hallucinated,
    bool Uncited,
    IReadOnlyList<string> Misquotes)
{
    public bool Refused => !Answer.Answerable;
}

/// <summary>Citation and quote checks of an answer against the passages it was written from.</summary>
public static partial class AnswerChecks
{
    /// <summary>Quotes shorter than this many words are not checked (a name in quotes is not a quotation).</summary>
    public const int MinQuoteWords = 4;

    public static CheckedAnswer Check(GroundedAnswer answer, AnswerContext context, string questionLanguage)
    {
        ArgumentNullException.ThrowIfNull(answer);
        ArgumentNullException.ThrowIfNull(context);
        var cited = CitedIds(answer).ToList();
        var valid = cited.Where(context.ParagraphIds.Contains).ToList();
        var hallucinated = cited.Where(c => !context.ParagraphIds.Contains(c)).ToList();

        // A quote can only be found in the English passages when the answer is English.
        var misquotes = new List<string>();
        if (questionLanguage == "en" && valid.Count > 0)
        {
            var cites = Normalize(string.Join(" ", valid.Select(context.TextOf)));
            misquotes.AddRange(Quotes(answer.Answer).Where(q => !cites.Contains(Normalize(q), StringComparison.Ordinal)));
        }

        return new CheckedAnswer(answer, valid, hallucinated, answer.Answerable && valid.Count == 0, misquotes);
    }

    /// <summary>Paragraph ids of the citation list and of the answer text, in order of first mention, without duplicates.</summary>
    public static IEnumerable<string> CitedIds(GroundedAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        return IdPattern().Matches(answer.Answer).Select(m => m.Value)
            .Concat((answer.Citations ?? []).Select(c => c.Trim()))
            .Where(c => c.Length > 0)
            .Distinct(StringComparer.Ordinal);
    }

    /// <summary>The answer text without its bracketed citations: what a judge or a reader compares.</summary>
    public static string WithoutCitations(string answer) =>
        SpacesBeforePunctuation().Replace(BracketPattern().Replace(answer ?? "", ""), "$1").Trim();

    /// <summary>Quoted passages of at least <see cref="MinQuoteWords"/> words: "…", “…”, «…», „…“.</summary>
    public static IEnumerable<string> Quotes(string text) =>
        QuotePattern().Matches(text ?? "")
            .Select(m => m.Groups["q"].Value.Trim())
            .Where(q => q.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length >= MinQuoteWords);

    /// <summary>Lower case, letters and digits only, single spaces: quotes match across punctuation and typography.</summary>
    internal static string Normalize(string text)
    {
        var builder = new StringBuilder(text.Length);
        var space = true;
        foreach (var c in text.ToLowerInvariant())
        {
            if (char.IsLetterOrDigit(c))
            {
                builder.Append(c);
                space = false;
            }
            else if (!space && c != '\'' && c != '’')
            {
                builder.Append(' ');
                space = true;
            }
        }

        return builder.ToString().Trim();
    }

    [GeneratedRegex(@"[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4}")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"\s*\[[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4}(?:\s*[,;]\s*[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4})*\]")]
    private static partial Regex BracketPattern();

    [GeneratedRegex(@"\s+([.,;:!?])")]
    private static partial Regex SpacesBeforePunctuation();

    [GeneratedRegex("(?:\"(?<q>[^\"]+)\"|“(?<q>[^”]+)”|«(?<q>[^»]+)»|„(?<q>[^“”]+)[“”])")]
    private static partial Regex QuotePattern();
}
