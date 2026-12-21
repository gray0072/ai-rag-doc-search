namespace DocSearch.Infrastructure.Ingestion;

/// <summary>What happened to a document in an import.</summary>
public static class DocumentOutcomes
{
    /// <summary>New edition: the document, its chapters, paragraphs, chunks and embeddings were inserted.</summary>
    public const string Added = "added";

    /// <summary>The content hash changed: the old rows were deleted and the new ones inserted (spec 09 §3; versions are I17).</summary>
    public const string Replaced = "replaced";

    /// <summary>Same content hash. Chunks or embeddings of the configuration may still have been written (a new chunking or model).</summary>
    public const string Unchanged = "unchanged";
}

/// <summary>
/// One document of an import. The counts are rows written; <see cref="ChunksKept"/> and <see cref="EmbeddingsKept"/> are
/// rows that were already there and stayed.
/// </summary>
public sealed record DocumentImport(
    string Edition,
    string Outcome,
    int Chapters,
    int Paragraphs,
    int Chunks,
    int ChunksKept,
    int Embeddings,
    int EmbeddingsKept);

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

    public int DocumentsReplaced => Documents.Count(d => d.Outcome == DocumentOutcomes.Replaced);

    public int DocumentsUnchanged => Documents.Count(d => d.Outcome == DocumentOutcomes.Unchanged);

    public int ChaptersWritten => Documents.Sum(d => d.Chapters);

    public int ParagraphsWritten => Documents.Sum(d => d.Paragraphs);

    public int ChunksWritten => Documents.Sum(d => d.Chunks);

    public int ChunksKept => Documents.Sum(d => d.ChunksKept);

    public int EmbeddingsWritten => Documents.Sum(d => d.Embeddings);

    public int EmbeddingsKept => Documents.Sum(d => d.EmbeddingsKept);

    /// <summary>Whether the import wrote any row.</summary>
    public bool Changed => ChaptersWritten + ParagraphsWritten + ChunksWritten + EmbeddingsWritten > 0 || DocumentsAdded + DocumentsReplaced > 0;
}
