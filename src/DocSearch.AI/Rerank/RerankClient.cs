using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Caching;
using DocSearch.AI.Providers;
using DocSearch.AI.Usage;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Rerank;

/// <summary>
/// A cross-encoder over an HTTP rerank endpoint (spec 05 §5): llama.cpp <c>llama-server --reranking</c>
/// (<c>/v1/rerank</c>) or OpenRouter's <c>/rerank</c> (Cohere, Qwen3-Reranker). Both take
/// <c>{model, query, documents, top_n}</c> and return <c>results[{index, relevance_score}]</c> and a usage object
/// (llama.cpp: <c>prompt_tokens</c>; OpenRouter: <c>total_tokens</c> and <c>cost</c>).
/// <para>
/// A cross-encoder scores each (query, document) pair on its own, so scores are cached per pair (kind
/// <c>rerank</c>; the key hashes endpoint, model, query and document): reranking the same candidates in another order,
/// or a subset of them at a smaller depth, costs nothing. Scores of different models are not comparable (logits vs
/// probabilities); only their order matters.
/// </para>
/// </summary>
public sealed partial class RerankClient
{
    private readonly HttpClient _http;
    private readonly ProviderOptions _provider;
    private readonly RerankProfileOptions _options;
    private readonly SqliteAiCache _cache;
    private readonly AiUsageLedger _ledger;
    private readonly ModelPricing? _pricing;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger _logger;
    private readonly bool _readCache;
    private readonly string _endpoint;

    internal RerankClient(
        string profile,
        RerankProfileOptions options,
        ProviderOptions provider,
        HttpClient http,
        SqliteAiCache cache,
        AiUsageLedger ledger,
        ModelPricing? pricing,
        TimeProvider timeProvider,
        ILogger logger,
        bool readCache)
    {
        Profile = profile;
        _options = options;
        _provider = provider;
        _http = http;
        _cache = cache;
        _ledger = ledger;
        _pricing = pricing;
        _timeProvider = timeProvider;
        _logger = logger;
        _readCache = readCache;
        _endpoint = provider.Endpoint.TrimEnd('/');
    }

    public string Profile { get; }

    public string Model => _options.Model;

    /// <summary>One score per document, in the order of <paramref name="documents"/>; higher is more relevant.</summary>
    public async Task<IReadOnlyList<double>> ScoreAsync(string query, IReadOnlyList<string> documents, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(documents);
        var keys = documents.Select(d => Key(_endpoint, Model, query, d)).ToArray();
        var scores = new Dictionary<string, double>(StringComparer.Ordinal);
        if (_readCache)
        {
            foreach (var (key, bytes) in await _cache.GetManyAsync(AiCacheKinds.Rerank, keys, cancellationToken).ConfigureAwait(false))
            {
                scores[key] = BitConverter.ToDouble(bytes);
            }
        }

        var hits = keys.Count(scores.ContainsKey);
        var misses = keys.Select((key, i) => (Key: key, Text: documents[i])).Where(m => !scores.ContainsKey(m.Key)).DistinctBy(m => m.Key).ToList();
        var requests = 0;
        long tokens = 0;
        decimal? cost = null;
        var started = _timeProvider.GetTimestamp();
        foreach (var batch in misses.Chunk(Math.Max(1, _options.BatchSize)))
        {
            var (batchScores, batchTokens, batchCost) = await PostAsync(query, [.. batch.Select(b => b.Text)], cancellationToken).ConfigureAwait(false);
            requests++;
            tokens += batchTokens;
            cost = batchCost is { } c ? (cost ?? 0) + c : _pricing is null ? cost : (cost ?? 0) + _pricing.Estimate(batchTokens, 0);
            var entries = new List<KeyValuePair<string, byte[]>>(batch.Length);
            for (var i = 0; i < batch.Length; i++)
            {
                scores[batch[i].Key] = batchScores[i];
                entries.Add(new(batch[i].Key, BitConverter.GetBytes(batchScores[i])));
            }

            await _cache.SetManyAsync(AiCacheKinds.Rerank, Model, entries, cancellationToken).ConfigureAwait(false);
        }

        var elapsed = requests == 0 ? TimeSpan.Zero : _timeProvider.GetElapsedTime(started);
        _ledger.Record(new AiUsageEntry(Profile, Model, AiOperation.Rerank, requests, documents.Count, hits, tokens, 0, cost, elapsed));
        LogCall(_logger, Profile, documents.Count, hits, requests, tokens, elapsed.TotalMilliseconds);
        return [.. keys.Select(k => scores[k])];
    }

    private async Task<(double[] Scores, long Tokens, decimal? Cost)> PostAsync(string query, IReadOnlyList<string> documents, CancellationToken cancellationToken)
    {
        var body = new JsonObject
        {
            ["model"] = Model,
            ["query"] = query,
            ["documents"] = new JsonArray([.. documents.Select(d => (JsonNode)JsonValue.Create(d))]),
            ["top_n"] = documents.Count,
        };
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(_endpoint + _options.RerankPath))
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
        if (!string.IsNullOrWhiteSpace(_provider.ApiKey))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _provider.ApiKey);
        }

        using var response = await _http.SendAsync(request, cancellationToken).ConfigureAwait(false);
        var text = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"POST {request.RequestUri} returned {(int)response.StatusCode}: {(text.Length <= 300 ? text : text[..300] + "…")}", null, response.StatusCode);
        }

        return Parse(text, documents.Count);
    }

    /// <summary>Scores in input order, tokens and the provider's cost (if it reports one).</summary>
    internal static (double[] Scores, long Tokens, decimal? Cost) Parse(string json, int count)
    {
        var root = JsonNode.Parse(json) ?? throw new InvalidDataException("The rerank response is empty.");
        var results = root["results"] as JsonArray ?? throw new InvalidDataException("The rerank response has no 'results'.");
        var scores = new double?[count];
        foreach (var result in results)
        {
            var index = result?["index"]?.GetValue<int>() ?? -1;
            if (index < 0 || index >= count || result?["relevance_score"] is not JsonValue score)
            {
                throw new InvalidDataException($"The rerank response has an invalid result: {result?.ToJsonString()}.");
            }

            scores[index] = score.GetValue<double>();
        }

        if (scores.Any(s => s is null))
        {
            throw new InvalidDataException($"The rerank response scored {scores.Count(s => s is not null)} of {count} documents.");
        }

        var usage = root["usage"];
        var tokens = (usage?["prompt_tokens"] ?? usage?["total_tokens"]) is JsonValue t ? t.GetValue<long>() : 0;
        decimal? cost = usage?["cost"] is JsonValue c && c.GetValueKind() == JsonValueKind.Number ? c.GetValue<decimal>() : null;
        return ([.. scores.Select(s => s!.Value)], tokens, cost);
    }

    internal static string Key(string endpoint, string model, string query, string document)
    {
        var identity = $"{endpoint}\n{model}\n{query.Length}\n{query}\n";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity + document)));
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "rerank {Profile}: {Count} documents, cache hits {Hits}, {Requests} requests, {Tokens} tokens, {ElapsedMs:0} ms")]
    private static partial void LogCall(ILogger logger, string profile, int count, int hits, int requests, long tokens, double elapsedMs);
}
