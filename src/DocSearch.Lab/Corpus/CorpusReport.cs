using System.Globalization;
using DocSearch.Core.Corpus;
using DocSearch.Core.Text;

namespace DocSearch.Lab.Corpus;

/// <summary>Output of the <c>corpus</c> commands. Tables are Markdown, so they can be pasted into the docs.</summary>
public static class CorpusReport
{
    private const int SnippetRadius = 60;

    public static void WriteStats(BookCorpus corpus, ITokenCounter tokens, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(corpus);
        ArgumentNullException.ThrowIfNull(tokens);
        ArgumentNullException.ThrowIfNull(output);

        output.WriteLine($"Tokens: {tokens.Name}. Words: runs of letters and digits.");
        output.WriteLine();
        output.WriteLine("| Edition | Title | Chapters | Paragraphs | Verse | Words | Tokens | Shortest paragraph | Longest paragraph |");
        output.WriteLine("|---|---|---:|---:|---:|---:|---:|---|---|");

        int chapters = 0, paragraphs = 0, verse = 0, words = 0, tokenCount = 0;
        foreach (var edition in corpus.Editions)
        {
            var stats = EditionStats.Compute(edition, tokens);
            output.WriteLine(Invariant(
                $"| {edition.Id} | {edition.Title} | {edition.Chapters.Count} | {edition.Paragraphs.Count} | {stats.Verse} | {stats.Words:N0} | {stats.Tokens:N0} | {stats.Shortest.Tokens} ({stats.Shortest.Id}) | {stats.Longest.Tokens:N0} ({stats.Longest.Id}) |"));
            chapters += edition.Chapters.Count;
            paragraphs += edition.Paragraphs.Count;
            verse += stats.Verse;
            words += stats.Words;
            tokenCount += stats.Tokens;
        }

        output.WriteLine(Invariant($"| **Total** | {corpus.Editions.Count} editions | {chapters} | {paragraphs} | {verse} | {words:N0} | {tokenCount:N0} | | |"));
    }

    public static int WriteParagraph(BookCorpus corpus, string id, int context, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(corpus);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        if (!ParagraphId.TryParse(id, out var paragraphId))
        {
            error.WriteLine($"'{id}' is not a paragraph id like oz/en/c02/p001.");
            return 1;
        }

        var edition = corpus.FindEdition(paragraphId.Edition);
        var paragraph = edition?.FindParagraph(paragraphId);
        if (edition is null || paragraph is null)
        {
            error.WriteLine($"Paragraph {paragraphId} not found.");
            return 1;
        }

        output.WriteLine($"{edition.Id}: {edition.Title}");
        Chapter? shownChapter = null;
        var from = Math.Max(0, paragraph.Ordinal - context);
        var to = Math.Min(edition.Paragraphs.Count - 1, paragraph.Ordinal + context);
        for (var ordinal = from; ordinal <= to; ordinal++)
        {
            var current = edition.Paragraphs[ordinal];
            var chapter = edition.GetChapter(current);
            if (chapter != shownChapter)
            {
                output.WriteLine();
                output.WriteLine($"## {chapter.Title} ({chapter.Id})");
                shownChapter = chapter;
            }

            var marker = current == paragraph ? ">>" : "  ";
            output.WriteLine();
            output.WriteLine(Invariant($"{marker} [{current.Id}] {current.Kind.ToString().ToLowerInvariant()}, chars {current.Start}–{current.End}"));
            output.WriteLine(current.Text);
        }

        return 0;
    }

    public static int WriteMatches(BookCorpus corpus, string quote, string? editionFilter, TextWriter output, TextWriter error)
    {
        ArgumentNullException.ThrowIfNull(corpus);
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(error);

        var editions = corpus.Select(editionFilter);
        if (editions.Count == 0)
        {
            error.WriteLine($"No edition matches '{editionFilter}'.");
            return 1;
        }

        var matches = QuoteFinder.Find(editions, quote);
        foreach (var match in matches)
        {
            output.WriteLine($"{match.Paragraph.Id}  {Snippet(match)}");
        }

        output.WriteLine(Invariant($"{matches.Count} match(es) in {matches.Select(m => m.Paragraph).Distinct().Count()} paragraph(s)."));
        return matches.Count > 0 ? 0 : 1;
    }

    private static string Snippet(QuoteMatch match)
    {
        var paragraph = match.Paragraph;
        var at = match.Start - paragraph.Start;
        var from = Math.Max(0, at - SnippetRadius);
        var to = Math.Min(paragraph.Text.Length, at + match.Length + SnippetRadius);
        var text = paragraph.Text;
        var snippet = $"{(from > 0 ? "…" : "")}{text[from..at]}[{text.Substring(at, match.Length)}]{text[(at + match.Length)..to]}{(to < text.Length ? "…" : "")}";
        return snippet.Replace('\n', ' ');
    }

    private static string Invariant(FormattableString value) => value.ToString(CultureInfo.InvariantCulture);

    private sealed record ParagraphSize(ParagraphId Id, int Tokens);

    private sealed record EditionStats(int Words, int Tokens, int Verse, ParagraphSize Shortest, ParagraphSize Longest)
    {
        public static EditionStats Compute(Edition edition, ITokenCounter tokens)
        {
            var sizes = edition.Paragraphs.Select(p => new ParagraphSize(p.Id, tokens.CountTokens(p.Text))).ToList();
            return new EditionStats(
                WordCounter.Count(edition.Text),
                tokens.CountTokens(edition.Text),
                edition.Paragraphs.Count(p => p.Kind == ParagraphKind.Verse),
                sizes.MinBy(s => s.Tokens)!,
                sizes.MaxBy(s => s.Tokens)!);
        }
    }
}
