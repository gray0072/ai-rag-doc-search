using System.Security.Claims;
using System.Security.Cryptography;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Identity;

namespace DocSearch.Api.Hosting;

/// <summary>
/// Who sends the request (I18, spec 12 §2, ADR-0015): the signed-in user (id, admin role) from the auth cookie, or an
/// anonymous visitor. <see cref="Scope"/> is what the request may read; <see cref="OwnerId"/> owns its conversations (the
/// user id, or the anonymous id of the <c>ds_anon</c> cookie, which is issued the first time a visitor needs one).
/// Scoped: one per request.
/// </summary>
public sealed class Visitor(IHttpContextAccessor accessor)
{
    private readonly HttpContext _http = accessor.HttpContext ?? throw new InvalidOperationException("A visitor exists only inside a request.");
    private Guid? _issued;

    /// <summary>The Identity user id of a signed-in user; null when anonymous.</summary>
    public Guid? UserId => TryGetUserId(_http.User, out var id) ? id : null;

    /// <summary>The user has the role <c>admin</c> (a claim of the auth cookie).</summary>
    public bool IsAdmin => UserId is not null && _http.User.IsInRole(Roles.Admin);

    /// <summary>What the request may read (spec 12 §3).</summary>
    public AccessScope Scope => UserId is { } id ? new AccessScope(id, IsAdmin) : AccessScope.Anonymous;

    /// <summary>The anonymous id of the <c>ds_anon</c> cookie; null when the request has none (or a malformed one).</summary>
    public Guid? AnonymousId => _issued ?? (AnonymousCookie.TryParse(_http.Request.Cookies[AnonymousCookie.Name], out var id) ? id : null);

    /// <summary>The owner of the request's conversations if it has one already (no cookie is issued): for lists and reads.</summary>
    public Guid? ExistingOwnerId => UserId ?? AnonymousId;

    /// <summary>
    /// The owner of a new conversation: the user id, or the anonymous id; an anonymous visitor without the cookie gets a
    /// new random id in a <c>ds_anon</c> cookie with the response (call it before the response starts).
    /// </summary>
    public Guid OwnerId()
    {
        if (ExistingOwnerId is { } owner)
        {
            return owner;
        }

        var id = AnonymousCookie.NewId();
        _http.Response.Cookies.Append(AnonymousCookie.Name, AnonymousCookie.Format(id), AnonymousCookie.CreateOptions());
        _issued = id;
        return id;
    }

    /// <summary>The Identity user id (<see cref="ClaimTypes.NameIdentifier"/>) of an authenticated request.</summary>
    public static bool TryGetUserId(ClaimsPrincipal user, out Guid userId)
    {
        ArgumentNullException.ThrowIfNull(user);
        userId = Guid.Empty;
        return user.Identity?.IsAuthenticated == true
            && Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out userId)
            && userId != Guid.Empty;
    }
}

/// <summary>
/// The anonymous owner cookie <c>ds_anon</c> (I18, as FilmSearch's <c>fs_sid</c>): a random id that owns an anonymous
/// visitor's conversations. It is not a credential for documents: an anonymous visitor reads only public documents.
/// </summary>
public static class AnonymousCookie
{
    public const string Name = "ds_anon";

    public static readonly TimeSpan MaxAge = TimeSpan.FromDays(365);

    /// <summary>A new id with 128 random bits from a cryptographic RNG, so it cannot be guessed.</summary>
    public static Guid NewId() => new(RandomNumberGenerator.GetBytes(16));

    public static string Format(Guid id) => id.ToString("N");

    public static bool TryParse(string? value, out Guid id) =>
        Guid.TryParseExact(value, "N", out id) && id != Guid.Empty;

    /// <summary>Removes the cookie: after a sign-in (its conversations now belong to the user) and a sign-out.</summary>
    public static void Delete(HttpResponse response)
    {
        ArgumentNullException.ThrowIfNull(response);
        response.Cookies.Delete(Name, CreateOptions());
    }

    public static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        MaxAge = MaxAge,
        IsEssential = true,
    };
}

/// <summary>
/// The client id of I19's budgets, turns and ratings (spec 13 §4) with users (I18): <c>user:&lt;id&gt;</c> for a
/// signed-in user (the <c>X-Client-Id</c> header is then ignored: a user cannot spend another client's budget or escape
/// their own), otherwise <see cref="HeaderClientIdResolver"/> (the header, or <c>anonymous</c>).
/// </summary>
public sealed class UserClientIdResolver : IClientIdResolver
{
    private readonly HeaderClientIdResolver _header = new();

    public const string UserPrefix = "user:";

    public ClientIdentity Resolve(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        return Visitor.TryGetUserId(context.User, out var id)
            ? new ClientIdentity(UserPrefix + id.ToString("N"), null)
            : _header.Resolve(context);
    }
}
