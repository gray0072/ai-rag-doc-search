using DocSearch.AI.Providers;
using Microsoft.Extensions.AI;

namespace DocSearch.AI.Embeddings;

/// <summary>
/// The embedder of one profile: adds the model's query or document prefix and returns vectors. Asymmetric models
/// (EmbeddingGemma, nomic, Qwen3-Embedding, e5) are trained with different prefixes for queries and documents; using
/// the wrong one, or none, costs recall silently, so the prefix is part of the profile, not of the caller.
/// </summary>
public sealed class TextEmbedder(string profile, EmbeddingProfileOptions options, IEmbeddingGenerator<string, Embedding<float>> generator, bool prefixes = true)
{
    public string Profile { get; } = profile;

    public string Model => options.Model;

    public int Dimensions => options.Dimensions;

    public EmbeddingProfileOptions Options => options;

    /// <summary>Whether the profile's query and document prefixes are added (false only to measure what they do, EXP-04).</summary>
    public bool Prefixes { get; } = prefixes;

    /// <summary>The same model without the profile's prefixes: texts are embedded as they are.</summary>
    public TextEmbedder WithoutPrefixes() => new(Profile, options, generator, prefixes: false);

    /// <summary>The text a query is embedded as.</summary>
    public string FormatQuery(string query) => Prefixes ? options.FormatQuery(query) : query;

    /// <summary>The text a document is embedded as.</summary>
    public string FormatDocument(string document) => Prefixes ? options.FormatDocument(document) : document;

    public async Task<ReadOnlyMemory<float>> EmbedQueryAsync(string query, CancellationToken cancellationToken)
    {
        var embeddings = await generator.GenerateAsync([FormatQuery(query)], cancellationToken: cancellationToken).ConfigureAwait(false);
        return embeddings[0].Vector;
    }

    public async Task<IReadOnlyList<ReadOnlyMemory<float>>> EmbedDocumentsAsync(IReadOnlyList<string> documents, CancellationToken cancellationToken)
    {
        if (documents.Count == 0)
        {
            return [];
        }

        var embeddings = await generator.GenerateAsync(documents.Select(FormatDocument), cancellationToken: cancellationToken).ConfigureAwait(false);
        return [.. embeddings.Select(e => e.Vector)];
    }
}
