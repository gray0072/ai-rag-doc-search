using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Answers;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocSearch.Infrastructure.Reading;

/// <summary>A paragraph of a window, as stored in <c>paragraphs</c>.</summary>
/// <param name="Id">Corpus id: <c>oz/en/c02/p001</c>.</param>
/// <param name="Kind">Prose or verse.</param>
/// <param name="Start">Character offset into the edition's normalized text.</param>
/// <param name="End">Exclusive end offset.</param>
/// <param name="Text">The paragraph's text (verse lines joined by <c>\n</c>).</param>
/// <param name="Target">The requested paragraph (the others are its neighbors).</param>
public sealed record WindowParagraph(string Id, ParagraphKind Kind, int Start, int End, string Text, bool Target);

/// <summary>A paragraph with its neighbors in the same chapter, from the latest imported version of its edition.</summary>
/// <param name="Id">The requested paragraph id, in its canonical form.</param>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Language">Language of the edition.</param>
/// <param name="BookTitle">Title of the edition (<c>documents.title</c>).</param>
/// <param name="ChapterId">Corpus id of the chapter: <c>oz/en/c02</c>.</param>
/// <param name="ChapterNumber">1-based.</param>
/// <param name="ChapterTitle">Title of the chapter.</param>
/// <param name="Paragraphs">The neighbors before, the paragraph, the neighbors after, in text order.</param>
/// <param name="HasBefore">The chapter has more paragraphs before the window.</param>
/// <param name="HasAfter">The chapter has more paragraphs after the window.</param>
public sealed record ParagraphWindow(
    string Id,
    string Book,
    string Edition,
    string Language,
    string BookTitle,
    string ChapterId,
    int ChapterNumber,
    string ChapterTitle,
    IReadOnlyList<WindowParagraph> Paragraphs,
    bool HasBefore,
    bool HasAfter);

/// <summary>
/// Reads paragraphs from the database (I15, <c>GET /api/paragraphs/{id}</c>): a paragraph and up to <c>before</c> /
/// <c>after</c> neighbors of its chapter, from the latest version of its edition's document. Two queries, no tracking.
/// The window never crosses a chapter boundary. Scoped (uses the request's <see cref="DocSearchDbContext"/>).
/// </summary>
public sealed class ParagraphReader(DocSearchDbContext db)
{
    /// <summary>The paragraph <paramref name="id"/> with its neighbors; null when no imported document has it.</summary>
    public async Task<ParagraphWindow?> ReadAsync(ParagraphId id, int before, int after, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(before);
        ArgumentOutOfRangeException.ThrowIfNegative(after);
        var corpusId = id.ToString();
        var edition = id.Edition;

        var target = await (
            from d in db.Documents.AsNoTracking()
            where d.Edition == edition
                && d.Version == db.Documents.Where(x => x.Edition == edition).Max(x => x.Version)
            join p in db.Paragraphs.AsNoTracking() on d.Id equals p.DocumentId
            where p.CorpusId == corpusId
            join c in db.Chapters.AsNoTracking() on p.ChapterId equals c.Id
            select new
            {
                d.Book,
                d.Language,
                BookTitle = d.Title,
                ChapterRowId = c.Id,
                ChapterId = c.CorpusId,
                ChapterNumber = c.Number,
                ChapterTitle = c.Title,
                p.Ordinal,
            })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (target is null)
        {
            return null;
        }

        // Ordinals are consecutive in a document; one more on each side tells whether the chapter goes on.
        var from = target.Ordinal - before - 1;
        var to = target.Ordinal + after + 1;
        var rows = await db.Paragraphs.AsNoTracking()
            .Where(p => p.ChapterId == target.ChapterRowId && p.Ordinal >= from && p.Ordinal <= to)
            .OrderBy(p => p.Ordinal)
            .Select(p => new { p.CorpusId, p.Ordinal, p.Kind, p.StartOffset, p.EndOffset, p.Text })
            .ToListAsync(cancellationToken).ConfigureAwait(false);

        var window = rows
            .Where(p => p.Ordinal >= target.Ordinal - before && p.Ordinal <= target.Ordinal + after)
            .Select(p => new WindowParagraph(p.CorpusId, p.Kind, p.StartOffset, p.EndOffset, p.Text, p.Ordinal == target.Ordinal))
            .ToList();
        return new ParagraphWindow(
            corpusId,
            target.Book,
            edition,
            target.Language,
            target.BookTitle,
            target.ChapterId,
            target.ChapterNumber,
            target.ChapterTitle,
            window,
            HasBefore: rows.Any(p => p.Ordinal < target.Ordinal - before),
            HasAfter: rows.Any(p => p.Ordinal > target.Ordinal + after));
    }

    /// <summary>
    /// Paragraphs by corpus id, resolved as the ask response resolves its citations (book, edition, book title,
    /// chapter, offsets, text), from the latest version of each edition; ids no imported document has are left out.
    /// One query, for the citations of a stored conversation.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, ResolvedCitation>> ResolveAsync(IEnumerable<string> ids, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(ids);
        var wanted = ids.Distinct(StringComparer.Ordinal).ToList();
        if (wanted.Count == 0)
        {
            return new Dictionary<string, ResolvedCitation>(StringComparer.Ordinal);
        }

        var rows = await (
            from p in db.Paragraphs.AsNoTracking()
            where wanted.Contains(p.CorpusId)
            join d in db.Documents.AsNoTracking() on p.DocumentId equals d.Id
            where d.Version == db.Documents.Where(x => x.Edition == d.Edition).Max(x => x.Version)
            join c in db.Chapters.AsNoTracking() on p.ChapterId equals c.Id
            select new
            {
                p.CorpusId,
                d.Book,
                d.Edition,
                BookTitle = d.Title,
                ChapterId = c.CorpusId,
                ChapterNumber = c.Number,
                ChapterTitle = c.Title,
                p.StartOffset,
                p.EndOffset,
                p.Text,
            })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return rows
            .DistinctBy(r => r.CorpusId, StringComparer.Ordinal)
            .ToDictionary(
                r => r.CorpusId,
                r => new ResolvedCitation(r.CorpusId, r.Book, r.Edition, r.BookTitle, r.ChapterId, r.ChapterNumber, r.ChapterTitle, r.StartOffset, r.EndOffset, r.Text),
                StringComparer.Ordinal);
    }
}

/// <summary>Registers the reading of stored documents (I15).</summary>
public static class ReadingSetup
{
    /// <summary><see cref="ParagraphReader"/> and <see cref="LibraryReader"/>, scoped. Needs <c>AddDatabase</c>.</summary>
    public static IServiceCollection AddReading(this IServiceCollection services)
    {
        services.TryAddScoped<ParagraphReader>();
        services.TryAddScoped<LibraryReader>();
        return services;
    }
}
