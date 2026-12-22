using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocSearch.Infrastructure.Persistence.Configurations;

// EF Core mapping of the spend of spec 13 §4: the rows the daily budgets sum. No foreign key to the turn.

internal sealed class SpendConfiguration : IEntityTypeConfiguration<SpendRecord>
{
    public void Configure(EntityTypeBuilder<SpendRecord> builder)
    {
        builder.ToTable("spend");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.ClientId).HasMaxLength(128);
        builder.Property(s => s.PaidUsd).HasPrecision(14, 8);

        // The budgets sum one day, of the service and of one client.
        builder.HasIndex(s => s.CreatedAt);
        builder.HasIndex(s => new { s.ClientId, s.CreatedAt });
    }
}
