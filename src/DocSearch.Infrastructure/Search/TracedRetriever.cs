using DocSearch.Core.Retrieval;
using DocSearch.Pipeline;

namespace DocSearch.Infrastructure.Search;

/// <summary>
/// The span <c>search</c> around one run of the service's retrieval pipeline (I19, spec 13): <c>POST /api/search</c>, a
/// <c>search</c> call of the agent, or the retrieval of a RAG answer. Its children are <c>search.embed_query</c>,
/// <c>search.vector</c> (with the SQL span of Npgsql) and <c>search.rerank</c>. Tags: depth, language, book filter, hits,
/// problems; never the query text. It changes nothing in the result.
/// </summary>
internal sealed class TracedRetriever(IRetriever inner) : IRetriever
{
    public string Name => inner.Name;

    public async Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        using var activity = PipelineTelemetry.Source.StartActivity("search");
        activity?.SetTag("docsearch.search.depth", depth);
        activity?.SetTag("docsearch.search.language", query.Language);
        if (query.Books is { Count: > 0 } books)
        {
            activity?.SetTag("docsearch.search.books", string.Join(',', books.Order(StringComparer.Ordinal)));
        }

        try
        {
            var result = await inner.SearchAsync(query, depth, cancellationToken).ConfigureAwait(false);
            activity?.SetTag("docsearch.search.hits", result.Hits.Count);
            if (result.Problems is { Count: > 0 } problems)
            {
                activity?.SetTag("docsearch.search.problems", problems.Count);
            }

            return result;
        }
        catch (Exception ex)
        {
            PipelineTelemetry.Fail(activity, ex);
            throw;
        }
    }
}
