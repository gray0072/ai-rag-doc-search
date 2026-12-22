using DocSearch.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocSearch.Infrastructure.Persistence.Configurations;

// I18 (spec 12, ADR-0015): the access lists of documents and the groups, in the schema docs, and the ASP.NET Core
// Identity tables in the schema identity with short snake_case names (as FilmSearch). Columns and keys of Identity come
// from IdentityDbContext; only table and index names change here.

internal sealed class EditionReaderConfiguration : IEntityTypeConfiguration<EditionReaderRecord>
{
    public void Configure(EntityTypeBuilder<EditionReaderRecord> builder)
    {
        builder.ToTable("edition_readers", t => t.HasCheckConstraint("ck_edition_readers_one_reader", "(user_id IS NULL) <> (group_id IS NULL)"));
        builder.HasKey(r => r.Id);

        builder.HasOne<EditionRecord>().WithMany().HasForeignKey(r => r.EditionId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(r => r.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<GroupRecord>().WithMany().HasForeignKey(r => r.GroupId).OnDelete(DeleteBehavior.Cascade);

        // A user or a group is a reader of a document once (PostgreSQL: NULLs are distinct, so each index covers its kind).
        builder.HasIndex(r => new { r.EditionId, r.UserId }).IsUnique();
        builder.HasIndex(r => new { r.EditionId, r.GroupId }).IsUnique();
        builder.HasIndex(r => r.UserId);
        builder.HasIndex(r => r.GroupId);
    }
}

internal sealed class GroupConfiguration : IEntityTypeConfiguration<GroupRecord>
{
    public void Configure(EntityTypeBuilder<GroupRecord> builder)
    {
        builder.ToTable("groups");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Name).HasMaxLength(AuthLimits.GroupNameMaxLength);
        builder.HasIndex(g => g.Name).IsUnique();
    }
}

internal sealed class GroupMemberConfiguration : IEntityTypeConfiguration<GroupMemberRecord>
{
    public void Configure(EntityTypeBuilder<GroupMemberRecord> builder)
    {
        builder.ToTable("group_members");
        builder.HasKey(m => new { m.GroupId, m.UserId });
        builder.HasOne<GroupRecord>().WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(m => m.UserId);
    }
}

internal static class IdentitySchema
{
    public const string Name = "identity";
}

internal sealed class AppUserConfiguration : IEntityTypeConfiguration<AppUser>
{
    public void Configure(EntityTypeBuilder<AppUser> builder)
    {
        builder.ToTable("users", IdentitySchema.Name);
        builder.HasIndex(u => u.NormalizedUserName).HasDatabaseName("ix_users_normalized_user_name");
        builder.HasIndex(u => u.NormalizedEmail).HasDatabaseName("ix_users_normalized_email");
    }
}

internal sealed class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        builder.ToTable("roles", IdentitySchema.Name);
        builder.HasIndex(r => r.NormalizedName).HasDatabaseName("ix_roles_normalized_name");
    }
}

internal sealed class UserRoleConfiguration : IEntityTypeConfiguration<IdentityUserRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserRole<Guid>> builder) => builder.ToTable("user_roles", IdentitySchema.Name);
}

internal sealed class UserClaimConfiguration : IEntityTypeConfiguration<IdentityUserClaim<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserClaim<Guid>> builder) => builder.ToTable("user_claims", IdentitySchema.Name);
}

internal sealed class UserLoginConfiguration : IEntityTypeConfiguration<IdentityUserLogin<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserLogin<Guid>> builder) => builder.ToTable("user_logins", IdentitySchema.Name);
}

internal sealed class UserTokenConfiguration : IEntityTypeConfiguration<IdentityUserToken<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityUserToken<Guid>> builder) => builder.ToTable("user_tokens", IdentitySchema.Name);
}

internal sealed class RoleClaimConfiguration : IEntityTypeConfiguration<IdentityRoleClaim<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRoleClaim<Guid>> builder)
    {
        builder.ToTable("role_claims", IdentitySchema.Name);
        // The same relationship as Identity's; only the constraint name (the convention used the old table name).
        builder.HasOne<IdentityRole<Guid>>().WithMany().HasForeignKey(c => c.RoleId).HasConstraintName("fk_role_claims_roles_role_id");
    }
}
