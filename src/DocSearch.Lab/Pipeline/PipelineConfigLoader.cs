using System.Text.Json;
using System.Text.Json.Nodes;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// Loads a configuration file (spec 02 §4). A file may name a <c>base</c> file (relative to itself); its values are
/// merged over the base, objects key by key, other values replaced; an object with another <c>strategy</c> (chunking)
/// replaces the base object. Then each <c>--set path=value</c> override is
/// applied (<c>retrieval.k=8</c>, <c>index.chunking.size=256</c>; the value is JSON if it parses, else a string), and
/// the name gets the overrides appended so two runs never share a name. Unknown keys are errors, so a typo cannot
/// silently fall back to a default.
/// </summary>
public static class PipelineConfigLoader
{
    private const string BaseKey = "base";

    /// <exception cref="InvalidDataException">The file, a base file or an override is invalid; the message says where.</exception>
    public static PipelineConfig Load(string path, IReadOnlyList<string>? overrides = null)
    {
        ArgumentNullException.ThrowIfNull(path);
        var root = LoadMerged(Path.GetFullPath(path), []);
        var applied = overrides ?? [];
        foreach (var assignment in applied)
        {
            Apply(root, assignment);
        }

        PipelineConfig config;
        try
        {
            config = root.Deserialize<PipelineConfig>(PipelineConfig.JsonOptions) ?? throw new JsonException("The configuration is null.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }

        if (applied.Count > 0 && !applied.Any(a => a.StartsWith("name=", StringComparison.Ordinal)))
        {
            config = config with { Name = $"{config.Name} [{string.Join(", ", applied)}]" };
        }

        var errors = Validate(config);
        return errors.Count == 0
            ? config with { Index = config.Index with { Chunking = ChunkingStrategies.WithDefaults(config.Index.Chunking) } }
            : throw new InvalidDataException($"{path}: " + string.Join(" ", errors));
    }

    /// <summary>The effective configuration as JSON, defaults included: what a report stores.</summary>
    public static string ToJson(PipelineConfig config) => JsonSerializer.Serialize(config, PipelineConfig.JsonOptions);

    public static IReadOnlyList<string> Validate(PipelineConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var errors = new List<string>();
        if (config.Editions.Count == 0)
        {
            errors.Add("'editions' is empty.");
        }

        errors.AddRange(ChunkingStrategies.Validate(config.Index.Chunking));
        if (ChunkingStrategies.NeedsEmbeddings(config.Index.Chunking) && string.IsNullOrWhiteSpace(config.Index.Embedding))
        {
            errors.Add($"'{config.Index.Chunking.Strategy}' chunking needs 'index.embedding' (it embeds every sentence).");
        }

        if (config.Index.Headers != "none")
        {
            errors.Add($"Headers '{config.Index.Headers}' are not implemented (only 'none' until I09).");
        }

        if (!RetrievalModes.All.Contains(config.Retrieval.Mode))
        {
            errors.Add($"Unknown retrieval mode '{config.Retrieval.Mode}'; modes: {string.Join(", ", RetrievalModes.All)}.");
        }

        if (config.Retrieval.Mode == RetrievalModes.Dense && string.IsNullOrWhiteSpace(config.Index.Embedding))
        {
            errors.Add("The dense mode needs 'index.embedding' (an embedding profile).");
        }

        if (config.Index.Dimensions is { } dimensions && (dimensions < 1 || string.IsNullOrWhiteSpace(config.Index.Embedding)))
        {
            errors.Add("'index.dimensions' needs an embedding profile and a value ≥ 1.");
        }

        if (config.Retrieval.K < 1 || config.Retrieval.Depth < config.Retrieval.K)
        {
            errors.Add("Retrieval needs k ≥ 1 and depth ≥ k.");
        }

        return errors;
    }

    private static JsonObject LoadMerged(string path, HashSet<string> visiting)
    {
        if (!visiting.Add(path))
        {
            throw new InvalidDataException($"{path}: 'base' files form a cycle.");
        }

        JsonObject node;
        try
        {
            node = JsonNode.Parse(File.ReadAllText(path), documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject
                ?? throw new InvalidDataException($"{path}: the file is not a JSON object.");
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException($"{path}: {ex.Message}", ex);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            throw new InvalidDataException($"Configuration file '{path}' not found.", ex);
        }

        if (node[BaseKey] is not { } baseNode)
        {
            return node;
        }

        if (baseNode.GetValueKind() != JsonValueKind.String)
        {
            throw new InvalidDataException($"{path}: 'base' must be a relative file path.");
        }

        var basePath = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(path)!, baseNode.GetValue<string>()));
        var merged = LoadMerged(basePath, visiting);
        node.Remove(BaseKey);
        Merge(merged, node);
        return merged;
    }

    private static void Merge(JsonObject target, JsonObject source)
    {
        foreach (var (key, value) in source.ToList())
        {
            if (value is JsonObject child && target[key] is JsonObject existing && !ChangesStrategy(existing, child))
            {
                Merge(existing, child);
            }
            else
            {
                target[key] = value?.DeepClone();
            }
        }
    }

    /// <summary>
    /// A chunking object with another strategy replaces the base object instead of being merged into it: the parameters
    /// of one strategy mean nothing to another (spec 02 §4).
    /// </summary>
    private static bool ChangesStrategy(JsonObject existing, JsonObject child) =>
        child["strategy"] is JsonValue strategy && existing["strategy"] is JsonValue old
        && strategy.GetValueKind() == JsonValueKind.String && old.GetValueKind() == JsonValueKind.String
        && strategy.GetValue<string>() != old.GetValue<string>();

    private static void Apply(JsonObject root, string assignment)
    {
        var equals = assignment.IndexOf('=', StringComparison.Ordinal);
        if (equals <= 0)
        {
            throw new InvalidDataException($"Override '{assignment}' is not 'path=value' (retrieval.k=8).");
        }

        var path = assignment[..equals].Split('.');
        var raw = assignment[(equals + 1)..];
        JsonNode? value;
        try
        {
            value = JsonNode.Parse(raw);
        }
        catch (JsonException)
        {
            value = JsonValue.Create(raw);
        }

        var target = root;
        foreach (var segment in path[..^1])
        {
            if (target[segment] is not JsonObject next)
            {
                next = [];
                target[segment] = next;
            }

            target = next;
        }

        target[path[^1]] = value;
    }
}
