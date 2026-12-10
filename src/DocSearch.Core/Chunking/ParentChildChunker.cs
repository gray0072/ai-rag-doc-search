using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>
/// <c>parent-child</c> (spec 04 §2), "small to big": parents are <c>paragraph-pack</c> chunks of <c>parentTokens</c>;
/// each parent is cut into children, sentence packs of <c>childTokens</c>. The children are indexed, a hit returns the
/// parent: one chunk per child whose span is the parent's and whose <see cref="Chunk.MatchText"/> is the child. The
/// retrievers return a parent once, at the rank of its best child. Ids: <c>oz/en/c02#003.02</c> (parent 3, child 2).
/// </summary>
public sealed class ParentChildChunker : IChunker
{
    private readonly int _childTokens;
    private readonly int _parentTokens;
    private readonly ITokenCounter _tokens;

    public ParentChildChunker(int childTokens, int parentTokens, ITokenCounter tokens)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(childTokens, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(parentTokens, childTokens);
        ArgumentNullException.ThrowIfNull(tokens);
        _childTokens = childTokens;
        _parentTokens = parentTokens;
        _tokens = tokens;
    }

    public string Name => string.Create(CultureInfo.InvariantCulture, $"parent-child-{_childTokens}-{_parentTokens}");

    public IReadOnlyList<Chunk> Split(Edition edition)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var chunks = new List<Chunk>();
        foreach (var layout in ChapterLayout.Of(edition, _tokens))
        {
            var parents = ParagraphPackChunker.PackParagraphs(layout, _parentTokens, 0);
            for (var p = 0; p < parents.Count; p++)
            {
                var parent = parents[p];
                var children = SentencePackChunker.PackSentences(layout, parent, _childTokens, 0);
                for (var c = 0; c < children.Count; c++)
                {
                    var child = children[c];
                    var (start, end) = layout.SpanOf(child.Start.Value, child.End.Value - child.Start.Value);
                    var tokens = layout.CountTokens(child.Start.Value, child.End.Value - child.Start.Value);
                    chunks.Add(layout.CreateChunk(ChapterLayout.Number(p + 1, c + 1), parent.Start.Value, parent.End.Value - parent.Start.Value)
                        .WithMatch(start, edition.Text[start..end], tokens));
                }
            }
        }

        return chunks;
    }
}
