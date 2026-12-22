using DocSearch.Api.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Jobs;

namespace DocSearch.Api.Modules.Ingestion;

/// <summary>
/// Ingestion module (spec 09 §3): the import of the books into the database. <c>POST /api/admin/import</c> is mapped only
/// in Development and in the integration tests (no authentication until I18); the import on startup is in
/// <c>Program.cs</c>, after the migrations. Since I17 both go through the job queue (spec 11 §3): the endpoint queues an
/// <c>import</c> job and waits for it, so its response is still the import report.
/// </summary>
public static class IngestionModule
{
    public static IServiceCollection AddIngestionModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddIngestion(configuration);
    }

    public static IEndpointRouteBuilder MapIngestionEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopmentOrTesting())
        {
            return app;
        }

        app.MapPost("/api/admin/import", ImportAsync)
            .WithName("ImportBooks")
            .WithTags("Admin")
            .WithSummary("Import the books of the configuration (Development only)")
            .WithDescription(
                "Queues an import job and waits for it. Idempotent: a second import of the same corpus writes nothing. "
                + "409 while another import is queued or running.")
            .Produces<ImportReport>()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status500InternalServerError);

        return app;
    }

    /// <summary>
    /// Queues the import and waits for it with the application's stopping token, not the request's: a client that gives
    /// up does not cut an import in the middle (each document is one transaction anyway).
    /// </summary>
    private static async Task<IResult> ImportAsync(IServiceProvider services, JobStore jobs, IHostApplicationLifetime lifetime)
    {
        var stopping = lifetime.ApplicationStopping;
        var enqueued = await services.EnqueueImportAsync(JobTriggers.Admin, stopping);
        if (!enqueued.Created)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "An import is already running.",
                detail: "One import runs at a time; try again when it has finished.",
                extensions: new Dictionary<string, object?> { ["code"] = "importRunning", ["jobId"] = enqueued.Job.Id });
        }

        var job = await jobs.WaitAsync(enqueued.Job.Id, stopping);
        return job is { State: JobStates.Succeeded, Result: { } result }
            ? Results.Text(result, "application/json")
            : Results.Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "The import failed.",
                detail: job?.Error,
                extensions: new Dictionary<string, object?> { ["code"] = "importFailed", ["jobId"] = enqueued.Job.Id });
    }
}
