namespace DocSearch.Core.Text;

/// <summary>
/// Counts words for statistics: runs of letters and digits; an apostrophe or hyphen between two letters stays inside
/// the word (<c>don’t</c>, <c>Mowgli’s</c>, <c>кое-что</c>). Dashes and punctuation are not words.
/// </summary>
public static class WordCounter
{
    public static int Count(string text)
    {
        ArgumentNullException.ThrowIfNull(text);

        var count = 0;
        var inWord = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (char.IsLetterOrDigit(c) || (inWord && char.GetUnicodeCategory(c) is System.Globalization.UnicodeCategory.NonSpacingMark))
            {
                if (!inWord)
                {
                    count++;
                    inWord = true;
                }
            }
            else if (inWord && IsJoiner(c) && i + 1 < text.Length && char.IsLetter(text[i + 1]))
            {
                // stays in the word
            }
            else
            {
                inWord = false;
            }
        }

        return count;
    }

    private static bool IsJoiner(char c) => c is '\'' or '’' or '-' or '‐';
}
