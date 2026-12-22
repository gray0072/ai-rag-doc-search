using DocSearch.Core.Corpus;
using Pgvector;

namespace DocSearch.Infrastructure.Persistence;

// Rows of the schema `docs` (spec 09 §2). Keys are Guid v7, set by the import from the TimeProvider (EF Core would
// generate one on insert for a key left empty); the corpus ids
// (`oz/en/c02/p001`, `oz/en/c03#12`) are kept as text next to them. Offsets are character offsets into the edition's
// normalized text (Edition.Text). Named *Record so they do not clash with the Core types Chapter, Paragraph and Chunk.

/// <summary>Values of <see cref="DocumentRecord.Origin"/>.</summary>
public static class DocumentOrigins
{
    /// <summary>Imported from the books folder (<c>Corpus:BooksPath</c>).</summary>
    public const string Corpus = "corpus";

    /// <summary>Uploaded through <c>PUT /api/admin/documents/{book}/{language}</c>.</summary>
    public const string Upload = "upload";
}

/// <summary>
/// A document (I17, spec 11 §2): one edition (<c>oz/en</c>) with its versions, which are the rows of
/// <see cref="DocumentRecord"/>. <see cref="ServedDocumentId"/> is the version that search, answers and citations use;
/// switching it is one row update. I18 hangs the access list of a document on this row: <see cref="IsPublic"/> and the
/// rows of <see cref="EditionReaderRecord"/> (spec 12 §3).
/// </summary>
public sealed class EditionRecord
{
    public Guid Id { get; set; }

    /// <summary>Edition id: <c>oz/en</c> (unique; <c>documents.edition</c> refers to it).</summary>
    public required string Edition { get; set; }

    /// <summary>Book id: <c>oz</c>.</summary>
    public required string Book { get; set; }

    public required string Language { get; set; }

    /// <summary>The served version (a <c>documents</c> row); null only inside the transaction that adds the first version.</summary>
    public Guid? ServedDocumentId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The time of the last switch of the served version.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// I18: everyone may read the document, anonymous visitors too. A corpus import creates public documents (the books are
    /// public domain), an upload creates a private one (only administrators read it until readers are granted).
    /// </summary>
    public bool IsPublic { get; set; }
}

/// <summary>
/// A reader of a document (I18, spec 12 §3): one user or one group (exactly one of <see cref="UserId"/> and
/// <see cref="GroupId"/>) may read every version of the edition.
/// </summary>
public sealed class EditionReaderRecord
{
    public Guid Id { get; set; }

    public Guid EditionId { get; set; }

    /// <summary>An Identity user (<c>identity.users</c>); null when the reader is a group.</summary>
    public Guid? UserId { get; set; }

    /// <summary>A group (<c>docs.groups</c>); null when the reader is a user.</summary>
    public Guid? GroupId { get; set; }

    public DateTimeOffset GrantedAt { get; set; }
}

/// <summary>A named group of users (I18): a reader of documents for all its members.</summary>
public sealed class GroupRecord
{
    public Guid Id { get; set; }

    /// <summary>Unique, 1–64 characters of letters, digits, <c>.</c>, <c>_</c> and <c>-</c>.</summary>
    public required string Name { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>A user in a group (I18).</summary>
public sealed class GroupMemberRecord
{
    public Guid GroupId { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset AddedAt { get; set; }
}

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

    /// <summary>1, 2, … per edition (I17, spec 11 §2): each new content of the edition is a new version.</summary>
    public int Version { get; set; } = 1;

    /// <summary>SHA-256 (hex) of the edition's normalized text and header.</summary>
    public required string ContentHash { get; set; }

    public DateTimeOffset ImportedAt { get; set; }

    /// <summary>Where the version came from (I17): <c>corpus</c> (the books folder) or <c>upload</c> (the admin API).</summary>
    public string Origin { get; set; } = DocumentOrigins.Corpus;

    /// <summary>The source Markdown of the version (spec 03 §2), parsed again for the service's editions; null for rows written before I17.</summary>
    public string? Markdown { get; set; }

    /// <summary>When a newer version replaced this one as the served version (I17); null while it is served.</summary>
    public DateTimeOffset? RetiredAt { get; set; }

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

    /// <summary>SHA-256 (hex) of <see cref="Text"/> (I17): what changed between two versions.</summary>
    public required string ContentHash { get; set; }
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

/// <summary>A stored conversation (I15, spec 09 §2): every <c>POST /api/ask</c> is a turn of one, owned by its asker (I18).</summary>
public sealed class ConversationRecord
{
    public Guid Id { get; set; }

    /// <summary>The first question, at most 80 characters.</summary>
    public required string Title { get; set; }

    /// <summary>
    /// I18: who owns the conversation: the user id of a signed-in user, or the anonymous id of the <c>ds_anon</c> cookie;
    /// only the owner lists, reads, continues, rates and deletes it. <see cref="Guid.Empty"/> for conversations stored
    /// before I18 (nobody owns them; administrators still see them).
    /// </summary>
    public Guid OwnerId { get; set; }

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

    /// <summary>
    /// I19: what the request paid to the providers: every AI call of the turn that was not a cache hit (the rewrite, the
    /// query embeddings, the rerank calls, the answer model), priced with <c>AI:Pricing</c>. The daily budgets sum it.
    /// </summary>
    public decimal PaidUsd { get; set; }

    /// <summary>I19: AI calls of the turn that reached a provider.</summary>
    public int ProviderCalls { get; set; }

    /// <summary>I19: chat responses and embeddings of the turn read from the AI cache.</summary>
    public int CacheHits { get; set; }

    /// <summary>I19: the W3C trace id (32 hex characters) of the request that answered the turn; null without tracing.</summary>
    public string? TraceId { get; set; }

    /// <summary>I19: who asked: the client id of the request (<c>X-Client-Id</c>, else <c>anonymous</c>); the signed-in user from I18.</summary>
    public string ClientId { get; set; } = "anonymous";
}

/// <summary>
/// A background job (I17, spec 11 §3, ADR-0012): the queue between the API (enqueues) and the job worker (claims and
/// runs). <see cref="LeaseId"/> is new on every claim; a worker writes heartbeats and the outcome only while it holds
/// the lease. <see cref="Parameters"/>, <see cref="Progress"/> and <see cref="Result"/> are JSON (<c>jsonb</c>).
/// </summary>
public sealed class JobRecord
{
    public Guid Id { get; set; }

    /// <summary><c>import</c>, <c>upload</c>, <c>reindex</c> or <c>delete</c>.</summary>
    public required string Kind { get; set; }

    /// <summary>What the job works on: <c>corpus</c>, <c>reindex</c> or an edition id. One active job per target.</summary>
    public required string Target { get; set; }

    /// <summary><c>queued</c>, <c>running</c>, <c>succeeded</c> or <c>failed</c>.</summary>
    public required string State { get; set; }

    /// <summary>Who asked: <c>startup</c> or <c>admin</c>.</summary>
    public required string Trigger { get; set; }

    public required string Parameters { get; set; }

    public string? Progress { get; set; }

    public string? Result { get; set; }

    public string? Error { get; set; }

    /// <summary>Starts of the job, a lost worker's included.</summary>
    public int Attempts { get; set; }

    public string? WorkerId { get; set; }

    public Guid? LeaseId { get; set; }

    public DateTimeOffset QueuedAt { get; set; }

    public DateTimeOffset? StartedAt { get; set; }

    public DateTimeOffset? HeartbeatAt { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }
}
