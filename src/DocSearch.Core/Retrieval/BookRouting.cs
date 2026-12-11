namespace DocSearch.Core.Retrieval;

/// <summary>The books a question is routed to; null searches all books. <see cref="Problem"/>: why the router fell back to all.</summary>
public sealed record BookRoute(IReadOnlySet<string>? Books, string? Problem = null)
{
    public static BookRoute All { get; } = new(Books: null);
}

/// <summary>
/// Picks the book(s) a question is about before the search (spec 05 §7, EXP-05): an oracle (the evaluation knows the
/// book), an LLM classifier, or a vote of the top hits. Falling back to all books is always safe; a wrong book loses
/// the evidence for good.
/// </summary>
public interface IBookRouter
{
    /// <summary><c>oracle</c>, <c>vote-5-0.6</c>, <c>router deepseek-flash</c>.</summary>
    string Name { get; }

    Task<BookRoute> RouteAsync(SearchQuery query, CancellationToken cancellationToken);
}

/// <summary>
/// Routing by the top hits: search all books, count the books of the first <paramref name="votes"/> hits, and keep the
/// leading book when it has at least <paramref name="share"/> of them; otherwise search all. Free (one more search), but
/// it can only confirm what the retriever already ranks first.
/// </summary>
public sealed class VoteBookRouter(IRetriever retriever, int votes, double share) : IBookRouter
{
    public string Name { get; } = FormattableString.Invariant($"vote-{votes}-{share:0.##}");

    public async Task<BookRoute> RouteAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var result = await retriever.SearchAsync(query with { Books = null }, votes, cancellationToken).ConfigureAwait(false);
        return Vote(result.Hits, share);
    }

    /// <summary>The leading book of the hits when its share reaches <paramref name="share"/>; ties and empty lists route to all.</summary>
    public static BookRoute Vote(IReadOnlyList<SearchHit> hits, double share)
    {
        ArgumentNullException.ThrowIfNull(hits);
        if (hits.Count == 0)
        {
            return BookRoute.All;
        }

        var counts = hits.GroupBy(h => h.Chunk.Book, StringComparer.Ordinal).Select(g => (Book: g.Key, Count: g.Count())).OrderByDescending(g => g.Count).ToList();
        var tie = counts.Count > 1 && counts[1].Count == counts[0].Count;
        return !tie && (double)counts[0].Count / hits.Count >= share - 1e-9
            ? new BookRoute(new HashSet<string>([counts[0].Book], StringComparer.Ordinal))
            : BookRoute.All;
    }
}
