using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocSearch.Infrastructure.Persistence.Configurations;

// EF Core mapping of the conversations of spec 09 §2 (I15). Deleting a conversation deletes its turns (cascade).

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<ConversationRecord>
{
    public void Configure(EntityTypeBuilder<ConversationRecord> builder)
    {
        builder.ToTable("conversations");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Title).HasMaxLength(80);

        // The list shows the latest conversations first; I18: the list of one owner.
        builder.HasIndex(c => c.UpdatedAt);
        builder.HasIndex(c => new { c.OwnerId, c.UpdatedAt });

        builder.HasMany(c => c.Turns).WithOne().HasForeignKey(t => t.ConversationId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class TurnConfiguration : IEntityTypeConfiguration<TurnRecord>
{
    public void Configure(EntityTypeBuilder<TurnRecord> builder)
    {
        builder.ToTable("turns");
        builder.HasKey(t => t.Id);

        builder.Property(t => t.Language).HasMaxLength(8);
        builder.Property(t => t.Method).HasMaxLength(16);
        // Npgsql maps List<string> to text[].
        builder.Property(t => t.Citations).HasColumnType("text[]");
        builder.Property(t => t.CostUsd).HasPrecision(12, 6);

        builder.HasIndex(t => new { t.ConversationId, t.Seq }).IsUnique();

        // I19: the cost of the request (a cheap call costs less than a millionth of a dollar), its trace and who asked.
        builder.Property(t => t.PaidUsd).HasPrecision(14, 8);
        builder.Property(t => t.TraceId).HasMaxLength(32);
        builder.Property(t => t.ClientId).HasMaxLength(128).HasDefaultValue("anonymous");

        // The daily budgets and the usage report sum the turns of a day, of the service and of one client.
        builder.HasIndex(t => t.CreatedAt);
        builder.HasIndex(t => new { t.ClientId, t.CreatedAt });
        builder.HasIndex(t => t.TraceId);
    }
}
