namespace DocSearch.Infrastructure.Ingestion;

/// <summary>What happened to a document in an import, an upload or a re-index (spec 09 §3, spec 11 §4).</summary>
public static class DocumentOutcomes
{
    /// <summary>New edition: the document, its first version and its index were written.</summary>
    public const string Added = "added";

    /// <summary>The content changed: a new version was written and is served now; the version before it is kept (I17).</summary>
    public const string Updated = "updated";

    /// <summary>Same content as the served version. Chunks or embeddings may still have been written (a new chunking or model).</summary>
    public const string Unchanged = "unchanged";

    /// <summary>
    /// Corpus import only: the served version was uploaded, so the books folder does not replace it (spec 11 §4); its
    /// index was still made complete.
    /// </summary>
    public const string KeptUpload = "keptUpload";
}

/// <summary>Paragraphs of a new version against the version it replaces, by corpus id and text hash.</summary>
public sealed record ParagraphChanges(int Same, int Changed, int Added, int Removed);

/// <summary>
/// One document of an import. The counts are rows written; <see cref="ChunksKept"/> and <see cref="EmbeddingsKept"/> are
/// rows that were already there and stayed. <see cref="EmbeddingsReused"/> of the <see cref="Embeddings"/> written got
/// their vector from a stored row with the same embedded text (I17), the others from the embedder.
/// <see cref="Version"/> is the version the document serves after the run; <see cref="Changes"/> compares a new version
/// with the one it replaced.
/// </summary>
public sealed record DocumentImport(
    string Edition,
    string Outcome,
    int Version,
    int Chapters,
    int Paragraphs,
    int Chunks,
    int ChunksKept,
    int Embeddings,
    int EmbeddingsKept,
    int EmbeddingsReused,
    ParagraphChanges? Changes);

/// <summary>
/// The embedding calls of an import (from the usage ledger): <see cref="Texts"/> asked for, <see cref="FromCache"/> of
/// them read from the AI cache, <see cref="ProviderRequests"/> that reached the provider, their tokens and cost.
/// </summary>
public sealed record EmbeddingUsage(int Texts, int FromCache, int ProviderRequests, long InputTokens, decimal? CostUsd);

/// <summary>
/// The report of an import (spec 09 §3). A second import of the same corpus and configuration writes nothing:
/// <see cref="Changed"/> is false and every document is <see cref="DocumentOutcomes.Unchanged"/>.
/// </summary>
public sealed record ImportReport(
    string Configuration,
    string Chunking,
    string EmbeddingModel,
    int Dimensions,
    IReadOnlyList<DocumentImport> Documents,
    EmbeddingUsage Embedding,
    double Seconds)
{
    public int DocumentsAdded => Documents.Count(d => d.Outcome == DocumentOutcomes.Added);

    public int DocumentsUpdated => Documents.Count(d => d.Outcome == DocumentOutcomes.Updated);

    public int DocumentsUnchanged => Documents.Count(d => d.Outcome is DocumentOutcomes.Unchanged or DocumentOutcomes.KeptUpload);

    public int ChaptersWritten => Documents.Sum(d => d.Chapters);

    public int ParagraphsWritten => Documents.Sum(d => d.Paragraphs);

    public int ChunksWritten => Documents.Sum(d => d.Chunks);

    public int ChunksKept => Documents.Sum(d => d.ChunksKept);

    public int EmbeddingsWritten => Documents.Sum(d => d.Embeddings);

    public int EmbeddingsKept => Documents.Sum(d => d.EmbeddingsKept);

    /// <summary>Embeddings written with a vector copied from a stored row (I17); the rest of <see cref="EmbeddingsWritten"/> came from the embedder.</summary>
    public int EmbeddingsReused => Documents.Sum(d => d.EmbeddingsReused);

    /// <summary>Whether the import wrote any row.</summary>
    public bool Changed => ChaptersWritten + ParagraphsWritten + ChunksWritten + EmbeddingsWritten > 0 || DocumentsAdded + DocumentsUpdated > 0;
}
