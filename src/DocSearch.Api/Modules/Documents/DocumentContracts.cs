using System.Text.Json;
using DocSearch.Infrastructure.Persistence;

namespace DocSearch.Api.Modules.Documents;

// The JSON of the admin endpoints of documents and jobs (I17, spec 11 §6), camelCase.

/// <summary>A job of the queue.</summary>
/// <param name="Id">The job id; <c>GET /api/admin/jobs/{id}</c> reads it.</param>
/// <param name="Kind"><c>import</c>, <c>upload</c>, <c>reindex</c> or <c>delete</c>.</param>
/// <param name="Target"><c>corpus</c>, <c>reindex</c> or an edition id: one active job per target.</param>
/// <param name="State"><c>queued</c>, <c>running</c>, <c>succeeded</c> or <c>failed</c>.</param>
/// <param name="Trigger"><c>startup</c> or <c>admin</c>.</param>
/// <param name="Attempts">Starts of the job (a lost worker's included).</param>
/// <param name="QueuedAt">When it was queued.</param>
/// <param name="StartedAt">When a worker first took it.</param>
/// <param name="FinishedAt">When it ended.</param>
/// <param name="Progress">The stage of a running job: <c>{ stage, done, total }</c>.</param>
/// <param name="Result">The result: an import report (import, upload, reindex) or <c>{ edition, version, versionsDeleted }</c>.</param>
/// <param name="Error">Why it failed.</param>
public sealed record JobResponse(
    Guid Id,
    string Kind,
    string Target,
    string State,
    string Trigger,
    int Attempts,
    DateTimeOffset QueuedAt,
    DateTimeOffset? StartedAt,
    DateTimeOffset? FinishedAt,
    JsonElement? Progress,
    JsonElement? Result,
    string? Error)
{
    public static JobResponse From(JobRecord job)
    {
        ArgumentNullException.ThrowIfNull(job);
        return new(
            job.Id, job.Kind, job.Target, job.State, job.Trigger, job.Attempts, job.QueuedAt, job.StartedAt, job.FinishedAt,
            Parse(job.Progress), Parse(job.Result), job.Error);
    }

    private static JsonElement? Parse(string? json) => json is null ? null : JsonDocument.Parse(json).RootElement.Clone();
}

/// <summary>The body of <c>POST /api/admin/reindex</c>.</summary>
/// <param name="ConfigFile">A pipeline configuration file (the lab's format), relative to the repository root or absolute.</param>
public sealed record ReindexRequest(string? ConfigFile);
