using DocSearch.AI.Providers;
using DocSearch.Pipeline;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Hosting;

/// <summary>The <c>Pipeline</c> section (spec 09 §5).</summary>
public sealed class PipelineOptions
{
    public const string SectionName = "Pipeline";

    /// <summary>The pipeline configuration file (the lab's format); a relative path is resolved against the repository root.</summary>
    public string ConfigFile { get; set; } = "evals/configs/recommended.json";
}

/// <summary>The <c>Corpus</c> section (spec 09 §5).</summary>
public sealed class CorpusOptions
{
    public const string SectionName = "Corpus";

    /// <summary>The books folder; a relative path is resolved against the repository root.</summary>
    public string BooksPath { get; set; } = "data/books";

    /// <summary>The absolute books folder.</summary>
    public string ResolveBooksPath() => RepositoryPaths.Resolve(BooksPath);
}

/// <summary>
/// The pipeline configuration the service runs (ADR-0008: a file the harness has measured), loaded and checked once
/// at startup. <see cref="ConfigFile"/> is the configured path (what responses and reports name), <see cref="FullPath"/>
/// the file that was read.
/// </summary>
public sealed record ServicePipeline(PipelineConfig Config, string ConfigFile, string FullPath)
{
    /// <summary>Loads and validates the file with the lab's loader, then the service's own rules (<see cref="Check"/>).</summary>
    /// <exception cref="InvalidDataException">The file is invalid or the service cannot run it; the message says why.</exception>
    public static ServicePipeline Load(PipelineOptions options, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(options);
        string path;
        PipelineConfig config;
        try
        {
            path = RepositoryPaths.Resolve(options.ConfigFile);
            config = PipelineConfigLoader.Load(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException($"Pipeline:ConfigFile '{options.ConfigFile}': {ex.Message}", ex);
        }

        var errors = Check(config, ai);
        return errors.Count == 0
            ? new ServicePipeline(config, options.ConfigFile, path)
            : throw new InvalidDataException($"Pipeline:ConfigFile '{options.ConfigFile}': " + string.Join(" ", errors));
    }

    /// <summary>
    /// What the service cannot run (spec 09 §5): retrieval modes that need an in-memory index, and profiles that are not
    /// in the service's <c>AI</c> section. The query-side stages (book router, query transformations, reranker) are the
    /// shared code and work.
    /// </summary>
    public static IReadOnlyList<string> Check(PipelineConfig config, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ai);
        var errors = new List<string>();

        if (config.Retrieval.Mode != RetrievalModes.Dense)
        {
            errors.Add(
                $"retrieval.mode '{config.Retrieval.Mode}' needs an in-memory index; the service searches pgvector and "
                + $"supports only '{RetrievalModes.Dense}' (spec 09 §5). It would answer differently from the measured file.");
        }

        if (config.Index.Embedding is { } embedding && !ai.EmbeddingProfiles.ContainsKey(embedding))
        {
            errors.Add($"index.embedding '{embedding}' is not in AI:EmbeddingProfiles of the service ({Names(ai.EmbeddingProfiles.Keys)}).");
        }

        RequireChat(errors, ai, "index.context.profile", config.Index.Context?.Profile);
        RequireChat(errors, ai, "retrieval.query.profile", config.Retrieval.Query?.Profile);
        RequireChat(errors, ai, "retrieval.books.profile", config.Retrieval.Books?.Profile);

        if (config.Retrieval.Rerank is { Profile: { } rerank } r)
        {
            if (r.Method == RerankMethods.Llm)
            {
                RequireChat(errors, ai, "retrieval.rerank.profile", rerank);
            }
            else if (r.Method == RerankMethods.CrossEncoder && !ai.RerankProfiles.ContainsKey(rerank))
            {
                errors.Add($"retrieval.rerank.profile '{rerank}' is not in AI:RerankProfiles of the service ({Names(ai.RerankProfiles.Keys)}).");
            }
        }

        return errors;
    }

    private static void RequireChat(List<string> errors, AiOptions ai, string key, string? profile)
    {
        if (profile is not null && !ai.ChatProfiles.ContainsKey(profile))
        {
            errors.Add($"{key} '{profile}' is not in AI:ChatProfiles of the service ({Names(ai.ChatProfiles.Keys)}).");
        }
    }

    private static string Names(IEnumerable<string> names) => string.Join(", ", names);
}

/// <summary>Registers the <c>Pipeline</c> and <c>Corpus</c> options and the <see cref="ServicePipeline"/>, validated at startup.</summary>
public static class PipelineSetup
{
    public static IServiceCollection AddServicePipeline(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<CorpusOptions>().Bind(configuration.GetSection(CorpusOptions.SectionName));
        services.AddOptions<PipelineOptions>().Bind(configuration.GetSection(PipelineOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<PipelineOptions>, PipelineOptionsValidation>();
        services.AddSingleton(sp => ServicePipeline.Load(
            sp.GetRequiredService<IOptions<PipelineOptions>>().Value, sp.GetRequiredService<IOptions<AiOptions>>().Value));

        return services;
    }

    /// <summary>Loads the file once at startup, so a bad file stops the host with the loader's message.</summary>
    private sealed class PipelineOptionsValidation(IOptions<AiOptions> ai) : IValidateOptions<PipelineOptions>
    {
        public ValidateOptionsResult Validate(string? name, PipelineOptions options)
        {
            try
            {
                _ = ServicePipeline.Load(options, ai.Value);
                return ValidateOptionsResult.Success;
            }
            catch (InvalidDataException ex)
            {
                return ValidateOptionsResult.Fail(ex.Message);
            }
        }
    }
}
