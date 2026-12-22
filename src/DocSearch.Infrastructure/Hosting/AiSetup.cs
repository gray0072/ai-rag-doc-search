using DocSearch.AI.Caching;
using DocSearch.AI.Prompts;
using DocSearch.AI.Providers;
using DocSearch.AI.Telemetry;
using DocSearch.AI.Usage;
using DocSearch.Infrastructure.Telemetry;
using DocSearch.Pipeline;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Hosting;

/// <summary>
/// The innermost HTTP handler of every AI client. Not registered in production (the network); the integration tests
/// register one with a fake OpenAI-compatible provider, so no test reaches a model.
/// </summary>
public sealed class AiTransport(Func<HttpMessageHandler> createHandler)
{
    public Func<HttpMessageHandler> CreateHandler { get; } = createHandler ?? throw new ArgumentNullException(nameof(createHandler));
}

/// <summary>
/// The AI services of a host (spec 09 §5), the same objects the lab's AI session holds: the <c>AI</c> options, the
/// on-disk cache (<c>AI:CachePath</c>, relative to the repository root, so the service shares the lab's file and its
/// cache keys), the usage ledger, the providers, the prompts and <see cref="IPipelineAi"/> over them. Singletons; the
/// container disposes the providers and the cache.
/// <para>
/// I19: the providers get the OpenTelemetry GenAI middleware (content only with <c>Telemetry:CaptureContent</c>, allowed
/// in Development), and every ledger entry goes to the <c>docsearch.ai.*</c> metrics (<see cref="AiMetrics"/>).
/// </para>
/// </summary>
public static class AiSetup
{
    /// <summary>The cache path of an in-memory cache (tests).</summary>
    public const string InMemoryCache = ":memory:";

    public static IServiceCollection AddPipelineAi(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        services.TryAddSingleton(TimeProvider.System);
        services.AddOptions<AiOptions>().Bind(configuration.GetSection(AiOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<AiOptions>, AiOptionsValidation>();

        services.AddSingleton(sp =>
        {
            var path = sp.GetRequiredService<IOptions<AiOptions>>().Value.CachePath;
            return SqliteAiCache.Open(path == InMemoryCache ? path : RepositoryPaths.Resolve(path), sp.GetRequiredService<TimeProvider>());
        });
        services.AddOptions<TelemetryOptions>().Bind(configuration.GetSection(TelemetryOptions.SectionName)).ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<TelemetryOptions>, TelemetryOptions.Validation>());
        services.TryAddSingleton<AiMetrics>();
        // The service keeps no ledger entries: an answer or an index run counts its calls in an AiUsageScope (I19).
        services.AddSingleton(sp => new AiUsageLedger(sp.GetRequiredService<AiMetrics>().Record, keepEntries: false));
        services.AddSingleton(sp => new AiProviders(
            sp.GetRequiredService<IOptions<AiOptions>>().Value,
            sp.GetRequiredService<SqliteAiCache>(),
            sp.GetRequiredService<AiUsageLedger>(),
            sp.GetRequiredService<ILoggerFactory>(),
            sp.GetRequiredService<TimeProvider>(),
            sp.GetService<AiTransport>()?.CreateHandler)
        {
            Telemetry = new AiTelemetryOptions(Enabled: true, sp.GetRequiredService<IOptions<TelemetryOptions>>().Value.CaptureContent),
        });
        services.AddSingleton<PromptLibrary>();
        services.AddSingleton<IPipelineAi, PipelineAi>();

        return services;
    }

    /// <summary>The checks of <see cref="AiProviders"/>, run at startup instead of at the first call.</summary>
    private sealed class AiOptionsValidation : IValidateOptions<AiOptions>
    {
        public ValidateOptionsResult Validate(string? name, AiOptions options)
        {
            var errors = AiOptionsValidator.Validate(options);
            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }
    }
}
