using System.Diagnostics;
using System.Text.Json;
using DocSearch.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Jobs;

/// <summary>Runs one kind of job. Registered as a keyed scoped service under its kind (<see cref="JobKinds"/>).</summary>
public interface IJobHandler
{
    /// <summary>Returns the result to store (serialized as JSON), or null.</summary>
    Task<object?> RunAsync(JobRecord job, JobProgress progress, CancellationToken cancellationToken);
}

/// <summary>The latest progress of a running job, written to the database with the next heartbeat.</summary>
public sealed class JobProgress
{
    private string? _json;

    public string? Json => Volatile.Read(ref _json);

    /// <summary>A stage of the job (<c>chunking</c>, <c>embedding</c>, <c>writing</c>) and its counters.</summary>
    public void Report(string stage, int? done = null, int? total = null) =>
        Volatile.Write(ref _json, JsonSerializer.Serialize(new { stage, done, total }, JobStore.Json));
}

/// <summary>
/// The job loop (spec 11 §3, ADR-0012): claims the next job from <see cref="JobStore"/>, runs its handler with a
/// heartbeat beside it, stores the outcome. One job at a time; several processes share the queue. A hosted service of
/// the API (<c>Jobs:RunWorker</c>); <see cref="RunNextAsync"/> also serves the startup import, which runs before the
/// hosted services start. On shutdown a running job is put back in the queue; a lost lease stops it at the next
/// heartbeat. A handler that throws fails the job at once (no retry: the error is in the job); only a lost worker's job
/// is taken again.
/// </summary>
public sealed partial class JobWorker(
    IServiceScopeFactory scopes,
    IOptions<JobOptions> options,
    JobSignal signal,
    TimeProvider time,
    ILogger<JobWorker> logger) : BackgroundService
{
    public string WorkerId { get; } = $"{Environment.MachineName}/{Environment.ProcessId}/{Guid.NewGuid().ToString("N")[..6]}";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!options.Value.RunWorker)
        {
            return;
        }

        LogStarted(logger, WorkerId);
        var poll = TimeSpan.FromMilliseconds(options.Value.PollIntervalMs);
        while (!stoppingToken.IsCancellationRequested)
        {
            bool ran;
            try
            {
                ran = await RunNextAsync(stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Database down or not migrated yet: try again after the poll interval.
                LogClaimFailed(logger, ex);
                ran = false;
            }

            if (ran)
            {
                continue;
            }

            try
            {
                await signal.WaitAsync(poll, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    /// <summary>Claims and runs one job; false when none was due.</summary>
    public async Task<bool> RunNextAsync(CancellationToken stoppingToken)
    {
        ClaimedJob? claimed;
        await using (var scope = scopes.CreateAsyncScope())
        {
            claimed = await scope.ServiceProvider.GetRequiredService<JobStore>().ClaimNextAsync(WorkerId, stoppingToken).ConfigureAwait(false);
        }

        if (claimed is null)
        {
            return false;
        }

        await RunAsync(claimed, stoppingToken).ConfigureAwait(false);
        return true;
    }

    private async Task RunAsync(ClaimedJob claimed, CancellationToken stoppingToken)
    {
        var job = claimed.Job;
        LogRunning(logger, job.Kind, job.Id, job.Attempts);
        var stopwatch = Stopwatch.StartNew();

        var progress = new JobProgress();
        using var run = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
        using var heartbeatStop = new CancellationTokenSource();
        var heartbeat = new Heartbeat();
        var heartbeatLoop = HeartbeatLoopAsync(claimed, progress, heartbeat, run, heartbeatStop.Token);

        string state;
        object? result = null;
        string? error = null;
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var handler = scope.ServiceProvider.GetRequiredKeyedService<IJobHandler>(job.Kind);
            result = await handler.RunAsync(job, progress, run.Token).ConfigureAwait(false);
            state = JobStates.Succeeded;
        }
        catch (OperationCanceledException) when (run.IsCancellationRequested)
        {
            state = JobStates.Queued;
        }
        catch (Exception ex)
        {
            (state, error) = (JobStates.Failed, $"{ex.GetType().Name}: {ex.Message}");
            LogFailed(logger, ex, job.Kind, job.Id);
        }
        finally
        {
            await heartbeatStop.CancelAsync().ConfigureAwait(false);
            await heartbeatLoop.ConfigureAwait(false);
        }

        await using (var scope = scopes.CreateAsyncScope())
        {
            var queue = scope.ServiceProvider.GetRequiredService<JobStore>();
            if (heartbeat.LeaseLost)
            {
                LogLeaseLost(logger, job.Kind, job.Id);
                return;
            }

            if (state == JobStates.Queued)
            {
                // Stopped by the shutdown: back to the queue; the next start runs it again.
                await queue.ReleaseAsync(job.Id, claimed.LeaseId, CancellationToken.None).ConfigureAwait(false);
                LogReleased(logger, job.Kind, job.Id);
                return;
            }

            var resultJson = result is null ? null : JsonSerializer.Serialize(result, result.GetType(), JobStore.Json);
            if (!await queue.FinishAsync(job.Id, claimed.LeaseId, state, progress.Json, resultJson, error, CancellationToken.None).ConfigureAwait(false))
            {
                LogLeaseLost(logger, job.Kind, job.Id);
                return;
            }
        }

        LogFinished(logger, job.Kind, job.Id, state, stopwatch.ElapsedMilliseconds);
    }

    /// <summary>Writes progress and the heartbeat every interval; cancels the run when the lease was lost.</summary>
    private async Task HeartbeatLoopAsync(ClaimedJob claimed, JobProgress progress, Heartbeat heartbeat, CancellationTokenSource run, CancellationToken stop)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(options.Value.HeartbeatIntervalMs), time);
        try
        {
            while (await timer.WaitForNextTickAsync(stop).ConfigureAwait(false))
            {
                try
                {
                    await using var scope = scopes.CreateAsyncScope();
                    var alive = await scope.ServiceProvider.GetRequiredService<JobStore>()
                        .HeartbeatAsync(claimed.Job.Id, claimed.LeaseId, progress.Json, stop).ConfigureAwait(false);
                    if (!alive)
                    {
                        heartbeat.LeaseLost = true;
                        await run.CancelAsync().ConfigureAwait(false);
                        return;
                    }
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    // A missed heartbeat is fine; the lease is many intervals long.
                    LogHeartbeatFailed(logger, ex, claimed.Job.Id);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The run ended.
        }
    }

    private sealed class Heartbeat
    {
        public volatile bool LeaseLost;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Job worker {WorkerId} started")]
    private static partial void LogStarted(ILogger logger, string workerId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not claim a job; retrying after the poll interval")]
    private static partial void LogClaimFailed(ILogger logger, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "Running {Kind} job {JobId} (attempt {Attempt})")]
    private static partial void LogRunning(ILogger logger, string kind, Guid jobId, int attempt);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Kind} job {JobId} finished: {State} in {ElapsedMs} ms")]
    private static partial void LogFinished(ILogger logger, string kind, Guid jobId, string state, long elapsedMs);

    [LoggerMessage(Level = LogLevel.Error, Message = "{Kind} job {JobId} failed")]
    private static partial void LogFailed(ILogger logger, Exception exception, string kind, Guid jobId);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Kind} job {JobId} put back in the queue: the worker is stopping")]
    private static partial void LogReleased(ILogger logger, string kind, Guid jobId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Kind} job {JobId}: the lease was lost (heartbeats too late); another worker owns the job now")]
    private static partial void LogLeaseLost(ILogger logger, string kind, Guid jobId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Heartbeat of job {JobId} failed")]
    private static partial void LogHeartbeatFailed(ILogger logger, Exception exception, Guid jobId);
}

/// <summary>Registers the job queue and the worker (spec 11 §3).</summary>
public static class JobsSetup
{
    /// <summary>The <c>Jobs</c> options (validated at startup), <see cref="JobStore"/> (scoped), <see cref="JobSignal"/> and the hosted <see cref="JobWorker"/>. Needs <c>AddDatabase</c>.</summary>
    public static IServiceCollection AddJobs(this IServiceCollection services, Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<JobOptions>().Bind(configuration.GetSection(JobOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<JobOptions>, JobOptions.Validation>();
        services.AddSingleton<JobSignal>();
        services.AddScoped<JobStore>();
        services.AddSingleton<JobWorker>();
        services.AddHostedService(sp => sp.GetRequiredService<JobWorker>());
        return services;
    }
}
