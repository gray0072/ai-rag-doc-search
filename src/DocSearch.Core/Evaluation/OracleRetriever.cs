using DocSearch.Core.Chunking;
using DocSearch.Core.Retrieval;

namespace DocSearch.Core.Evaluation;

/// <summary>
/// The upper bound of a chunking (EXP-01) and a check of the harness: for each evidence span of the question, the chunk
/// that holds most of it, in the order of the spans. Its recall@k is 1.0 whenever k ≥ the number of spans; a recall
/// below that means the coverage rule or the chunker is broken. At a small token budget even the oracle loses spans:
/// that is the price of the chunk size. Query ids are <c>&lt;question id&gt;/&lt;language&gt;</c>.
/// </summary>
public sealed class OracleRetriever(string name, IReadOnlyList<Chunk> chunks, EvidenceSpans evidence) : IRetriever
{
    public string Name { get; } = name;

    public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var questionId = query.Id.Split('/')[0];
        var hits = new List<SearchHit>();
        foreach (var span in evidence.For(questionId))
        {
            var best = chunks
                .Where(c => c.Edition == span.Edition)
                .MaxBy(c => c.Overlap(span.Start, span.End));
            if (best is not null && best.Overlap(span.Start, span.End) > 0 && hits.All(h => h.Chunk.Edition != best.Edition || h.Chunk.Start != best.Start || h.Chunk.End != best.End))
            {
                hits.Add(new SearchHit(best, 1));
            }
        }

        return Task.FromResult(new RetrievalResult([.. hits.Take(depth)], []));
    }
}
