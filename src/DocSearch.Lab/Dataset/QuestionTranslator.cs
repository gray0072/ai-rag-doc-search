using System.Text.Json;
using System.Text.RegularExpressions;
using DocSearch.AI.Chat;
using DocSearch.AI.Prompts;
using DocSearch.Core.Evaluation;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Dataset;

/// <summary>Fixed name forms per book (<c>evals/datasets/glossary.json</c>): the ru and sv questions use them.</summary>
public sealed record GlossaryEntry(string En, string Ru, string Sv);

public sealed record TranslationOutput(IReadOnlyList<TranslatedQuestion> Translations);

public sealed record TranslatedQuestion(string Id, string Ru, string Sv);

/// <summary>
/// Translates English golden questions to Russian and Swedish with the prompt <c>dataset-translate.vN</c> (I03). The
/// questions and the book's glossary go to the model as JSON data; the answer must give every id with a Cyrillic
/// Russian and a non-Cyrillic Swedish text, else it goes back once with the problems. The owner reviews the result.
/// </summary>
public sealed partial class QuestionTranslator(IChatClient client, PromptTemplate prompt)
{
    public const string PromptName = "dataset-translate";

    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<GlossaryEntry>>> LoadGlossaryAsync(string path, CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(path);
        return await JsonSerializer.DeserializeAsync<Dictionary<string, IReadOnlyList<GlossaryEntry>>>(stream, GoldenSet.JsonOptions, cancellationToken).ConfigureAwait(false)
            ?? throw new InvalidDataException($"{path} is empty.");
    }

    /// <returns>Translations by id; ids the model failed on are missing, with their problems.</returns>
    public async Task<(IReadOnlyDictionary<string, TranslatedQuestion> Translations, IReadOnlyList<string> Problems)> TranslateAsync(
        string book, IReadOnlyList<GoldenQuestion> questions, IReadOnlyList<GlossaryEntry> glossary, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(questions);
        var input = JsonSerializer.Serialize(
            new
            {
                book,
                glossary = glossary.Where(g => questions.Any(q => Mentions(q.Question.En, g.En))),
                questions = questions.Select(q => new { id = q.Id, en = q.Question.En }),
            },
            GoldenSet.JsonOptions);

        List<ChatMessage> messages = [new(ChatRole.System, prompt.Render(new Dictionary<string, string>())), new(ChatRole.User, input)];
        var options = new ChatOptions
        {
            Temperature = 0,
            MaxOutputTokens = 4096,
            ResponseFormat = StructuredChat.FormatFor<TranslationOutput>("translations", "Russian and Swedish versions of the questions."),
        };

        var ids = questions.Select(q => q.Id).ToHashSet(StringComparer.Ordinal);
        var result = await StructuredChat.GetAsync<TranslationOutput>(client, messages, options, output => Check(output, ids), cancellationToken).ConfigureAwait(false);
        var good = (result.Value?.Translations ?? [])
            .Where(t => ids.Contains(t.Id) && Check(new TranslationOutput([t]), new HashSet<string>([t.Id], StringComparer.Ordinal)).Count == 0)
            .GroupBy(t => t.Id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        return (good, result.Problems);
    }

    internal static IReadOnlyList<string> Check(TranslationOutput output, IReadOnlySet<string> ids)
    {
        var problems = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var t in output.Translations ?? [])
        {
            if (!ids.Contains(t.Id))
            {
                problems.Add($"unknown id '{t.Id}'");
                continue;
            }

            seen.Add(t.Id);
            if (string.IsNullOrWhiteSpace(t.Ru) || !Cyrillic().IsMatch(t.Ru))
            {
                problems.Add($"{t.Id}: the Russian text is empty or not in Cyrillic");
            }

            if (string.IsNullOrWhiteSpace(t.Sv) || Cyrillic().IsMatch(t.Sv))
            {
                problems.Add($"{t.Id}: the Swedish text is empty or contains Cyrillic");
            }
        }

        problems.AddRange(ids.Where(id => !seen.Contains(id)).Select(id => $"{id}: missing"));
        return problems;
    }

    private static bool Mentions(string text, string term) =>
        text.Contains(term, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"\p{IsCyrillic}")]
    private static partial Regex Cyrillic();
}
