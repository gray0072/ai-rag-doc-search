using DocSearch.Api.Hosting;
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

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting($"ConnectionStrings:{DatabaseSetup.ConnectionName}", connectionString ?? postgres.ConnectionString);
        builder.UseSetting(DatabaseSetup.MigrateOnStartupKey, "true");
        builder.UseSetting("AI:CachePath", AiSetup.InMemoryCache);
        builder.UseSetting("AI:Providers:openrouter:ApiKey", "test-key");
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
