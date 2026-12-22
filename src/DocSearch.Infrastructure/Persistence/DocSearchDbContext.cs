using DocSearch.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DocSearch.Infrastructure.Persistence;

/// <summary>
/// The EF Core context of the service (spec 09 §2): documents, chapters, paragraphs, chunks and their embeddings, and
/// the conversations with their turns (I15), in the schema <c>docs</c>, snake_case names. Entity configurations live in <c>Configurations/</c> of this assembly.
/// <para>
/// It is also the ASP.NET Core Identity store (I18, ADR-0015): users and roles in the schema <c>identity</c>; the groups
/// and the access lists of documents are in <c>docs</c>.
/// </para>
/// </summary>
public sealed class DocSearchDbContext(DbContextOptions<DocSearchDbContext> options)
    : IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>(options)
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

    public DbSet<SpendRecord> Spend => Set<SpendRecord>();

    public DbSet<EditionReaderRecord> EditionReaders => Set<EditionReaderRecord>();

    public DbSet<GroupRecord> Groups => Set<GroupRecord>();

    public DbSet<GroupMemberRecord> GroupMembers => Set<GroupMemberRecord>();

    /// <summary>
    /// Fixed Identity schema version (no passkeys table). By default Identity reads it from the app's
    /// <c>IdentityOptions</c>, which do not exist at design time: the migrations and the runtime model could differ.
    /// </summary>
    protected override Version SchemaVersion => IdentitySchemaVersions.Version2;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasDefaultSchema(Schema);

        // Identity tables first: the configurations below move them to the identity schema.
        base.OnModelCreating(builder);

        // pgvector: the `vector` type of chunk_embeddings.vector.
        builder.HasPostgresExtension("vector");

        builder.ApplyConfigurationsFromAssembly(typeof(DocSearchDbContext).Assembly);
    }
}
