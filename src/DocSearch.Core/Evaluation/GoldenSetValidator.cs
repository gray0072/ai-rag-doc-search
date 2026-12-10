using System.Text.RegularExpressions;
using DocSearch.Core.Corpus;

namespace DocSearch.Core.Evaluation;

public enum IssueSeverity
{
    Warning,
    Error,
}

/// <summary>A problem of one question (or of the whole set when <see cref="QuestionId"/> is empty).</summary>
public sealed record DatasetIssue(string QuestionId, IssueSeverity Severity, string Message)
{
    public override string ToString() => $"{(Severity == IssueSeverity.Error ? "error" : "warning")} {QuestionId}: {Message}";
}

/// <summary>An evidence quote resolved to its place in the edition.</summary>
public sealed record ResolvedEvidence(string QuestionId, EvidenceQuote Evidence, QuoteMatch Match);

public sealed record ValidationResult(IReadOnlyList<DatasetIssue> Issues, IReadOnlyList<ResolvedEvidence> Evidence)
{
    public IEnumerable<DatasetIssue> Errors => Issues.Where(i => i.Severity == IssueSeverity.Error);

    public IEnumerable<DatasetIssue> Warnings => Issues.Where(i => i.Severity == IssueSeverity.Warning);

    public bool IsValid => !Errors.Any();
}

/// <summary>
/// Checks the golden set against the corpus (FR-E1): unique ids, known books and types, three language variants,
/// answerable questions with evidence, every quote found exactly once in its English edition. Warnings flag what a
/// reviewer should look at: a question that copies the wording of its evidence, very long quotes.
/// </summary>
public static partial class GoldenSetValidator
{
    /// <summary>Shorter quotes are ambiguous even when they happen to be unique.</summary>
    public const int MinQuoteLength = 12;

    /// <summary>Evidence is a short quote, not a paragraph.</summary>
    public const int MaxQuoteLength = 300;

    /// <summary>A paraphrase question shares no run of this many words with its evidence.</summary>
    public const int ParaphraseCopiedWords = 4;

    /// <summary>Any question that shares a run of this many words with its evidence copies the text.</summary>
    public const int CopiedWords = 7;

    public static ValidationResult Validate(IReadOnlyList<GoldenQuestion> questions, BookCorpus corpus, bool requireReviewed = false)
    {
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(corpus);

        var issues = new List<DatasetIssue>();
        var resolved = new List<ResolvedEvidence>();
        var books = corpus.Editions.Select(e => e.Book).ToHashSet(StringComparer.Ordinal);

        foreach (var duplicate in questions.GroupBy(q => q.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            issues.Add(new(duplicate.Key, IssueSeverity.Error, $"The id is used {duplicate.Count()} times."));
        }

        foreach (var q in questions)
        {
            void Error(string message) => issues.Add(new(q.Id, IssueSeverity.Error, message));
            void Warning(string message) => issues.Add(new(q.Id, IssueSeverity.Warning, message));

            if (!books.Contains(q.Book))
            {
                Error($"Unknown book '{q.Book}'.");
            }

            var id = IdPattern().Match(q.Id);
            if (!id.Success || id.Groups["book"].Value != q.Book)
            {
                Error($"The id must be '<book>-NNN' with the book '{q.Book}'.");
            }

            if (!QuestionTypes.All.Contains(q.Type))
            {
                Error($"Unknown type '{q.Type}'. Types: {string.Join(", ", QuestionTypes.All)}.");
            }

            if (q.Split is not (Splits.Dev or Splits.Test))
            {
                Error($"Split must be '{Splits.Dev}' or '{Splits.Test}', not '{q.Split}'.");
            }

            if (q.Origin is not (Origins.Drafted or Origins.Hand))
            {
                Error($"Origin must be '{Origins.Drafted}' or '{Origins.Hand}', not '{q.Origin}'.");
            }

            if (requireReviewed && !q.Reviewed)
            {
                Error("Not reviewed by the owner.");
            }

            CheckLanguages(q, Error);

            if (string.IsNullOrWhiteSpace(q.Answer))
            {
                Error("The answer is empty.");
            }

            if ((q.Type == QuestionTypes.Unanswerable) == q.Answerable)
            {
                Error(q.Answerable ? "An unanswerable-type question must have answerable: false." : "Only unanswerable-type questions have answerable: false.");
            }

            if (!q.Answerable && q.Evidence.Count > 0)
            {
                Error("An unanswerable question has no evidence.");
            }

            if (q.Answerable && q.Evidence.Count == 0)
            {
                Error("An answerable question needs evidence.");
            }

            if (q.Answerable && QuestionTypes.NeedsSeveralSpans(q.Type) && q.Evidence.Count < 2)
            {
                Error($"A {q.Type} question needs at least two evidence spans.");
            }

            var spans = new List<QuoteMatch>();
            foreach (var evidence in q.Evidence)
            {
                if (CheckEvidence(q, evidence, corpus, Error, Warning) is { } match)
                {
                    if (spans.Any(s => s.Edition == match.Edition && s.Start < match.Start + match.Length && match.Start < s.Start + s.Length))
                    {
                        Error($"Evidence \"{Short(evidence.Quote)}\" overlaps another evidence span.");
                    }

                    spans.Add(match);
                    resolved.Add(new ResolvedEvidence(q.Id, evidence, match));
                }
            }

            foreach (var evidence in q.Evidence)
            {
                var limit = q.Type == QuestionTypes.Paraphrase ? ParaphraseCopiedWords : CopiedWords;
                var run = WordingOverlap.LongestSharedRun(q.Question.En, evidence.Quote);
                if (run.Count >= limit)
                {
                    Warning($"The question copies {run.Count} words of its evidence: \"{string.Join(' ', run)}\".");
                }
            }
        }

        return new ValidationResult(issues, resolved);
    }

    private static void CheckLanguages(GoldenQuestion q, Action<string> error)
    {
        foreach (var language in QuestionText.Languages)
        {
            var text = q.Question.Get(language);
            if (string.IsNullOrWhiteSpace(text))
            {
                error($"The {language} question is empty.");
                continue;
            }

            var cyrillic = Cyrillic().IsMatch(text);
            if (language == "ru" && !cyrillic)
            {
                error("The ru question has no Cyrillic letters.");
            }
            else if (language != "ru" && cyrillic)
            {
                error($"The {language} question contains Cyrillic letters.");
            }
        }
    }

    private static QuoteMatch? CheckEvidence(
        GoldenQuestion q, EvidenceQuote evidence, BookCorpus corpus, Action<string> error, Action<string> warning)
    {
        var edition = corpus.FindEdition(evidence.Edition);
        if (edition is null)
        {
            error($"Evidence edition '{evidence.Edition}' does not exist.");
            return null;
        }

        if (edition.Language != "en")
        {
            error($"Evidence must quote an English edition (ADR-0003), not '{edition.Id}'.");
        }

        if (edition.Book != q.Book && q.Type != QuestionTypes.CrossBook)
        {
            error($"Evidence from '{edition.Id}' for a question about '{q.Book}' (only cross-book questions may quote other books).");
        }

        var quote = evidence.Quote.Trim();
        if (quote.Length < MinQuoteLength)
        {
            error($"Evidence \"{quote}\" is shorter than {MinQuoteLength} characters.");
        }
        else if (quote.Length > MaxQuoteLength)
        {
            warning($"Evidence \"{Short(quote)}\" is longer than {MaxQuoteLength} characters.");
        }

        var matches = QuoteFinder.Find([edition], quote);
        switch (matches.Count)
        {
            case 0:
                error($"Evidence \"{Short(quote)}\" is not found in {edition.Id}.");
                return null;
            case > 1:
                error($"Evidence \"{Short(quote)}\" occurs {matches.Count} times in {edition.Id} ({string.Join(", ", matches.Select(m => m.Paragraph.Id))}); make it longer.");
                return null;
            default:
                return matches[0];
        }
    }

    private static string Short(string text) => text.Length <= 60 ? text : text[..57] + "...";

    [GeneratedRegex(@"^(?<book>[a-z0-9]+(?:-[a-z0-9]+)*)-\d{3}$")]
    private static partial Regex IdPattern();

    [GeneratedRegex(@"\p{IsCyrillic}")]
    private static partial Regex Cyrillic();
}
