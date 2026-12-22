using DocSearch.Core.Corpus;
using Pgvector;

namespace DocSearch.Infrastructure.Persistence;

// Rows of the schema `docs` (spec 09 §2). Keys are Guid v7, set by the import from the TimeProvider (EF Core would
// generate one on insert for a key left empty); the corpus ids
// (`oz/en/c02/p001`, `oz/en/c03#12`) are kept as text next to them. Offsets are character offsets into the edition's
// normalized text (Edition.Text). Named *Record so they do not clash with the Core types Chapter, Paragraph and Chunk.

/// <summary>One imported edition (<c>oz/en</c>) in one version.</summary>
public sealed class DocumentRecord
{
    public Guid Id { get; set; }

    /// <summary>Book id: <c>oz</c>.</summary>
    public required string Book { get; set; }

    /// <summary>Edition id: <c>oz/en</c>.</summary>
    public required string Edition { get; set; }

    public required string Language { get; set; }

    public required string Title { get; set; }

    public string? Author { get; set; }

    /// <summary>Null for an original.</summary>
    public string? Translator { get; set; }

    public string? Source { get; set; }

    public string? License { get; set; }

    /// <summary>1 in I14; document versions come in I17.</summary>
    public int Version { get; set; } = 1;

    /// <summary>SHA-256 (hex) of the edition's normalized text and header.</summary>
    public required string ContentHash { get; set; }

    public DateTimeOffset ImportedAt { get; set; }

    public List<ChapterRecord> Chapters { get; } = [];

    public List<ParagraphRecord> Paragraphs { get; } = [];

    public List<ChunkRecord> Chunks { get; } = [];
}

/// <summary>A chapter of a document.</summary>
public sealed class ChapterRecord
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    /// <summary><c>oz/en/c02</c>.</summary>
    public required string CorpusId { get; set; }

    /// <summary>1-based.</summary>
    public int Number { get; set; }

    public required string Title { get; set; }

    public int StartOffset { get; set; }

    public int EndOffset { get; set; }

    public List<ParagraphRecord> Paragraphs { get; } = [];
}

/// <summary>A paragraph, the citable unit (spec 03 §3).</summary>
public sealed class ParagraphRecord
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    public Guid ChapterId { get; set; }

    /// <summary><c>oz/en/c02/p001</c>.</summary>
    public required string CorpusId { get; set; }

    /// <summary>Position in the edition (0-based, across chapters).</summary>
    public int Ordinal { get; set; }

    public ParagraphKind Kind { get; set; }

    public required string Text { get; set; }

    public int StartOffset { get; set; }

    public int EndOffset { get; set; }
}

/// <summary>A chunk of a document under one chunking configuration.</summary>
public sealed class ChunkRecord
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }

    /// <summary>Name of the chunking configuration: <c>paragraph-pack-256-o1</c> (an enrichment adds its label).</summary>
    public required string Chunking { get; set; }

    /// <summary>The chunk id of the corpus: <c>oz/en/c03#12</c>.</summary>
    public required string CorpusId { get; set; }

    /// <summary>Chapter number.</summary>
    public int Chapter { get; set; }

    public int Ordinal { get; set; }

    /// <summary>The text the index embeds.</summary>
    public required string Text { get; set; }

    public int Tokens { get; set; }

    /// <summary>Corpus ids of the paragraphs the chunk covers.</summary>
    public required List<string> ParagraphIds { get; set; }

    public int StartOffset { get; set; }

    public int EndOffset { get; set; }

    /// <summary>SHA-256 (hex) of <see cref="Text"/>.</summary>
    public required string ContentHash { get; set; }

    public List<ChunkEmbeddingRecord> Embeddings { get; } = [];
}

/// <summary>The vector of a chunk under one embedding model.</summary>
public sealed class ChunkEmbeddingRecord
{
    public Guid Id { get; set; }

    public Guid ChunkId { get; set; }

    /// <summary>The provider's model id: <c>google/gemini-embedding-001</c>.</summary>
    public required string Model { get; set; }

    public int Dimensions { get; set; }

    /// <summary>SHA-256 (hex) of the exact embedded text, document prefix included.</summary>
    public required string ContentHash { get; set; }

    /// <summary>pgvector column without a fixed dimension, so models of several lengths live side by side.</summary>
    public required Vector Vector { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A stored conversation (I15, spec 09 §2): every <c>POST /api/ask</c> is a turn of one. No owner yet (I18).</summary>
public sealed class ConversationRecord
{
    public Guid Id { get; set; }

    /// <summary>The first question, at most 80 characters.</summary>
    public required string Title { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The time of the last turn.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    public List<TurnRecord> Turns { get; } = [];
}

/// <summary>An answered question of a conversation.</summary>
public sealed class TurnRecord
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    /// <summary>1, 2, … in the conversation.</summary>
    public int Seq { get; set; }

    /// <summary>The question as asked.</summary>
    public required string Question { get; set; }

    /// <summary>The rewrite of a follow-up that was answered instead; null when the question was not rewritten.</summary>
    public string? StandaloneQuestion { get; set; }

    /// <summary><c>en</c>, <c>ru</c> or <c>sv</c>.</summary>
    public required string Language { get; set; }

    /// <summary><c>agent</c> or <c>rag</c>.</summary>
    public required string Method { get; set; }

    /// <summary>The answer text with its citation brackets.</summary>
    public required string Answer { get; set; }

    public bool Answerable { get; set; }

    /// <summary>The valid cited paragraph ids, in order of first mention; resolved when the conversation is read.</summary>
    public required List<string> Citations { get; set; }

    /// <summary>Input tokens of the answer-model calls and the rewrite of the turn.</summary>
    public long InputTokens { get; set; }

    public long OutputTokens { get; set; }

    /// <summary>The tokens priced with <c>AI:Pricing</c>; null without a price.</summary>
    public decimal? CostUsd { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
