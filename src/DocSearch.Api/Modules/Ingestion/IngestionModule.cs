using DocSearch.Api.Hosting;
using DocSearch.Infrastructure.Ingestion;

namespace DocSearch.Api.Modules.Ingestion;

/// <summary>
/// Ingestion module (spec 09 §3): the import of the books into the database. <c>POST /api/admin/import</c> is mapped only
/// in Development and in the integration tests (no authentication until I18); the import on startup is in
/// <c>Program.cs</c>, after the migrations.
/// </summary>
public static class IngestionModule
{
    public static IServiceCollection AddIngestionModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddIngestion();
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
            .WithDescription("Idempotent: a second import of the same corpus writes nothing. 409 while another import runs.")
            .Produces<ImportReport>()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return app;
    }

    /// <summary>
    /// Runs the import with the application's stopping token, not the request's: a client that gives up does not cut an
    /// import in the middle (each document is one transaction anyway).
    /// </summary>
    private static async Task<IResult> ImportAsync(BookImporter importer, IHostApplicationLifetime lifetime)
    {
        var report = await importer.TryImportAsync(lifetime.ApplicationStopping);
        return report is null
            ? Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "An import is already running.",
                detail: "One import runs at a time; try again when it has finished.",
                extensions: new Dictionary<string, object?> { ["code"] = "importRunning" })
            : Results.Ok(report);
    }
}
