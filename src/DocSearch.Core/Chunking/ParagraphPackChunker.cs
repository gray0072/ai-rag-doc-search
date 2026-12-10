using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>paragraph-pack</c> (spec 04 §2): whole paragraphs packed up to <c>maxTokens</c>; a paragraph longer than the limit
/// is split by sentences into chunks of its own. The "recursive splitter" idea with the book's own structure: cut at
/// paragraph breaks first, at sentence ends only when a paragraph does not fit. Neighboring chunks share
/// <c>overlapParagraphs</c> paragraphs.
/// </summary>
public sealed class ParagraphPackChunker : IChunker
{
    private readonly int _maxTokens;
    private readonly int _overlap;
    private readonly ITokenCounter _tokens;

    public ParagraphPackChunker(int maxTokens, int overlapParagraphs, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(overlapParagraphs);
        ArgumentNullException.ThrowIfNull(tokens);
        _maxTokens = maxTokens;
        _overlap = overlapParagraphs;
        _tokens = tokens;
    }

    public string Name => _overlap == 0
        ? string.Create(CultureInfo.InvariantCulture, $"paragraph-pack-{_maxTokens}")
        : string.Create(CultureInfo.InvariantCulture, $"paragraph-pack-{_maxTokens}-o{_overlap}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var packs = PackParagraphs(layout, _maxTokens, _overlap);
            chunks.AddRange(packs.Select((p, i) => layout.CreateChunk(ChapterLayout.Number(i + 1), p.Start.Value, p.End.Value - p.Start.Value)));
        }

        return chunks;
    }

    /// <summary>The packs of a chapter as ranges of sentence indices of the layout.</summary>
    internal static IReadOnlyList<Range> PackParagraphs(ChapterLayout layout, int maxTokens, int overlap)
    {
        var blocks = layout.Blocks;
        var blockTokens = blocks.Select(b => layout.CountTokens(b.Start.Value, b.End.Value - b.Start.Value)).ToArray();
        var packs = ChapterLayout.Pack(
            blocks.Count,
            maxTokens,
            overlap,
            i => blockTokens[i],
            (f, c) => layout.CountTokens(blocks[f].Start.Value, blocks[f + c - 1].End.Value - blocks[f].Start.Value));

        var result = new List<Range>();
        foreach (var pack in packs)
        {
            var first = pack.Start.Value;
            var last = pack.End.Value - 1;
            if (first == last && blockTokens[first] > maxTokens)
            {
                result.AddRange(SentencePackChunker.PackSentences(layout, blocks[first], maxTokens, 0));
            }
            else
            {
                result.Add(blocks[first].Start..blocks[last].End);
            }
        }

        return result;
    }
}
