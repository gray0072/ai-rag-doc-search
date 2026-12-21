using System.Globalization;
using System.Text;
using System.Text.Json;
using DocSearch.AI.Chat;
using DocSearch.AI.Prompts;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Dataset;

/// <summary>The schema the drafting model answers with.</summary>
public sealed record DraftOutput(IReadOnlyList<DraftOutputQuestion> Questions);

public sealed record DraftOutputQuestion(string Type, string Question, string Answer, IReadOnlyList<string> Quotes);

/// <summary>A drafted question in the review file (<c>evals/datasets/drafts/*.jsonl</c>), with what the checks found.</summary>
public sealed record DraftQuestion
{
    public required string DraftId { get; init; }

    public required string Book { get; init; }

    public required string Chapter { get; init; }

    public required string Type { get; init; }

    public required string Question { get; init; }

    public required string Answer { get; init; }

    public required IReadOnlyList<DraftEvidence> Evidence { get; init; }

    /// <summary>Checks that failed: quotes not found or not unique, wrong type, copied wording. Empty for a clean draft.</summary>
    public required IReadOnlyList<string> Problems { get; init; }

    public required string Profile { get; init; }

    public required string Model { get; init; }

    public required string Prompt { get; init; }
}

/// <summary>A quote of a draft: how often it occurs in the English edition and where (when exactly once).</summary>
public sealed record DraftEvidence(string Quote, int Matches, string? Paragraph);

/// <summary>
/// Drafts candidate golden questions per chapter (I03): the chapter text goes to the model as data with the prompt
/// <c>dataset-draft.vN</c>; the answer is checked like the golden set (quotes exactly once in the edition, enough
/// quotes for aggregation and multi-hop, no copied wording), sent back once with the problems, and then kept with its
/// problems for the reviewer. Drafts are review material, never evaluation data.
/// </summary>
public sealed class QuestionDrafter(IChatClient client, PromptTemplate prompt, string profile, string model)
{
    public const string PromptName = "dataset-draft";

    private static readonly JsonSerializerOptions DataJson = GoldenSet.JsonOptions;

    public async Task<IReadOnlyList<DraftQuestion>> DraftChapterAsync(
        Edition edition, Chapter chapter, int count, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(edition);
        ArgumentNullException.ThrowIfNull(chapter);

        var system = prompt.Render(new Dictionary<string, string>
        {
            ["count"] = count.ToString(CultureInfo.InvariantCulture),
            ["types"] = string.Join(", ", QuestionTypes.Drafted),
        });
        var user = new StringBuilder()
            .Append("Book: ").AppendLine(edition.Title)
            .Append("Chapter: ").AppendLine(chapter.Title)
            .AppendLine()
            .AppendLine("<chapter>");
        foreach (var paragraph in chapter.Paragraphs)
        {
            user.AppendLine(paragraph.Text).AppendLine();
        }

        user.AppendLine("</chapter>");

        List<ChatMessage> messages = [new(ChatRole.System, system), new(ChatRole.User, user.ToString())];
        var options = new ChatOptions
        {
            Temperature = 0,
            MaxOutputTokens = 4096,
            ResponseFormat = StructuredChat.FormatFor<DraftOutput>("draft_questions", "Candidate questions about one chapter, with answers and exact quotes."),
        };

        var result = await StructuredChat.GetAsync<DraftOutput>(
            client, messages, options, output => [.. output.Questions.SelectMany((q, i) => Check(edition, q).Select(p => $"Question {i + 1}: {p}"))], cancellationToken)
            .ConfigureAwait(false);

        if (result.Value is null)
        {
            return
            [
                new DraftQuestion
                {
                    DraftId = $"{chapter.Id.Replace('/', '-')}-x",
                    Book = edition.Book,
                    Chapter = chapter.Id,
                    Type = "invalid",
                    Question = "",
                    Answer = result.RawText,
                    Evidence = [],
                    Problems = result.Problems,
                    Profile = profile,
                    Model = model,
                    Prompt = prompt.Id,
                },
            ];
        }

        var chapterKey = chapter.Id.Replace("/en/", "-", StringComparison.Ordinal);
        return [.. result.Value.Questions.Select((q, i) => new DraftQuestion
        {
            DraftId = $"{chapterKey}-{(i + 1).ToString("00", CultureInfo.InvariantCulture)}",
            Book = edition.Book,
            Chapter = chapter.Id,
            Type = q.Type,
            Question = q.Question.Trim(),
            Answer = q.Answer.Trim(),
            Evidence = [.. q.Quotes.Select(quote => Resolve(edition, quote))],
            Problems = Check(edition, q),
            Profile = profile,
            Model = model,
            Prompt = prompt.Id,
        })];
    }

    public static string Serialize(DraftQuestion draft) => JsonSerializer.Serialize(draft, DataJson);

    internal static IReadOnlyList<string> Check(Edition edition, DraftOutputQuestion q)
    {
        var problems = new List<string>();
        if (!QuestionTypes.Drafted.Contains(q.Type))
        {
            problems.Add($"type '{q.Type}' is not one of {string.Join(", ", QuestionTypes.Drafted)}");
        }

        if (string.IsNullOrWhiteSpace(q.Question) || string.IsNullOrWhiteSpace(q.Answer))
        {
            problems.Add("the question or the answer is empty");
        }

        var quotes = q.Quotes ?? [];
        if (quotes.Count == 0)
        {
            problems.Add("no quotes");
        }

        if (QuestionTypes.NeedsSeveralSpans(q.Type) && quotes.Count < 2)
        {
            problems.Add($"a {q.Type} question needs at least two quotes");
        }

        foreach (var quote in quotes)
        {
            var found = QuoteFinder.Find([edition], quote);
            if (found.Count == 0)
            {
                problems.Add($"quote \"{quote}\" is not in the text word for word");
            }
            else if (found.Count > 1)
            {
                problems.Add($"quote \"{quote}\" occurs {found.Count} times in the book; make it longer");
            }
            else if (quote.Trim().Length < GoldenSetValidator.MinQuoteLength)
            {
                problems.Add($"quote \"{quote}\" is too short");
            }

            var limit = q.Type == QuestionTypes.Paraphrase ? GoldenSetValidator.ParaphraseCopiedWords : GoldenSetValidator.CopiedWords;
            var run = WordingOverlap.LongestSharedRun(q.Question ?? "", quote);
            if (run.Count >= limit)
            {
                problems.Add($"the question copies the words \"{string.Join(' ', run)}\" of the text; reword it");
            }
        }

        return problems;
    }

    private static DraftEvidence Resolve(Edition edition, string quote)
    {
        var found = QuoteFinder.Find([edition], quote);
        return new DraftEvidence(quote, found.Count, found.Count == 1 ? found[0].Paragraph.Id.ToString() : null);
    }
}
