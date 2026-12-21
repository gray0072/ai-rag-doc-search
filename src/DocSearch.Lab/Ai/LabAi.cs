using DocSearch.AI.Caching;
using DocSearch.AI.Prompts;
using DocSearch.AI.Providers;
using DocSearch.AI.Usage;
using DocSearch.Pipeline;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DocSearch.Lab.Ai;

/// <summary>
/// Everything an AI command needs: providers, the cache, the usage ledger of this run and the prompts. It is the
/// <see cref="IPipelineAi"/> of the lab: the shared pipeline code gets the session as is.
/// </summary>
public sealed class LabAiSession(AiProviders providers, SqliteAiCache cache, ILoggerFactory loggerFactory) : IPipelineAi, IDisposable
{
    public AiProviders Providers { get; } = providers;

    public SqliteAiCache Cache { get; } = cache;

    public AiUsageLedger Ledger => Providers.Ledger;

    public PromptLibrary Prompts { get; } = new();

    public void Dispose()
    {
        Providers.Dispose();
        Cache.Dispose();
        loggerFactory.Dispose();
    }
}

/// <summary>Opens an AI session whose log lines go to <c>log</c>.</summary>
public delegate LabAiSession LabAiFactory(TextWriter log);

/// <summary>
/// Configuration of the lab (spec 02 §4): <c>appsettings.json</c> next to the executable, then the user secrets of the
/// lab (the OpenRouter key), then environment variables with the prefix <c>DOCSEARCH_</c>
/// (<c>DOCSEARCH_AI__DefaultChatProfile=...</c>).
/// </summary>
public static class LabAi
{
    public static IConfiguration LoadConfiguration() =>
        new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddUserSecrets(typeof(LabAi).Assembly, optional: true)
            .AddEnvironmentVariables("DOCSEARCH_")
            .Build();

    public static AiOptions LoadOptions(IConfiguration configuration)
    {
        var options = new AiOptions();
        configuration.GetSection(AiOptions.SectionName).Bind(options);
        return options;
    }

    /// <summary>The default session: real providers, the cache file under the repository root.</summary>
    public static LabAiSession Open(TextWriter log)
    {
        var options = LoadOptions(LoadConfiguration());
        var cachePath = Path.IsPathRooted(options.CachePath)
            ? options.CachePath
            : Path.Combine(RepositoryPaths.FindRoot(), options.CachePath);
        return Open(options, SqliteAiCache.Open(cachePath), log, transport: null);
    }

    public static LabAiSession Open(AiOptions options, SqliteAiCache cache, TextWriter log, Func<HttpMessageHandler>? transport)
    {
        var loggerFactory = LoggerFactory.Create(b => b
            .SetMinimumLevel(LogLevel.Information)
            .AddProvider(new TextWriterLoggerProvider(log, LogLevel.Information)));
        try
        {
            var providers = new AiProviders(options, cache, new AiUsageLedger(), loggerFactory, TimeProvider.System, transport);
            return new LabAiSession(providers, cache, loggerFactory);
        }
        catch
        {
            loggerFactory.Dispose();
            cache.Dispose();
            throw;
        }
    }
}
