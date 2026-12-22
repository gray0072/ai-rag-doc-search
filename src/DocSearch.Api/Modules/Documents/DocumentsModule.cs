using System.Globalization;
using System.Text;
using DocSearch.AI.Providers;
using DocSearch.Api.Hosting;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Documents;
using DocSearch.Infrastructure.Jobs;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;

namespace DocSearch.Api.Modules.Documents;

/// <summary>The <c>Documents</c> section (spec 11 §7).</summary>
public sealed class DocumentsOptions
{
    public const string SectionName = "Documents";

    /// <summary>The largest Markdown upload in bytes (the largest book of the corpus is about 0.4 MB).</summary>
    public int MaxUploadBytes { get; set; } = 5 * 1024 * 1024;
}

/// <summary>
/// Documents module (I17, spec 11 §6): the admin endpoints of documents, versions and jobs under <c>/api/admin</c>.
/// Mapped only in Development and in the integration tests, as <c>POST /api/admin/import</c>: there are no users until
/// I18. Writes are jobs of the queue: the endpoints validate, queue and answer 202 with the job (or wait for it with
/// <c>?wait=true</c>). Errors are Problem Details with a <c>code</c>.
/// </summary>
public static class DocumentsModule
{
    /// <summary>The <c>code</c> of each Problem Details response.</summary>
    public static class Codes
    {
        public const string InvalidEdition = "invalidEdition";
        public const string MarkdownRequired = "markdownRequired";
        public const string InvalidMarkdown = "invalidMarkdown";
        public const string DocumentTooLarge = "documentTooLarge";
        public const string DocumentNotFound = "documentNotFound";
        public const string VersionNotFound = "versionNotFound";
        public const string VersionServed = "versionServed";
        public const string JobActive = "jobActive";
        public const string JobNotFound = "jobNotFound";
        public const string InvalidConfiguration = "invalidConfiguration";
    }

    private const int MaxJobs = 50;

    public static IServiceCollection AddDocumentsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<DocumentsOptions>().Bind(configuration.GetSection(DocumentsOptions.SectionName));
        return services;
    }

    public static IEndpointRouteBuilder MapDocumentsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopmentOrTesting())
        {
            return app;
        }

        var admin = app.MapGroup("/api/admin").WithTags("Admin");
        admin.MapGet("/documents", ListAsync)
            .WithName("ListDocuments")
            .WithSummary("The documents with their served version (Development only)")
            .Produces<IReadOnlyList<DocumentEntry>>();
        admin.MapGet("/documents/{book}/{language}", GetAsync)
            .WithName("GetDocument")
            .WithSummary("A document with its versions and their index rows (Development only)")
            .Produces<DocumentDetails>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        admin.MapPut("/documents/{book}/{language}", UploadAsync)
            .WithName("UploadDocument")
            .WithSummary("Upload the Markdown of an edition: a new version, re-indexed incrementally (Development only)")
            .WithDescription(
                "The body is the Markdown of spec 03 (Content-Type text/markdown, UTF-8). It is validated at once; then an upload job "
                + "writes a new version (only chunks with new text are embedded) and serves it. 202 with the job, or 200 with the "
                + "finished job when wait=true. 400: invalidEdition, markdownRequired, invalidMarkdown (with line and reason); "
                + "413: documentTooLarge; 409: jobActive (a job of this document is queued or running).")
            .Accepts<string>("text/markdown")
            .Produces<JobResponse>(StatusCodes.Status202Accepted)
            .Produces<JobResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);
        admin.MapDelete("/documents/{book}/{language}", DeleteDocumentAsync)
            .WithName("DeleteDocument")
            .WithSummary("Delete a document with all its versions (Development only)")
            .Produces<JobResponse>(StatusCodes.Status202Accepted)
            .Produces<JobResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapDelete("/documents/{book}/{language}/versions/{version:int}", DeleteVersionAsync)
            .WithName("DeleteDocumentVersion")
            .WithSummary("Delete a version that is not served (Development only)")
            .Produces<JobResponse>(StatusCodes.Status202Accepted)
            .Produces<JobResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapPost("/reindex", ReindexAsync)
            .WithName("Reindex")
            .WithSummary("Index the served documents with another configuration file, side by side (Development only)")
            .WithDescription(
                "Writes the chunks and vectors of the file's chunking and embedding model next to the served index; the search keeps "
                + "its configuration until Pipeline:ConfigFile is switched. 400: invalidConfiguration; 409: jobActive.")
            .Accepts<ReindexRequest>("application/json")
            .Produces<JobResponse>(StatusCodes.Status202Accepted)
            .Produces<JobResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        admin.MapGet("/jobs", ListJobsAsync)
            .WithName("ListJobs")
            .WithSummary($"The latest {MaxJobs} jobs (Development only)")
            .Produces<IReadOnlyList<JobResponse>>();
        admin.MapGet("/jobs/{id:guid}", GetJobAsync)
            .WithName("GetJob")
            .WithSummary("A job: state, progress, result or error (Development only)")
            .Produces<JobResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<IResult> ListAsync(DocumentCatalog catalog, CancellationToken cancellationToken) =>
        TypedResults.Ok(await catalog.ListAsync(cancellationToken));

    private static async Task<IResult> GetAsync(string book, string language, DocumentCatalog catalog, CancellationToken cancellationToken)
    {
        if (InvalidEdition(book, language) is { } invalid)
        {
            return invalid;
        }

        var document = await catalog.GetAsync($"{book}/{language}", cancellationToken);
        return document is null ? DocumentNotFound($"{book}/{language}") : TypedResults.Ok(document);
    }

    /// <summary>Validates the edition and the Markdown at once (a client sees a format error without a job), then queues the upload.</summary>
    private static async Task<IResult> UploadAsync(
        string book,
        string language,
        bool? wait,
        HttpRequest request,
        JobStore jobs,
        IOptions<DocumentsOptions> options,
        IHostApplicationLifetime lifetime,
        CancellationToken cancellationToken)
    {
        if (InvalidEdition(book, language) is { } invalid)
        {
            return invalid;
        }

        var max = options.Value.MaxUploadBytes;
        if (request.ContentLength > max)
        {
            return TooLarge(max);
        }

        // Read at most one byte more than allowed, so a body without Content-Length cannot exhaust memory.
        using var buffer = new MemoryStream();
        var chunk = new byte[81920];
        int read;
        while ((read = await request.Body.ReadAsync(chunk, cancellationToken)) > 0)
        {
            buffer.Write(chunk, 0, read);
            if (buffer.Length > max)
            {
                return TooLarge(max);
            }
        }

        string markdown;
        try
        {
            markdown = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetString(buffer.GetBuffer(), 0, (int)buffer.Length);
        }
        catch (DecoderFallbackException)
        {
            return Validation(Codes.InvalidMarkdown, "body", "The body is not UTF-8 text.");
        }

        markdown = markdown.TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(markdown))
        {
            return Validation(Codes.MarkdownRequired, "body", "The body must be the Markdown of an edition (spec 03).");
        }

        var edition = $"{book}/{language}";
        try
        {
            _ = DocumentMarkdown.Parse(markdown, edition, edition);
        }
        catch (CorpusFormatException ex)
        {
            return TypedResults.ValidationProblem(
                new Dictionary<string, string[]> { ["body"] = [$"Line {ex.Line.ToString(CultureInfo.InvariantCulture)}: {ex.Reason}"] },
                title: "The Markdown breaks the format of spec 03.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.InvalidMarkdown, ["line"] = ex.Line, ["reason"] = ex.Reason });
        }

        return await QueueAsync(jobs, JobKinds.Upload, edition, new UploadParameters(edition, markdown), wait, lifetime, cancellationToken);
    }

    private static async Task<IResult> DeleteDocumentAsync(
        string book, string language, bool? wait, DocumentCatalog catalog, JobStore jobs, IHostApplicationLifetime lifetime, CancellationToken cancellationToken)
    {
        if (InvalidEdition(book, language) is { } invalid)
        {
            return invalid;
        }

        var edition = $"{book}/{language}";
        return await catalog.GetAsync(edition, cancellationToken) is null
            ? DocumentNotFound(edition)
            : await QueueAsync(jobs, JobKinds.Delete, edition, new DeleteParameters(edition, null), wait, lifetime, cancellationToken);
    }

    private static async Task<IResult> DeleteVersionAsync(
        string book,
        string language,
        int version,
        bool? wait,
        DocumentCatalog catalog,
        JobStore jobs,
        IHostApplicationLifetime lifetime,
        CancellationToken cancellationToken)
    {
        if (InvalidEdition(book, language) is { } invalid)
        {
            return invalid;
        }

        var edition = $"{book}/{language}";
        var document = await catalog.GetAsync(edition, cancellationToken);
        if (document is null)
        {
            return DocumentNotFound(edition);
        }

        var entry = document.Versions.FirstOrDefault(v => v.Version == version);
        if (entry is null)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "The version was not found.",
                detail: $"'{edition}' has no version {version.ToString(CultureInfo.InvariantCulture)}.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.VersionNotFound });
        }

        if (entry.Served)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "The served version cannot be deleted.",
                detail: $"Version {version.ToString(CultureInfo.InvariantCulture)} is the served version of '{edition}'. Upload a new version first, or delete the document.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.VersionServed });
        }

        return await QueueAsync(jobs, JobKinds.Delete, edition, new DeleteParameters(edition, version), wait, lifetime, cancellationToken);
    }

    private static async Task<IResult> ReindexAsync(
        ReindexRequest request, bool? wait, JobStore jobs, IOptions<AiOptions> ai, IHostApplicationLifetime lifetime, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ConfigFile))
        {
            return Validation(Codes.InvalidConfiguration, "configFile", "configFile is required: a pipeline configuration file.");
        }

        try
        {
            _ = ReindexJobHandler.LoadTarget(request.ConfigFile, ai.Value);
        }
        catch (InvalidDataException ex)
        {
            return Validation(Codes.InvalidConfiguration, "configFile", ex.Message);
        }

        return await QueueAsync(jobs, JobKinds.Reindex, JobTargets.Reindex, new ReindexParameters(request.ConfigFile), wait, lifetime, cancellationToken);
    }

    private static async Task<IResult> ListJobsAsync(JobStore jobs, CancellationToken cancellationToken) =>
        TypedResults.Ok((await jobs.ListAsync(MaxJobs, cancellationToken)).Select(JobResponse.From).ToList());

    private static async Task<IResult> GetJobAsync(Guid id, JobStore jobs, CancellationToken cancellationToken) =>
        await jobs.GetAsync(id, cancellationToken) is { } job
            ? TypedResults.Ok(JobResponse.From(job))
            : TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "The job was not found.",
                detail: $"There is no job '{id}'.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.JobNotFound });

    /// <summary>
    /// Queues a job: 409 when the target has an active job; else 202 with the job, or with <paramref name="wait"/> the
    /// finished job (200; it waits with the application's stopping token, so a client that gives up does not stop it).
    /// </summary>
    private static async Task<IResult> QueueAsync(
        JobStore jobs, string kind, string target, object parameters, bool? wait, IHostApplicationLifetime lifetime, CancellationToken cancellationToken)
    {
        var enqueued = await jobs.EnqueueAsync(kind, target, JobTriggers.Admin, parameters, cancellationToken);
        if (!enqueued.Created)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "A job of this target is already queued or running.",
                detail: $"Job {enqueued.Job.Id} ({enqueued.Job.Kind}, {enqueued.Job.State}) works on '{target}'; try again when it has finished.",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.JobActive, ["jobId"] = enqueued.Job.Id });
        }

        if (wait != true)
        {
            return TypedResults.Accepted($"/api/admin/jobs/{enqueued.Job.Id}", JobResponse.From(enqueued.Job));
        }

        var finished = await jobs.WaitAsync(enqueued.Job.Id, lifetime.ApplicationStopping);
        return TypedResults.Ok(JobResponse.From(finished ?? enqueued.Job));
    }

    private static ValidationProblem? InvalidEdition(string book, string language) =>
        DocumentMarkdown.IsBookId(book) && DocumentMarkdown.IsLanguage(language)
            ? null
            : Validation(
                Codes.InvalidEdition,
                "edition",
                $"'{book}/{language}' is not an edition id: a book id (lower-case letters, digits and '-', at most 40 characters) and a two-letter language code.");

    private static ValidationProblem Validation(string code, string field, string message) =>
        TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [field] = [message] },
            title: "The request is invalid.",
            extensions: new Dictionary<string, object?> { ["code"] = code });

    private static ProblemHttpResult TooLarge(int max) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status413PayloadTooLarge,
            title: "The document is too large.",
            detail: $"The Markdown may have at most {max.ToString(CultureInfo.InvariantCulture)} bytes (Documents:MaxUploadBytes).",
            extensions: new Dictionary<string, object?> { ["code"] = Codes.DocumentTooLarge });

    private static ProblemHttpResult DocumentNotFound(string edition) =>
        TypedResults.Problem(
            statusCode: StatusCodes.Status404NotFound,
            title: "The document was not found.",
            detail: $"There is no document '{edition}'.",
            extensions: new Dictionary<string, object?> { ["code"] = Codes.DocumentNotFound });
}
