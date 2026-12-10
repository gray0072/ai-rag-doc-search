using System.Globalization;
using System.Numerics.Tensors;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>semantic</c> (spec 04 §2): topic-aware splitting. Every sentence is embedded; where the cosine distance between
/// neighboring sentences is above the <c>breakpointPercentile</c> of the chapter's distances, a new chunk starts. Then the
/// segments are fitted to <c>minTokens</c>..<c>maxTokens</c> as in <c>paragraph</c>: long ones split by sentences,
/// short ones merged with the next. The vectors are computed outside Core (one embedding per sentence at index time,
/// cached) and passed in: see <see cref="SentenceTexts"/>.
/// </summary>
public sealed class SemanticChunker : IChunker
{
    private readonly int _percentile;
    private readonly int _minTokens;
    private readonly int _maxTokens;
    private readonly ITokenCounter _tokens;
    private readonly Func<string, ReadOnlyMemory<float>> _vectors;

    /// <param name="breakpointPercentile">Percentile (1–99) of the chapter's neighbor distances above which a chunk ends.</param>
    /// <param name="minTokens">Smaller segments are merged with the next.</param>
    /// <param name="maxTokens">Larger segments are split by sentences.</param>
    /// <param name="tokens">The neutral tokenizer.</param>
    /// <param name="vectors">The vector of a sentence text, for every text of <see cref="SentenceTexts"/>.</param>
    public SemanticChunker(int breakpointPercentile, int minTokens, int maxTokens, ITokenCounter tokens, Func<string, ReadOnlyMemory<float>> vectors)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(breakpointPercentile, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(breakpointPercentile, 99);
        ArgumentOutOfRangeException.ThrowIfNegative(minTokens);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxTokens, Math.Max(1, minTokens));
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(vectors);
        _percentile = breakpointPercentile;
        _minTokens = minTokens;
        _maxTokens = maxTokens;
        _tokens = tokens;
        _vectors = vectors;
    }

    public string Name => string.Create(CultureInfo.InvariantCulture, $"semantic-p{_percentile}-{_minTokens}-{_maxTokens}");

    /// <summary>The distinct sentence texts of the editions: what has to be embedded before <see cref="Split"/>.</summary>
    public static IReadOnlyList<string> SentenceTexts(IEnumerable<Edition> editions, ITokenCounter tokens)
    {
        ArgumentNullException.ThrowIfNull(editions);
        return
        [
            .. editions
                .SelectMany(e => ChapterLayout.Of(e, tokens).SelectMany(l => l.Sentences.Select(s => e.Text[s.Start..s.End])))
                .Distinct(StringComparer.Ordinal),
        ];
    }

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var segments = Segments(edition, layout);
            var ranges = ParagraphChunker.MergeAndSplit(layout, segments, _minTokens, _maxTokens);
            chunks.AddRange(ranges.Select((r, i) => layout.CreateChunk(ChapterLayout.Number(i + 1), r.Start.Value, r.End.Value - r.Start.Value)));
        }

        return chunks;
    }

    private List<Range> Segments(Edition edition, ChapterLayout layout)
    {
        var sentences = layout.Sentences;
        if (sentences.Count < 2)
        {
            return sentences.Count == 0 ? [] : [0..1];
        }

        var vectors = sentences.Select(s => _vectors(edition.Text[s.Start..s.End])).ToArray();
        var distances = new double[sentences.Count - 1];
        for (var i = 0; i < distances.Length; i++)
        {
            distances[i] = 1 - TensorPrimitives.CosineSimilarity(vectors[i].Span, vectors[i + 1].Span);
        }

        var threshold = Percentile(distances, _percentile);
        var segments = new List<Range>();
        var start = 0;
        for (var i = 0; i < distances.Length; i++)
        {
            if (distances[i] > threshold)
            {
                segments.Add(start..(i + 1));
                start = i + 1;
            }
        }

        segments.Add(start..sentences.Count);
        return segments;
    }

    /// <summary>Linear interpolation between the closest ranks (numpy's default).</summary>
    public static double Percentile(IReadOnlyList<double> values, double percentile)
    {
        var sorted = values.Order().ToArray();
        var position = percentile / 100 * (sorted.Length - 1);
        var lower = (int)Math.Floor(position);
        var upper = (int)Math.Ceiling(position);
        return sorted[lower] + ((sorted[upper] - sorted[lower]) * (position - lower));
    }
}
