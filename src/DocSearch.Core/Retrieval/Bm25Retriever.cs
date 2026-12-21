using DocSearch.Core.Chunking;
using DocSearch.Core.Text;

namespace DocSearch.Core.Retrieval;

/// <summary>
/// Okapi BM25 over the chunks (spec 05 §3), the classic keyword baseline. A chunk scores, for every distinct query term
/// it contains, <c>idf · tf·(k1+1) / (tf + k1·(1 − b + b·len/avglen))</c>, with the Lucene idf
/// <c>ln(1 + (N − df + 0.5)/(df + 0.5))</c>. <c>k1</c> limits how much repeating a word helps, <c>b</c> how much long
/// chunks are penalized. The indexed text is <see cref="Chunk.IndexText"/>.
/// </summary>
/// <remarks>
/// Each language of the index is a separate BM25 index with its own analyzer (<see cref="TextAnalyzers"/>: English
/// Porter, Russian and Swedish Snowball), its own idf and average length (EXP-11). The query is analyzed once per language
/// and each chunk is scored with the terms of its own language, so a Russian question finds Russian chunks and an English
/// (or translated) question English ones. Chunks without any query term are not returned, so a list can be shorter than
/// the depth (a Russian question against the English text finds almost nothing). Chunks outside the query's books or
/// edition languages (<see cref="SearchQuery.Includes"/>) are skipped.
/// </remarks>
public sealed class Bm25Retriever : IRetriever
{
    private readonly IReadOnlyList<Chunk> _chunks;
    private readonly List<LanguageIndex> _languages = [];
    private readonly int[] _lengths;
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
        foreach (var group in Enumerable.Range(0, chunks.Count).GroupBy(i => chunks[i].Language, StringComparer.Ordinal))
        {
            var index = new LanguageIndex(group.Key);
            foreach (var i in group)
            {
                var terms = TextAnalyzers.Analyze(group.Key, chunks[i].IndexText);
                _lengths[i] = terms.Count;
                index.Count++;
                index.TotalLength += terms.Count;
                foreach (var term in terms.GroupBy(t => t, StringComparer.Ordinal))
                {
                    (index.Postings.TryGetValue(term.Key, out var list) ? list : index.Postings[term.Key] = []).Add((i, term.Count()));
                }
            }

            _languages.Add(index);
        }

        _collapse = Ranking.NeedsCollapse(chunks);
    }

    public string Name { get; }

    /// <summary>Distinct terms over all languages.</summary>
    public int TermCount => _languages.Sum(l => l.Postings.Count);

    public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = _timeProvider.GetTimestamp();
        var scores = new float[_chunks.Count];
        foreach (var language in _languages)
        {
            if (query.Editions is { } editions && !editions.Contains(language.Language))
            {
                continue;
            }

            var averageLength = language.TotalLength / (double)language.Count;
            foreach (var term in TextAnalyzers.Analyze(language.Language, query.Text).Distinct(StringComparer.Ordinal))
            {
                if (!language.Postings.TryGetValue(term, out var postings))
                {
                    continue;
                }

                var idf = Math.Log(1 + ((language.Count - postings.Count + 0.5) / (postings.Count + 0.5)));
                foreach (var (chunk, count) in postings)
                {
                    var norm = _k1 * (1 - _b + (_b * _lengths[chunk] / averageLength));
                    scores[chunk] += (float)(idf * count * (_k1 + 1) / (count + norm));
                }
            }
        }

        Ranking.Exclude(_chunks, scores, query);
        var hits = Ranking.Rank(_chunks, scores, depth, positiveOnly: true, _collapse);
        return Task.FromResult(new RetrievalResult(hits, [new StageTiming("search", _timeProvider.GetElapsedTime(started))]));
    }

    private sealed class LanguageIndex(string language)
    {
        public string Language { get; } = language;

        public Dictionary<string, List<(int Chunk, int Count)>> Postings { get; } = new(StringComparer.Ordinal);

        public int Count { get; set; }

        public long TotalLength { get; set; }
    }
}
