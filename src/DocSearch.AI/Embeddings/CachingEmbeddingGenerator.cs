using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using DocSearch.AI.Caching;
using DocSearch.AI.Telemetry;
using DocSearch.AI.Usage;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;

namespace DocSearch.AI.Embeddings;

/// <summary>
/// Embedding cache and batching in front of the provider (spec 02 §6). The texts that come in already carry the model's
/// prefix (<see cref="TextEmbedder"/> adds it), so the key — SHA-256 over the model identity and the full input — covers
/// model, prefix and text: the same chunk embedded as a query and as a document gets two entries, as it should.
/// <para>
/// The model identity is endpoint + model id + dimensions: the same model id on another server may be another
/// quantization with other vectors, and vectors of different lengths must never mix.
/// </para>
/// Misses are de-duplicated and sent in batches of <c>batchSize</c>; every batch is stored as soon as it returns, so
/// an index build that fails half-way keeps what it paid for.
/// <para>
/// With <c>readCache</c> false every text goes to the model and the results replace the cached ones: a cold build,
/// for measuring build time and latency (<c>lab index bench</c>) without deleting the cache.
/// </para>
/// <para>
/// Each call is a span <c>cache embeddings</c> (I19) with the hits and misses; the GenAI spans of the provider batches
/// are its children.
/// </para>
/// </summary>
internal sealed partial class CachingEmbeddingGenerator(
    IEmbeddingGenerator<string, Embedding<float>> innerGenerator,
    SqliteAiCache cache,
    string profile,
    string endpoint,
    string model,
    int dimensions,
    int batchSize,
    AiUsageLedger ledger,
    ILogger logger,
    bool readCache = true) : DelegatingEmbeddingGenerator<string, Embedding<float>>(innerGenerator)
{
    public override async Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(
        IEnumerable<string> values, EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        using var activity = AiTelemetry.Source.StartActivity("cache embeddings");
        activity?.SetTag(AiTelemetry.ProfileTag, profile);
        activity?.SetTag("gen_ai.request.model", model);

        var texts = values as IReadOnlyList<string> ?? [.. values];
        var requested = options?.Dimensions ?? dimensions;
        var keys = texts.Select(t => Key(endpoint, model, requested, t)).ToArray();

        var cached = readCache
            ? await cache.GetManyAsync(AiCacheKinds.Embedding, keys, cancellationToken).ConfigureAwait(false)
            : new Dictionary<string, byte[]>();
        var vectors = new Dictionary<string, float[]>(StringComparer.Ordinal);
        foreach (var (key, bytes) in cached)
        {
            vectors[key] = MemoryMarshal.Cast<byte, float>(bytes).ToArray();
        }

        // One request per distinct missing text, in input order.
        var misses = keys.Select((key, i) => (Key: key, Text: texts[i]))
            .Where(m => !vectors.ContainsKey(m.Key))
            .DistinctBy(m => m.Key)
            .ToList();
        activity?.SetTag(AiTelemetry.CacheHitsTag, texts.Count - misses.Count);
        activity?.SetTag(AiTelemetry.CacheMissesTag, misses.Count);

        var usage = new UsageDetails { InputTokenCount = 0 };
        foreach (var batch in misses.Chunk(batchSize))
        {
            var generated = await base.GenerateAsync(batch.Select(m => m.Text), options, cancellationToken).ConfigureAwait(false);
            if (generated.Count != batch.Length)
            {
                throw new InvalidOperationException($"Embedding model {model} returned {generated.Count} vectors for {batch.Length} texts.");
            }

            var entries = new List<KeyValuePair<string, byte[]>>(batch.Length);
            for (var i = 0; i < batch.Length; i++)
            {
                var vector = generated[i].Vector.ToArray();
                if (vector.Length != requested)
                {
                    throw new InvalidOperationException(
                        $"Embedding model {model} returned {vector.Length} dimensions; profile '{profile}' expects {requested} "
                        + $"(AI:EmbeddingProfiles:{profile}:Dimensions).");
                }

                vectors[batch[i].Key] = vector;
                entries.Add(new(batch[i].Key, MemoryMarshal.AsBytes(vector.AsSpan()).ToArray()));
            }

            await cache.SetManyAsync(AiCacheKinds.Embedding, model, entries, cancellationToken).ConfigureAwait(false);
            if (generated.Usage is { } batchUsage)
            {
                usage.Add(batchUsage);
            }
        }

        var hits = texts.Count - misses.Count;
        if (hits > 0)
        {
            ledger.Record(new AiUsageEntry(profile, model, AiOperation.Embedding, 0, hits, hits, 0, 0, null, TimeSpan.Zero));
        }

        LogCache(logger, profile, texts.Count, hits, misses.Count);

        var result = new GeneratedEmbeddings<Embedding<float>>(
            keys.Select(k => new Embedding<float>(vectors[k]) { ModelId = model }))
        {
            Usage = usage,
        };
        return result;
    }

    /// <summary>The cache key of one input (prefix included) for a model on an endpoint.</summary>
    internal static string Key(string endpoint, string model, int dimensions, string input)
    {
        var identity = string.Create(CultureInfo.InvariantCulture, $"{endpoint}\n{model}\n{dimensions}\n");
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(identity + input)));
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "embed {Profile}: {Count} texts, cache hits {Hits}, misses {Misses}")]
    private static partial void LogCache(ILogger logger, string profile, int count, int hits, int misses);
}
