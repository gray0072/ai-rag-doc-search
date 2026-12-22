using System.Text.RegularExpressions;

namespace DocSearch.Api.Hosting;

/// <summary>Who asks: the id the budgets, turns and ratings are counted under, or why the request's id is refused.</summary>
/// <param name="ClientId">The id; null when <paramref name="Error"/> is set.</param>
/// <param name="Error">Why the request's id is invalid (a 400 <c>invalidClientId</c>); null: valid.</param>
public readonly record struct ClientIdentity(string? ClientId, string? Error);

/// <summary>
/// Finds who sent a request (I19, spec 13 §4). Until users exist (I18) the default is <see cref="HeaderClientIdResolver"/>;
/// I18 registers its own resolver (the signed-in user) before the modules, and the budgets, turns and ratings use it
/// without other changes.
/// </summary>
public interface IClientIdResolver
{
    ClientIdentity Resolve(HttpContext context);
}

/// <summary>
/// The client id of the optional <c>X-Client-Id</c> header: 1–64 characters of letters, digits, <c>.</c>, <c>_</c>,
/// <c>@</c> and <c>-</c>; without it, <see cref="Anonymous"/> (all anonymous requests share one client budget). The
/// header is not authentication: a client that changes it gets a new client budget, so the service budget is the real
/// cap until I18. No <c>:</c>, so a header can never look like an I18 user id (<c>user:&lt;id&gt;</c>).
/// </summary>
public sealed partial class HeaderClientIdResolver : IClientIdResolver
{
    public const string HeaderName = "X-Client-Id";

    public const string Anonymous = "anonymous";

    public const int MaxLength = 64;

    public ClientIdentity Resolve(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var values = context.Request.Headers[HeaderName];
        if (values.Count == 0 || string.IsNullOrWhiteSpace(values.ToString()))
        {
            return new ClientIdentity(Anonymous, null);
        }

        var id = values.Count == 1 ? values[0]!.Trim() : null;
        return id is not null && ClientIdPattern().IsMatch(id)
            ? new ClientIdentity(id, null)
            : new ClientIdentity(null, $"{HeaderName} must be one value of 1–{MaxLength} letters, digits, '.', '_', '@' or '-'.");
    }

    [GeneratedRegex(@"^[A-Za-z0-9._@-]{1,64}$")]
    private static partial Regex ClientIdPattern();
}
