using DocSearch.Core.Chunking;
using DocSearch.Core.Text;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// Okapi BM25 over the chunks (spec 05 §3), the classic keyword baseline. A chunk scores, for every distinct query term
/// it contains, <c>idf · tf·(k1+1) / (tf + k1·(1 − b + b·len/avglen))</c>, with the Lucene idf
/// <c>ln(1 + (N − df + 0.5)/(df + 0.5))</c>. <c>k1</c> limits how much repeating a word helps, <c>b</c> how much long
/// chunks are penalized. Terms come from <see cref="EnglishAnalyzer"/>. The indexed text is <see cref="Chunk.MatchText"/>. Chunks without any query term are not returned,
/// so a list can be shorter than the depth (a Russian question against the English text finds almost nothing). Chunks of
/// books outside <see cref="SearchQuery.Books"/> are skipped.
/// </summary>
public sealed class Bm25Retriever : IRetriever
{
    private readonly IReadOnlyList<Chunk> _chunks;
    private readonly Dictionary<string, List<(int Chunk, int Count)>> _postings = new(StringComparer.Ordinal);
    private readonly int[] _lengths;
    private readonly double _averageLength;
    private readonly double _k1;
    private readonly double _b;
    private readonly TimeProvider _timeProvider;
    private readonly bool _collapse;

    public Bm25Retriever(string name, IReadOnlyList<Chunk> chunks, double k1, double b, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(chunks);
        ArgumentOutOfRangeException.ThrowIfNegative(k1);
        ArgumentOutOfRangeException.ThrowIfNegative(b);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(b, 1);
        Name = name;
        _chunks = chunks;
        _k1 = k1;
        _b = b;
        _timeProvider = timeProvider;
        _lengths = new int[chunks.Count];
        for (var i = 0; i < chunks.Count; i++)
        {
            var terms = EnglishAnalyzer.Analyze(chunks[i].MatchText);
            _lengths[i] = terms.Count;
            foreach (var group in terms.GroupBy(t => t, StringComparer.Ordinal))
            {
                (_postings.TryGetValue(group.Key, out var list) ? list : _postings[group.Key] = []).Add((i, group.Count()));
            }
        }

        _averageLength = chunks.Count == 0 ? 0 : _lengths.Average();
        _collapse = Ranking.NeedsCollapse(chunks);
    }

    public string Name { get; }

    public int TermCount => _postings.Count;

    public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = _timeProvider.GetTimestamp();
        var scores = new float[_chunks.Count];
        foreach (var term in EnglishAnalyzer.Analyze(query.Text).Distinct(StringComparer.Ordinal))
        {
            if (!_postings.TryGetValue(term, out var postings))
            {
                continue;
            }

            var idf = Math.Log(1 + ((_chunks.Count - postings.Count + 0.5) / (postings.Count + 0.5)));
            foreach (var (chunk, count) in postings)
            {
                var norm = _k1 * (1 - _b + (_b * _lengths[chunk] / _averageLength));
                scores[chunk] += (float)(idf * count * (_k1 + 1) / (count + norm));
            }
        }

        Ranking.Exclude(_chunks, scores, query);
        var hits = Ranking.Rank(_chunks, scores, depth, positiveOnly: true, _collapse);
        return Task.FromResult(new RetrievalResult(hits, [new StageTiming("search", _timeProvider.GetElapsedTime(started))]));
    }
}
