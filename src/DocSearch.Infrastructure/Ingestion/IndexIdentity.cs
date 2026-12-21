using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using DocSearch.AI.Providers;
using DocSearch.Core.Chunking;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Pipeline;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>
/// What the rows of one configuration are stored under (spec 09 §2): the <see cref="Chunking"/> name of
/// <c>chunks.chunking</c> and the embedding <see cref="Model"/> and <see cref="Dimensions"/> of
/// <c>chunk_embeddings</c>. The import writes these values; the search filters by them, so several chunkings and models
/// can live side by side. Built from the configuration and the <c>AI</c> options only: no provider is called and no
/// key is needed.
/// </summary>
public sealed class IndexIdentity
{
    private readonly EmbeddingProfileOptions _profile;

    private IndexIdentity(string chunking, string embeddingProfile, EmbeddingProfileOptions profile, int dimensions, bool prefixes)
    {
        Chunking = chunking;
        EmbeddingProfile = embeddingProfile;
        _profile = profile;
        Dimensions = dimensions;
        Prefixes = prefixes;
    }

    /// <summary>The chunker's name, with the enrichment label when the configuration has one: <c>paragraph-pack-256-o1</c>.</summary>
    public string Chunking { get; }

    /// <summary>The embedding profile of the configuration: <c>gemini-embedding</c>.</summary>
    public string EmbeddingProfile { get; }

    /// <summary>The provider's model id: <c>google/gemini-embedding-001</c>.</summary>
    public string Model => _profile.Model;

    /// <summary>Dimensions of the stored vectors (<c>index.dimensions</c> when the configuration truncates them).</summary>
    public int Dimensions { get; }

    /// <summary>Whether the profile's document prefix is added (<c>index.prefixes</c>).</summary>
    public bool Prefixes { get; }

    /// <exception cref="ArgumentException">The configuration has no embedding profile, or it is not in the <c>AI</c> options.</exception>
    public static IndexIdentity For(PipelineConfig config, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ai);
        var profileName = config.Index.Embedding
            ?? throw new ArgumentException($"Configuration '{config.Name}' has no index.embedding; the service stores vectors.");
        profileName = AiOptions.CanonicalName(ai.EmbeddingProfiles, profileName);
        var profile = ai.GetEmbeddingProfile(profileName);

        var chunking = ChunkerName(config.Index.Chunking);
        if (PipelineFactory.Enrichment(config) is { } enrichment)
        {
            chunking += " + " + enrichment;
        }

        return new IndexIdentity(chunking, profileName, profile, config.Index.Dimensions ?? profile.Dimensions, config.Index.Prefixes);
    }

    /// <summary>The service's identity: from its configuration file and its <c>AI</c> options.</summary>
    public static IndexIdentity For(ServicePipeline pipeline, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        return For(pipeline.Config, ai);
    }

    /// <summary>The text a chunk's index text is embedded as (the document prefix, if any): what the embedding cache key names.</summary>
    public string FormatDocument(string indexText) => Prefixes ? _profile.FormatDocument(indexText) : indexText;

    /// <summary>SHA-256 of a text as lower-case hex (64 characters): the content hashes of spec 09 §2.</summary>
    public static string Hash(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }

    /// <summary>
    /// The chunker's name without building it: <c>semantic</c> needs sentence vectors to split, not to be named, so its
    /// vector lookup is never called here.
    /// </summary>
    private static string ChunkerName(ChunkingConfig chunking)
    {
        var c = ChunkingStrategies.WithDefaults(chunking);
        return c.Strategy == ChunkingStrategies.Semantic
            ? new SemanticChunker(
                c.BreakpointPercentile!.Value, c.MinTokens!.Value, c.MaxTokens!.Value, O200kTokenCounter.Instance,
                _ => throw new InvalidOperationException("Not used to name the chunker.")).Name
            : PipelineFactory.CreateChunker(c).Name;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Chunking} / {Model} {Dimensions}d{(Prefixes ? "" : " no-prefixes")}");
}
