using System.Collections.Concurrent;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Text;

namespace DocSearch.Core.Answering;

/// <summary>What the long-context mode puts into the prompt (spec 06 §5, EXP-10).</summary>
public static class LongContextScopes
{
    /// <summary>The chapters that hold the evidence (known from the golden set): the upper bound of "retrieve a chapter".</summary>
    public const string OracleChapter = "oracle-chapter";

    /// <summary>The chapter of the top retrieved chunk: small-to-big retrieval with whole chapters.</summary>
    public const string RetrievedChapter = "retrieved-chapter";

    /// <summary>The whole book of the question (known from the golden set; a book router is right on 96–97% of queries, EXP-05).</summary>
    public const string Book = "book";

    /// <summary>
    /// The whole book an LLM book router names (EXP-13): <see cref="Book"/> without the golden set, so it also answers
    /// a new question. A router that names no single book gives all books.
    /// </summary>
    public const string RoutedBook = "routed-book";

    /// <summary>All books of the configuration, always in the same order (one shared prompt prefix for the provider cache).</summary>
    public const string All = "all";

    public static IReadOnlyList<string> Values { get; } = [OracleChapter, RetrievedChapter, Book, RoutedBook, All];

    /// <summary>The scope needs the retrieval pipeline (the oracle chapter falls back to it for a question without evidence).</summary>
    public static bool UsesRetrieval(string scope) => scope is OracleChapter or RetrievedChapter;

    /// <summary>The scope needs the configuration's book router (<c>retrieval.books</c> with filter <c>router</c>).</summary>
    public static bool UsesRouter(string scope) => scope == RoutedBook;

    /// <summary>The context is a few chapters: the judge can read all of it.</summary>
    public static bool IsSmall(string scope) => scope is OracleChapter or RetrievedChapter;
}

/// <summary>
/// Context of the long-context mode (spec 06 §5): whole chapters instead of retrieved chunks, one passage per chapter,
/// every paragraph with its id, so citations work as in RAG. Chapters are given in reading order (edition order of the
/// configuration, then chapter number): the same chapters always render to the same text, which is what lets the
/// provider's prompt cache reuse a book. Contexts are memoized per chapter set; a whole corpus is counted once.
/// </summary>
public sealed class LongContextAssembler(ITokenCounter tokens)
{
    private readonly ConcurrentDictionary<string, AnswerContext> _contexts = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, Passage> _passages = new(StringComparer.Ordinal);

    /// <summary>The chapters as numbered passages, in the order given.</summary>
    public AnswerContext Assemble(IReadOnlyList<(Edition Edition, Chapter Chapter)> chapters)
    {
        ArgumentNullException.ThrowIfNull(chapters);
        var key = string.Join(",", chapters.Select(c => c.Chapter.Id));
        return _contexts.GetOrAdd(key, _ =>
        {
            var passages = chapters
                .Select((c, i) =>
                {
                    var template = _passages.GetOrAdd(c.Chapter.Id, _ => ChapterPassage(c.Edition, c.Chapter));
                    var text = ContextAssembler.RenderPassage(i + 1, c.Edition, template.Chunk, template.Segments);
                    return template with { Number = i + 1, Rank = i + 1, Text = text, Tokens = tokens.CountTokens(text) };
                })
                .ToList();
            return new AnswerContext(passages, passages.Sum(p => p.Tokens), passages.Sum(p => p.Tokens), PassageOrders.Book);
        });
    }

    /// <summary>A chapter as one chunk: from the start of its first paragraph to the end of its last.</summary>
    public Chunk ChapterChunk(Edition edition, Chapter chapter)
    {
        ArgumentNullException.ThrowIfNull(edition);
        ArgumentNullException.ThrowIfNull(chapter);
        if (chapter.Paragraphs.Count == 0)
        {
            throw new ArgumentException($"Chapter {chapter.Id} has no paragraphs.", nameof(chapter));
        }

        var start = chapter.Paragraphs[0].Start;
        var end = chapter.Paragraphs[^1].End;
        var text = edition.Text[start..end];
        return new Chunk(chapter.Id, edition.Id, chapter.Number, start, end, text, tokens.CountTokens(text), [.. chapter.Paragraphs.Select(p => p.Id)]);
    }

    /// <summary>The chapters (of the given editions) that hold at least one of <paramref name="spans"/>, in reading order.</summary>
    public static IReadOnlyList<(Edition Edition, Chapter Chapter)> ChaptersOf(IReadOnlyList<Edition> editions, IEnumerable<EvidenceSpan> spans)
    {
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(spans);
        var list = spans.ToList();
        return
        [
            .. editions.SelectMany(e => e.Chapters
                .Where(c => c.Paragraphs.Count > 0 && list.Any(s => s.Edition == e.Id && s.Start < c.Paragraphs[^1].End && c.Paragraphs[0].Start < s.End))
                .Select(c => (e, c))),
        ];
    }

    /// <summary>The chapters (of the given editions) of the given paragraph ids, in reading order.</summary>
    public static IReadOnlyList<(Edition Edition, Chapter Chapter)> ChaptersOf(IReadOnlyList<Edition> editions, IEnumerable<string> paragraphIds)
    {
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(paragraphIds);
        var ids = paragraphIds.Select(id => ParagraphId.TryParse(id, out var p) ? p : (ParagraphId?)null).OfType<ParagraphId>().ToList();
        return [.. editions.SelectMany(e => e.Chapters.Where(c => ids.Any(p => p.Edition == e.Id && p.Chapter == c.Number)).Select(c => (e, c)))];
    }

    /// <summary>Every chapter of the editions, in reading order.</summary>
    public static IReadOnlyList<(Edition Edition, Chapter Chapter)> AllChapters(IEnumerable<Edition> editions)
    {
        ArgumentNullException.ThrowIfNull(editions);
        return [.. editions.SelectMany(e => e.Chapters.Where(c => c.Paragraphs.Count > 0).Select(c => (e, c)))];
    }

    private Passage ChapterPassage(Edition edition, Chapter chapter)
    {
        var chunk = ChapterChunk(edition, chapter);
        var segments = ContextAssembler.Segments(chunk, edition);
        var text = ContextAssembler.RenderPassage(1, edition, chunk, segments);
        return new Passage(1, chunk, 1, edition.Title, chapter.Title, segments, text, tokens.CountTokens(text));
    }
}

/// <summary>
/// Where the evidence sits in a long context (the "lost in the middle" question of EXP-10): 0 is the start of the
/// passage block, 1 its end, measured in characters of the shown paragraphs.
/// </summary>
public static class EvidencePosition
{
    /// <summary>The mean depth of the evidence spans the context shows; null when it shows none.</summary>
    public static double? Depth(AnswerContext context, IReadOnlyList<EvidenceSpan> spans)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(spans);
        var segments = context.Passages.SelectMany(p => p.Segments).ToList();
        var total = segments.Sum(s => (double)s.Text.Length);
        if (total == 0 || spans.Count == 0)
        {
            return null;
        }

        var depths = new List<double>();
        foreach (var span in spans)
        {
            double before = 0;
            foreach (var s in segments)
            {
                if (s.Paragraph.Edition == span.Edition && s.Start < span.End && span.Start < s.End)
                {
                    depths.Add(before / total);
                    break;
                }

                before += s.Text.Length;
            }
        }

        return depths.Count == 0 ? null : depths.Average();
    }
}
