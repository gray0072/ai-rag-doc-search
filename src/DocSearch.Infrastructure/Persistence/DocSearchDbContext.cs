using Microsoft.EntityFrameworkCore;

namespace DocSearch.Infrastructure.Persistence;

/// <summary>
/// The EF Core context of the service (spec 09 §2): documents, chapters, paragraphs, chunks and their embeddings, and
/// the conversations with their turns (I15), in the schema <c>docs</c>, snake_case names. Entity configurations live in <c>Configurations/</c> of this assembly.
/// </summary>
public sealed class DocSearchDbContext(DbContextOptions<DocSearchDbContext> options) : DbContext(options)
{
    public const string Schema = "docs";

    public DbSet<DocumentRecord> Documents => Set<DocumentRecord>();

    public DbSet<ChapterRecord> Chapters => Set<ChapterRecord>();

    public DbSet<ParagraphRecord> Paragraphs => Set<ParagraphRecord>();

    public DbSet<ChunkRecord> Chunks => Set<ChunkRecord>();

    public DbSet<ChunkEmbeddingRecord> ChunkEmbeddings => Set<ChunkEmbeddingRecord>();

    public DbSet<ConversationRecord> Conversations => Set<ConversationRecord>();

    public DbSet<TurnRecord> Turns => Set<TurnRecord>();

    public DbSet<EditionRecord> Editions => Set<EditionRecord>();

    public DbSet<JobRecord> Jobs => Set<JobRecord>();

    public DbSet<FeedbackRecord> Feedback => Set<FeedbackRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        modelBuilder.HasDefaultSchema(Schema);

        // pgvector: the `vector` type of chunk_embeddings.vector.
        modelBuilder.HasPostgresExtension("vector");

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocSearchDbContext).Assembly);
    }
}
