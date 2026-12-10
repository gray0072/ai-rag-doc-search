using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>sentence-window</c> (spec 04 §2): every sentence is indexed on its own (precise matching), and a hit returns the
/// sentence with <c>window</c> sentences on each side within the chapter (context for the answer). Each chunk is the
/// window; its <see cref="Chunk.MatchText"/> is the sentence. Windows of neighboring sentences overlap; the retrievers drop
/// a hit whose sentence is already inside a returned window.
/// </summary>
public sealed class SentenceWindowChunker : IChunker
{
    private readonly int _window;
    private readonly ITokenCounter _tokens;

    public SentenceWindowChunker(int window, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(window);
        ArgumentNullException.ThrowIfNull(tokens);
        _window = window;
        _tokens = tokens;
    }

    public string Name => string.Create(CultureInfo.InvariantCulture, $"sentence-window-{_window}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var sentences = layout.Sentences;
            for (var i = 0; i < sentences.Count; i++)
            {
                var first = Math.Max(0, i - _window);
                var last = Math.Min(sentences.Count - 1, i + _window);
                var sentence = sentences[i];
                chunks.Add(layout.CreateChunk(ChapterLayout.Number(i + 1), first, last - first + 1)
                    .WithMatch(sentence.Start, edition.Text[sentence.Start..sentence.End], sentence.Tokens));
            }
        }

        return chunks;
    }
}
