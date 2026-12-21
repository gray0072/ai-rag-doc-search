using System.Text;
using DocSearch.AI.Usage;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Pgvector;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>
/// The import of the books (spec 09 §3): the editions of the configuration → documents, chapters, paragraphs, chunks and
/// embeddings, with the code the lab uses (corpus loader, <see cref="PipelineFactory"/> chunker and enrichment,
/// <see cref="IndexEmbedder"/> over the chunks' <see cref="Chunk.IndexText"/>, so the embedding cache keys are the
/// lab's and the corpus is not paid for again).
/// <para>
/// Idempotent by content hash: a document with the same hash keeps its rows; its chunks are kept when the chunker gives
/// the same ids and hashes, its vectors when the embedded text has the same hash. A changed document is replaced.
/// Everything is computed (and embedded) first; then each document is written in one transaction, so a failure leaves
/// the database as it was for that document. One import at a time: <see cref="TryImportAsync"/> returns null while
/// another runs (the endpoint answers 409).
/// </para>
/// </summary>
public sealed partial class BookImporter(
    IServiceScopeFactory scopes,
    ServicePipeline pipeline,
    IOptions<CorpusOptions> corpus,
    IPipelineAi ai,
    IndexIdentity identity,
    IndexStatus status,
    TimeProvider timeProvider,
    ILogger<BookImporter> logger) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);

    /// <summary>Whether an import is running now.</summary>
    public bool IsRunning => _gate.CurrentCount == 0;

    /// <summary>Runs an import, or returns null at once when another import is running.</summary>
    public async Task<ImportReport?> TryImportAsync(CancellationToken cancellationToken)
    {
        if (!await _gate.WaitAsync(0, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        try
        {
            status.Started();
            var report = await ImportAsync(cancellationToken).ConfigureAwait(false);
            status.Succeeded(report);
            LogImported(
                logger, report.Configuration, report.DocumentsAdded, report.DocumentsReplaced, report.DocumentsUnchanged, report.ParagraphsWritten,
                report.ChunksWritten, report.ChunksKept, report.EmbeddingsWritten, report.EmbeddingsKept, report.Embedding.FromCache,
                report.Embedding.ProviderRequests, report.Embedding.CostUsd ?? 0, report.Seconds);
            return report;
        }
        catch (Exception ex)
        {
            status.Failed(ex.Message);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task<ImportReport> ImportAsync(CancellationToken cancellationToken)
    {
        var started = timeProvider.GetTimestamp();
        var ledgerMark = ai.Providers.Ledger.Entries.Count;
        var config = pipeline.Config;

        // 1. The editions of the configuration, chunked and enriched exactly as the lab's index build does.
        var books = await BookCorpus.LoadAsync(corpus.Value.ResolveBooksPath(), cancellationToken).ConfigureAwait(false);
        var editions = config.Editions
            .Select(id => books.FindEdition(id)
                ?? throw new InvalidDataException($"Configuration '{config.Name}': no edition '{id}' in the books folder '{corpus.Value.BooksPath}'."))
            .ToList();
        var chunker = await PipelineFactory.CreateChunkerAsync(config, editions, ai, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<Chunk> chunks = [.. editions.SelectMany(chunker.Split)];
        (chunks, _) = await PipelineFactory.EnrichAsync(config, editions, chunks, ai, cancellationToken).ConfigureAwait(false);
        var chunksByEdition = chunks.ToLookup(c => c.Edition, StringComparer.Ordinal);

        // 2. A plan per document: what is in the database, what has to be written.
        var plans = new List<DocumentPlan>();
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            foreach (var edition in editions)
            {
                plans.Add(await PlanAsync(db, edition, [.. chunksByEdition[edition.Id]], cancellationToken).ConfigureAwait(false));
            }
        }

        // 3. Embed what has no stored vector, in one call: the cached embedder reads the lab's vectors and batches the rest.
        var toEmbed = plans.SelectMany(p => p.ToEmbed).ToList();
        var vectors = new Dictionary<Chunk, ReadOnlyMemory<float>>(ReferenceEqualityComparer.Instance);
        if (toEmbed.Count > 0)
        {
            var embedder = IndexEmbedder.Create(config, ai);
            var embedded = await embedder.EmbedDocumentsAsync([.. toEmbed.Select(c => c.IndexText)], cancellationToken).ConfigureAwait(false);
            for (var i = 0; i < toEmbed.Count; i++)
            {
                vectors[toEmbed[i]] = embedded[i];
            }
        }

        // 4. Write each document in its own transaction.
        var documents = new List<DocumentImport>();
        foreach (var plan in plans)
        {
            documents.Add(await WriteAsync(plan, vectors, cancellationToken).ConfigureAwait(false));
        }

        return new ImportReport(
            config.Name, identity.Chunking, identity.Model, identity.Dimensions, documents, Usage(ledgerMark),
            Math.Round(timeProvider.GetElapsedTime(started).TotalSeconds, 3));
    }

    private async Task<DocumentPlan> PlanAsync(DocSearchDbContext db, Edition edition, IReadOnlyList<Chunk> chunks, CancellationToken cancellationToken)
    {
        var duplicate = chunks.GroupBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"Chunking '{identity.Chunking}' gives several entries with the id '{duplicate.Key}'; the service stores one row per chunk id.");
        }

        var hash = DocumentHash(edition);
        var existing = await db.Documents.AsNoTracking()
            .Where(d => d.Edition == edition.Id && d.Version == 1)
            .Select(d => new { d.Id, d.ContentHash })
            .SingleOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.ContentHash != hash)
        {
            return new DocumentPlan(edition, hash, existing?.Id, NewDocument: true, chunks, StoredChunks: null, chunks, []);
        }

        // Same document: keep its chunks if the chunker gives the same ones, and the vectors whose embedded text is the same.
        var chunkRows = db.Chunks.AsNoTracking().Where(c => c.DocumentId == existing.Id && c.Chunking == identity.Chunking);
        var stored = await chunkRows
            .Select(c => new StoredChunk(c.Id, c.CorpusId, c.ContentHash))
            .ToDictionaryAsync(c => c.CorpusId, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var sameChunks = stored.Count == chunks.Count
            && chunks.All(c => stored.TryGetValue(c.Id, out var s) && s.ContentHash == IndexIdentity.Hash(c.Text));
        if (!sameChunks)
        {
            return new DocumentPlan(edition, hash, existing.Id, NewDocument: false, chunks, StoredChunks: null, chunks, []);
        }

        var embeddings = await db.ChunkEmbeddings.AsNoTracking()
            .Where(e => e.Model == identity.Model && chunkRows.Any(c => c.Id == e.ChunkId))
            .Select(e => new StoredEmbedding(e.Id, e.ChunkId, e.Dimensions, e.ContentHash))
            .ToDictionaryAsync(e => e.ChunkId, cancellationToken).ConfigureAwait(false);
        var toEmbed = chunks.Where(c => !IsCurrent(embeddings.GetValueOrDefault(stored[c.Id].Id), c)).ToList();
        var stale = toEmbed.Select(c => embeddings.GetValueOrDefault(stored[c.Id].Id)?.Id).OfType<Guid>().ToList();
        return new DocumentPlan(edition, hash, existing.Id, NewDocument: false, chunks, stored, toEmbed, stale);
    }

    private bool IsCurrent(StoredEmbedding? embedding, Chunk chunk) =>
        embedding is not null && embedding.Dimensions == identity.Dimensions && embedding.ContentHash == EmbeddingHash(chunk);

    private async Task<DocumentImport> WriteAsync(DocumentPlan plan, Dictionary<Chunk, ReadOnlyMemory<float>> vectors, CancellationToken cancellationToken)
    {
        var edition = plan.Edition;
        if (!plan.NewDocument && plan.StoredChunks is not null && plan.ToEmbed.Count == 0)
        {
            return new DocumentImport(edition.Id, DocumentOutcomes.Unchanged, 0, 0, 0, plan.Chunks.Count, 0, plan.Chunks.Count);
        }

        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();

        // The retrying execution strategy (Aspire) replays the whole delegate, so the rows are built inside it.
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(ct).ConfigureAwait(false);
            var now = timeProvider.GetUtcNow();
            DocumentImport result;
            if (plan.NewDocument)
            {
                if (plan.ExistingId is { } old)
                {
                    // Cascade: chapters, paragraphs, chunks and embeddings go with the document.
                    await db.Documents.Where(d => d.Id == old).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                }

                var document = NewDocument(edition, plan.Hash, now);
                AddChunks(document.Id, plan.Chunks, vectors, now, db);
                db.Documents.Add(document);
                result = new DocumentImport(
                    edition.Id, plan.ExistingId is null ? DocumentOutcomes.Added : DocumentOutcomes.Replaced, document.Chapters.Count,
                    document.Paragraphs.Count, plan.Chunks.Count, 0, plan.Chunks.Count, 0);
            }
            else if (plan.StoredChunks is null)
            {
                // Same document, but the chunker gives other chunks (its code changed): the chunks of this chunking are replaced.
                var documentId = plan.ExistingId!.Value;
                await db.Chunks.Where(c => c.DocumentId == documentId && c.Chunking == identity.Chunking).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                AddChunks(documentId, plan.Chunks, vectors, now, db);
                result = new DocumentImport(edition.Id, DocumentOutcomes.Unchanged, 0, 0, plan.Chunks.Count, 0, plan.Chunks.Count, 0);
            }
            else
            {
                // Same chunks: only the missing or stale vectors are written.
                if (plan.StaleEmbeddings.Count > 0)
                {
                    await db.ChunkEmbeddings.Where(e => plan.StaleEmbeddings.Contains(e.Id)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                }

                db.ChunkEmbeddings.AddRange(plan.ToEmbed.Select(c => NewEmbedding(plan.StoredChunks[c.Id].Id, c, vectors[c], now)));
                result = new DocumentImport(
                    edition.Id, DocumentOutcomes.Unchanged, 0, 0, 0, plan.Chunks.Count, plan.ToEmbed.Count, plan.Chunks.Count - plan.ToEmbed.Count);
            }

            await db.SaveChangesAsync(ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            return result;
        }, cancellationToken).ConfigureAwait(false);
    }

    private static DocumentRecord NewDocument(Edition edition, string hash, DateTimeOffset now)
    {
        var document = new DocumentRecord
        {
            Id = Guid.CreateVersion7(now),
            Book = edition.Book,
            Edition = edition.Id,
            Language = edition.Language,
            Title = edition.Title,
            Author = edition.Author,
            Translator = edition.Translator,
            Source = edition.Source,
            License = edition.License,
            Version = 1,
            ContentHash = hash,
            ImportedAt = now,
        };
        foreach (var chapter in edition.Chapters)
        {
            var row = new ChapterRecord
            {
                Id = Guid.CreateVersion7(now),
                DocumentId = document.Id,
                CorpusId = chapter.Id,
                Number = chapter.Number,
                Title = chapter.Title,
                StartOffset = chapter.Start,
                EndOffset = chapter.End,
            };
            foreach (var paragraph in chapter.Paragraphs)
            {
                var p = new ParagraphRecord
                {
                    Id = Guid.CreateVersion7(now),
                    DocumentId = document.Id,
                    ChapterId = row.Id,
                    CorpusId = paragraph.Id.ToString(),
                    Ordinal = paragraph.Ordinal,
                    Kind = paragraph.Kind,
                    Text = paragraph.Text,
                    StartOffset = paragraph.Start,
                    EndOffset = paragraph.End,
                };
                row.Paragraphs.Add(p);
                document.Paragraphs.Add(p);
            }

            document.Chapters.Add(row);
        }

        return document;
    }

    private void AddChunks(Guid documentId, IReadOnlyList<Chunk> chunks, Dictionary<Chunk, ReadOnlyMemory<float>> vectors, DateTimeOffset now, DocSearchDbContext db)
    {
        for (var i = 0; i < chunks.Count; i++)
        {
            var chunk = chunks[i];
            var row = new ChunkRecord
            {
                Id = Guid.CreateVersion7(now),
                DocumentId = documentId,
                Chunking = identity.Chunking,
                CorpusId = chunk.Id,
                Chapter = chunk.Chapter,
                Ordinal = i,
                Text = chunk.Text,
                Tokens = chunk.Tokens,
                ParagraphIds = [.. chunk.Paragraphs.Select(p => p.ToString())],
                StartOffset = chunk.Start,
                EndOffset = chunk.End,
                ContentHash = IndexIdentity.Hash(chunk.Text),
            };
            row.Embeddings.Add(NewEmbedding(row.Id, chunk, vectors[chunk], now));
            db.Chunks.Add(row);
        }
    }

    private ChunkEmbeddingRecord NewEmbedding(Guid chunkId, Chunk chunk, ReadOnlyMemory<float> vector, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        ChunkId = chunkId,
        Model = identity.Model,
        Dimensions = vector.Length,
        ContentHash = EmbeddingHash(chunk),
        Vector = new Vector(vector),
        CreatedAt = now,
    };

    /// <summary>SHA-256 of the exact text the vector is of: the index text with the profile's document prefix.</summary>
    private string EmbeddingHash(Chunk chunk) => IndexIdentity.Hash(identity.FormatDocument(chunk.IndexText));

    /// <summary>SHA-256 of the edition's header (title and metadata, sorted) and normalized text.</summary>
    internal static string DocumentHash(Edition edition)
    {
        var text = new StringBuilder();
        text.Append("title: ").Append(edition.Title).Append('\n');
        foreach (var (key, value) in edition.Metadata.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            text.Append(key).Append(": ").Append(value).Append('\n');
        }

        text.Append('\n').Append(edition.Text);
        return IndexIdentity.Hash(text.ToString());
    }

    /// <summary>The embedding calls since <paramref name="mark"/> (a search running at the same time adds its query embeddings).</summary>
    private EmbeddingUsage Usage(int mark)
    {
        var entries = ai.Providers.Ledger.Entries.Skip(mark)
            .Where(e => e.Operation == AiOperation.Embedding && string.Equals(e.Profile, identity.EmbeddingProfile, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return new EmbeddingUsage(
            entries.Sum(e => e.Items),
            entries.Sum(e => e.CachedItems),
            entries.Sum(e => e.Requests),
            entries.Sum(e => e.InputTokens),
            entries.Any(e => e.CostUsd is not null) ? entries.Sum(e => e.CostUsd ?? 0) : null);
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Import of '{Configuration}': documents {Added} added, {Replaced} replaced, {Unchanged} unchanged; paragraphs {Paragraphs} written; "
            + "chunks {Chunks} written, {ChunksKept} kept; embeddings {Embeddings} written, {EmbeddingsKept} kept ({FromCache} from the cache, "
            + "{Requests} provider requests, {CostUsd} USD); {Seconds} s")]
    private static partial void LogImported(
        ILogger logger, string configuration, int added, int replaced, int unchanged, int paragraphs, int chunks, int chunksKept, int embeddings,
        int embeddingsKept, int fromCache, int requests, decimal costUsd, double seconds);

    private sealed record StoredEmbedding(Guid Id, Guid ChunkId, int Dimensions, string ContentHash);

    private sealed record StoredChunk(Guid Id, string CorpusId, string ContentHash);

    /// <summary>
    /// What to write for one edition. <see cref="NewDocument"/>: insert the document (deleting <see cref="ExistingId"/>
    /// first, if any). Otherwise the document stays; <see cref="StoredChunks"/> null: its chunks of this chunking are
    /// replaced; else only <see cref="ToEmbed"/> get new vectors (replacing <see cref="StaleEmbeddings"/>).
    /// </summary>
    private sealed record DocumentPlan(
        Edition Edition,
        string Hash,
        Guid? ExistingId,
        bool NewDocument,
        IReadOnlyList<Chunk> Chunks,
        IReadOnlyDictionary<string, StoredChunk>? StoredChunks,
        IReadOnlyList<Chunk> ToEmbed,
        IReadOnlyList<Guid> StaleEmbeddings);
}
