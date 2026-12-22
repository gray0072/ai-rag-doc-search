using System.ComponentModel.DataAnnotations;
using DocSearch.Api.Hosting;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Conversations;
using DocSearch.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace DocSearch.Api.Modules.Auth;

/// <summary>
/// Users (I18, spec 12 §2, ADR-0015; FilmSearch ADR-0010): register, sign in and out with an HttpOnly cookie for the web
/// app, the current user, the <c>admin</c> policy of <c>/api/admin/...</c>. Signing in moves the anonymous visitor's
/// conversations to the account. The visitor of a request is <see cref="Visitor"/>; I19's client id of a signed-in user is
/// <c>user:&lt;id&gt;</c> (<see cref="UserClientIdResolver"/>).
/// </summary>
public static partial class AuthModule
{
    /// <summary>Authorization policy of the admin endpoints.</summary>
    public const string AdminPolicy = "admin";

    public const string AuthCookieName = "ds_auth";

    public static readonly TimeSpan AuthCookieLifetime = TimeSpan.FromDays(14);

    /// <summary>
    /// The folder of the data protection keys that sign the cookies (I21 deployment: a volume). Empty: ASP.NET Core's
    /// default (the user profile), fine for development; in a container the keys would be lost on every restart and
    /// every visitor signed out.
    /// </summary>
    public const string KeysPathKey = "DataProtection:KeysPath";

    /// <summary>
    /// Identity with the EF Core stores, the auth cookie, the admin policy, the <see cref="Visitor"/> of a request and the
    /// client id of a signed-in user. Call it before the modules: I19's modules register their default client id
    /// resolver with <c>TryAdd</c>.
    /// </summary>
    public static IServiceCollection AddAuthModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddIdentityInfrastructure(configuration);
        services.AddOptions<AuthOptions>().Bind(configuration.GetSection(AuthOptions.SectionName));
        services.AddHttpContextAccessor();
        services.AddScoped<Visitor>();
        services.AddSingleton<IClientIdResolver, UserClientIdResolver>();
        if (configuration[KeysPathKey] is { Length: > 0 } keysPath)
        {
            // One key ring per deployment; the keys are not encrypted at rest (the volume is readable only on the host).
            services.AddDataProtection().SetApplicationName("docsearch").PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        }

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = AuthCookieName;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            // Lax: not sent with cross-site POSTs, which (with JSON-only bodies) is the CSRF protection of the API.
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.ExpireTimeSpan = AuthCookieLifetime;
            options.SlidingExpiration = true;
            // An API: answer 401 / 403 instead of redirecting to a login page.
            options.Events.OnRedirectToLogin = context =>
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return Task.CompletedTask;
            };
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });

        services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, policy => policy.RequireAuthenticatedUser().RequireRole(Roles.Admin));
        return services;
    }

    /// <summary>The group <c>/api/admin</c>: every endpoint needs the admin role (401 without a user, 403 for other users).</summary>
    public static RouteGroupBuilder MapAdminGroup(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        return app.MapGroup("/api/admin")
            .WithTags("Admin")
            .RequireAuthorization(AdminPolicy)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);
    }

    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.MapGroup("/api/auth").WithTags("Auth");
        group.MapPost("/register", RegisterAsync)
            .WithName("Register")
            .WithSummary("Create an account and sign it in")
            .WithDescription(
                "The anonymous visitor's conversations move to the account. Password: 8-128 characters, no composition rules. "
                + "400: validation problem (errors per field Email / Password); 403: registrationClosed; 409: emailTaken.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPost("/login", LoginAsync)
            .WithName("Login")
            .WithSummary("Sign in with email and password (cookie ds_auth)")
            .WithDescription(
                "The anonymous visitor's conversations move to the account. 401: invalidCredentials (unknown email or wrong password), "
                + "lockedOut (5 failures: 5 minutes); 400: validation problem.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized);
        group.MapPost("/logout", LogoutAsync)
            .WithName("Logout")
            .WithSummary("Sign out; the next anonymous request starts with no conversations");
        group.MapGet("/me", MeAsync)
            .WithName("GetCurrentUser")
            .WithSummary("The signed-in user with roles and groups, or authenticated false");
        return app;
    }

    /// <summary>Creates the admin role and the configured admin account (after the migrations).</summary>
    public static async Task SeedAdminAsync(this IServiceProvider services, CancellationToken cancellationToken)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AdminAccountSeeder>().SeedAsync(cancellationToken);
    }

    private static async Task<Results<Ok<CurrentUser>, ValidationProblem, ProblemHttpResult>> RegisterAsync(
        RegisterRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        AccessAdmin access,
        IOptions<AuthOptions> options,
        TimeProvider time,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        if (!options.Value.AllowRegistration)
        {
            return Problem(StatusCodes.Status403Forbidden, AuthErrorCodes.RegistrationClosed, "Registration is closed.", "Ask an administrator for an account.");
        }

        if (Invalid(request) is { } invalid)
        {
            return invalid;
        }

        var email = request.Email!.Trim();
        var now = time.GetUtcNow();
        var user = new AppUser { Id = Guid.CreateVersion7(now), UserName = email, Email = email, CreatedAt = now };
        var result = await users.CreateAsync(user, request.Password!);
        if (!result.Succeeded)
        {
            if (result.Errors.Any(e => e.Code is nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName)))
            {
                return Problem(StatusCodes.Status409Conflict, AuthErrorCodes.EmailTaken, "An account with this email already exists.", null);
            }

            // Password rules and email format: field errors like the request validation.
            return TypedResults.ValidationProblem(result.Errors
                .GroupBy(e => e.Code.StartsWith("Password", StringComparison.Ordinal) ? "Password" : "Email")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()));
        }

        await SignInAsync(user, signIn, http, cancellationToken);
        return TypedResults.Ok(await CurrentUserAsync(user, users, access, cancellationToken));
    }

    private static async Task<Results<Ok<CurrentUser>, ValidationProblem, ProblemHttpResult>> LoginAsync(
        LoginRequest request,
        UserManager<AppUser> users,
        SignInManager<AppUser> signIn,
        AccessAdmin access,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        if (Invalid(request) is { } invalid)
        {
            return invalid;
        }

        var user = await users.FindByEmailAsync(request.Email!.Trim());
        if (user is null)
        {
            return LoginProblem(AuthErrorCodes.InvalidCredentials);
        }

        // Checks the password and the lockout without signing in yet: the move of the anonymous conversations runs first.
        var result = await signIn.CheckPasswordSignInAsync(user, request.Password!, lockoutOnFailure: true);
        if (result.IsLockedOut)
        {
            return LoginProblem(AuthErrorCodes.LockedOut);
        }

        if (!result.Succeeded)
        {
            return LoginProblem(AuthErrorCodes.InvalidCredentials);
        }

        await SignInAsync(user, signIn, http, cancellationToken);
        return TypedResults.Ok(await CurrentUserAsync(user, users, access, cancellationToken));
    }

    private static async Task<NoContent> LogoutAsync(SignInManager<AppUser> signIn, HttpContext http)
    {
        await signIn.SignOutAsync();
        AnonymousCookie.Delete(http.Response);
        return TypedResults.NoContent();
    }

    private static async Task<Ok<CurrentUser>> MeAsync(HttpContext http, UserManager<AppUser> users, AccessAdmin access, CancellationToken cancellationToken)
    {
        if (!Visitor.TryGetUserId(http.User, out _) || await users.GetUserAsync(http.User) is not { } user)
        {
            return TypedResults.Ok(CurrentUser.Anonymous);
        }

        return TypedResults.Ok(await CurrentUserAsync(user, users, access, cancellationToken));
    }

    /// <summary>
    /// Moves the anonymous visitor's conversations to the user, then issues the cookie (a failed move signs nobody in).
    /// Only an anonymous request moves anything: signing in as B while signed in as A must not give A's conversations to B.
    /// The anonymous cookie is removed.
    /// </summary>
    private static async Task SignInAsync(AppUser user, SignInManager<AppUser> signIn, HttpContext http, CancellationToken cancellationToken)
    {
        var visitor = http.RequestServices.GetRequiredService<Visitor>();
        if (visitor.UserId is null && visitor.AnonymousId is { } anonymous)
        {
            var moved = await http.RequestServices.GetRequiredService<ConversationStore>().MoveAsync(anonymous, user.Id, cancellationToken);
            if (moved > 0)
            {
                var logger = http.RequestServices.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(AuthModule).FullName!);
                LogMoved(logger, moved);
            }
        }

        await signIn.SignInAsync(user, isPersistent: true);
        AnonymousCookie.Delete(http.Response);
    }

    private static async Task<CurrentUser> CurrentUserAsync(AppUser user, UserManager<AppUser> users, AccessAdmin access, CancellationToken cancellationToken) =>
        new(true, user.Email, [.. (await users.GetRolesAsync(user)).Order(StringComparer.Ordinal)], await access.GroupsOfAsync(user.Id, cancellationToken));

    /// <summary>The data annotations of the request as a validation problem (errors keyed by property: <c>Email</c>, <c>Password</c>).</summary>
    private static ValidationProblem? Invalid(object request)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(request, new ValidationContext(request), results, validateAllProperties: true))
        {
            return null;
        }

        return TypedResults.ValidationProblem(
            results.SelectMany(r => r.MemberNames.DefaultIfEmpty("").Select(m => (Member: m, r.ErrorMessage)))
                .GroupBy(x => x.Member, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage ?? "Invalid.").ToArray(), StringComparer.Ordinal),
            title: "The request is invalid.");
    }

    private static ProblemHttpResult LoginProblem(string code) => Problem(
        StatusCodes.Status401Unauthorized,
        code,
        code == AuthErrorCodes.LockedOut ? "Too many failed attempts. Try again in a few minutes." : "The email or password is incorrect.",
        null);

    private static ProblemHttpResult Problem(int status, string code, string title, string? detail) =>
        TypedResults.Problem(statusCode: status, title: title, detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });

    [LoggerMessage(Level = LogLevel.Information, Message = "Sign-in moved {Count} anonymous conversation(s) to the account")]
    private static partial void LogMoved(ILogger logger, int count);
}
