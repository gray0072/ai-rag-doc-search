using DocSearch.Core.Retrieval;

namespace DocSearch.Pipeline;

/// <summary>
/// The service's guard around a reranker (spec 09 §4): when the reranker's model cannot be reached at all (an HTTP
/// error or a timeout after the provider's retries), the candidates keep their order and the result carries the problem
/// <c>unavailable (...)</c>, so a search still answers. An invalid answer of the model is the reranker's own fallback
/// (one retry, then the usable part) and never reaches this class. The lab does not use it: a run that cannot reach its
/// model should stop, not report numbers without the reranker.
/// </summary>
public sealed class FallbackReranker(IReranker inner) : IReranker
{
    /// <summary>The start of the problem text of a fallback: <c>rerank: unavailable (...)</c> in the pipeline's problems.</summary>
    public const string Unavailable = "unavailable";

    private const int MaxMessage = 200;

    public string Name => inner.Name;

    public async Task<RerankResult> RerankAsync(SearchQuery query, IReadOnlyList<SearchHit> candidates, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        try
        {
            return await inner.RerankAsync(query, candidates, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            var message = ex.Message.ReplaceLineEndings(" ");
            if (message.Length > MaxMessage)
            {
                message = message[..MaxMessage] + "…";
            }

            return new RerankResult(candidates, $"{Unavailable} ({ex.GetType().Name}: {message}); candidate order kept");
        }
    }
}
