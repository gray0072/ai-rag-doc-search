using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DocSearch.Infrastructure.Ingestion;

/// <summary>The state of the imports since the process started.</summary>
public enum ImportState
{
    /// <summary>No import ran in this process (the database may still hold an index from an earlier run).</summary>
    NotStarted,

    Running,

    /// <summary>The last import succeeded.</summary>
    Succeeded,

    /// <summary>The last import failed; the database keeps what earlier imports wrote (each document is written in one transaction).</summary>
    Failed,
}

/// <summary>Rows of the configuration's index: served documents with chunks of its chunking, their chunks and embeddings.</summary>
public sealed record IndexCounts(int Documents, int Chunks, int Embeddings)
{
    /// <summary>Every chunk has its vector, and there is at least one: the search can run.</summary>
    public bool Ready => Chunks > 0 && Embeddings == Chunks;
}

/// <summary>
/// The index status the search reads (spec 09 §3, §4): the state of the last import in this process and the rows in the
/// database for the configuration's <see cref="IndexIdentity"/>. The search answers 503 <c>indexNotReady</c> while
/// <see cref="IsReadyAsync"/> is false. A failed startup import leaves the API running; the next successful import (or
/// an index already in the database) makes it ready. Thread-safe singleton.
/// </summary>
public sealed class IndexStatus(IndexIdentity identity, TimeProvider timeProvider)
{
    private readonly Lock _lock = new();
    private volatile bool _ready;

    public ImportState State { get; private set; } = ImportState.NotStarted;

    public DateTimeOffset? ChangedAt { get; private set; }

    /// <summary>The report of the last successful import.</summary>
    public ImportReport? LastReport { get; private set; }

    /// <summary>The error of the last failed import.</summary>
    public string? LastError { get; private set; }

    /// <summary>
    /// Whether the database holds the configuration's index (chunks, every one with its vector). Once true it stays true:
    /// imports never leave a document half-written, and a new version is served in the transaction that writes its index.
    /// </summary>
    public async Task<bool> IsReadyAsync(DocSearchDbContext db, CancellationToken cancellationToken)
    {
        if (_ready)
        {
            return true;
        }

        var counts = await CountAsync(db, identity, cancellationToken).ConfigureAwait(false);
        _ready = counts.Ready;
        return _ready;
    }

    /// <summary>Rows of <paramref name="identity"/>'s chunking and model, over the served versions of the documents (I17).</summary>
    public static async Task<IndexCounts> CountAsync(DocSearchDbContext db, IndexIdentity identity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(identity);
        var served = db.Editions.Where(e => e.ServedDocumentId != null).Select(e => e.ServedDocumentId!.Value);
        var chunks = db.Chunks.Where(c => c.Chunking == identity.Chunking && served.Contains(c.DocumentId));
        var documents = await chunks.Select(c => c.DocumentId).Distinct().CountAsync(cancellationToken).ConfigureAwait(false);
        var chunkCount = await chunks.CountAsync(cancellationToken).ConfigureAwait(false);
        var embeddings = await db.ChunkEmbeddings
            .Where(e => e.Model == identity.Model && e.Dimensions == identity.Dimensions && chunks.Any(c => c.Id == e.ChunkId))
            .CountAsync(cancellationToken).ConfigureAwait(false);
        return new IndexCounts(documents, chunkCount, embeddings);
    }

    internal void Started() => Set(ImportState.Running, null, null);

    internal void Succeeded(ImportReport report)
    {
        Set(ImportState.Succeeded, report, null);
        _ready = report.Documents.Count > 0 || _ready;
    }

    internal void Failed(string error) => Set(ImportState.Failed, LastReport, error);

    private void Set(ImportState state, ImportReport? report, string? error)
    {
        lock (_lock)
        {
            State = state;
            LastReport = report ?? LastReport;
            LastError = error;
            ChangedAt = timeProvider.GetUtcNow();
        }
    }
}
