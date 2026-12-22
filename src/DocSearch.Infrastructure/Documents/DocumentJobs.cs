using System.Text.Json;
using DocSearch.AI.Providers;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Jobs;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Documents;

/// <summary>Parameters of an <c>upload</c> job: the edition and its Markdown (already validated by the endpoint).</summary>
public sealed record UploadParameters(string Edition, string Markdown);

/// <summary>Parameters of a <c>reindex</c> job: the configuration file to index side by side (spec 11 §5).</summary>
public sealed record ReindexParameters(string ConfigFile);

/// <summary>Parameters of a <c>delete</c> job: a document, or one of its versions.</summary>
public sealed record DeleteParameters(string Edition, int? Version);

/// <summary>The result of a <c>delete</c> job.</summary>
/// <param name="Edition">The document.</param>
/// <param name="Version">The deleted version; null when the whole document was deleted.</param>
/// <param name="VersionsDeleted">Versions removed (with their chapters, paragraphs, chunks and embeddings).</param>
public sealed record DeleteResult(string Edition, int? Version, int VersionsDeleted);

/// <summary>
/// An <c>upload</c> job (spec 11 §4): the Markdown becomes a new version of its edition and is served, unless it has the
/// served version's content (outcome <c>unchanged</c>; the index is still made complete). Only chunks whose embedded
/// text is new are embedded.
/// </summary>
internal sealed class UploadJobHandler(ServicePipeline pipeline, DocumentIndexer indexer, IndexIdentity identity) : IJobHandler
{
    public async Task<object?> RunAsync(JobRecord job, JobProgress progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var parameters = JsonSerializer.Deserialize<UploadParameters>(job.Parameters, JobStore.Json)
            ?? throw new InvalidDataException("The job has no parameters.");
        var edition = DocumentMarkdown.Parse(parameters.Markdown, parameters.Edition, $"{parameters.Edition} (upload)");
        var hash = DocumentIndexer.DocumentHash(edition);
        var served = (await indexer.ServedAsync(cancellationToken).ConfigureAwait(false)).GetValueOrDefault(edition.Id);
        var work = served is null
            ? new DocumentWork(edition, hash, parameters.Markdown, DocumentOrigins.Upload, null, NewVersion: true, DocumentOutcomes.Added)
            : served.ContentHash == hash
                ? new DocumentWork(edition, hash, parameters.Markdown, served.Origin, served, NewVersion: false, DocumentOutcomes.Unchanged)
                : new DocumentWork(edition, hash, parameters.Markdown, DocumentOrigins.Upload, served, NewVersion: true, DocumentOutcomes.Updated);
        var config = pipeline.Config;
        var run = await indexer.RunAsync(new IndexTarget(config, identity), [work], progress, cancellationToken).ConfigureAwait(false);
        return new ImportReport(config.Name, identity.Chunking, identity.Model, identity.Dimensions, run.Documents, run.Embedding, run.Seconds);
    }
}

/// <summary>
/// A <c>reindex</c> job (spec 11 §5): the index of another configuration file (another chunking or embedding model) for
/// every served version, written next to the served index under its own <see cref="IndexIdentity"/>. The search keeps
/// using the service's configuration; switching is a change of <c>Pipeline:ConfigFile</c> and a restart, and the new
/// index is complete by then. Vectors of texts already embedded with the same model are copied.
/// </summary>
public sealed class ReindexJobHandler(DocumentIndexer indexer, IOptions<AiOptions> ai) : IJobHandler
{
    public async Task<object?> RunAsync(JobRecord job, JobProgress progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var parameters = JsonSerializer.Deserialize<ReindexParameters>(job.Parameters, JobStore.Json)
            ?? throw new InvalidDataException("The job has no parameters.");
        var config = LoadTarget(parameters.ConfigFile, ai.Value);
        var identity = IndexIdentity.For(config, ai.Value);
        var works = new List<DocumentWork>();
        foreach (var (id, version) in (await indexer.ServedAsync(cancellationToken).ConfigureAwait(false)).OrderBy(s => s.Key, StringComparer.Ordinal))
        {
            var edition = await indexer.LoadEditionAsync(id, version, _ => null, cancellationToken).ConfigureAwait(false);
            works.Add(new DocumentWork(edition, version.ContentHash, null, version.Origin, version, NewVersion: false, DocumentOutcomes.Unchanged));
        }

        var run = await indexer.RunAsync(new IndexTarget(config, identity), works, progress, cancellationToken).ConfigureAwait(false);
        return new ImportReport(config.Name, identity.Chunking, identity.Model, identity.Dimensions, run.Documents, run.Embedding, run.Seconds);
    }

    /// <summary>
    /// Loads a configuration file to re-index with: it must be a file the service could run (the checks of
    /// <see cref="ServicePipeline.Check"/>), since it is meant to become <c>Pipeline:ConfigFile</c>.
    /// </summary>
    /// <exception cref="InvalidDataException">The file cannot be read or the service cannot run it.</exception>
    public static PipelineConfig LoadTarget(string configFile, AiOptions ai)
    {
        PipelineConfig config;
        try
        {
            config = PipelineConfigLoader.Load(RepositoryPaths.Resolve(configFile));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException)
        {
            throw new InvalidDataException($"'{configFile}': {ex.Message}", ex);
        }

        var errors = ServicePipeline.Check(config, ai);
        if (config.Index.Embedding is null)
        {
            errors = [.. errors, "it has no index.embedding; the service stores vectors."];
        }

        return errors.Count == 0 ? config : throw new InvalidDataException($"'{configFile}': " + string.Join(" ", errors));
    }
}

/// <summary>
/// A <c>delete</c> job (spec 11 §4): a whole document (the edition row; its versions and their rows go by cascade), or
/// one version that is not served. A served version cannot be deleted alone: the database refuses it too
/// (<c>editions.served_document_id</c>, ON DELETE NO ACTION).
/// </summary>
internal sealed class DeleteJobHandler(DocSearchDbContext db) : IJobHandler
{
    public async Task<object?> RunAsync(JobRecord job, JobProgress progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(job);
        var parameters = JsonSerializer.Deserialize<DeleteParameters>(job.Parameters, JobStore.Json)
            ?? throw new InvalidDataException("The job has no parameters.");
        if (parameters.Version is not { } version)
        {
            var versions = await db.Documents.CountAsync(d => d.Edition == parameters.Edition, cancellationToken).ConfigureAwait(false);
            await db.Editions.Where(e => e.Edition == parameters.Edition).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
            return new DeleteResult(parameters.Edition, null, versions);
        }

        var served = await db.Editions.Where(e => e.Edition == parameters.Edition).Select(e => e.ServedDocumentId).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        var deleted = await db.Documents
            .Where(d => d.Edition == parameters.Edition && d.Version == version && d.Id != served)
            .ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false);
        return deleted == 1
            ? new DeleteResult(parameters.Edition, version, 1)
            : throw new InvalidOperationException($"'{parameters.Edition}' has no version {version} that is not served.");
    }
}
