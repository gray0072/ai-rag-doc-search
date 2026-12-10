using System.Security.Cryptography;
using System.Text;
using DocSearch.Core.Chunking;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// The floor of every metric (EXP-01): chunks drawn at random, without repeats. The draw depends only on the query id
/// and the seed, so a run is reproducible.
/// </summary>
public sealed class RandomRetriever(string name, IReadOnlyList<Chunk> chunks, int seed) : IRetriever
{
    public string Name { get; } = name;

    public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{seed}\n{query.Id}"));
        var random = new Random(BitConverter.ToInt32(hash, 0));
        var order = Enumerable.Range(0, chunks.Count).ToArray();
        var count = Math.Min(depth, order.Length);
        for (var i = 0; i < count; i++)
        {
            var j = random.Next(i, order.Length);
            (order[i], order[j]) = (order[j], order[i]);
        }

        return Task.FromResult(new RetrievalResult([.. order.Take(count).Select(i => new SearchHit(chunks[i], 0))], []));
    }
}
