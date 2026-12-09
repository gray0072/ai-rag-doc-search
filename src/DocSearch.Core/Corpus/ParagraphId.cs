using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DocSearch.Core.Corpus;

/// <summary>A stable paragraph id <c>&lt;book&gt;/&lt;lang&gt;/c&lt;NN&gt;/p&lt;NNN&gt;</c> (FR-C2), e.g. <c>oz/en/c02/p001</c>.</summary>
public readonly partial record struct ParagraphId(string Book, string Language, int Chapter, int Paragraph)
{
    public string Edition => $"{Book}/{Language}";

    public string ChapterId => $"{Edition}/{FormatChapter(Chapter)}";

    public override string ToString() =>
        $"{ChapterId}/p{Paragraph.ToString("000", CultureInfo.InvariantCulture)}";

    public static ParagraphId Parse(string value) =>
        TryParse(value, out var id) ? id : throw new FormatException($"'{value}' is not a paragraph id like oz/en/c02/p001.");

    public static bool TryParse([NotNullWhen(true)] string? value, out ParagraphId id)
    {
        id = default;
        var match = value is null ? Match.Empty : IdPattern().Match(value);
        if (!match.Success)
        {
            return false;
        }

        id = new ParagraphId(
            match.Groups["book"].Value,
            match.Groups["lang"].Value,
            int.Parse(match.Groups["chapter"].Value, CultureInfo.InvariantCulture),
            int.Parse(match.Groups["paragraph"].Value, CultureInfo.InvariantCulture));
        return id.Chapter > 0 && id.Paragraph > 0;
    }

    internal static string FormatChapter(int number) => $"c{number.ToString("00", CultureInfo.InvariantCulture)}";

    [GeneratedRegex(@"^(?<book>[a-z0-9]+(?:-[a-z0-9]+)*)/(?<lang>[a-z]{2})/c(?<chapter>\d{2,3})/p(?<paragraph>\d{3,4})$")]
    private static partial Regex IdPattern();
}
