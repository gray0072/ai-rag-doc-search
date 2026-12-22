using System.Text;
using DocSearch.AI.Usage;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Jobs;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Pgvector;

namespace DocSearch.Infrastructure.Documents;

/// <summary>The index of one configuration: what is chunked and embedded (<see cref="Config"/>) and what the rows are stored under (<see cref="Identity"/>).</summary>
public sealed record IndexTarget(PipelineConfig Config, IndexIdentity Identity);

/// <summary>A stored version of a document, as the planning reads it.</summary>
/// <param name="DocumentId">The <c>documents</c> row.</param>
/// <param name="Version">1, 2, …</param>
/// <param name="ContentHash">SHA-256 of the edition's header and normalized text.</param>
/// <param name="Origin"><c>corpus</c> or <c>upload</c>.</param>
/// <param name="HasMarkdown">Whether the row has its source Markdown (rows written before I17 have none).</param>
public sealed record StoredVersion(Guid DocumentId, int Version, string ContentHash, string Origin, bool HasMarkdown);

/// <summary>
/// One document of an indexing run. <see cref="NewVersion"/>: write <see cref="Edition"/> as a new version and serve it.
/// Otherwise <see cref="Served"/> is the served version, whose content is <see cref="Edition"/>: make sure the index of
/// the target is complete for it (and store <see cref="Markdown"/> if the row has none).
/// </summary>
public sealed record DocumentWork(Edition Edition, string Hash, string? Markdown, string Origin, StoredVersion? Served, bool NewVersion, string Outcome);

/// <summary>The documents of an indexing run, the embedding calls and the time.</summary>
public sealed record IndexRun(IReadOnlyList<DocumentImport> Documents, EmbeddingUsage Embedding, double Seconds);

/// <summary>
/// Writes versions of documents and their index (I17, spec 11 §4), with the lab's code: the corpus parser, the chunker
/// and enrichment of <see cref="PipelineFactory"/>, <see cref="IndexEmbedder"/> over <see cref="Chunk.IndexText"/>.
/// <list type="number">
/// <item>Chunk and enrich every edition of the run with the target's configuration.</item>
/// <item>Plan each document, reading the database: a new version needs every chunk row and a vector for each; a served
/// version keeps its chunks when the chunker gives the same ids and hashes and its vectors when the embedded text has
/// the same hash.</item>
/// <item>Find the vectors that are needed in <c>chunk_embeddings</c> by <c>(model, dimensions, content_hash)</c>, the
/// hash of the exact embedded text: a vector depends only on that text and the model, not on the document, version or
/// chunking, so it is copied. Only the texts with no stored vector go to the embedder (the AI cache is in front of it).</item>
/// <item>Write each document in one transaction: the new version's rows and the switch of
/// <c>editions.served_document_id</c> together, so search sees the old version or the new one, never a mix.</item>
/// </list>
/// Singleton; each step takes a database context from its own scope. The caller makes sure only one run writes at a
/// time (the job queue runs one job at a time).
/// </summary>
public sealed class DocumentIndexer(IServiceScopeFactory scopes, IPipelineAi ai, TimeProvider timeProvider)
{
    /// <summary>The served version of every document, by edition id.</summary>
    public async Task<IReadOnlyDictionary<string, StoredVersion>> ServedAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var rows = await (
            from e in db.Editions.AsNoTracking()
            join d in db.Documents.AsNoTracking() on e.ServedDocumentId equals d.Id
            select new { e.Edition, d.Id, d.Version, d.ContentHash, d.Origin, HasMarkdown = d.Markdown != null })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows.ToDictionary(r => r.Edition, r => new StoredVersion(r.Id, r.Version, r.ContentHash, r.Origin, r.HasMarkdown), StringComparer.Ordinal);
    }

    /// <summary>The content of a stored version: its Markdown parsed, or the books folder's edition for a row without Markdown.</summary>
    public async Task<Edition> LoadEditionAsync(string edition, StoredVersion version, Func<string, Edition?> fromBooks, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(fromBooks);
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var markdown = await db.Documents.AsNoTracking().Where(d => d.Id == version.DocumentId).Select(d => d.Markdown)
            .SingleAsync(cancellationToken).ConfigureAwait(false);
        return markdown is not null
            ? DocumentMarkdown.Parse(markdown, edition, $"{edition} v{version.Version}")
            : fromBooks(edition) ?? throw new InvalidDataException($"'{edition}' v{version.Version} has no stored Markdown and is not in the books folder.");
    }

    /// <summary>Runs the plan, the vector lookup, the embedding and the writes for <paramref name="works"/>.</summary>
    public async Task<IndexRun> RunAsync(IndexTarget target, IReadOnlyList<DocumentWork> works, JobProgress? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(target);
        ArgumentNullException.ThrowIfNull(works);
        var started = timeProvider.GetTimestamp();
        // The calls of this run only (I19's scope follows the async flow): a search running at the same time is not counted.
        using var usage = AiUsageScope.Begin();
        var (config, identity) = target;

        // 1. Chunk and enrich exactly as the lab's index build does.
        progress?.Report("chunking", 0, works.Count);
        var editions = works.Select(w => w.Edition).ToList();
        IReadOnlyList<Chunk> chunks = [];
        if (editions.Count > 0)
        {
            var chunker = await PipelineFactory.CreateChunkerAsync(config, editions, ai, cancellationToken).ConfigureAwait(false);
            chunks = [.. editions.SelectMany(chunker.Split)];
            (chunks, _) = await PipelineFactory.EnrichAsync(config, editions, chunks, ai, cancellationToken).ConfigureAwait(false);
        }

        var chunksByEdition = chunks.ToLookup(c => c.Edition, StringComparer.Ordinal);

        // 2. A plan per document.
        var plans = new List<Plan>();
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            foreach (var work in works)
            {
                plans.Add(await PlanAsync(db, identity, work, [.. chunksByEdition[work.Edition.Id]], cancellationToken).ConfigureAwait(false));
            }
        }

        // 3. The vectors: copied from stored rows with the same embedded text, the rest embedded in one call.
        var needed = plans.SelectMany(p => p.NeedVectors).ToList();
        var vectors = new Dictionary<string, ReadOnlyMemory<float>>(StringComparer.Ordinal);
        var reused = new HashSet<string>(StringComparer.Ordinal);
        if (needed.Count > 0)
        {
            progress?.Report("embedding", 0, needed.Count);
            var hashes = needed.Select(c => EmbeddingHash(identity, c)).Distinct(StringComparer.Ordinal).ToList();
            foreach (var (hash, vector) in await StoredVectorsAsync(identity, hashes, cancellationToken).ConfigureAwait(false))
            {
                vectors[hash] = vector;
                reused.Add(hash);
            }

            var toEmbed = needed.DistinctBy(c => EmbeddingHash(identity, c), StringComparer.Ordinal)
                .Where(c => !vectors.ContainsKey(EmbeddingHash(identity, c)))
                .ToList();
            if (toEmbed.Count > 0)
            {
                var embedder = IndexEmbedder.Create(config, ai);
                var embedded = await embedder.EmbedDocumentsAsync([.. toEmbed.Select(c => c.IndexText)], cancellationToken).ConfigureAwait(false);
                for (var i = 0; i < toEmbed.Count; i++)
                {
                    vectors[EmbeddingHash(identity, toEmbed[i])] = embedded[i];
                }
            }
        }

        // 4. Write each document in its own transaction.
        var documents = new List<DocumentImport>();
        for (var i = 0; i < plans.Count; i++)
        {
            progress?.Report("writing", i, plans.Count);
            documents.Add(await WriteAsync(identity, plans[i], vectors, reused, cancellationToken).ConfigureAwait(false));
        }

        return new IndexRun(documents, Usage(identity, usage.Entries), Math.Round(timeProvider.GetElapsedTime(started).TotalSeconds, 3));
    }

    /// <summary>SHA-256 of the edition's header (title and metadata, sorted) and normalized text.</summary>
    public static string DocumentHash(Edition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var text = new StringBuilder();
        text.Append("title: ").Append(edition.Title).Append('\n');
        foreach (var (key, value) in edition.Metadata.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            text.Append(key).Append(": ").Append(value).Append('\n');
        }

        text.Append('\n').Append(edition.Text);
        return IndexIdentity.Hash(text.ToString());
    }

    /// <summary>SHA-256 of the exact text the vector is of: the index text with the profile's document prefix.</summary>
    private static string EmbeddingHash(IndexIdentity identity, Chunk chunk) => IndexIdentity.Hash(identity.FormatDocument(chunk.IndexText));

    private static async Task<Plan> PlanAsync(DocSearchDbContext db, IndexIdentity identity, DocumentWork work, IReadOnlyList<Chunk> chunks, CancellationToken cancellationToken)
    {
        var duplicate = chunks.GroupBy(c => c.Id, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidOperationException(
                $"Chunking '{identity.Chunking}' gives several entries with the id '{duplicate.Key}'; the service stores one row per chunk id.");
        }

        if (work.NewVersion)
        {
            var changes = work.Served is null ? null : await ParagraphChangesAsync(db, work.Served.DocumentId, work.Edition, cancellationToken).ConfigureAwait(false);
            return new Plan(work, chunks, StoredChunks: null, chunks, [], changes);
        }

        // The served version: keep its chunks if the chunker gives the same ones, and the vectors whose embedded text is the same.
        var documentId = work.Served!.DocumentId;
        var chunkRows = db.Chunks.AsNoTracking().Where(c => c.DocumentId == documentId && c.Chunking == identity.Chunking);
        var stored = await chunkRows
            .Select(c => new StoredChunk(c.Id, c.CorpusId, c.ContentHash))
            .ToDictionaryAsync(c => c.CorpusId, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        var sameChunks = stored.Count == chunks.Count
            && chunks.All(c => stored.TryGetValue(c.Id, out var s) && s.ContentHash == IndexIdentity.Hash(c.Text));
        if (!sameChunks)
        {
            return new Plan(work, chunks, StoredChunks: null, chunks, [], null);
        }

        var embeddings = await db.ChunkEmbeddings.AsNoTracking()
            .Where(e => e.Model == identity.Model && chunkRows.Any(c => c.Id == e.ChunkId))
            .Select(e => new StoredEmbedding(e.Id, e.ChunkId, e.Dimensions, e.ContentHash))
            .ToDictionaryAsync(e => e.ChunkId, cancellationToken).ConfigureAwait(false);
        var toEmbed = chunks.Where(c => !IsCurrent(identity, embeddings.GetValueOrDefault(stored[c.Id].Id), c)).ToList();
        var stale = toEmbed.Select(c => embeddings.GetValueOrDefault(stored[c.Id].Id)?.Id).OfType<Guid>().ToList();
        return new Plan(work, chunks, stored, toEmbed, stale, null);
    }

    private static bool IsCurrent(IndexIdentity identity, StoredEmbedding? embedding, Chunk chunk) =>
        embedding is not null && embedding.Dimensions == identity.Dimensions && embedding.ContentHash == EmbeddingHash(identity, chunk);

    /// <summary>The paragraphs of the new content against the served version, by corpus id and text hash.</summary>
    private static async Task<ParagraphChanges> ParagraphChangesAsync(DocSearchDbContext db, Guid served, Edition edition, CancellationToken cancellationToken)
    {
        var old = await db.Paragraphs.AsNoTracking().Where(p => p.DocumentId == served)
            .ToDictionaryAsync(p => p.CorpusId, p => p.ContentHash, StringComparer.Ordinal, cancellationToken).ConfigureAwait(false);
        int same = 0, changed = 0, added = 0;
        foreach (var paragraph in edition.Paragraphs)
        {
            if (!old.TryGetValue(paragraph.Id.ToString(), out var hash))
            {
                added++;
            }
            else if (hash == IndexIdentity.Hash(paragraph.Text))
            {
                same++;
            }
            else
            {
                changed++;
            }
        }

        return new ParagraphChanges(same, changed, added, old.Count - same - changed);
    }

    /// <summary>One stored vector per hash of the target's model and dimensions (any document, version or chunking).</summary>
    private async Task<IReadOnlyList<(string Hash, ReadOnlyMemory<float> Vector)>> StoredVectorsAsync(
        IndexIdentity identity, IReadOnlyList<string> hashes, CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var strategy = db.Database.CreateExecutionStrategy();
        return await strategy.ExecuteAsync(async ct =>
        {
            await db.Database.OpenConnectionAsync(ct).ConfigureAwait(false);
            try
            {
                await using var command = new NpgsqlCommand(
                    """
                    SELECT DISTINCT ON (content_hash) content_hash, vector
                    FROM docs.chunk_embeddings
                    WHERE model = @model AND dimensions = @dimensions AND content_hash = ANY(@hashes)
                    ORDER BY content_hash, id
                    """,
                    (NpgsqlConnection)db.Database.GetDbConnection());
                command.Parameters.Add(new NpgsqlParameter("model", identity.Model));
                command.Parameters.Add(new NpgsqlParameter("dimensions", identity.Dimensions));
                command.Parameters.Add(new NpgsqlParameter("hashes", hashes.ToArray()));
                await using var reader = await command.ExecuteReaderAsync(ct).ConfigureAwait(false);
                var rows = new List<(string, ReadOnlyMemory<float>)>();
                while (await reader.ReadAsync(ct).ConfigureAwait(false))
                {
                    rows.Add((reader.GetString(0), reader.GetFieldValue<Vector>(1).Memory));
                }

                return rows;
            }
            finally
            {
                await db.Database.CloseConnectionAsync().ConfigureAwait(false);
            }
        }, cancellationToken).ConfigureAwait(false);
    }

    private async Task<DocumentImport> WriteAsync(
        IndexIdentity identity, Plan plan, Dictionary<string, ReadOnlyMemory<float>> vectors, HashSet<string> reused, CancellationToken cancellationToken)
    {
        var work = plan.Work;
        var edition = work.Edition;
        var reusedCount = plan.NeedVectors.Count(c => reused.Contains(EmbeddingHash(identity, c)));
        var backfill = !work.NewVersion && work.Markdown is not null && work.Served is { HasMarkdown: false };
        if (!work.NewVersion && plan.StoredChunks is not null && plan.NeedVectors.Count == 0 && !backfill)
        {
            return new DocumentImport(edition.Id, work.Outcome, work.Served!.Version, 0, 0, 0, plan.Chunks.Count, 0, plan.Chunks.Count, 0, null);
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
            if (work.NewVersion)
            {
                var document = await AddVersionAsync(db, work, now, ct).ConfigureAwait(false);
                AddChunks(db, identity, document.Id, plan.Chunks, vectors, now);
                await db.SaveChangesAsync(ct).ConfigureAwait(false);
                await SwitchAsync(db, edition.Id, document.Id, now, ct).ConfigureAwait(false);
                result = new DocumentImport(
                    edition.Id, work.Outcome, document.Version, document.Chapters.Count, document.Paragraphs.Count, plan.Chunks.Count, 0,
                    plan.Chunks.Count, 0, reusedCount, plan.Changes);
            }
            else
            {
                var documentId = work.Served!.DocumentId;
                if (plan.StoredChunks is null)
                {
                    // The chunker gives other chunks for this chunking (a new chunking, or its code changed): they are replaced.
                    await db.Chunks.Where(c => c.DocumentId == documentId && c.Chunking == identity.Chunking).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    AddChunks(db, identity, documentId, plan.Chunks, vectors, now);
                    result = new DocumentImport(edition.Id, work.Outcome, work.Served.Version, 0, 0, plan.Chunks.Count, 0, plan.Chunks.Count, 0, reusedCount, null);
                }
                else
                {
                    // Same chunks: only the missing or stale vectors are written.
                    if (plan.StaleEmbeddings.Count > 0)
                    {
                        await db.ChunkEmbeddings.Where(e => plan.StaleEmbeddings.Contains(e.Id)).ExecuteDeleteAsync(ct).ConfigureAwait(false);
                    }

                    db.ChunkEmbeddings.AddRange(plan.NeedVectors.Select(c => NewEmbedding(identity, plan.StoredChunks[c.Id].Id, c, vectors, now)));
                    result = new DocumentImport(
                        edition.Id, work.Outcome, work.Served.Version, 0, 0, 0, plan.Chunks.Count, plan.NeedVectors.Count,
                        plan.Chunks.Count - plan.NeedVectors.Count, reusedCount, null);
                }

                if (backfill)
                {
                    await db.Documents.Where(d => d.Id == documentId && d.Markdown == null)
                        .ExecuteUpdateAsync(s => s.SetProperty(d => d.Markdown, work.Markdown), ct).ConfigureAwait(false);
                }

                await db.SaveChangesAsync(ct).ConfigureAwait(false);
            }

            await transaction.CommitAsync(ct).ConfigureAwait(false);
            return result;
        }, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Inserts the document row (if new) and the version with its chapters and paragraphs; the chunks come after.</summary>
    private static async Task<DocumentRecord> AddVersionAsync(DocSearchDbContext db, DocumentWork work, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var edition = work.Edition;
        if (!await db.Editions.AnyAsync(e => e.Edition == edition.Id, cancellationToken).ConfigureAwait(false))
        {
            // Served version null until the switch below: the two rows refer to each other.
            db.Editions.Add(new EditionRecord
            {
                Id = Guid.CreateVersion7(now),
                Edition = edition.Id,
                Book = edition.Book,
                Language = edition.Language,
                CreatedAt = now,
                UpdatedAt = now,
                // I18 (spec 12 §3): the books folder holds public-domain books; an upload stays private until an
                // administrator grants readers. A later version never changes the access list.
                IsPublic = work.Origin == DocumentOrigins.Corpus,
            });
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }

        var last = await db.Documents.Where(d => d.Edition == edition.Id).MaxAsync(d => (int?)d.Version, cancellationToken).ConfigureAwait(false);
        var document = NewDocument(edition, work, (last ?? 0) + 1, now);
        db.Documents.Add(document);
        return document;
    }

    /// <summary>Serves <paramref name="documentId"/>: the edition row points at it, the version it replaces is retired. Same transaction as the writes.</summary>
    private static async Task SwitchAsync(DocSearchDbContext db, string edition, Guid documentId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var previous = await db.Editions.Where(e => e.Edition == edition).Select(e => e.ServedDocumentId).SingleAsync(cancellationToken).ConfigureAwait(false);
        if (previous is { } old)
        {
            await db.Documents.Where(d => d.Id == old).ExecuteUpdateAsync(s => s.SetProperty(d => d.RetiredAt, now), cancellationToken).ConfigureAwait(false);
        }

        await db.Editions.Where(e => e.Edition == edition)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.ServedDocumentId, documentId).SetProperty(e => e.UpdatedAt, now), cancellationToken)
            .ConfigureAwait(false);
    }

    private static DocumentRecord NewDocument(Edition edition, DocumentWork work, int version, DateTimeOffset now)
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
            Version = version,
            ContentHash = work.Hash,
            ImportedAt = now,
            Origin = work.Origin,
            Markdown = work.Markdown,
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
                    ContentHash = IndexIdentity.Hash(paragraph.Text),
                };
                row.Paragraphs.Add(p);
                document.Paragraphs.Add(p);
            }

            document.Chapters.Add(row);
        }

        return document;
    }

    private static void AddChunks(
        DocSearchDbContext db, IndexIdentity identity, Guid documentId, IReadOnlyList<Chunk> chunks, Dictionary<string, ReadOnlyMemory<float>> vectors, DateTimeOffset now)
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
            row.Embeddings.Add(NewEmbedding(identity, row.Id, chunk, vectors, now));
            db.Chunks.Add(row);
        }
    }

    private static ChunkEmbeddingRecord NewEmbedding(
        IndexIdentity identity, Guid chunkId, Chunk chunk, Dictionary<string, ReadOnlyMemory<float>> vectors, DateTimeOffset now)
    {
        var hash = EmbeddingHash(identity, chunk);
        var vector = vectors[hash];
        return new ChunkEmbeddingRecord
        {
            Id = Guid.CreateVersion7(now),
            ChunkId = chunkId,
            Model = identity.Model,
            Dimensions = vector.Length,
            ContentHash = hash,
            Vector = new Vector(vector),
            CreatedAt = now,
        };
    }

    /// <summary>The embedding calls of the target's profile among the run's <paramref name="recorded"/> calls.</summary>
    private static EmbeddingUsage Usage(IndexIdentity identity, IReadOnlyList<AiUsageEntry> recorded)
    {
        var entries = recorded
            .Where(e => e.Operation == AiOperation.Embedding && string.Equals(e.Profile, identity.EmbeddingProfile, StringComparison.OrdinalIgnoreCase))
            .ToList();
        return new EmbeddingUsage(
            entries.Sum(e => e.Items),
            entries.Sum(e => e.CachedItems),
            entries.Sum(e => e.Requests),
            entries.Sum(e => e.InputTokens),
            entries.Any(e => e.CostUsd is not null) ? entries.Sum(e => e.CostUsd ?? 0) : null);
    }

    private sealed record StoredEmbedding(Guid Id, Guid ChunkId, int Dimensions, string ContentHash);

    private sealed record StoredChunk(Guid Id, string CorpusId, string ContentHash);

    /// <summary>
    /// What to write for one document. New version: every chunk, each with a vector. Served version:
    /// <see cref="StoredChunks"/> null replaces the chunks of the target's chunking; else only <see cref="NeedVectors"/>
    /// get new vectors (replacing <see cref="StaleEmbeddings"/>).
    /// </summary>
    private sealed record Plan(
        DocumentWork Work,
        IReadOnlyList<Chunk> Chunks,
        IReadOnlyDictionary<string, StoredChunk>? StoredChunks,
        IReadOnlyList<Chunk> NeedVectors,
        IReadOnlyList<Guid> StaleEmbeddings,
        ParagraphChanges? Changes);
}
