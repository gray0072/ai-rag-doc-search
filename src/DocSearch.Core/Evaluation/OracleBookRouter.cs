using DocSearch.Core.Retrieval;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// The upper bound of book routing (EXP-05): the book(s) of the question's evidence. A question without evidence
/// (unanswerable) searches all books. Query ids are <c>&lt;question id&gt;/&lt;language&gt;</c>.
/// </summary>
public sealed class OracleBookRouter(EvidenceSpans evidence) : IBookRouter
{
    public string Name => "oracle";

    /// <summary>The books that hold the evidence of a question (from its quotes), or its <c>book</c> when it has none.</summary>
    public static IReadOnlySet<string> GoldBooks(GoldenQuestion question)
    {
        ArgumentNullException.ThrowIfNull(question);
        return question.Evidence.Count == 0
            ? new HashSet<string>([question.Book], StringComparer.Ordinal)
            : question.Evidence.Select(e => BookOf(e.Edition)).ToHashSet(StringComparer.Ordinal);
    }

    public Task<BookRoute> RouteAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var spans = evidence.For(query.Id.Split('/')[0]);
        return Task.FromResult(spans.Count == 0
            ? BookRoute.All
            : new BookRoute(spans.Select(s => BookOf(s.Edition)).ToHashSet(StringComparer.Ordinal)));
    }

    private static string BookOf(string edition) => edition[..edition.IndexOf('/', StringComparison.Ordinal)];
}
