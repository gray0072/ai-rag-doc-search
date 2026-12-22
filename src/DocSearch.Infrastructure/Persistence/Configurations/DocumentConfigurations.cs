using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocSearch.Infrastructure.Persistence.Configurations;

// EF Core mapping of spec 09 §2. Deleting a document deletes its chapters, paragraphs, chunks and embeddings (cascade).

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<DocumentRecord>
{
    public void Configure(EntityTypeBuilder<DocumentRecord> builder)
    {
        builder.ToTable("documents");
        builder.HasKey(d => d.Id);

        builder.Property(d => d.Book).HasMaxLength(64);
        builder.Property(d => d.Edition).HasMaxLength(64);
        builder.Property(d => d.Language).HasMaxLength(8);
        builder.Property(d => d.ContentHash).HasMaxLength(64);

        builder.Property(d => d.Origin).HasMaxLength(16);

        builder.HasIndex(d => new { d.Edition, d.Version }).IsUnique();

        // I17: every version belongs to its document (the edition row); deleting the document deletes its versions.
        builder.HasOne<EditionRecord>().WithMany().HasForeignKey(d => d.Edition).HasPrincipalKey(e => e.Edition).OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(d => d.Chapters).WithOne().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(d => d.Paragraphs).WithOne().HasForeignKey(p => p.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(d => d.Chunks).WithOne().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ChapterConfiguration : IEntityTypeConfiguration<ChapterRecord>
{
    public void Configure(EntityTypeBuilder<ChapterRecord> builder)
    {
        builder.ToTable("chapters");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.CorpusId).HasMaxLength(64);

        builder.HasIndex(c => new { c.DocumentId, c.Number }).IsUnique();

        builder.HasMany(c => c.Paragraphs).WithOne().HasForeignKey(p => p.ChapterId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ParagraphConfiguration : IEntityTypeConfiguration<ParagraphRecord>
{
    public void Configure(EntityTypeBuilder<ParagraphRecord> builder)
    {
        builder.ToTable("paragraphs");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.CorpusId).HasMaxLength(64);
        // `Prose` / `Verse`: readable in SQL and stable when the enum gets new members.
        builder.Property(p => p.Kind).HasConversion<string>().HasMaxLength(16);
        builder.Property(p => p.ContentHash).HasMaxLength(64);

        builder.HasIndex(p => new { p.DocumentId, p.CorpusId }).IsUnique();
    }
}

internal sealed class ChunkConfiguration : IEntityTypeConfiguration<ChunkRecord>
{
    public void Configure(EntityTypeBuilder<ChunkRecord> builder)
    {
        builder.ToTable("chunks");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Chunking).HasMaxLength(200);
        builder.Property(c => c.CorpusId).HasMaxLength(64);
        builder.Property(c => c.ContentHash).HasMaxLength(64);
        // Npgsql maps List<string> to text[].
        builder.Property(c => c.ParagraphIds).HasColumnType("text[]");

        builder.HasIndex(c => new { c.DocumentId, c.Chunking, c.CorpusId }).IsUnique();

        builder.HasMany(c => c.Embeddings).WithOne().HasForeignKey(e => e.ChunkId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ChunkEmbeddingConfiguration : IEntityTypeConfiguration<ChunkEmbeddingRecord>
{
    public void Configure(EntityTypeBuilder<ChunkEmbeddingRecord> builder)
    {
        builder.ToTable("chunk_embeddings");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Model).HasMaxLength(200);
        builder.Property(e => e.ContentHash).HasMaxLength(64);

        // No dimension in the column type: vectors of several models (768, 3072, ...) live side by side, as in
        // FilmSearch ADR-0008. Exact scan for now: pgvector limits only indexes (HNSW on `vector` up to 2000 dimensions,
        // on `halfvec` up to 4000), not the column, so the full 3072-dim Gemini vector fits. The index is ADR-0009 (I14).
        builder.Property(e => e.Vector).HasColumnType("vector");

        builder.HasIndex(e => new { e.ChunkId, e.Model }).IsUnique();

        // I17: a new version looks up stored vectors by the hash of the embedded text (spec 11 §4).
        builder.HasIndex(e => new { e.Model, e.Dimensions, e.ContentHash });
    }
}

/// <summary>I17 (spec 11 §2): the document of an edition and its served version.</summary>
internal sealed class EditionConfiguration : IEntityTypeConfiguration<EditionRecord>
{
    public void Configure(EntityTypeBuilder<EditionRecord> builder)
    {
        builder.ToTable("editions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Edition).HasMaxLength(64);
        builder.Property(e => e.Book).HasMaxLength(64);
        builder.Property(e => e.Language).HasMaxLength(8);

        // The principal key of documents.edition (unique).
        builder.HasAlternateKey(e => e.Edition);

        // NO ACTION is checked at the end of the statement: the served version cannot be deleted alone, but deleting the
        // document (cascade to all its versions) passes.
        builder.HasOne<DocumentRecord>().WithMany().HasForeignKey(e => e.ServedDocumentId).OnDelete(DeleteBehavior.NoAction);
    }
}

/// <summary>I17 (spec 11 §3, ADR-0012): the job queue.</summary>
internal sealed class JobConfiguration : IEntityTypeConfiguration<JobRecord>
{
    /// <summary>One queued or running job per target: a second import or a second upload of the same edition gets 409.</summary>
    public const string ActiveTargetIndex = "ix_jobs_active_target";

    public void Configure(EntityTypeBuilder<JobRecord> builder)
    {
        builder.ToTable("jobs");
        builder.HasKey(j => j.Id);

        builder.Property(j => j.Kind).HasMaxLength(16);
        builder.Property(j => j.Target).HasMaxLength(128);
        builder.Property(j => j.State).HasMaxLength(16);
        builder.Property(j => j.Trigger).HasMaxLength(16);
        builder.Property(j => j.WorkerId).HasMaxLength(200);
        builder.Property(j => j.Parameters).HasColumnType("jsonb");
        builder.Property(j => j.Progress).HasColumnType("jsonb");
        builder.Property(j => j.Result).HasColumnType("jsonb");

        builder.HasIndex(j => j.Target).IsUnique().HasFilter("state IN ('queued', 'running')").HasDatabaseName(ActiveTargetIndex);
        builder.HasIndex(j => new { j.State, j.QueuedAt });
    }
}
