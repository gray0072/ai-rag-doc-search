using System.Text.RegularExpressions;
using DocSearch.Core.Corpus;

namespace DocSearch.Infrastructure.Documents;

/// <summary>
/// The Markdown of a document (spec 03 §2) and the ids of an edition (spec 11 §4): the parser the books folder uses, so
/// an uploaded file and a book file give the same <see cref="Edition"/>.
/// </summary>
public static partial class DocumentMarkdown
{
    /// <summary>Whether <paramref name="book"/> is a book id: lower-case letters and digits, words joined by <c>-</c>, at most 40 characters.</summary>
    public static bool IsBookId(string? book) => book is { Length: > 0 and <= 40 } && BookPattern().IsMatch(book);

    /// <summary>Whether <paramref name="language"/> is a two-letter lower-case language code (the file name of spec 03).</summary>
    public static bool IsLanguage(string? language) => language is { Length: 2 } && language.All(char.IsAsciiLetterLower);

    /// <summary>Parses the Markdown of the edition <paramref name="edition"/> (<c>oz/en</c>).</summary>
    /// <exception cref="CorpusFormatException">The text breaks the format of spec 03 §2; the message names the line.</exception>
    public static Edition Parse(string markdown, string edition, string source)
    {
        ArgumentNullException.ThrowIfNull(edition);
        var slash = edition.IndexOf('/', StringComparison.Ordinal);
        if (slash <= 0)
        {
            throw new ArgumentException($"'{edition}' is not an edition id (<book>/<language>).", nameof(edition));
        }

        return EditionParser.Parse(markdown, edition[..slash], edition[(slash + 1)..], source);
    }

    [GeneratedRegex("^[a-z0-9]+(-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex BookPattern();
}
