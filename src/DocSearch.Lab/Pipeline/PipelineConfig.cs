using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// A pipeline configuration (spec 02 §4): which editions are indexed, how they are chunked and embedded, and how the
/// question is searched. Files live in <c>evals/configs/</c>; the effective configuration (after <c>base</c> and
/// <c>--set</c>) is printed and stored with every report.
/// </summary>
public sealed record PipelineConfig
{
    public required string Name { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>Edition ids to index: <c>oz/en</c>.</summary>
    public required IReadOnlyList<string> Editions { get; init; }

    public required IndexConfig Index { get; init; }

    public required RetrievalConfig Retrieval { get; init; }

    /// <summary>True when building or searching the index calls a model: dense retrieval or <c>semantic</c> chunking.</summary>
    [JsonIgnore]
    public bool NeedsAi => Retrieval.Mode == RetrievalModes.Dense || ChunkingStrategies.NeedsEmbeddings(Index.Chunking);

    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}

public sealed record IndexConfig
{
    public required ChunkingConfig Chunking { get; init; }

    /// <summary>Header added to the embedded text (spec 04 §3): only <c>none</c> until I09.</summary>
    public string Headers { get; init; } = "none";

    /// <summary>Embedding profile (<c>AI:EmbeddingProfiles</c>); needed by the dense mode.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Embedding { get; init; }

    /// <summary>
    /// Keep only the first n dimensions of every vector (Matryoshka truncation, spec 05 §2); the index renormalizes, so
    /// cosine stays cosine. Only for profiles marked <c>Matryoshka</c>. Null: the profile's full length.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Dimensions { get; init; }

    /// <summary>Add the profile's query and document prefixes (default). False embeds the bare texts: EXP-04 measures what the prefixes do.</summary>
    public bool Prefixes { get; init; } = true;
}

/// <summary>
/// A chunking strategy and its parameters (spec 04 §2). Only the parameters of the strategy may be set; the loader fills
/// in the defaults of the strategy (<see cref="ChunkingStrategies.WithDefaults"/>), so the effective configuration shows
/// every value that shaped the chunks. Sizes are tokens of the neutral tokenizer.
/// </summary>
public sealed record ChunkingConfig
{
    /// <summary>One of <see cref="ChunkingStrategies.All"/>.</summary>
    public required string Strategy { get; init; }

    /// <summary>Window size (<c>fixed</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Size { get; init; }

    /// <summary>Tokens shared by neighboring windows (<c>fixed</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Overlap { get; init; }

    /// <summary>Size limit of a chunk (<c>sentence-pack</c>, <c>paragraph-pack</c>, <c>paragraph</c>, <c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxTokens { get; init; }

    /// <summary>Chunks below this are merged with the next (<c>paragraph</c>, <c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MinTokens { get; init; }

    /// <summary>Sentences shared by neighboring chunks (<c>sentence-pack</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? OverlapSentences { get; init; }

    /// <summary>Paragraphs shared by neighboring chunks (<c>paragraph-pack</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? OverlapParagraphs { get; init; }

    /// <summary>Sentences added on each side of a matched sentence (<c>sentence-window</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Window { get; init; }

    /// <summary>Size of the indexed children (<c>parent-child</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ChildTokens { get; init; }

    /// <summary>Size of the returned parents, paragraph packs (<c>parent-child</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ParentTokens { get; init; }

    /// <summary>Percentile of neighbor-sentence distances where a chunk ends (<c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BreakpointPercentile { get; init; }
}

/// <summary>The chunking strategies (spec 04 §2), their parameters and defaults.</summary>
public static class ChunkingStrategies
{
    public const string Fixed = "fixed";
    public const string SentencePack = "sentence-pack";
    public const string ParagraphPack = "paragraph-pack";
    public const string Paragraph = "paragraph";
    public const string SentenceWindow = "sentence-window";
    public const string ParentChild = "parent-child";
    public const string Semantic = "semantic";

    public static IReadOnlyList<string> All { get; } = [Fixed, SentencePack, ParagraphPack, Paragraph, SentenceWindow, ParentChild, Semantic];

    /// <summary>The configuration with the defaults of its strategy for every parameter that is not set.</summary>
    public static ChunkingConfig WithDefaults(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Strategy switch
        {
            Fixed => c with { Size = c.Size ?? 512, Overlap = c.Overlap ?? 0 },
            SentencePack => c with { MaxTokens = c.MaxTokens ?? 256, OverlapSentences = c.OverlapSentences ?? 0 },
            ParagraphPack => c with { MaxTokens = c.MaxTokens ?? 512, OverlapParagraphs = c.OverlapParagraphs ?? 0 },
            Paragraph => c with { MinTokens = c.MinTokens ?? 64, MaxTokens = c.MaxTokens ?? 512 },
            SentenceWindow => c with { Window = c.Window ?? 2 },
            ParentChild => c with { ChildTokens = c.ChildTokens ?? 128, ParentTokens = c.ParentTokens ?? 1024 },
            Semantic => c with { BreakpointPercentile = c.BreakpointPercentile ?? 95, MinTokens = c.MinTokens ?? 64, MaxTokens = c.MaxTokens ?? 512 },
            _ => c,
        };
    }

    /// <summary>The parameters (JSON names) of a strategy.</summary>
    public static IReadOnlyList<string> Parameters(string strategy) => strategy switch
    {
        Fixed => ["size", "overlap"],
        SentencePack => ["maxTokens", "overlapSentences"],
        ParagraphPack => ["maxTokens", "overlapParagraphs"],
        Paragraph => ["minTokens", "maxTokens"],
        SentenceWindow => ["window"],
        ParentChild => ["childTokens", "parentTokens"],
        Semantic => ["breakpointPercentile", "minTokens", "maxTokens"],
        _ => [],
    };

    /// <summary>Errors of a configuration: unknown strategy, a parameter of another strategy, values out of range.</summary>
    public static IReadOnlyList<string> Validate(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Strategy))
        {
            return [$"Unknown chunking strategy '{c.Strategy}'; strategies: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        var allowed = Parameters(c.Strategy);
        var set = new (string Name, int? Value)[]
        {
            ("size", c.Size), ("overlap", c.Overlap), ("maxTokens", c.MaxTokens), ("minTokens", c.MinTokens),
            ("overlapSentences", c.OverlapSentences), ("overlapParagraphs", c.OverlapParagraphs), ("window", c.Window),
            ("childTokens", c.ChildTokens), ("parentTokens", c.ParentTokens), ("breakpointPercentile", c.BreakpointPercentile),
        };
        foreach (var (name, _) in set.Where(p => p.Value is not null && !allowed.Contains(p.Name)))
        {
            errors.Add($"'{name}' is not a parameter of '{c.Strategy}' chunking (it has {string.Join(", ", allowed)}).");
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        var d = WithDefaults(c);
        var ok = d.Strategy switch
        {
            Fixed => d.Size >= 1 && d.Overlap >= 0 && d.Overlap < d.Size,
            SentencePack => d.MaxTokens >= 1 && d.OverlapSentences >= 0,
            ParagraphPack => d.MaxTokens >= 1 && d.OverlapParagraphs >= 0,
            Paragraph => d.MinTokens >= 0 && d.MaxTokens >= Math.Max(1, d.MinTokens!.Value),
            SentenceWindow => d.Window >= 0,
            ParentChild => d.ChildTokens >= 1 && d.ParentTokens >= d.ChildTokens,
            Semantic => d.BreakpointPercentile is >= 1 and <= 99 && d.MinTokens >= 0 && d.MaxTokens >= Math.Max(1, d.MinTokens!.Value),
            _ => false,
        };
        if (!ok)
        {
            errors.Add(d.Strategy switch
            {
                Fixed => "'fixed' chunking needs size ≥ 1 and 0 ≤ overlap < size.",
                SentencePack => "'sentence-pack' chunking needs maxTokens ≥ 1 and overlapSentences ≥ 0.",
                ParagraphPack => "'paragraph-pack' chunking needs maxTokens ≥ 1 and overlapParagraphs ≥ 0.",
                Paragraph => "'paragraph' chunking needs 0 ≤ minTokens ≤ maxTokens and maxTokens ≥ 1.",
                SentenceWindow => "'sentence-window' chunking needs window ≥ 0.",
                ParentChild => "'parent-child' chunking needs 1 ≤ childTokens ≤ parentTokens.",
                _ => "'semantic' chunking needs breakpointPercentile in 1..99 and 0 ≤ minTokens ≤ maxTokens.",
            });
        }

        return errors;
    }

    /// <summary>True when building the chunks needs embeddings (<c>semantic</c>).</summary>
    public static bool NeedsEmbeddings(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Strategy == Semantic;
    }
}

public sealed record RetrievalConfig
{
    /// <summary><c>dense</c>, <c>bm25</c>, <c>random</c> or <c>oracle</c> (see <see cref="RetrievalModes"/>).</summary>
    public required string Mode { get; init; }

    /// <summary>Chunks passed on (to the answer model, later); the metrics are computed at every k and budget anyway.</summary>
    public int K { get; init; } = 10;

    /// <summary>How many chunks a search returns; recall@B4000 of small chunks needs more than 50.</summary>
    public int Depth { get; init; } = 100;

    public Bm25Config Bm25 { get; init; } = new();

    /// <summary>Seed of the random mode.</summary>
    public int Seed { get; init; } = 1;
}

/// <summary>BM25 parameters (Lucene defaults); tuned in I07.</summary>
public sealed record Bm25Config
{
    public double K1 { get; init; } = 1.2;

    public double B { get; init; } = 0.75;
}

public static class RetrievalModes
{
    public const string Dense = "dense";
    public const string Bm25 = "bm25";
    public const string Random = "random";
    public const string Oracle = "oracle";

    public static IReadOnlyList<string> All { get; } = [Dense, Bm25, Random, Oracle];

    /// <summary>Reference points, not candidates: never the best value of a report.</summary>
    public static bool IsReference(string mode) => mode is Random or Oracle;
}
