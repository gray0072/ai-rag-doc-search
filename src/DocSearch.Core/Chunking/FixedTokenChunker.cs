using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// The naive baseline of every RAG tutorial (spec 04 §2, <c>fixed</c>): windows of <c>size</c> tokens that start every
/// <c>size − overlap</c> tokens, cut anywhere, also in the middle of a word or a sentence. The window runs over the
/// chapter text including its heading, so the first chunk of a chapter carries the chapter title. Whitespace at the cut
/// is trimmed. The last window of a chapter is shorter.
/// </summary>
public sealed class FixedTokenChunker : IChunker
{
    private readonly int _size;
    private readonly int _overlap;
    private readonly ITokenCounter _tokens;

    public FixedTokenChunker(int size, int overlap, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(overlap);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(overlap, size);
        ArgumentNullException.ThrowIfNull(tokens);
        _size = size;
        _overlap = overlap;
        _tokens = tokens;
    }

    public string Name => _overlap == 0
        ? string.Create(CultureInfo.InvariantCulture, $"fixed-{_size}")
        : string.Create(CultureInfo.InvariantCulture, $"fixed-{_size}-o{_overlap}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);

        var chunks = new List<Chunk>();
        foreach (var chapter in edition.Chapters)
        {
            var text = edition.Text[chapter.Start..chapter.End];
            var starts = _tokens.GetTokenStarts(text);
            var number = 0;
            for (var first = 0; first < starts.Count; first += _size - _overlap)
            {
                var last = Math.Min(first + _size, starts.Count);
                var start = chapter.Start + starts[first];
                var end = last < starts.Count ? chapter.Start + starts[last] : chapter.End;
                (start, end) = Trim(edition.Text, start, end);
                if (end > start)
                {
                    chunks.Add(Create(edition, chapter, ++number, start, end));
                }

                if (last >= starts.Count)
                {
                    break;
                }
            }
        }

        return chunks;
    }

    private Chunk Create(Edition edition, Chapter chapter, int number, int start, int end)
    {
        var text = edition.Text[start..end];
        var paragraphs = chapter.Paragraphs.Where(p => p.Start < end && p.End > start).Select(p => p.Id).ToList();
        var id = string.Create(CultureInfo.InvariantCulture, $"{chapter.Id}#{number:000}");
        return new Chunk(id, edition.Id, chapter.Number, start, end, text, _tokens.CountTokens(text), paragraphs);
    }

    private static (int Start, int End) Trim(string text, int start, int end)
    {
        while (start < end && char.IsWhiteSpace(text[start]))
        {
            start++;
        }

        while (end > start && char.IsWhiteSpace(text[end - 1]))
        {
            end--;
        }

        return (start, end);
    }
}
