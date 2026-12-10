using DocSearch.AI.Embeddings;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;

namespace DocSearch.Lab.Pipeline;

/// <summary>What an index build produced and cost (the cost side of a report).</summary>
public sealed record IndexStats(
    string Chunker,
    int Chunks,
    int Tokens,
    int MinTokens,
    double AverageTokens,
    int MaxTokens,
    double ChunkSeconds,
    double EmbedSeconds,
    string? EmbeddingProfile,
    string? EmbeddingModel);

public sealed record BuiltIndex(PipelineConfig Config, IReadOnlyList<Chunk> Chunks, IRetriever Retriever, IndexStats Stats)
{
    public Chunk? FindChunk(string id) => Chunks.FirstOrDefault(c => c.Id == id);
}

/// <summary>
/// Builds the in-memory index of a configuration (ADR-0002): chunk the editions, embed the chunks through the cache
/// (a warm cache makes this a SQLite read), and wrap the result in the retriever of the mode.
/// </summary>
public static class IndexBuilder
{
    /// <param name="config">The configuration.</param>
    /// <param name="corpus">The loaded corpus.</param>
    /// <param name="evidence">Evidence spans; the oracle mode needs them.</param>
    /// <param name="ai">The AI session; the dense mode needs it.</param>
    /// <param name="timeProvider">Clock for build and query timings.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    public static async Task<BuiltIndex> BuildAsync(
        PipelineConfig config, BookCorpus corpus, EvidenceSpans? evidence, LabAiSession? ai, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(corpus);

        var started = timeProvider.GetTimestamp();
        var chunker = CreateChunker(config.Index.Chunking);
        var chunks = new List<Chunk>();
        foreach (var editionId in config.Editions)
        {
            var edition = corpus.FindEdition(editionId) ?? throw new ArgumentException($"Configuration '{config.Name}': no edition '{editionId}' in the corpus.");
            chunks.AddRange(chunker.Split(edition));
        }

        var chunkSeconds = timeProvider.GetElapsedTime(started).TotalSeconds;
        var name = $"{config.Retrieval.Mode} {chunker.Name}";
        IRetriever retriever;
        double embedSeconds = 0;
        string? model = null;
        switch (config.Retrieval.Mode)
        {
            case RetrievalModes.Dense:
                if (ai is null)
                {
                    throw new InvalidOperationException("The dense mode needs an AI session.");
                }

                var embedder = ai.Providers.CreateEmbedder(config.Index.Embedding);
                model = embedder.Model;
                var embedStarted = timeProvider.GetTimestamp();
                var vectors = await embedder.EmbedDocumentsAsync([.. chunks.Select(c => c.Text)], cancellationToken).ConfigureAwait(false);
                embedSeconds = timeProvider.GetElapsedTime(embedStarted).TotalSeconds;
                retriever = new DenseRetriever($"{name} {embedder.Profile}", new DenseIndex(chunks, vectors), new EmbedderQueryEncoder(embedder), timeProvider);
                break;
            case RetrievalModes.Bm25:
                retriever = new Bm25Retriever(name, chunks, config.Retrieval.Bm25.K1, config.Retrieval.Bm25.B, timeProvider);
                break;
            case RetrievalModes.Random:
                retriever = new RandomRetriever(name, chunks, config.Retrieval.Seed);
                break;
            case RetrievalModes.Oracle:
                retriever = new OracleRetriever(name, chunks, evidence ?? throw new InvalidOperationException("The oracle mode needs the evidence of the golden set."));
                break;
            default:
                throw new ArgumentException($"Unknown retrieval mode '{config.Retrieval.Mode}'.");
        }

        var tokens = chunks.Select(c => c.Tokens).DefaultIfEmpty(0).ToList();
        var stats = new IndexStats(
            chunker.Name,
            chunks.Count,
            tokens.Sum(),
            tokens.Min(),
            Math.Round(tokens.Average(), 1),
            tokens.Max(),
            Math.Round(chunkSeconds, 3),
            Math.Round(embedSeconds, 3),
            config.Retrieval.Mode == RetrievalModes.Dense ? config.Index.Embedding : null,
            model);
        return new BuiltIndex(config, chunks, retriever, stats);
    }

    public static IChunker CreateChunker(ChunkingConfig chunking)
    {
        ArgumentNullException.ThrowIfNull(chunking);
        return chunking.Strategy switch
        {
            "fixed" => new FixedTokenChunker(chunking.Size, chunking.Overlap, O200kTokenCounter.Instance),
            _ => throw new ArgumentException($"Chunking strategy '{chunking.Strategy}' is not implemented."),
        };
    }

    private sealed class EmbedderQueryEncoder(TextEmbedder embedder) : IQueryEncoder
    {
        public Task<ReadOnlyMemory<float>> EncodeQueryAsync(string query, CancellationToken cancellationToken) =>
            embedder.EmbedQueryAsync(query, cancellationToken);
    }
}
