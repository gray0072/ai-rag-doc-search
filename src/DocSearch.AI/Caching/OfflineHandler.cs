using System.Collections.Concurrent;
using System.Text.Json;

namespace DocSearch.AI.Caching;

/// <summary>
/// A request that offline mode (<c>AI:Offline</c>) refused: the AI cache had no answer for it, so the run would have
/// called the provider.
/// </summary>
public sealed record AiCacheMiss(string Method, string Url, string? Model, string? Input);

/// <summary>A run in offline mode needed a provider call: a prompt, model or pipeline change, or a stale CI cache.</summary>
public sealed class AiCacheMissException(AiCacheMiss miss)
    : InvalidOperationException(
        $"AI cache miss in offline mode (AI:Offline): {miss.Method} {miss.Url}{(miss.Model is null ? "" : $" (model {miss.Model})")}"
        + $"{(miss.Input is null ? "" : $", input \"{miss.Input}\"")}. The cache has no response for this request, and offline mode never calls a "
        + "provider. A prompt, model or pipeline change needs a paid dev run and a new CI cache: docs/handbook/change-a-model-or-prompt.md.")
{
    public AiCacheMiss Miss { get; } = miss;
}

/// <summary>
/// The innermost HTTP handler of every client in offline mode (I20, ADR-0014): no request leaves the process. The
/// caches sit in front of the HTTP clients, so a request that reaches this handler is a cache miss (or a call that is
/// never cached); it is recorded in <see cref="AiCacheMisses"/> and fails with <see cref="AiCacheMissException"/>.
/// Not a transient failure, so the retry handler passes it on at once.
/// </summary>
public sealed class OfflineHandler(AiCacheMisses misses) : HttpMessageHandler
{
    /// <summary>The longest input text kept in a miss: enough to find the call.</summary>
    private const int InputLength = 120;

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        string? model = null, input = null;
        if (request.Content is not null)
        {
            var body = await request.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            (model, input) = Describe(body);
        }

        var miss = new AiCacheMiss(request.Method.Method, request.RequestUri?.ToString() ?? "", model, input);
        misses.Add(miss);
        throw new AiCacheMissException(miss);
    }

    /// <summary>The model of a request body and a short form of its input: the last message of a chat call, the first text of an embedding call.</summary>
    internal static (string? Model, string? Input) Describe(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return (null, null);
            }

            var model = root.TryGetProperty("model", out var m) && m.ValueKind == JsonValueKind.String ? m.GetString() : null;
            string? input = null;
            if (root.TryGetProperty("messages", out var messages) && messages.ValueKind == JsonValueKind.Array && messages.GetArrayLength() > 0)
            {
                var last = messages[messages.GetArrayLength() - 1];
                input = last.TryGetProperty("content", out var content)
                    ? content.ValueKind == JsonValueKind.String ? content.GetString() : content.GetRawText()
                    : last.GetRawText();
            }
            else if (root.TryGetProperty("input", out var embeddingInput))
            {
                input = embeddingInput.ValueKind switch
                {
                    JsonValueKind.String => embeddingInput.GetString(),
                    JsonValueKind.Array when embeddingInput.GetArrayLength() > 0 && embeddingInput[0].ValueKind == JsonValueKind.String =>
                        embeddingInput.GetArrayLength() == 1
                            ? embeddingInput[0].GetString()
                            : $"{embeddingInput[0].GetString()} (+{embeddingInput.GetArrayLength() - 1} more)",
                    _ => null,
                };
            }
            else if (root.TryGetProperty("query", out var query) && query.ValueKind == JsonValueKind.String)
            {
                input = query.GetString();
            }

            return (model, Shorten(input));
        }
        catch (JsonException)
        {
            return (null, null);
        }
    }

    private static string? Shorten(string? text)
    {
        if (text is null)
        {
            return null;
        }

        var flat = string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        return flat.Length <= InputLength ? flat : flat[..InputLength] + "…";
    }
}

/// <summary>The requests an offline run refused, in order (thread-safe; answers run in parallel).</summary>
public sealed class AiCacheMisses
{
    private readonly ConcurrentQueue<AiCacheMiss> _misses = new();

    public int Count => _misses.Count;

    public IReadOnlyList<AiCacheMiss> All => [.. _misses];

    internal void Add(AiCacheMiss miss) => _misses.Enqueue(miss);
}
