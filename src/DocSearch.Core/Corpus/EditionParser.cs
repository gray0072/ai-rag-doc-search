using System.Text;
using System.Text.RegularExpressions;

namespace DocSearch.Core.Corpus;

/// <summary>
/// Parses one book file in the format of spec 03 §2 into an <see cref="Edition"/>. Violations of the format throw
/// <see cref="CorpusFormatException"/> with the line number.
/// </summary>
public static partial class EditionParser
{
    private const string VerseMarker = "> ";
    private const string HardBreak = "  ";

    /// <param name="content">The file content (LF or CRLF line ends).</param>
    /// <param name="book">Book id, the folder name (<c>oz</c>).</param>
    /// <param name="language">Language code, the file name (<c>en</c>).</param>
    /// <param name="source">File path or name for error messages.</param>
    /// <returns>The edition with its normalized text, chapters and paragraphs.</returns>
    public static Edition Parse(string content, string book, string language, string source)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(book);
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        source ??= $"{book}/{language}.md";

        var lines = content.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            lines[i] = lines[i].TrimEnd('\r');
        }

        var index = SkipBlank(lines, 0);
        var title = ParseTitle(lines, index, source);
        index++;

        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        for (index = SkipBlank(lines, index); index < lines.Length && lines[index].StartsWith("<!--", StringComparison.Ordinal); index = SkipBlank(lines, index + 1))
        {
            var match = MetadataPattern().Match(lines[index]);
            if (!match.Success)
            {
                throw Error(source, index, "Malformed metadata comment; expected '<!-- key: value -->'.");
            }

            var key = match.Groups["key"].Value;
            if (!metadata.TryAdd(key, match.Groups["value"].Value))
            {
                throw Error(source, index, $"Duplicate metadata key '{key}'.");
            }
        }

        if (metadata.TryGetValue("language", out var declared) && declared != language)
        {
            throw Error(source, FindLine(lines, "<!-- language:"), $"The file declares language '{declared}', but its name says '{language}'.");
        }

        var builder = new EditionBuilder(book, language);
        foreach (var block in ReadBlocks(lines, index))
        {
            AddBlock(builder, block, source);
        }

        if (builder.ChapterCount == 0)
        {
            throw Error(source, lines.Length - 1, "The book has no chapters ('## ' headings).");
        }

        return builder.Build(title, metadata);
    }

    private static string ParseTitle(string[] lines, int index, string source)
    {
        if (index >= lines.Length)
        {
            throw Error(source, 0, "The file is empty.");
        }

        var line = lines[index];
        if (!line.StartsWith("# ", StringComparison.Ordinal) || line.Length <= 2)
        {
            throw Error(source, index, "The file must start with the title: '# <title>'.");
        }

        return line[2..].Trim();
    }

    private static void AddBlock(EditionBuilder builder, Block block, string source)
    {
        var first = block.Lines[0];
        if (first.StartsWith("## ", StringComparison.Ordinal))
        {
            if (block.Lines.Count > 1)
            {
                throw Error(source, block.FirstLine + 1, "A chapter heading must be followed by a blank line.");
            }

            var title = first[3..].Trim();
            if (title.Length == 0)
            {
                throw Error(source, block.FirstLine, "Empty chapter heading.");
            }

            builder.StartChapter(title);
            return;
        }

        if (first.StartsWith('#'))
        {
            throw Error(source, block.FirstLine, "Only '# ' (the title, once) and '## ' (chapters) headings are allowed.");
        }

        if (first.StartsWith("<!--", StringComparison.Ordinal))
        {
            throw Error(source, block.FirstLine, "Metadata comments are allowed only right after the title.");
        }

        if (builder.ChapterCount == 0)
        {
            throw Error(source, block.FirstLine, "Text before the first chapter heading ('## ').");
        }

        if (first.StartsWith('>'))
        {
            builder.AddParagraph(ParagraphKind.Verse, ParseVerse(block, source));
            return;
        }

        if (block.Lines.Count > 1)
        {
            var second = block.Lines[1];
            var reason = second.StartsWith('>')
                ? "A verse block must be separated from prose by a blank line."
                : "A prose paragraph must be one line; separate paragraphs with a blank line.";
            throw Error(source, block.FirstLine + 1, reason);
        }

        builder.AddParagraph(ParagraphKind.Prose, StripEmphasis(first.Trim()));
    }

    /// <summary>
    /// Removes the underscores of Markdown emphasis, as Gutenberg marks italics: <c>_their_</c> → <c>their</c>,
    /// <c>_Un_important</c> → <c>Unimportant</c>; an emphasized verse may span lines.
    /// </summary>
    private static string StripEmphasis(string text) =>
        text.Contains('_', StringComparison.Ordinal) ? EmphasisPattern().Replace(text, "$1") : text;

    private static string ParseVerse(Block block, string source)
    {
        var verse = new StringBuilder();
        for (var i = 0; i < block.Lines.Count; i++)
        {
            var line = block.Lines[i];
            var lineNumber = block.FirstLine + i;
            if (!line.StartsWith(VerseMarker, StringComparison.Ordinal))
            {
                throw Error(source, lineNumber, "Every line of a verse block must start with '> '.");
            }

            var isLast = i == block.Lines.Count - 1;
            if (!isLast && !line.EndsWith(HardBreak, StringComparison.Ordinal))
            {
                throw Error(source, lineNumber, "A verse line must end with a hard break (two spaces), except the last one.");
            }

            var text = line[VerseMarker.Length..].Trim();
            if (text.Length == 0)
            {
                throw Error(source, lineNumber, "Empty verse line; separate stanzas into verse blocks with a blank line.");
            }

            if (i > 0)
            {
                verse.Append('\n');
            }

            verse.Append(text);
        }

        return StripEmphasis(verse.ToString());
    }

    private static IEnumerable<Block> ReadBlocks(string[] lines, int start)
    {
        var current = new List<string>();
        var firstLine = start;
        for (var i = start; i <= lines.Length; i++)
        {
            var line = i < lines.Length ? lines[i] : string.Empty;
            if (string.IsNullOrWhiteSpace(line))
            {
                if (current.Count > 0)
                {
                    yield return new Block(firstLine, current);
                    current = [];
                }

                continue;
            }

            if (current.Count == 0)
            {
                firstLine = i;
            }

            current.Add(line);
        }
    }

    private static int SkipBlank(string[] lines, int index)
    {
        while (index < lines.Length && string.IsNullOrWhiteSpace(lines[index]))
        {
            index++;
        }

        return index;
    }

    private static int FindLine(string[] lines, string prefix) =>
        Math.Max(0, Array.FindIndex(lines, l => l.StartsWith(prefix, StringComparison.Ordinal)));

    /// <summary>An error at a 0-based line index; the message shows it 1-based.</summary>
    private static CorpusFormatException Error(string source, int index, string reason) => new(source, index + 1, reason);

    [GeneratedRegex(@"(?<![\p{L}\p{N}_])_(?=[^\s_])(.+?)(?<=[^\s_])_(?!_)", RegexOptions.Singleline)]
    private static partial Regex EmphasisPattern();

    [GeneratedRegex(@"^<!--\s*(?<key>[a-z][a-z0-9-]*)\s*:\s*(?<value>.*?)\s*-->\s*$")]
    private static partial Regex MetadataPattern();

    /// <summary>Lines between blank lines; <c>FirstLine</c> is the 0-based index of the first one.</summary>
    private sealed record Block(int FirstLine, List<string> Lines);

    private sealed class EditionBuilder(string book, string language)
    {
        private const string Separator = "\n\n";

        private readonly StringBuilder _text = new();
        private readonly List<Chapter> _chapters = [];
        private readonly List<Paragraph> _paragraphs = [];
        private List<Paragraph> _chapterParagraphs = [];
        private string? _chapterTitle;
        private int _chapterStart;

        public int ChapterCount => _chapters.Count + (_chapterTitle is null ? 0 : 1);

        public void StartChapter(string title)
        {
            CloseChapter();
            _chapterTitle = title;
            _chapterStart = Append(title);
            _chapterParagraphs = [];
        }

        public void AddParagraph(ParagraphKind kind, string text)
        {
            var id = new ParagraphId(book, language, ChapterCount, _chapterParagraphs.Count + 1);
            var paragraph = new Paragraph(id, kind, text, Append(text), _paragraphs.Count);
            _chapterParagraphs.Add(paragraph);
            _paragraphs.Add(paragraph);
        }

        public Edition Build(string title, IReadOnlyDictionary<string, string> metadata)
        {
            CloseChapter();
            return new Edition(book, language, title, metadata, _text.ToString(), _chapters, _paragraphs);
        }

        private void CloseChapter()
        {
            if (_chapterTitle is null)
            {
                return;
            }

            var end = _chapterParagraphs.Count > 0 ? _chapterParagraphs[^1].End : _chapterStart + _chapterTitle.Length;
            _chapters.Add(new Chapter($"{book}/{language}", _chapters.Count + 1, _chapterTitle, _chapterStart, end, _chapterParagraphs));
            _chapterTitle = null;
        }

        private int Append(string value)
        {
            if (_text.Length > 0)
            {
                _text.Append(Separator);
            }

            var start = _text.Length;
            _text.Append(value);
            return start;
        }
    }
}
