using System.Text.Json;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;

namespace DocSearch.Core.Evaluation;

/// <summary>How chunks are matched to evidence (spec 07 §3): by characters of the span, or by chapter (EXP-11).</summary>
public static class EvidenceMatching
{
    /// <summary>A chunk covers a span when it holds at least half of its characters (the default).</summary>
    public const string Span = "span";

    /// <summary>
    /// A chunk covers a span when it lies in the same chapter, mapped to the original by the <see cref="ChapterMap"/>:
    /// the only match possible for a translation, whose paragraphs are not aligned with the original.
    /// </summary>
    public const string Chapter = "chapter";

    public static IReadOnlyList<string> All { get; } = [Span, Chapter];
}

/// <summary>
/// The chapters of translated editions mapped to the chapters of their original (EXP-11): a translation may drop or add
/// chapters (the Russian <i>Jungle Book</i> has a preface and no songs, the Swedish <i>Alice</i> an afterword). Read from
/// <c>evals/datasets/chapter-map.json</c>: for every translation, the original chapter number of each of its chapters in
/// order, or null for a chapter the original does not have. An original edition maps to itself.
/// </summary>
public sealed class ChapterMap
{
    public const string DefaultRelativePath = "evals/datasets/chapter-map.json";

    private static readonly JsonSerializerOptions JsonOptions = new() { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };

    private readonly Dictionary<string, IReadOnlyList<int?>> _map;
    private readonly HashSet<string> _originals;

    public ChapterMap(IReadOnlyDictionary<string, IReadOnlyList<int?>> map, IEnumerable<string> originals)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(originals);
        _map = new Dictionary<string, IReadOnlyList<int?>>(map, StringComparer.Ordinal);
        _originals = new HashSet<string>(originals, StringComparer.Ordinal);
    }

    /// <summary>The chapter of the original that chapter <paramref name="chapter"/> of <paramref name="edition"/> corresponds to; null: none.</summary>
    public int? ToOriginal(string edition, int chapter)
    {
        if (_originals.Contains(edition))
        {
            return chapter;
        }

        if (!_map.TryGetValue(edition, out var chapters))
        {
            throw new ArgumentException($"The chapter map has no edition '{edition}'.", nameof(edition));
        }

        return chapter >= 1 && chapter <= chapters.Count ? chapters[chapter - 1] : null;
    }

    /// <summary>Chapter-level coverage: the chunk is of the span's book and its chapter maps to the span's chapter.</summary>
    public bool Covers(EvidenceSpan span, Chunk chunk)
    {
        ArgumentNullException.ThrowIfNull(span);
        ArgumentNullException.ThrowIfNull(chunk);
        return chunk.Book == span.Book && ToOriginal(chunk.Edition, chunk.Chapter) == span.Chapter;
    }

    /// <summary>
    /// Reads the map and checks it against the corpus: every translation is listed, with one entry per chapter, and every
    /// number is a chapter of the book's original (the edition without a translator).
    /// </summary>
    public static async Task<ChapterMap> LoadAsync(string path, BookCorpus corpus, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(corpus);
        Dictionary<string, List<int?>>? raw;
        await using (var stream = File.OpenRead(path))
        {
            raw = await JsonSerializer.DeserializeAsync<Dictionary<string, List<int?>>>(
                stream, JsonOptions, cancellationToken).ConfigureAwait(false);
        }

        raw ??= [];
        var editions = corpus.Editions;
        var originals = editions.Where(e => e.Translator is null).ToDictionary(e => e.Book, StringComparer.Ordinal);
        var errors = new List<string>();
        foreach (var edition in editions.Where(e => e.Translator is not null))
        {
            if (!raw.TryGetValue(edition.Id, out var chapters))
            {
                errors.Add($"{edition.Id} is missing");
                continue;
            }

            if (chapters.Count != edition.Chapters.Count)
            {
                errors.Add($"{edition.Id} has {edition.Chapters.Count} chapters, the map {chapters.Count}");
            }

            var limit = originals.TryGetValue(edition.Book, out var original) ? original.Chapters.Count : 0;
            errors.AddRange(chapters.Where(c => c is not null && (c < 1 || c > limit)).Select(c => $"{edition.Id}: no chapter {c} in the original"));
        }

        errors.AddRange(raw.Keys.Where(k => !editions.Any(e => e.Id == k && e.Translator is not null)).Select(k => $"{k} is not a translation in the corpus"));
        if (errors.Count > 0)
        {
            throw new InvalidDataException($"{path}: {string.Join("; ", errors)}.");
        }

        return new ChapterMap(raw.ToDictionary(p => p.Key, p => (IReadOnlyList<int?>)p.Value, StringComparer.Ordinal), originals.Values.Select(e => e.Id));
    }
}
