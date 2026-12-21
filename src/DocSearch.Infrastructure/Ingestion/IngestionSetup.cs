using DocSearch.AI.Providers;
using DocSearch.Infrastructure.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>Registers the import (spec 09 §3): <see cref="IndexIdentity"/>, <see cref="IndexStatus"/> and <see cref="BookImporter"/>.</summary>
public static partial class IngestionSetup
{
    /// <summary>Config flag: import the corpus on startup, after the migrations (true in Development).</summary>
    public const string ImportOnStartupKey = "Ingestion:ImportOnStartup";

    /// <summary>Needs <c>AddPipelineAi</c>, <c>AddServicePipeline</c> and <c>AddDatabase</c>.</summary>
    public static IServiceCollection AddIngestion(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(sp => IndexIdentity.For(sp.GetRequiredService<ServicePipeline>(), sp.GetRequiredService<IOptions<AiOptions>>().Value));
        services.AddSingleton<IndexStatus>();
        services.AddSingleton<BookImporter>();
        return services;
    }

    /// <summary>Whether <see cref="ImportOnStartupKey"/> is set.</summary>
    public static bool ImportOnStartup(this IConfiguration configuration) => configuration.GetValue<bool>(ImportOnStartupKey);

    /// <summary>
    /// The startup import. A failure (no key, provider down, a bad books folder) is logged and kept in
    /// <see cref="IndexStatus"/>: the API still starts, and the search answers 503 until an index is there.
    /// </summary>
    public static async Task ImportOnStartupAsync(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var importer = services.GetRequiredService<BookImporter>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IngestionSetup));
        var stopping = services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        try
        {
            if (await importer.TryImportAsync(stopping).ConfigureAwait(false) is null)
            {
                LogImportBusy(logger);
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stopping.IsCancellationRequested)
        {
            LogImportFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Startup import skipped: another import is running.")]
    private static partial void LogImportBusy(ILogger logger);

    [LoggerMessage(Level = LogLevel.Error, Message = "Startup import failed; the API runs without a fresh index and the search answers 503 until an index is there.")]
    private static partial void LogImportFailed(ILogger logger, Exception exception);
}
