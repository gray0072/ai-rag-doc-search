using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>paragraph</c> (spec 04 §2): the natural citable unit as the chunk. A paragraph is a chunk; one longer than
/// <c>maxTokens</c> is split by sentences; paragraphs shorter than <c>minTokens</c> (dialogue lines, the heading) are
/// merged with the next ones until the chunk reaches <c>minTokens</c>, without passing <c>maxTokens</c>.
/// </summary>
public sealed class ParagraphChunker : IChunker
{
    private readonly int _minTokens;
    private readonly int _maxTokens;
    private readonly ITokenCounter _tokens;

    public ParagraphChunker(int minTokens, int maxTokens, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(minTokens);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, Math.Max(1, minTokens));
        ArgumentNullException.ThrowIfNull(tokens);
        _minTokens = minTokens;
        _maxTokens = maxTokens;
        _tokens = tokens;
    }

    public string Name => string.Create(CultureInfo.InvariantCulture, $"paragraph-{_minTokens}-{_maxTokens}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var ranges = MergeAndSplit(layout, layout.Blocks, _minTokens, _maxTokens);
            chunks.AddRange(ranges.Select((r, i) => layout.CreateChunk(ChapterLayout.Number(i + 1), r.Start.Value, r.End.Value - r.Start.Value)));
        }

        return chunks;
    }

    /// <summary>
    /// Units (consecutive ranges of sentences) made into chunks: a unit over <paramref name="maxTokens"/> is split by
    /// sentences; units under <paramref name="minTokens"/> are merged with the following ones while the result stays
    /// within <paramref name="maxTokens"/>. Shared by <c>paragraph</c> (units = paragraphs) and <c>semantic</c>
    /// (units = topic segments).
    /// </summary>
    internal static IReadOnlyList<Range> MergeAndSplit(ChapterLayout layout, IReadOnlyList<Range> units, int minTokens, int maxTokens)
    {
        var result = new List<Range>();
        int? bufferStart = null;
        var bufferEnd = 0;

        void Flush()
        {
            if (bufferStart is { } start)
            {
                result.Add(start..bufferEnd);
                bufferStart = null;
            }
        }

        foreach (var unit in units)
        {
            var count = unit.End.Value - unit.Start.Value;
            if (layout.CountTokens(unit.Start.Value, count) > maxTokens)
            {
                Flush();
                result.AddRange(SentencePackChunker.PackSentences(layout, unit, maxTokens, 0));
                continue;
            }

            if (bufferStart is { } open && layout.CountTokens(open, unit.End.Value - open) > maxTokens)
            {
                Flush();
            }

            bufferStart ??= unit.Start.Value;
            bufferEnd = unit.End.Value;
            if (layout.CountTokens(bufferStart.Value, bufferEnd - bufferStart.Value) >= minTokens)
            {
                Flush();
            }
        }

        Flush();
        return result;
    }
}
