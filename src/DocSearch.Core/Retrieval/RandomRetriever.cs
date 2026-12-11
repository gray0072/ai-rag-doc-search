using System.Security.Cryptography;
using System.Text;
using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// The floor of every metric (EXP-01): chunks drawn at random, without repeats (expanded chunks collapsed as in <see cref="Ranking"/>). The draw depends only on the query id
/// and the seed, so a run is reproducible.
/// </summary>
public sealed class RandomRetriever(string name, IReadOnlyList<Chunk> chunks, int seed) : IRetriever
{
    private readonly bool _collapse = Ranking.NeedsCollapse(chunks);

    public string Name { get; } = name;

    public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}\n{query.Id}"));
        var random = new Random(BitConverter.ToInt32(hash, 0));
        var order = Enumerable.Range(0, chunks.Count).ToArray();
        for (var i = 0; i < order.Length; i++)
        {
            var j = random.Next(i, order.Length);
            (order[i], order[j]) = (order[j], order[i]);
        }

        var hits = order.Where(i => query.Includes(chunks[i])).Select(i => new SearchHit(chunks[i], 0));
        return Task.FromResult(new RetrievalResult(_collapse ? Ranking.Collapse(hits, depth) : [.. hits.Take(depth)], []));
    }
}
