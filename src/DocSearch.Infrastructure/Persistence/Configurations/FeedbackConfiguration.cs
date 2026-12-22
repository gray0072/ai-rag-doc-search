using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocSearch.Infrastructure.Persistence.Configurations;

// EF Core mapping of the feedback of spec 13 §2 (I19). Deleting a turn (its conversation) deletes its feedback.

internal sealed class FeedbackConfiguration : IEntityTypeConfiguration<FeedbackRecord>
{
    public void Configure(EntityTypeBuilder<FeedbackRecord> builder)
    {
        builder.ToTable("feedback");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.Rating).HasMaxLength(8);
        builder.Property(f => f.Reason).HasMaxLength(1000);
        builder.Property(f => f.ClientId).HasMaxLength(128);

        // One rating per turn; the owner's list shows the latest first.
        builder.HasIndex(f => f.TurnId).IsUnique();
        builder.HasIndex(f => f.UpdatedAt);

        builder.HasOne<TurnRecord>().WithMany().HasForeignKey(f => f.TurnId).OnDelete(DeleteBehavior.Cascade);
    }
}
