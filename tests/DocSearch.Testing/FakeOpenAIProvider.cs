using System.Collections.Concurrent;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;

namespace DocSearch.Testing;

/// <summary>
/// An OpenAI-compatible provider in memory: <c>POST /embeddings</c> returns a deterministic vector per input text,
/// <c>POST /chat/completions</c> a scripted answer, <c>GET</c> a model list. Records every request; can fail the first
/// requests with a status code. No network, no LM Studio (NFR-7).
/// </summary>
public sealed class FakeOpenAIProvider
{
    public ConcurrentQueue<(HttpMethod Method, string Path, string Body)> Requests { get; } = new();

    public int Dimensions { get; set; } = 8;

    public string ChatAnswer { get; set; } = "Dorothy is a girl from Kansas.";

    /// <summary>Prompt tokens the fake reports as read from its prompt cache (<c>prompt_tokens_details.cached_tokens</c>).</summary>
    public int CachedPromptTokens { get; set; }

    /// <summary>Prompt tokens the fake reports for every chat call (<c>usage.prompt_tokens</c>).</summary>
    public int PromptTokens { get; set; } = 40;

    /// <summary>
    /// Answers a chat call by its request body (the parsed JSON) before <see cref="ChatAnswers"/> and
    /// <see cref="ChatAnswer"/>; null falls through to them. Lets a test answer the reranker and a scripted agent apart.
    /// </summary>
    public Func<JsonNode, string?>? ChatResponder { get; set; }

    /// <summary>
    /// Answers of the next chat calls, in order; <see cref="ChatAnswer"/> when it is empty. An answer made by
    /// <see cref="ToolCalls"/> becomes a tool-call message (<c>tool_calls</c>, finish reason <c>tool_calls</c>).
    /// </summary>
    public ConcurrentQueue<string> ChatAnswers { get; } = new();

    public string ModelList { get; set; } = """{"object":"list","data":[{"id":"fake-embed","type":"embeddings","state":"loaded","max_context_length":2048},{"id":"fake-chat","type":"llm"}]}""";

    /// <summary>Status codes returned (in order) before the provider starts answering.</summary>
    public ConcurrentQueue<HttpStatusCode> Failures { get; } = new();

    /// <summary>A scripted answer with tool calls: (name, arguments as JSON) each.</summary>
    public static string ToolCalls(params (string Name, string Arguments)[] calls) =>
        ToolCallsPrefix + new JsonArray([.. calls.Select(c => (JsonNode)new JsonObject { ["name"] = c.Name, ["arguments"] = c.Arguments })]).ToJsonString();

    private const string ToolCallsPrefix = "TOOL_CALLS:";

    public int Count(string pathSuffix) => Requests.Count(r => r.Path.EndsWith(pathSuffix, StringComparison.Ordinal));

    public HttpMessageHandler CreateHandler() => new Handler(this);

    /// <summary>The vector the fake returns for an input: unit length, different for different texts.</summary>
    public static float[] VectorFor(string input, int dimensions)
    {
        var vector = new float[dimensions];
        for (var i = 0; i < input.Length; i++)
        {
            vector[(input[i] + i) % dimensions] += 1 + (input[i] % 7);
        }

        var norm = MathF.Sqrt(vector.Sum(v => v * v));
        return [.. vector.Select(v => norm == 0 ? 0 : v / norm)];
    }

    private async Task<HttpResponseMessage> RespondAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        var path = request.RequestUri!.AbsolutePath;
        Requests.Enqueue((request.Method, path, body));

        if (Failures.TryDequeue(out var failure))
        {
            return new HttpResponseMessage(failure) { Content = new StringContent("""{"error":{"message":"busy"}}""") };
        }

        if (request.Method == HttpMethod.Get)
        {
            return Json(ModelList);
        }

        var json = JsonNode.Parse(body)!;
        if (path.EndsWith("/embeddings", StringComparison.Ordinal))
        {
            var inputs = json["input"] is JsonArray array ? array.Select(n => n!.GetValue<string>()).ToList() : [json["input"]!.GetValue<string>()];
            var base64 = json["encoding_format"]?.GetValue<string>() == "base64";
            var data = new JsonArray();
            for (var i = 0; i < inputs.Count; i++)
            {
                var vector = VectorFor(inputs[i], Dimensions);
                JsonNode embedding = base64
                    ? JsonValue.Create(Convert.ToBase64String(MemoryMarshal.AsBytes(vector.AsSpan())))
                    : new JsonArray([.. vector.Select(v => (JsonNode)JsonValue.Create(v))]);
                data.Add(new JsonObject { ["object"] = "embedding", ["index"] = i, ["embedding"] = embedding });
            }

            var tokens = inputs.Sum(t => t.Length / 4 + 1);
            return Json(new JsonObject
            {
                ["object"] = "list",
                ["data"] = data,
                ["model"] = json["model"]!.GetValue<string>(),
                ["usage"] = new JsonObject { ["prompt_tokens"] = tokens, ["total_tokens"] = tokens },
            }.ToJsonString());
        }

        if (path.EndsWith("/chat/completions", StringComparison.Ordinal))
        {
            return Json(new JsonObject
            {
                ["id"] = "chatcmpl-1",
                ["object"] = "chat.completion",
                ["created"] = 0,
                ["model"] = json["model"]!.GetValue<string>(),
                ["choices"] = new JsonArray(new JsonObject
                {
                    ["index"] = 0,
                    ["message"] = Message(ChatResponder?.Invoke(json) ?? (ChatAnswers.TryDequeue(out var next) ? next : ChatAnswer), out var finish),
                    ["finish_reason"] = finish,
                }),
                ["usage"] = new JsonObject
                {
                    ["prompt_tokens"] = PromptTokens,
                    ["completion_tokens"] = 10,
                    ["total_tokens"] = PromptTokens + 10,
                    ["prompt_tokens_details"] = new JsonObject { ["cached_tokens"] = CachedPromptTokens },
                },
            }.ToJsonString());
        }

        if (path.EndsWith("/rerank", StringComparison.Ordinal))
        {
            var query = json["query"]!.GetValue<string>();
            var documents = json["documents"]!.AsArray().Select(n => n!.GetValue<string>()).ToList();
            var results = new JsonArray([
                .. documents.Select((d, i) => (Index: i, Score: RerankScore(query, d)))
                    .OrderByDescending(r => r.Score)
                    .Select(r => (JsonNode)new JsonObject { ["index"] = r.Index, ["relevance_score"] = r.Score }),
            ]);
            var tokens = documents.Sum(d => (query.Length + d.Length) / 4);
            return Json(new JsonObject { ["results"] = results, ["usage"] = new JsonObject { ["prompt_tokens"] = tokens } }.ToJsonString());
        }

        return new HttpResponseMessage(HttpStatusCode.NotFound);
    }

    /// <summary>The fake cross-encoder: the share of the query's words (lower case, 3+ letters) that the document contains.</summary>
    public static double RerankScore(string query, string document)
    {
        var words = query.ToLowerInvariant().Split([' ', '?', '.', ','], StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length >= 3).Distinct().ToList();
        var text = document.ToLowerInvariant();
        return words.Count == 0 ? 0 : (double)words.Count(text.Contains) / words.Count;
    }

    private static JsonObject Message(string answer, out string finish)
    {
        if (!answer.StartsWith(ToolCallsPrefix, StringComparison.Ordinal))
        {
            finish = "stop";
            return new JsonObject { ["role"] = "assistant", ["content"] = answer };
        }

        finish = "tool_calls";
        var calls = JsonNode.Parse(answer[ToolCallsPrefix.Length..])!.AsArray();
        return new JsonObject
        {
            ["role"] = "assistant",
            ["content"] = null,
            ["tool_calls"] = new JsonArray([.. calls.Select((c, i) => (JsonNode)new JsonObject
            {
                ["id"] = $"call_{i + 1}",
                ["type"] = "function",
                ["function"] = new JsonObject { ["name"] = c!["name"]!.GetValue<string>(), ["arguments"] = c["arguments"]!.GetValue<string>() },
            })]),
        };
    }

    private static HttpResponseMessage Json(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class Handler(FakeOpenAIProvider provider) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            provider.RespondAsync(request, cancellationToken);
    }
}
