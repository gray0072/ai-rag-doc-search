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
}

public sealed record ChunkingConfig
{
    /// <summary>Spec 04 §2: only <c>fixed</c> until I05.</summary>
    public required string Strategy { get; init; }

    /// <summary>Window size in tokens of the neutral tokenizer (<c>fixed</c>).</summary>
    public int Size { get; init; } = 512;

    /// <summary>Tokens shared by neighboring windows (<c>fixed</c>).</summary>
    public int Overlap { get; init; }
}

public sealed record RetrievalConfig
{
    /// <summary><c>dense</c>, <c>bm25</c>, <c>random</c> or <c>oracle</c> (see <see cref="RetrievalModes"/>).</summary>
    public required string Mode { get; init; }

    /// <summary>Chunks passed on (to the answer model, later); the metrics are computed at every k and budget anyway.</summary>
    public int K { get; init; } = 10;

    /// <summary>How many chunks a search returns; recall@B of small chunks needs more than 20.</summary>
    public int Depth { get; init; } = 50;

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
