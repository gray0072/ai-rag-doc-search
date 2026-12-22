using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Documents;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Jobs;
using DocSearch.Infrastructure.Persistence;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>
/// The import of the books (spec 09 §3, spec 11 §4), the handler of the <c>import</c> job: the editions of the
/// configuration from the books folder become documents, through <see cref="DocumentIndexer"/>.
/// <list type="bullet">
/// <item>An edition without a document is added (version 1).</item>
/// <item>An edition whose file differs from the served version (content hash) gets a new version, which is served; the
/// version before it stays citable (I17; I14 replaced it).</item>
/// <item>An edition whose served version was uploaded is kept: the books folder does not overwrite an administrator's
/// version.</item>
/// <item>Every served document (uploaded ones too) gets the index of the configuration if it lacks it: same chunks and
/// vectors are kept, vectors of a known text are copied, only new texts are embedded.</item>
/// </list>
/// Idempotent: a second import of the same corpus writes nothing. It runs as a job, so one import runs at a time across
/// processes; <see cref="IndexStatus"/> keeps the state of the last import in this process.
/// </summary>
public sealed partial class BookImporter(
    ServicePipeline pipeline,
    IOptions<CorpusOptions> corpus,
    DocumentIndexer indexer,
    IndexIdentity identity,
    IndexStatus status,
    ILogger<BookImporter> logger) : IJobHandler
{
    public async Task<object?> RunAsync(JobRecord job, JobProgress progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(progress);
        try
        {
            status.Started();
            var report = await ImportAsync(progress, cancellationToken).ConfigureAwait(false);
            status.Succeeded(report);
            LogImported(
                logger, report.Configuration, report.DocumentsAdded, report.DocumentsUpdated, report.DocumentsUnchanged, report.ParagraphsWritten,
                report.ChunksWritten, report.ChunksKept, report.EmbeddingsWritten, report.EmbeddingsKept, report.EmbeddingsReused,
                report.Embedding.FromCache, report.Embedding.ProviderRequests, report.Embedding.CostUsd ?? 0, report.Seconds);
            return report;
        }
        catch (Exception ex)
        {
            status.Failed(ex.Message);
            throw;
        }
    }

    private async Task<ImportReport> ImportAsync(JobProgress progress, CancellationToken cancellationToken)
    {
        var config = pipeline.Config;
        var booksPath = corpus.Value.ResolveBooksPath();

        // The files of the configuration's editions: their text is stored with each version.
        var files = new List<(Edition Edition, string Markdown)>();
        foreach (var id in config.Editions)
        {
            var path = Path.Combine(booksPath, id.Replace('/', Path.DirectorySeparatorChar) + ".md");
            if (!File.Exists(path))
            {
                throw new InvalidDataException($"Configuration '{config.Name}': no edition '{id}' in the books folder '{corpus.Value.BooksPath}'.");
            }

            var markdown = await File.ReadAllTextAsync(path, cancellationToken).ConfigureAwait(false);
            files.Add((DocumentMarkdown.Parse(markdown, id, Path.GetRelativePath(Directory.GetCurrentDirectory(), path)), markdown));
        }

        var served = await indexer.ServedAsync(cancellationToken).ConfigureAwait(false);
        var works = new List<DocumentWork>();
        foreach (var (edition, markdown) in files)
        {
            var hash = DocumentIndexer.DocumentHash(edition);
            var current = served.GetValueOrDefault(edition.Id);
            if (current is null)
            {
                works.Add(new DocumentWork(edition, hash, markdown, DocumentOrigins.Corpus, null, NewVersion: true, DocumentOutcomes.Added));
            }
            else if (current.Origin == DocumentOrigins.Upload && current.ContentHash != hash)
            {
                var uploaded = await indexer.LoadEditionAsync(edition.Id, current, _ => null, cancellationToken).ConfigureAwait(false);
                works.Add(new DocumentWork(uploaded, current.ContentHash, null, current.Origin, current, NewVersion: false, DocumentOutcomes.KeptUpload));
            }
            else if (current.ContentHash != hash)
            {
                works.Add(new DocumentWork(edition, hash, markdown, DocumentOrigins.Corpus, current, NewVersion: true, DocumentOutcomes.Updated));
            }
            else
            {
                works.Add(new DocumentWork(edition, hash, markdown, current.Origin, current, NewVersion: false, DocumentOutcomes.Unchanged));
            }
        }

        // Documents that are not editions of the configuration (uploads of other books) get the configuration's index too.
        foreach (var (id, version) in served.Where(s => !config.Editions.Contains(s.Key)).OrderBy(s => s.Key, StringComparer.Ordinal))
        {
            var edition = await indexer.LoadEditionAsync(id, version, _ => null, cancellationToken).ConfigureAwait(false);
            works.Add(new DocumentWork(edition, version.ContentHash, null, version.Origin, version, NewVersion: false, DocumentOutcomes.Unchanged));
        }

        var run = await indexer.RunAsync(new IndexTarget(config, identity), works, progress, cancellationToken).ConfigureAwait(false);
        return new ImportReport(config.Name, identity.Chunking, identity.Model, identity.Dimensions, run.Documents, run.Embedding, run.Seconds);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Import of '{Configuration}': documents {Added} added, {Updated} updated, {Unchanged} unchanged; paragraphs {Paragraphs} written; "
            + "chunks {Chunks} written, {ChunksKept} kept; embeddings {Embeddings} written ({Reused} copied from stored vectors), {EmbeddingsKept} kept; "
            + "embedder: {FromCache} from the cache, {Requests} provider requests, {CostUsd} USD; {Seconds} s")]
    private static partial void LogImported(
        ILogger logger, string configuration, int added, int updated, int unchanged, int paragraphs, int chunks, int chunksKept, int embeddings,
        int embeddingsKept, int reused, int fromCache, int requests, decimal costUsd, double seconds);
}
