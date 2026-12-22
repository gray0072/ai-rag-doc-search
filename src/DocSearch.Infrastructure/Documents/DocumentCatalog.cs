using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DocSearch.Infrastructure.Documents;

/// <summary>A document in the admin list.</summary>
public sealed record DocumentEntry(
    string Edition, string Book, string Language, string Title, int? ServedVersion, string? Origin, int Versions, DateTimeOffset UpdatedAt);

/// <summary>A version of a document, with its rows of the service's index.</summary>
public sealed record DocumentVersionEntry(
    int Version,
    bool Served,
    string Origin,
    string Title,
    string ContentHash,
    DateTimeOffset ImportedAt,
    DateTimeOffset? RetiredAt,
    int Chapters,
    int Paragraphs,
    int Chunks,
    int Embeddings);

/// <summary>A document with its versions, newest first.</summary>
public sealed record DocumentDetails(string Edition, string Book, string Language, int? ServedVersion, IReadOnlyList<DocumentVersionEntry> Versions);

/// <summary>
/// Reads the documents and their versions for the admin endpoints (spec 11 §6). The chunk and embedding counts are those
/// of the service's <see cref="IndexIdentity"/>. Scoped.
/// </summary>
public sealed class DocumentCatalog(DocSearchDbContext db, IndexIdentity identity)
{
    public async Task<IReadOnlyList<DocumentEntry>> ListAsync(CancellationToken cancellationToken) =>
        await (
            from e in db.Editions.AsNoTracking()
            join d in db.Documents.AsNoTracking() on e.ServedDocumentId equals d.Id into served
            from d in served.DefaultIfEmpty()
            orderby e.Edition
            select new DocumentEntry(
                e.Edition,
                e.Book,
                e.Language,
                d == null ? e.Edition : d.Title,
                d == null ? null : d.Version,
                d == null ? null : d.Origin,
                db.Documents.Count(x => x.Edition == e.Edition),
                e.UpdatedAt))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <summary>The document of <paramref name="edition"/>; null when there is none.</summary>
    public async Task<DocumentDetails?> GetAsync(string edition, CancellationToken cancellationToken)
    {
        var document = await db.Editions.AsNoTracking().FirstOrDefaultAsync(e => e.Edition == edition, cancellationToken).ConfigureAwait(false);
        if (document is null)
        {
            return null;
        }

        var versions = await db.Documents.AsNoTracking()
            .Where(d => d.Edition == edition)
            .OrderByDescending(d => d.Version)
            .Select(d => new DocumentVersionEntry(
                d.Version,
                d.Id == document.ServedDocumentId,
                d.Origin,
                d.Title,
                d.ContentHash,
                d.ImportedAt,
                d.RetiredAt,
                db.Chapters.Count(c => c.DocumentId == d.Id),
                db.Paragraphs.Count(p => p.DocumentId == d.Id),
                db.Chunks.Count(c => c.DocumentId == d.Id && c.Chunking == identity.Chunking),
                db.ChunkEmbeddings.Count(x => x.Model == identity.Model && db.Chunks.Any(c => c.Id == x.ChunkId && c.DocumentId == d.Id && c.Chunking == identity.Chunking))))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return new DocumentDetails(document.Edition, document.Book, document.Language, versions.FirstOrDefault(v => v.Served)?.Version, versions);
    }
}
