using System.Text.Json;
using System.Text.Json.Nodes;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// Loads a configuration file (spec 02 §4). A file may name a <c>base</c> file (relative to itself); its values are
/// merged over the base, objects key by key, other values replaced; an object with another <c>strategy</c> (chunking),
/// <c>method</c> (fusion, rerank, answer) or <c>filter</c> (books) replaces the base object. Then each <c>--set path=value</c> override is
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
        if (errors.Count > 0)
        {
            throw new InvalidDataException($"{path}: " + string.Join(" ", errors));
        }

        var retrieval = config.Retrieval with
        {
            Fusion = config.Retrieval.Mode == RetrievalModes.Hybrid ? config.Retrieval.Fusion ?? new FusionConfig() : null,
            Query = config.Retrieval.Query is { Method: not QueryMethods.None } query ? QueryMethods.WithDefaults(query) : null,
            Books = config.Retrieval.Books is { Filter: not BookFilters.None } books ? BookFilters.WithDefaults(books) : null,
            Rerank = config.Retrieval.Rerank is { Method: not RerankMethods.None } rerank ? RerankMethods.WithDefaults(rerank) : null,
        };
        return config with
        {
            Index = config.Index with { Chunking = ChunkingStrategies.WithDefaults(config.Index.Chunking) },
            Retrieval = retrieval,
            Answer = config.Answer is { } answer ? AnswerMethods.WithDefaults(answer) : null,
        };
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

        if (!Core.Chunking.ChunkHeaders.All.Contains(config.Index.Headers))
        {
            errors.Add($"Unknown headers '{config.Index.Headers}'; headers: {string.Join(", ", Core.Chunking.ChunkHeaders.All)}.");
        }

        if (config.Index.Context is { } context)
        {
            if (string.IsNullOrWhiteSpace(context.Profile))
            {
                errors.Add("'index.context' needs 'profile' (a chat profile).");
            }

            if (context.Parallel < 1 || context.MaxTokens < 16)
            {
                errors.Add("'index.context' needs parallel ≥ 1 and maxTokens ≥ 16.");
            }
        }

        if (config.Retrieval.Query is { } query)
        {
            errors.AddRange(QueryMethods.Validate(query));
        }

        if (!RetrievalModes.All.Contains(config.Retrieval.Mode))
        {
            errors.Add($"Unknown retrieval mode '{config.Retrieval.Mode}'; modes: {string.Join(", ", RetrievalModes.All)}.");
        }

        if (RetrievalModes.UsesEmbeddings(config.Retrieval.Mode) && string.IsNullOrWhiteSpace(config.Index.Embedding))
        {
            errors.Add($"The {config.Retrieval.Mode} mode needs 'index.embedding' (an embedding profile).");
        }

        if (config.Retrieval.Fusion is { } fusion)
        {
            if (config.Retrieval.Mode != RetrievalModes.Hybrid)
            {
                errors.Add("'retrieval.fusion' belongs to the hybrid mode.");
            }

            if (fusion.Method is not ("rrf" or "weighted") || fusion.K < 0 || fusion.DenseWeight is < 0 or > 1 || fusion.Candidates < 1)
            {
                errors.Add("Fusion needs method 'rrf' or 'weighted', k ≥ 0, 0 ≤ denseWeight ≤ 1 and candidates ≥ 1.");
            }
        }

        if (config.Retrieval.Books is { } books)
        {
            errors.AddRange(BookFilters.Validate(books));
        }

        if (config.Retrieval.EditionLanguages is { } languages && !Core.Retrieval.EditionLanguages.All.Contains(languages))
        {
            errors.Add($"Unknown 'retrieval.editionLanguages' '{languages}'; values: {string.Join(", ", Core.Retrieval.EditionLanguages.All)}.");
        }

        if (config.Retrieval.Rerank is { } rerank)
        {
            errors.AddRange(RerankMethods.Validate(rerank));
        }

        if (config.Answer is { } answer)
        {
            errors.AddRange(AnswerMethods.Validate(answer));
            if (answer.Scope is { } scope && Core.Answering.LongContextScopes.UsesRouter(scope) && config.Retrieval.Books?.Filter != BookFilters.Router)
            {
                errors.Add($"The long-context scope '{scope}' needs a book router: 'retrieval.books' with filter 'router'.");
            }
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

    /// <summary>Keys that select a kind of object: a chunking <c>strategy</c>, a fusion or rerank <c>method</c>, a book <c>filter</c>.</summary>
    private static readonly string[] KindKeys = ["strategy", "method", "filter"];

    /// <summary>
    /// An object of another kind (another chunking strategy, rerank method, book filter) replaces the base object instead
    /// of being merged into it: the parameters of one kind mean nothing to another (spec 02 §4).
    /// </summary>
    private static bool ChangesStrategy(JsonObject existing, JsonObject child) =>
        KindKeys.Any(key =>
            child[key] is JsonValue kind && existing[key] is JsonValue old
            && kind.GetValueKind() == JsonValueKind.String && old.GetValueKind() == JsonValueKind.String
            && kind.GetValue<string>() != old.GetValue<string>());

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
