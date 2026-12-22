using Microsoft.AspNetCore.Identity;

namespace DocSearch.Infrastructure.Identity;

/// <summary>
/// A registered user (I18, ASP.NET Core Identity, schema <c>identity</c>; ADR-0015). The user name is the email. The id
/// owns the user's conversations and is what access lists name (<c>docs.edition_readers.user_id</c>).
/// </summary>
public sealed class AppUser : IdentityUser<Guid>
{
    public DateTimeOffset CreatedAt { get; set; }
}

/// <summary>Role names (I18).</summary>
public static class Roles
{
    /// <summary>The admin endpoints (<c>/api/admin/...</c>) and every document (spec 12 §3).</summary>
    public const string Admin = "admin";
}

/// <summary>Input limits of the auth endpoints (as FilmSearch).</summary>
public static class AuthLimits
{
    public const int PasswordMinLength = 8;

    /// <summary>Hashing very long passwords costs CPU for nothing; 128 is far above any password manager default.</summary>
    public const int PasswordMaxLength = 128;

    /// <summary>Length of the Identity user name and email columns.</summary>
    public const int EmailMaxLength = 256;

    /// <summary>Length of a group name.</summary>
    public const int GroupNameMaxLength = 64;
}
