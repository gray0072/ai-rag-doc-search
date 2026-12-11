using DocSearch.AI.Embeddings;
using DocSearch.Core.Retrieval;
using DocSearch.Lab.Ai;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// The embedding side of a configuration (spec 05 §2): the embedder of <c>index.embedding</c>, with or without the
/// profile's prefixes (<c>index.prefixes</c>), and Matryoshka truncation to <c>index.dimensions</c>. Truncation keeps
/// the first n values of each vector; <see cref="DenseIndex"/> renormalizes documents and queries, so the score is the
/// cosine of the truncated vectors. The cache holds the full vectors: every truncation of a model shares them.
/// </summary>
public sealed class IndexEmbedder : IQueryEncoder
{
    private readonly TextEmbedder _queries;

    private IndexEmbedder(TextEmbedder embedder, TextEmbedder queries, int dimensions)
    {
        Embedder = embedder;
        _queries = queries;
        Dimensions = dimensions;
    }

    public TextEmbedder Embedder { get; }

    /// <summary>Dimensions the index keeps.</summary>
    public int Dimensions { get; }

    public bool Truncated => Dimensions < Embedder.Dimensions;

    /// <summary>Profile with the variant: <c>qwen3-emb-4b 256d no-prefixes</c>.</summary>
    public string Label =>
        Embedder.Profile + (Truncated ? $" {Dimensions}d" : "") + (Embedder.Prefixes ? "" : " no-prefixes");

    /// <param name="config">The configuration.</param>
    /// <param name="ai">The AI session.</param>
    /// <param name="readCache">False embeds the documents again (a cold build).</param>
    /// <param name="readQueryCache">False embeds every query again (cold query latency); documents still come from the cache.</param>
    /// <exception cref="ArgumentException">The configuration asks for a truncation the profile does not allow.</exception>
    public static IndexEmbedder Create(PipelineConfig config, LabAiSession ai, bool readCache = true, bool readQueryCache = true)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ai);
        var embedder = ai.Providers.CreateEmbedder(config.Index.Embedding, readCache);
        var queries = readQueryCache == readCache ? embedder : ai.Providers.CreateEmbedder(config.Index.Embedding, readQueryCache);
        if (!config.Index.Prefixes)
        {
            embedder = embedder.WithoutPrefixes();
            queries = queries.WithoutPrefixes();
        }

        var dimensions = config.Index.Dimensions ?? embedder.Dimensions;
        if (dimensions != embedder.Dimensions)
        {
            if (!embedder.Options.Matryoshka)
            {
                throw new ArgumentException(
                    $"Configuration '{config.Name}': profile '{embedder.Profile}' is not a Matryoshka model (AI:EmbeddingProfiles:{embedder.Profile}:Matryoshka); "
                    + "its vectors cannot be truncated.");
            }

            if (dimensions > embedder.Dimensions)
            {
                throw new ArgumentException(
                    $"Configuration '{config.Name}': index.dimensions {dimensions} is more than the {embedder.Dimensions} of profile '{embedder.Profile}'.");
            }
        }

        return new IndexEmbedder(embedder, queries, dimensions);
    }

    public async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedDocumentsAsync(IReadOnlyList<string> documents, CancellationToken cancellationToken)
    {
        var vectors = await Embedder.EmbedDocumentsAsync(documents, cancellationToken).ConfigureAwait(false);
        return Truncated ? [.. vectors.Select(Truncate)] : vectors;
    }

    public async Task<ReadOnlyMemory<float>> EncodeQueryAsync(string query, CancellationToken cancellationToken)
    {
        var vector = await _queries.EmbedQueryAsync(query, cancellationToken).ConfigureAwait(false);
        return Truncated ? Truncate(vector) : vector;
    }

    private ReadOnlyMemory<float> Truncate(ReadOnlyMemory<float> vector) => vector[..Dimensions];
}
