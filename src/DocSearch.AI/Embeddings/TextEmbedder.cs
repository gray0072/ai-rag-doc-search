using DocSearch.AI.Providers;
using Microsoft.Extensions.AI;

namespace DocSearch.AI.Embeddings;

/// <summary>
/// The embedder of one profile: adds the model's query or document prefix and returns vectors. Asymmetric models
/// (EmbeddingGemma, nomic, Qwen3-Embedding, e5) are trained with different prefixes for queries and documents; using
/// the wrong one, or none, costs recall silently, so the prefix is part of the profile, not of the caller.
/// </summary>
public sealed class TextEmbedder(string profile, EmbeddingProfileOptions options, IEmbeddingGenerator<string, Embedding<float>> generator)
{
    public string Profile { get; } = profile;

    public string Model => options.Model;

    public int Dimensions => options.Dimensions;

    public EmbeddingProfileOptions Options => options;

    public async Task<ReadOnlyMemory<float>> EmbedQueryAsync(string query, CancellationToken cancellationToken)
    {
        var embeddings = await generator.GenerateAsync([options.FormatQuery(query)], cancellationToken: cancellationToken).ConfigureAwait(false);
        return embeddings[0].Vector;
    }

    public async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedDocumentsAsync(IReadOnlyList<string> documents, CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
        {
            return [];
        }

        var embeddings = await generator.GenerateAsync(documents.Select(options.FormatDocument), cancellationToken: cancellationToken).ConfigureAwait(false);
        return [.. embeddings.Select(e => e.Vector)];
    }
}
