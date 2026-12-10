using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.AI;

namespace DocSearch.Lab.Dataset;

/// <summary>The result of a structured call: the last parsed value (if any), its problems, and how many calls it took.</summary>
public sealed record StructuredResult<T>(T? Value, IReadOnlyList<string> Problems, int Attempts, string RawText)
    where T : class;

/// <summary>
/// Structured output as AGENTS.md asks: a JSON Schema made from a C# type, parse and validate the answer, send it back
/// once with the errors, then return what there is with its problems. Invalid output never throws; the caller counts
/// and shows it.
/// </summary>
public static class StructuredChat
{
    public const int MaxAttempts = 2;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        NumberHandling = JsonNumberHandling.AllowReadingFromString,
    };

    public static ChatResponseFormat FormatFor<T>(string name, string description) =>
        ChatResponseFormat.ForJsonSchema(AIJsonUtilities.CreateJsonSchema(typeof(T), serializerOptions: Json), name, description);

    /// <summary>Calls the model; <c>validate</c> returns the problems of a parsed value (an empty list accepts it).</summary>
    public static async Task<StructuredResult<T>> GetAsync<T>(
        IChatClient client,
        IList<ChatMessage> messages,
        ChatOptions options,
        Func<T, IReadOnlyList<string>> validate,
        CancellationToken cancellationToken)
        where T : class
    {
        ArgumentNullException.ThrowIfNull(client);
        ArgumentNullException.ThrowIfNull(messages);
        ArgumentNullException.ThrowIfNull(validate);

        T? last = null;
        IReadOnlyList<string> problems = [];
        var text = "";
        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            var response = await client.GetResponseAsync(messages, options, cancellationToken).ConfigureAwait(false);
            text = response.Text;
            var parsed = TryParse<T>(text, out var parseError);
            if (parsed is null)
            {
                problems = [parseError];
            }
            else
            {
                last = parsed;
                problems = validate(parsed);
                if (problems.Count == 0)
                {
                    return new StructuredResult<T>(parsed, [], attempt, text);
                }
            }

            if (attempt < MaxAttempts)
            {
                messages.Add(new ChatMessage(ChatRole.Assistant, text));
                messages.Add(new ChatMessage(
                    ChatRole.User,
                    "Your answer has problems:\n- " + string.Join("\n- ", problems) +
                    "\nAnswer again with the complete corrected JSON object (all items, not only the fixed ones)."));
            }
        }

        return new StructuredResult<T>(last, problems, MaxAttempts, text);
    }

    internal static T? TryParse<T>(string text, out string error)
        where T : class
    {
        var json = text.Trim();
        if (json.StartsWith("```", StringComparison.Ordinal))
        {
            // Some models wrap JSON in a Markdown fence even with a response format.
            var start = json.IndexOf('\n', StringComparison.Ordinal);
            var end = json.LastIndexOf("```", StringComparison.Ordinal);
            json = start >= 0 && end > start ? json[(start + 1)..end] : json;
        }

        try
        {
            error = "";
            return JsonSerializer.Deserialize<T>(json, Json) ?? throw new JsonException("The answer is null.");
        }
        catch (JsonException ex)
        {
            error = $"The answer is not valid JSON for the schema: {ex.Message}";
            return null;
        }
    }
}
