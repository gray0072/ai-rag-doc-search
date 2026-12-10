using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// The golden set as loaded from its JSONL file. <see cref="Hash"/> is a short SHA-256 of the file's bytes; reports name
/// it next to the dataset version of the README, so a report can be traced to the exact file.
/// </summary>
public sealed record GoldenSet(string Path, string Hash, IReadOnlyList<GoldenQuestion> Questions)
{
    public const string DefaultRelativePath = "evals/datasets/golden.jsonl";

    /// <summary>
    /// Strict JSON: a misspelled field is an error, not a silently empty value; required members must be present.
    /// Non-ASCII text (Russian, Swedish, typographic quotes) is written as is, so the file stays readable.
    /// </summary>
    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    /// <exception cref="InvalidDataException">A line is not a valid question; the message names the line.</exception>
    public static async Task<GoldenSet> LoadAsync(string path, CancellationToken cancellationToken = default)
    {
        var bytes = await File.ReadAllBytesAsync(path, cancellationToken).ConfigureAwait(false);
        return Parse(path, bytes);
    }

    public static GoldenSet Parse(string path, byte[] bytes)
    {
        ArgumentNullException.ThrowIfNull(bytes);
        var questions = new List<GoldenQuestion>();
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
                questions.Add(JsonSerializer.Deserialize<GoldenQuestion>(line, JsonOptions) ?? throw new JsonException("The line is null."));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException($"{System.IO.Path.GetFileName(path)}:{lineNumber}: {ex.Message}", ex);
            }
        }

        return new GoldenSet(path, Convert.ToHexStringLower(SHA256.HashData(bytes))[..12], questions);
    }

    /// <summary>One question per line, in the given order, UTF-8 without BOM, <c>\n</c> line ends.</summary>
    public static async Task SaveAsync(string path, IEnumerable<GoldenQuestion> questions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(questions);
        var builder = new StringBuilder();
        foreach (var question in questions)
        {
            builder.Append(JsonSerializer.Serialize(question, JsonOptions)).Append('\n');
        }

        await File.WriteAllTextAsync(path, builder.ToString(), new UTF8Encoding(false), cancellationToken).ConfigureAwait(false);
    }
}
