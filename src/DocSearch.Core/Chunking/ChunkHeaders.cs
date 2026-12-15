using DocSearch.Core.Corpus;

namespace DocSearch.Core.Chunking;

/// <summary>
/// Header lines of the enrichment (spec 04 §3): text added before a chunk when it is indexed, so that its embedding
/// knows where the chunk is. A chunk of fiction often names nobody ("She shook her head"); the book and chapter title
/// give the search something to match a question that names the book or the episode.
/// </summary>
public static class ChunkHeaders
{
    public const string None = "none";

    /// <summary><c>The Wonderful Wizard of Oz › Chapter XV. The Discovery of Oz, the Terrible</c>.</summary>
    public const string BookChapter = "book-chapter";

    public static IReadOnlyList<string> All { get; } = [None, BookChapter];

    /// <summary>The header of a chunk in <paramref name="edition"/>, or an empty string for <see cref="None"/>.</summary>
    public static string For(string headers, Edition edition, Chunk chunk)
    {
        ArgumentNullException.ThrowIfNull(edition);
        ArgumentNullException.ThrowIfNull(chunk);
        return headers switch
        {
            None => "",
            BookChapter => $"{edition.Title} › {edition.Chapters[chunk.Chapter - 1].Title}",
            _ => throw new ArgumentException($"Unknown headers '{headers}'; headers: {string.Join(", ", All)}.", nameof(headers)),
        };
    }
}
