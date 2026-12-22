using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// A follow-up of the conversation set (<c>evals/datasets/followups.jsonl</c>, I15): earlier turns and a follow-up in
/// en, ru and sv whose standalone form is the golden question <see cref="Golden"/>. It measures the follow-up rewrite of
/// the service (spec 09 §4 "Conversations"): retrieval of the raw follow-up, of its rewrite and of the golden question.
/// </summary>
public sealed record FollowUp
{
    /// <summary><c>fu-NN</c>.</summary>
    public required string Id { get; init; }

    /// <summary>The dev golden question the follow-up stands for; its evidence scores the retrieval.</summary>
    public required string Golden { get; init; }

    /// <summary>The earlier turns, oldest first: a related question and a short correct answer written from the book.</summary>
    public required IReadOnlyList<FollowUpTurn> History { get; init; }

    /// <summary>The follow-up as a user would ask it, leaning on the history (<c>followUp</c> in the file).</summary>
    [JsonPropertyName("followUp")]
    public required QuestionText FollowUpText { get; init; }
}

/// <summary>An earlier turn of a follow-up's conversation, in the three languages.</summary>
public sealed record FollowUpTurn
{
    public required QuestionText Question { get; init; }

    public required QuestionText Answer { get; init; }
}

/// <summary>The follow-up set as loaded from its JSONL file; <see cref="Hash"/> is a short SHA-256 of the file's bytes.</summary>
public sealed record FollowUpSet(string Path, string Hash, IReadOnlyList<FollowUp> FollowUps)
{
    public const string DefaultRelativePath = "evals/datasets/followups.jsonl";

    /// <exception cref="InvalidDataException">A line is not a valid follow-up; the message names the line.</exception>
    public static async Task<FollowUpSet> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        var followUps = new List<FollowUp>();
        var lineNumber = 0;
        using var reader = new StringReader(Encoding.UTF8.GetString(bytes));
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            try
            {
                followUps.Add(JsonSerializer.Deserialize<FollowUp>(line, GoldenSet.JsonOptions) ?? throw new JsonException("The line is null."));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{System.IO.Path.GetFileName(path)}:{lineNumber}: {ex.Message}", ex);
            }
        }

        return new FollowUpSet(path, Convert.ToHexStringLower(SHA256.HashData(bytes))[..12], followUps);
    }

    /// <summary>
    /// The errors of the set against the golden set: unique ids, one follow-up per golden question, a golden question
    /// that exists, is answerable and is in <c>dev</c> (the set is for tuning; test stays for conclusions), at least one
    /// earlier turn, no empty text, Russian in Cyrillic.
    /// </summary>
    public IReadOnlyList<string> Validate(GoldenSet golden)
    {
        ArgumentNullException.ThrowIfNull(golden);
        var errors = new List<string>();
        var questions = golden.Questions.ToDictionary(q => q.Id, StringComparer.Ordinal);
        foreach (var duplicate in FollowUps.GroupBy(f => f.Id, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            errors.Add($"{duplicate.Key}: the id is used {duplicate.Count()} times.");
        }

        foreach (var duplicate in FollowUps.GroupBy(f => f.Golden, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            errors.Add($"{string.Join(", ", duplicate.Select(f => f.Id))}: one follow-up per golden question ({duplicate.Key}).");
        }

        foreach (var followUp in FollowUps)
        {
            if (!questions.TryGetValue(followUp.Golden, out var question))
            {
                errors.Add($"{followUp.Id}: no golden question '{followUp.Golden}'.");
            }
            else if (!question.Answerable || question.Split != Splits.Dev)
            {
                errors.Add($"{followUp.Id}: the golden question {followUp.Golden} must be answerable and in dev (it is {question.Type}, {question.Split}).");
            }

            if (followUp.History.Count == 0)
            {
                errors.Add($"{followUp.Id}: no earlier turn.");
            }

            var texts = followUp.History.SelectMany(t => new[] { ("question", t.Question), ("answer", t.Answer) }).Append(("followUp", followUp.FollowUpText));
            foreach (var (field, text) in texts)
            {
                foreach (var language in QuestionText.Languages)
                {
                    var value = text.Get(language);
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        errors.Add($"{followUp.Id}: {field}.{language} is empty.");
                    }
                    else if (language == "ru" && !value.Any(c => c is >= '\u0400' and <= '\u04FF'))
                    {
                        errors.Add($"{followUp.Id}: {field}.ru is not in Cyrillic.");
                    }
                }
            }
        }

        return errors;
    }
}
