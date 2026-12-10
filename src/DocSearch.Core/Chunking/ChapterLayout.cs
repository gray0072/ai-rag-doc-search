using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Core.Chunking;

/// <summary>A sentence (or the chapter heading) with its span in the edition text and its tokens.</summary>
public readonly record struct Sentence(int Start, int End, int Tokens);

/// <summary>
/// A chapter cut into the units the structure-aware strategies pack (spec 04 §2): blocks (the heading, then each
/// paragraph) made of sentences. The heading is a block of one sentence, so the first chunk of a chapter carries the
/// chapter title, as with <c>fixed</c>. Sentences come from <see cref="SentenceSplitter"/> of the edition's language and
/// never cross a paragraph.
/// </summary>
public sealed class ChapterLayout
{
    private readonly Edition _edition;
    private readonly ITokenCounter _tokens;

    private ChapterLayout(Edition edition, Chapter chapter, ITokenCounter tokens, IReadOnlyList<Sentence> sentences, IReadOnlyList<Range> blocks)
    {
        _edition = edition;
        _tokens = tokens;
        Chapter = chapter;
        Sentences = sentences;
        Blocks = blocks;
    }

    public Chapter Chapter { get; }

    /// <summary>All sentences of the chapter in order, the heading first.</summary>
    public IReadOnlyList<Sentence> Sentences { get; }

    /// <summary>The heading and the paragraphs as ranges of <see cref="Sentences"/>, in order; none is empty.</summary>
    public IReadOnlyList<Range> Blocks { get; }

    /// <summary>The layout of every chapter of an edition.</summary>
    public static IReadOnlyList<ChapterLayout> Of(Edition edition, ITokenCounter tokens)
    {
        ArgumentNullException.ThrowIfNull(edition);
        ArgumentNullException.ThrowIfNull(tokens);
        var splitter = SentenceSplitter.ForLanguage(edition.Language);
        return [.. edition.Chapters.Select(c => Of(edition, c, splitter, tokens))];
    }

    /// <summary>The text of <c>sentences[first..(first + count)]</c>, from the start of the first to the end of the last.</summary>
    public (int Start, int End) SpanOf(int first, int count) => (Sentences[first].Start, Sentences[first + count - 1].End);

    /// <summary>Tokens of the text from the start of sentence <paramref name="first"/> to the end of the <paramref name="count"/>th.</summary>
    public int CountTokens(int first, int count)
    {
        var (start, end) = SpanOf(first, count);
        return count == 1 ? Sentences[first].Tokens : _tokens.CountTokens(_edition.Text[start..end]);
    }

    /// <summary>A chunk over the sentences <c>[first, first + count)</c>, numbered within the chapter.</summary>
    public Chunk CreateChunk(string number, int first, int count)
    {
        var (start, end) = SpanOf(first, count);
        return Create(_edition, Chapter, number, start, end, _tokens);
    }

    /// <summary>Chunk number formats: <c>003</c>; a child or a sentence of a chunk <c>003.02</c>.</summary>
    public static string Number(int number) => number.ToString("000", CultureInfo.InvariantCulture);

    public static string Number(int number, int part) => string.Create(CultureInfo.InvariantCulture, $"{number:000}.{part:00}");

    internal static Chunk Create(Edition edition, Chapter chapter, string number, int start, int end, ITokenCounter tokens)
    {
        var text = edition.Text[start..end];
        var paragraphs = chapter.Paragraphs.Where(p => p.Start < end && p.End > start).Select(p => p.Id).ToList();
        return new Chunk($"{chapter.Id}#{number}", edition.Id, chapter.Number, start, end, text, tokens.CountTokens(text), paragraphs);
    }

    /// <summary>
    /// Greedy packing of consecutive units: as many as fit into <paramref name="maxTokens"/>, measured on the real text
    /// (the separators between units cost tokens too). A unit larger than the limit is a pack of its own. The next pack
    /// starts <paramref name="overlap"/> units before the end of the previous one, but always after its start.
    /// </summary>
    /// <param name="count">Number of units.</param>
    /// <param name="maxTokens">Size limit of a pack.</param>
    /// <param name="overlap">Units shared by neighboring packs.</param>
    /// <param name="unitTokens">Tokens of one unit.</param>
    /// <param name="packTokens">Tokens of the text of units <c>[first, first + count)</c>.</param>
    public static IReadOnlyList<Range> Pack(int count, int maxTokens, int overlap, Func<int, int> unitTokens, Func<int, int, int> packTokens)
    {
        ArgumentNullException.ThrowIfNull(unitTokens);
        ArgumentNullException.ThrowIfNull(packTokens);
        var packs = new List<Range>();
        var first = 0;
        while (first < count)
        {
            // Estimate with one token per separator, then confirm on the real text and drop units that do not fit.
            var end = first + 1;
            var estimate = unitTokens(first);
            while (end < count && estimate + 1 + unitTokens(end) <= maxTokens)
            {
                estimate += 1 + unitTokens(end);
                end++;
            }

            while (end - first > 1 && packTokens(first, end - first) > maxTokens)
            {
                end--;
            }

            packs.Add(first..end);
            if (end >= count)
            {
                break;
            }

            first = Math.Max(first + 1, end - overlap);
        }

        return packs;
    }

    private static ChapterLayout Of(Edition edition, Chapter chapter, SentenceSplitter splitter, ITokenCounter tokens)
    {
        var sentences = new List<Sentence>();
        var blocks = new List<Range>();

        var headingEnd = chapter.Paragraphs.Count > 0 ? chapter.Paragraphs[0].Start : chapter.End;
        var (start, end) = Trim(edition.Text, chapter.Start, headingEnd);
        if (end > start)
        {
            blocks.Add(sentences.Count..(sentences.Count + 1));
            sentences.Add(new Sentence(start, end, tokens.CountTokens(edition.Text[start..end])));
        }

        foreach (var paragraph in chapter.Paragraphs)
        {
            var first = sentences.Count;
            foreach (var span in splitter.Split(paragraph.Text))
            {
                var s = paragraph.Start + span.Start;
                sentences.Add(new Sentence(s, s + span.Length, tokens.CountTokens(span.Of(paragraph.Text))));
            }

            if (sentences.Count > first)
            {
                blocks.Add(first..sentences.Count);
            }
        }

        return new ChapterLayout(edition, chapter, tokens, sentences, blocks);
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
