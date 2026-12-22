using System.Text.Json;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;

namespace DocSearch.Infrastructure.Jobs;

/// <summary>Kinds of jobs (spec 11 §3).</summary>
public static class JobKinds
{
    /// <summary>The editions of the configuration from the books folder (startup, <c>POST /api/admin/import</c>).</summary>
    public const string Import = "import";

    /// <summary>A new version of one edition from an uploaded Markdown file.</summary>
    public const string Upload = "upload";

    /// <summary>The index of another configuration file for every served version, side by side.</summary>
    public const string Reindex = "reindex";

    /// <summary>A document with all its versions, or one version that is not served.</summary>
    public const string Delete = "delete";
}

/// <summary>States of a job.</summary>
public static class JobStates
{
    public const string Queued = "queued";

    public const string Running = "running";

    public const string Succeeded = "succeeded";

    public const string Failed = "failed";

    public static bool IsFinished(string state) => state is Succeeded or Failed;
}

/// <summary>Who queued a job.</summary>
public static class JobTriggers
{
    public const string Startup = "startup";

    public const string Admin = "admin";
}

/// <summary>Targets of jobs that are not an edition: one active job per target (spec 11 §3).</summary>
public static class JobTargets
{
    /// <summary>The corpus import.</summary>
    public const string Corpus = "corpus";

    /// <summary>A re-index with another configuration.</summary>
    public const string Reindex = "reindex";
}

/// <summary>Configuration section <c>Jobs</c> (spec 11 §6): the job worker of the API process.</summary>
public sealed class JobOptions
{
    public const string SectionName = "Jobs";

    /// <summary>Run the job worker in this process (a hosted service). Off: another process runs the queue.</summary>
    public bool RunWorker { get; set; } = true;

    /// <summary>Delay between two looks at an empty queue; an enqueue in this process wakes the worker at once.</summary>
    public int PollIntervalMs { get; set; } = 1000;

    /// <summary>How often a running job writes its heartbeat and progress.</summary>
    public int HeartbeatIntervalMs { get; set; } = 2000;

    /// <summary>A running job without a heartbeat for this long belongs to a lost worker: another worker takes it.</summary>
    public int LeaseSeconds { get; set; } = 60;

    /// <summary>Starts of a job (lost workers included) before it is failed.</summary>
    public int MaxAttempts { get; set; } = 3;

    internal sealed class Validation : IValidateOptions<JobOptions>
    {
        public ValidateOptionsResult Validate(string? name, JobOptions options)
        {
            var errors = new List<string>();
            if (options.PollIntervalMs < 10)
            {
                errors.Add("Jobs:PollIntervalMs must be at least 10.");
            }

            if (options.HeartbeatIntervalMs < 10)
            {
                errors.Add("Jobs:HeartbeatIntervalMs must be at least 10.");
            }

            if (options.LeaseSeconds * 1000 <= options.HeartbeatIntervalMs * 2)
            {
                errors.Add("Jobs:LeaseSeconds must be longer than two heartbeat intervals.");
            }

            if (options.MaxAttempts < 1)
            {
                errors.Add("Jobs:MaxAttempts must be at least 1.");
            }

            return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
        }
    }
}

/// <summary>The outcome of an enqueue: the new job, or the active job of the same target (the caller answers 409).</summary>
public sealed record EnqueueResult(bool Created, JobRecord Job);

/// <summary>A job claimed by a worker: the lease id goes with every heartbeat and the outcome.</summary>
internal sealed record ClaimedJob(JobRecord Job, Guid LeaseId);

/// <summary>
/// The job table as a queue (spec 11 §3, ADR-0012, after FilmSearch ADR-0009). The API enqueues; a worker claims the
/// oldest queued job, or a running job whose heartbeat is older than the lease, with <c>FOR UPDATE SKIP LOCKED</c>, and
/// runs it outside the claim transaction. Jobs run one at a time across all processes: the claim takes a transaction
/// advisory lock and skips while a job with a live lease runs, so versions of a document are never written by two jobs
/// at once. Jobs are idempotent by content hash, so a job taken over from a lost worker can run again safely.
/// Scoped: uses the scope's <see cref="DocSearchDbContext"/>.
/// </summary>
public sealed class JobStore(DocSearchDbContext db, TimeProvider time, IOptions<JobOptions> options, JobSignal signal)
{
    public const int MaxErrorLength = 4000;

    /// <summary>Key of the advisory lock of the claim ("DSJOB").</summary>
    private const long ClaimLockKey = 0x44_53_4A_4F_42;

    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Queues a job, or returns the queued or running job of the same <paramref name="target"/> (one active job per
    /// target). Wakes the worker of this process.
    /// </summary>
    public async Task<EnqueueResult> EnqueueAsync(string kind, string target, string trigger, object parameters, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var now = time.GetUtcNow();
        var record = new JobRecord
        {
            Id = Guid.CreateVersion7(now),
            Kind = kind,
            Target = target,
            State = JobStates.Queued,
            Trigger = trigger,
            Parameters = JsonSerializer.Serialize(parameters, parameters.GetType(), Json),
            QueuedAt = now,
        };

        db.Jobs.Add(record);
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            signal.Wake();
            return new EnqueueResult(true, record);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg
            && pg.ConstraintName == JobConfiguration.ActiveTargetIndex)
        {
            db.Entry(record).State = EntityState.Detached;
            var active = await db.Jobs.AsNoTracking()
                .Where(j => j.Target == target && (j.State == JobStates.Queued || j.State == JobStates.Running))
                .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);

            // The active job may have finished in between: then there is room again.
            return active is null
                ? await EnqueueAsync(kind, target, trigger, parameters, cancellationToken).ConfigureAwait(false)
                : new EnqueueResult(false, active);
        }
    }

    public Task<JobRecord?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Jobs.AsNoTracking().FirstOrDefaultAsync(j => j.Id == id, cancellationToken);

    /// <summary>The latest jobs, newest first.</summary>
    public async Task<IReadOnlyList<JobRecord>> ListAsync(int limit, CancellationToken cancellationToken) =>
        await db.Jobs.AsNoTracking().OrderByDescending(j => j.QueuedAt).ThenByDescending(j => j.Id).Take(limit)
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <summary>
    /// Waits until the job is finished (polls the row; the worker may run in another process) and returns it; null when
    /// the job does not exist.
    /// </summary>
    public async Task<JobRecord?> WaitAsync(Guid id, CancellationToken cancellationToken)
    {
        var poll = TimeSpan.FromMilliseconds(Math.Min(options.Value.PollIntervalMs, 100));
        while (true)
        {
            db.ChangeTracker.Clear();
            var job = await GetAsync(id, cancellationToken).ConfigureAwait(false);
            if (job is null || JobStates.IsFinished(job.State))
            {
                return job;
            }

            await Task.Delay(poll, time, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Takes the oldest queued job, or a running job of a lost worker, and marks it running under a new lease. A lost job
    /// that used up its attempts is failed instead. Null when nothing is due or a job with a live lease is running.
    /// </summary>
    internal async Task<ClaimedJob?> ClaimNextAsync(string workerId, CancellationToken cancellationToken)
    {
        while (true)
        {
            var (claimed, closedOne) = await db.Database.CreateExecutionStrategy()
                .ExecuteAsync(ct => ClaimOnceAsync(workerId, ct), cancellationToken).ConfigureAwait(false);
            if (claimed is not null || !closedOne)
            {
                return claimed;
            }
        }
    }

    private async Task<(ClaimedJob? Claimed, bool ClosedOne)> ClaimOnceAsync(string workerId, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var now = time.GetUtcNow();
        var staleBefore = now.AddSeconds(-settings.LeaseSeconds);

        db.ChangeTracker.Clear();
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        // Claims are serialized across processes, so the check "no job with a live lease runs" holds until the commit.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({ClaimLockKey})", cancellationToken).ConfigureAwait(false);
        var busy = await db.Jobs.AnyAsync(j => j.State == JobStates.Running && j.HeartbeatAt >= staleBefore, cancellationToken).ConfigureAwait(false);
        if (busy)
        {
            return (null, false);
        }

        // Not composed with LINQ: EF sends the statement as written, row lock included.
        var candidates = await db.Jobs
            .FromSql($"""
                SELECT * FROM docs.jobs
                WHERE state = 'queued' OR (state = 'running' AND heartbeat_at < {staleBefore})
                ORDER BY queued_at, id
                LIMIT 1
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        if (candidates is not [var job])
        {
            return (null, false);
        }

        if (job.State == JobStates.Running && job.Attempts >= settings.MaxAttempts)
        {
            job.State = JobStates.Failed;
            job.Error = $"The worker running the job stopped sending heartbeats ({job.Attempts} attempts).";
            job.FinishedAt = now;
            job.LeaseId = null;
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return (null, true);
        }

        var lease = Guid.NewGuid();
        job.State = JobStates.Running;
        job.Attempts++;
        job.WorkerId = workerId;
        job.LeaseId = lease;
        job.StartedAt ??= now;
        job.HeartbeatAt = now;
        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return (new ClaimedJob(job, lease), false);
    }

    /// <summary>Refreshes the heartbeat and progress while the worker holds the lease; false when the lease was lost.</summary>
    internal async Task<bool> HeartbeatAsync(Guid jobId, Guid lease, string? progressJson, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var updated = await Owned(jobId, lease)
            .ExecuteUpdateAsync(
                s => s.SetProperty(j => j.HeartbeatAt, now).SetProperty(j => j.Progress, j => progressJson ?? j.Progress),
                cancellationToken).ConfigureAwait(false);
        return updated > 0;
    }

    /// <summary>Writes the outcome; false when the lease was lost meanwhile (another worker owns the job now).</summary>
    internal async Task<bool> FinishAsync(
        Guid jobId, Guid lease, string state, string? progressJson, string? resultJson, string? error, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        error = error is { Length: > MaxErrorLength } ? error[..MaxErrorLength] : error;
        var updated = await Owned(jobId, lease)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(j => j.State, state)
                    .SetProperty(j => j.Progress, j => progressJson ?? j.Progress)
                    .SetProperty(j => j.Result, resultJson)
                    .SetProperty(j => j.Error, error)
                    .SetProperty(j => j.FinishedAt, now)
                    .SetProperty(j => j.HeartbeatAt, now)
                    .SetProperty(j => j.LeaseId, (Guid?)null),
                cancellationToken).ConfigureAwait(false);
        return updated > 0;
    }

    /// <summary>Puts a job back in the queue when its worker shuts down; the stop does not count as an attempt.</summary>
    internal Task ReleaseAsync(Guid jobId, Guid lease, CancellationToken cancellationToken) =>
        Owned(jobId, lease)
            .ExecuteUpdateAsync(
                s => s
                    .SetProperty(j => j.State, JobStates.Queued)
                    .SetProperty(j => j.Attempts, j => j.Attempts - 1)
                    .SetProperty(j => j.WorkerId, (string?)null)
                    .SetProperty(j => j.LeaseId, (Guid?)null),
                cancellationToken);

    private IQueryable<JobRecord> Owned(Guid jobId, Guid lease) =>
        db.Jobs.Where(j => j.Id == jobId && j.LeaseId == lease && j.State == JobStates.Running);
}

/// <summary>Wakes the worker of this process when a job is queued (other processes find it at their next poll).</summary>
public sealed class JobSignal : IDisposable
{
    private readonly SemaphoreSlim _signal = new(0, 1);

    public void Wake()
    {
        try
        {
            if (_signal.CurrentCount == 0)
            {
                _signal.Release();
            }
        }
        catch (SemaphoreFullException)
        {
            // Already signalled.
        }
    }

    /// <summary>Waits for a wake-up or the timeout.</summary>
    public Task WaitAsync(TimeSpan timeout, CancellationToken cancellationToken) => _signal.WaitAsync(timeout, cancellationToken);

    public void Dispose() => _signal.Dispose();
}
