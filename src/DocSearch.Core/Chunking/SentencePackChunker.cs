using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>sentence-pack</c> (spec 04 §2): whole sentences packed up to <c>maxTokens</c>, across paragraphs but never across a
/// chapter. Tests whether respecting sentence boundaries beats cutting anywhere (<c>fixed</c>). Neighboring chunks share
/// <c>overlapSentences</c> sentences. A single sentence longer than the limit is a chunk of its own.
/// </summary>
public sealed class SentencePackChunker : IChunker
{
    private readonly int _maxTokens;
    private readonly int _overlap;
    private readonly ITokenCounter _tokens;

    public SentencePackChunker(int maxTokens, int overlapSentences, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(overlapSentences);
        ArgumentNullException.ThrowIfNull(tokens);
        _maxTokens = maxTokens;
        _overlap = overlapSentences;
        _tokens = tokens;
    }

    public string Name => _overlap == 0
        ? string.Create(CultureInfo.InvariantCulture, $"sentence-pack-{_maxTokens}")
        : string.Create(CultureInfo.InvariantCulture, $"sentence-pack-{_maxTokens}-o{_overlap}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var packs = PackSentences(layout, 0..layout.Sentences.Count, _maxTokens, _overlap);
            chunks.AddRange(packs.Select((p, i) => layout.CreateChunk(ChapterLayout.Number(i + 1), p.Start.Value, p.End.Value - p.Start.Value)));
        }

        return chunks;
    }

    /// <summary>Packs of the sentences in <paramref name="range"/>, as ranges of sentence indices of the layout.</summary>
    internal static IReadOnlyList<Range> PackSentences(ChapterLayout layout, Range range, int maxTokens, int overlap)
    {
        var offset = range.Start.Value;
        var count = range.End.Value - offset;
        return
        [
            .. ChapterLayout.Pack(count, maxTokens, overlap, i => layout.Sentences[offset + i].Tokens, (f, c) => layout.CountTokens(offset + f, c))
                .Select(p => (offset + p.Start.Value)..(offset + p.End.Value)),
        ];
    }
}
