using DocSearch.AI.Providers;
using DocSearch.Infrastructure.Documents;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Jobs;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>
/// Registers the import and the documents (spec 09 §3, spec 11): <see cref="IndexIdentity"/>, <see cref="IndexStatus"/>,
/// <see cref="DocumentIndexer"/>, <see cref="ServedEditions"/>, the job queue and worker, and the job handlers.
/// </summary>
public static partial class IngestionSetup
{
    /// <summary>Config flag: import the corpus on startup, after the migrations (true in Development).</summary>
    public const string ImportOnStartupKey = "Ingestion:ImportOnStartup";

    /// <summary>Needs <c>AddPipelineAi</c>, <c>AddServicePipeline</c> and <c>AddDatabase</c>.</summary>
    public static IServiceCollection AddIngestion(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton(sp => IndexIdentity.For(sp.GetRequiredService<ServicePipeline>(), sp.GetRequiredService<IOptions<AiOptions>>().Value));
        services.AddSingleton<IndexStatus>();
        services.AddSingleton<DocumentIndexer>();
        services.AddSingleton<ServedEditions>();
        services.AddScoped<DocumentCatalog>();
        services.AddJobs(configuration);
        services.AddKeyedScoped<IJobHandler, BookImporter>(JobKinds.Import);
        services.AddKeyedScoped<IJobHandler, UploadJobHandler>(JobKinds.Upload);
        services.AddKeyedScoped<IJobHandler, ReindexJobHandler>(JobKinds.Reindex);
        services.AddKeyedScoped<IJobHandler, DeleteJobHandler>(JobKinds.Delete);
        return services;
    }

    /// <summary>Whether <see cref="ImportOnStartupKey"/> is set.</summary>
    public static bool ImportOnStartup(this IConfiguration configuration) => configuration.GetValue<bool>(ImportOnStartupKey);

    /// <summary>Queues the corpus import, or finds the import that is already queued or running (one per target).</summary>
    public static async Task<EnqueueResult> EnqueueImportAsync(this IServiceProvider services, string trigger, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<JobStore>()
            .EnqueueAsync(JobKinds.Import, JobTargets.Corpus, trigger, new { }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// The startup import, before the endpoints serve requests: queues an <c>import</c> job and runs the queue in this
    /// process until that job is finished (the hosted worker starts only with the host). If another process runs it, this
    /// waits for it. A failure (no key, provider down, a bad books folder) is logged and kept in
    /// <see cref="IndexStatus"/>: the API still starts, and the search answers 503 until an index is there.
    /// </summary>
    public static async Task ImportOnStartupAsync(this IServiceProvider services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(IngestionSetup));
        var stopping = services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        var worker = services.GetRequiredService<JobWorker>();
        var poll = TimeSpan.FromMilliseconds(services.GetRequiredService<IOptions<JobOptions>>().Value.PollIntervalMs);
        try
        {
            var job = (await services.EnqueueImportAsync(JobTriggers.Startup, stopping).ConfigureAwait(false)).Job;
            while (true)
            {
                await using (var scope = services.CreateAsyncScope())
                {
                    var current = await scope.ServiceProvider.GetRequiredService<JobStore>().GetAsync(job.Id, stopping).ConfigureAwait(false);
                    if (current is null || JobStates.IsFinished(current.State))
                    {
                        if (current?.State == JobStates.Failed)
                        {
                            LogImportJobFailed(logger, current.Error);
                        }

                        return;
                    }
                }

                if (!await worker.RunNextAsync(stopping).ConfigureAwait(false))
                {
                    await Task.Delay(poll, stopping).ConfigureAwait(false);
                }
            }
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !stopping.IsCancellationRequested)
        {
            LogImportFailed(logger, ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Startup import failed: {Error}; the API runs without a fresh index and the search answers 503 until an index is there.")]
    private static partial void LogImportJobFailed(ILogger logger, string? error);

    [LoggerMessage(Level = LogLevel.Error, Message = "Startup import failed; the API runs without a fresh index and the search answers 503 until an index is there.")]
    private static partial void LogImportFailed(ILogger logger, Exception exception);
}
