using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Documents;

/// <summary>The served version of one document.</summary>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="DocumentId">The <c>documents</c> row of the version.</param>
/// <param name="Version">1, 2, …</param>
public sealed record ServedVersion(string Edition, Guid DocumentId, int Version);

/// <summary>
/// The editions the service searches and answers from (I17, spec 11 §5): the served version of every document, parsed
/// from its stored Markdown, in the search's tie order: the configuration's editions first in its order, then the other
/// documents by edition id. <see cref="Stamp"/> changes whenever a served version changes.
/// </summary>
public sealed record ServedSet(string Stamp, IReadOnlyList<ServedVersion> Versions, IReadOnlyList<Edition> Editions)
{
    /// <summary>Book ids of the editions, in their order: what the <c>books</c> filter accepts.</summary>
    public IReadOnlyList<string> Books { get; } = [.. Editions.Select(e => e.Book).Distinct(StringComparer.Ordinal)];

    /// <summary>Edition ids in the tie order of the vector query.</summary>
    public IReadOnlyList<string> EditionIds { get; } = [.. Editions.Select(e => e.Id)];
}

/// <summary>
/// Keeps the <see cref="ServedSet"/> of the database (I17, spec 11 §5). <see cref="GetAsync"/> reads the served
/// versions (one small query) and re-parses only the editions whose version changed, so a switch made by a job, in this
/// process or another, is seen at the next search. Before the first import (no document in the database) the set is
/// the configuration's editions from the books folder, as in I14–I16. A served version without stored Markdown (written
/// before I17) is read from the books folder. Thread-safe singleton.
/// </summary>
public sealed class ServedEditions(IServiceScopeFactory scopes, ServicePipeline pipeline, IOptions<CorpusOptions> corpus) : IDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private volatile ServedSet? _current;
    private BookCorpus? _books;

    /// <summary>The set of the last <see cref="GetAsync"/>; null before the first.</summary>
    public ServedSet? Current => _current;

    /// <summary>The served set now; parses what changed since the last call.</summary>
    public async Task<ServedSet> GetAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<ServedVersion> versions;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            versions = await ReadVersionsAsync(db, cancellationToken).ConfigureAwait(false);
        }

        var stamp = Stamp(versions);
        if (_current is { } current && current.Stamp == stamp)
        {
            return current;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_current is { } again && again.Stamp == stamp)
            {
                return again;
            }

            var set = await BuildAsync(versions, stamp, _current, cancellationToken).ConfigureAwait(false);
            _current = set;
            return set;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    /// <summary>The served version of every document.</summary>
    public static async Task<IReadOnlyList<ServedVersion>> ReadVersionsAsync(DocSearchDbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);
        return await (
            from e in db.Editions.AsNoTracking()
            join d in db.Documents.AsNoTracking() on e.ServedDocumentId equals d.Id
            orderby e.Edition
            select new ServedVersion(e.Edition, d.Id, d.Version))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    private static string Stamp(IReadOnlyList<ServedVersion> versions) =>
        string.Join(';', versions.Select(v => $"{v.Edition}={v.DocumentId:N}"));

    private async Task<ServedSet> BuildAsync(IReadOnlyList<ServedVersion> versions, string stamp, ServedSet? previous, CancellationToken cancellationToken)
    {
        var config = pipeline.Config;
        if (versions.Count == 0)
        {
            // Nothing imported yet: the configuration's editions, as before I17 (the search answers 503 anyway).
            var books = await BooksAsync(cancellationToken).ConfigureAwait(false);
            return new ServedSet(stamp, [], [.. config.Editions.Select(id => FindInBooks(books, id))]);
        }

        // Editions whose version did not change are reused; the others are parsed from their Markdown.
        // (Versions and Editions of a set are in the same order; the set before the first import has no versions.)
        var known = previous is null
            ? []
            : previous.Versions.Zip(previous.Editions).ToDictionary(x => x.First.DocumentId, x => x.Second);
        var missing = versions.Where(v => !known.ContainsKey(v.DocumentId)).Select(v => v.DocumentId).ToList();
        Dictionary<Guid, string?> markdown;
        await using (var scope = scopes.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            markdown = await db.Documents.AsNoTracking()
                .Where(d => missing.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, d => d.Markdown, cancellationToken).ConfigureAwait(false);
        }

        var editions = new Dictionary<string, Edition>(StringComparer.Ordinal);
        foreach (var version in versions)
        {
            if (known.TryGetValue(version.DocumentId, out var edition))
            {
                editions[version.Edition] = edition;
            }
            else if (markdown.GetValueOrDefault(version.DocumentId) is { } text)
            {
                editions[version.Edition] = DocumentMarkdown.Parse(text, version.Edition, $"{version.Edition} v{version.Version}");
            }
            else
            {
                editions[version.Edition] = FindInBooks(await BooksAsync(cancellationToken).ConfigureAwait(false), version.Edition);
            }
        }

        var order = config.Editions.Where(editions.ContainsKey)
            .Concat(editions.Keys.Where(id => !config.Editions.Contains(id)).Order(StringComparer.Ordinal))
            .ToList();
        var byEdition = versions.ToDictionary(v => v.Edition, StringComparer.Ordinal);
        return new ServedSet(stamp, [.. order.Select(id => byEdition[id])], [.. order.Select(id => editions[id])]);
    }

    private async Task<BookCorpus> BooksAsync(CancellationToken cancellationToken) =>
        _books ??= await BookCorpus.LoadAsync(corpus.Value.ResolveBooksPath(), cancellationToken).ConfigureAwait(false);

    private Edition FindInBooks(BookCorpus books, string id) =>
        books.FindEdition(id)
            ?? throw new InvalidDataException($"No edition '{id}' in the books folder '{corpus.Value.BooksPath}', and the database has no Markdown for it.");
}
