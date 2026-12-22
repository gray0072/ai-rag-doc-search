using System.Net;
using System.Net.Http.Json;
using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Auth;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DocSearch.IntegrationTests.Infrastructure;

/// <summary>
/// The API in process (TestServer) against the Testcontainers database, environment <c>Testing</c> (not Development: the
/// API's user secrets with the real key are not loaded). Migrations run on startup. The AI cache is in memory, and every
/// AI HTTP call goes to <see cref="Transport"/>, which refuses by default, so no test reaches a model or the network
/// (AGENTS.md); fake a provider with <c>factory.Transport = fake.CreateHandler</c> (<see cref="FakeOpenAIProvider"/>). The
/// OpenRouter key is a dummy value, so the AI clients can be created. <paramref name="settings"/> are extra configuration
/// values; <paramref name="configureServices"/> runs last; <paramref name="environment"/> replaces <c>Testing</c>.
/// <para>
/// Visitors (I18, spec 12): every client of <see cref="WebApplicationFactory{TEntryPoint}.CreateClient()"/> is one
/// anonymous visitor, <see cref="Visitor"/>, whose <c>ds_anon</c> cookie is a default header, so the conversations it
/// starts stay its own from client to client (as in one browser). <see cref="CreateAnonymousClient"/> is another
/// anonymous visitor; <see cref="CreateAdminClientAsync"/> and <see cref="CreateUserClientAsync"/> are signed in (the
/// <c>ds_auth</c> cookie as a header); <see cref="CreateBrowserClient"/> keeps cookies like a browser, over https. The
/// admin account <see cref="AdminEmail"/> is seeded at startup.
/// </para>
/// </summary>
public sealed class DocSearchApiFactory(
    PostgresFixture postgres,
    string? connectionString = null,
    IReadOnlyDictionary<string, string?>? settings = null,
    Action<IServiceCollection>? configureServices = null,
    string environment = HostEnvironmentExtensions.Testing) : WebApplicationFactory<Program>
{
    /// <summary>The innermost HTTP handler of the AI clients; replace it before the first request to fake a provider.</summary>
    public Func<HttpMessageHandler> Transport { get; set; } = () => new NoNetworkHandler();

    /// <summary>The seeded admin account of every test host (test values, not a secret).</summary>
    public const string AdminEmail = "admin@docsearch.test";

    public const string AdminPassword = "admin-password-for-tests";

    /// <summary>The password of the accounts <see cref="CreateUserClientAsync"/> registers.</summary>
    public const string UserPassword = "user-password-for-tests";

    /// <summary>The anonymous visitor of the clients of <c>CreateClient()</c>.</summary>
    public Guid Visitor { get; } = AnonymousCookie.NewId();

    /// <summary>A client of another anonymous visitor (its own <c>ds_anon</c> cookie).</summary>
    public HttpClient CreateAnonymousClient(Guid? visitor = null)
    {
        var client = CreateDefaultClient();
        client.DefaultRequestHeaders.Remove("Cookie");
        client.DefaultRequestHeaders.Add("Cookie", $"{AnonymousCookie.Name}={AnonymousCookie.Format(visitor ?? AnonymousCookie.NewId())}");
        return client;
    }

    /// <summary>A client that keeps the cookies of the responses, over https (the cookies are <c>Secure</c>), with no cookie at first.</summary>
    public HttpClient CreateBrowserClient()
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        client.DefaultRequestHeaders.Remove("Cookie");
        return client;
    }

    /// <summary>A client signed in as the seeded admin.</summary>
    public Task<HttpClient> CreateAdminClientAsync() => SignInAsync(AdminEmail, AdminPassword);

    /// <summary>A client signed in as <paramref name="email"/>; the account is registered first when it does not exist.</summary>
    public async Task<HttpClient> CreateUserClientAsync(string email)
    {
        using var anonymous = CreateDefaultClient();
        anonymous.DefaultRequestHeaders.Remove("Cookie");
        using var register = await anonymous.PostAsJsonAsync("/api/auth/register", new { email, password = UserPassword });
        if (register.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Conflict))
        {
            throw new InvalidOperationException($"Register {email}: {(int)register.StatusCode} {await register.Content.ReadAsStringAsync()}");
        }

        return await SignInAsync(email, UserPassword);
    }

    /// <summary>Signs in and returns a client that sends the auth cookie (and no anonymous cookie).</summary>
    public async Task<HttpClient> SignInAsync(string email, string password)
    {
        var client = CreateDefaultClient();
        client.DefaultRequestHeaders.Remove("Cookie");
        using var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        if (login.StatusCode != HttpStatusCode.OK)
        {
            throw new InvalidOperationException($"Sign-in {email}: {(int)login.StatusCode} {await login.Content.ReadAsStringAsync()}");
        }

        var cookie = login.Headers.GetValues("Set-Cookie")
            .Select(c => c.Split(';')[0])
            .Single(c => c.StartsWith(AuthModule.AuthCookieName + "=", StringComparison.Ordinal));
        client.DefaultRequestHeaders.Add("Cookie", cookie);
        return client;
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        client.DefaultRequestHeaders.Add("Cookie", $"{AnonymousCookie.Name}={AnonymousCookie.Format(Visitor)}");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionName}", connectionString ?? postgres.ConnectionString);
        builder.UseSetting(DatabaseSetup.MigrateOnStartupKey, "true");
        builder.UseSetting("AI:CachePath", AiSetup.InMemoryCache);
        builder.UseSetting("AI:Providers:openrouter:ApiKey", "test-key");
        builder.UseSetting("Auth:Admin:Email", AdminEmail);
        builder.UseSetting("Auth:Admin:Password", AdminPassword);
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton(new AiTransport(() => Transport()));
            configureServices?.Invoke(services);
        });
    }

    /// <summary>Fails every request: a test that calls a model without faking the provider fails loudly.</summary>
    private sealed class NoNetworkHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new InvalidOperationException($"Integration tests must not call AI providers: {request.Method} {request.RequestUri}.");
    }
}
