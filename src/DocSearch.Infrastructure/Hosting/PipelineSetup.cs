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

    /// <summary>
    /// The file whose <c>answer</c> section serves <c>method: rag</c> of <c>POST /api/ask</c> (spec 09 §4): single-shot RAG
    /// over the same editions, index and retrieval as <see cref="ConfigFile"/>. Not read when <see cref="ConfigFile"/>
    /// answers with <c>rag</c> itself.
    /// </summary>
    public string RagConfigFile { get; set; } = "evals/configs/baseline.json";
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
/// the file that was read. <see cref="RagConfig"/> is the configuration whose <c>answer</c> section serves
/// <c>method: rag</c> (I15): the file of <c>Pipeline:RagConfigFile</c>, or the main file when it answers with
/// <c>rag</c> itself.
/// </summary>
public sealed record ServicePipeline(PipelineConfig Config, string ConfigFile, string FullPath, PipelineConfig RagConfig, string RagConfigFile)
{
    /// <summary>Loads and validates the files with the lab's loader, then the service's own rules (<see cref="Check"/>, <see cref="CheckRag"/>).</summary>
    /// <exception cref="InvalidDataException">A file is invalid or the service cannot run it; the message says why.</exception>
    public static ServicePipeline Load(PipelineOptions options, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(options);
        var (config, path) = LoadFile("Pipeline:ConfigFile", options.ConfigFile);
        var errors = Check(config, ai);
        if (errors.Count > 0)
        {
            throw new InvalidDataException($"Pipeline:ConfigFile '{options.ConfigFile}': " + string.Join(" ", errors));
        }

        if (config.Answer?.Method == AnswerMethods.Rag)
        {
            return new ServicePipeline(config, options.ConfigFile, path, config, options.ConfigFile);
        }

        var (rag, _) = LoadFile("Pipeline:RagConfigFile", options.RagConfigFile);
        var ragErrors = CheckRag(config, rag, ai);
        return ragErrors.Count == 0
            ? new ServicePipeline(config, options.ConfigFile, path, rag, options.RagConfigFile)
            : throw new InvalidDataException($"Pipeline:RagConfigFile '{options.RagConfigFile}': " + string.Join(" ", ragErrors));
    }

    /// <summary>
    /// What the service cannot answer with from the RAG file (spec 09 §4): another method than <c>rag</c>, an answer
    /// profile the service does not configure, or other editions, index or retrieval than the main file (RAG must answer
    /// over the same index and search).
    /// </summary>
    public static IReadOnlyList<string> CheckRag(PipelineConfig main, PipelineConfig rag, AiOptions ai)
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(rag);
        ArgumentNullException.ThrowIfNull(ai);
        var errors = new List<string>();
        if (rag.Answer is not { } answer)
        {
            errors.Add("the file has no 'answer' section; it serves method 'rag' of POST /api/ask.");
        }
        else
        {
            if (answer.Method != AnswerMethods.Rag)
            {
                errors.Add($"answer.method is '{answer.Method}'; the file serves method '{AnswerMethods.Rag}', so it must be '{AnswerMethods.Rag}'.");
            }

            RequireChat(errors, ai, "answer.profile", answer.Profile);
        }

        var differ = new List<string>();
        if (Json(main.Editions) != Json(rag.Editions))
        {
            differ.Add("editions");
        }

        if (Json(main.Index) != Json(rag.Index))
        {
            differ.Add("index");
        }

        if (Json(main.Retrieval) != Json(rag.Retrieval))
        {
            differ.Add("retrieval");
        }

        if (differ.Count > 0)
        {
            errors.Add($"its {string.Join(", ", differ)} differ from Pipeline:ConfigFile '{main.Name}'; RAG must answer over the same index and search.");
        }

        return errors;
    }

    private static (PipelineConfig Config, string Path) LoadFile(string key, string file)
    {
        try
        {
            var path = RepositoryPaths.Resolve(file);
            return (PipelineConfigLoader.Load(path), path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException($"{key} '{file}': {ex.Message}", ex);
        }
    }

    private static string Json<T>(T value) => System.Text.Json.JsonSerializer.Serialize(value, PipelineConfig.JsonOptions);

    /// <summary>
    /// What the service cannot run (spec 09 §5): retrieval modes that need an in-memory index, an answer method other than
    /// <c>agent</c> or <c>rag</c> (or no answer section), and profiles that are not in the service's <c>AI</c> section. The query-side stages (book router, query transformations, reranker) are the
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

        if (config.Answer is not { } answer)
        {
            errors.Add("the file has no 'answer' section; the service answers with it (POST /api/ask, spec 09 §4).");
        }
        else
        {
            if (answer.Method is not (AnswerMethods.Agent or AnswerMethods.Rag))
            {
                errors.Add(
                    $"answer.method '{answer.Method}' is not served; the service answers with '{AnswerMethods.Agent}' or '{AnswerMethods.Rag}' (spec 09 §4).");
            }

            RequireChat(errors, ai, "answer.profile", answer.Profile);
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
