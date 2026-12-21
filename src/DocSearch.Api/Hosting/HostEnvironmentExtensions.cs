namespace DocSearch.Api.Hosting;

public static class HostEnvironmentExtensions
{
    /// <summary>The environment of the integration tests (<c>WebApplicationFactory</c>).</summary>
    public const string Testing = "Testing";

    /// <summary>
    /// Development or the integration tests: what is open only on a developer's machine (the OpenAPI document, later the
    /// admin import, spec 09 §4). The tests do not run as Development, so the API's user secrets are not loaded there.
    /// </summary>
    public static bool IsDevelopmentOrTesting(this IHostEnvironment environment) =>
        environment.IsDevelopment() || environment.IsEnvironment(Testing);
}
