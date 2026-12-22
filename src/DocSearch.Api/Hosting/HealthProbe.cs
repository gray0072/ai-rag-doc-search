namespace DocSearch.Api.Hosting;

/// <summary>
/// The health check of the container image (I21, spec 15 §2): <c>dotnet DocSearch.Api.dll healthcheck [url]</c> gets
/// <c>/health</c> of the running API and exits 0 when it answers 2xx, else 1. The chiseled base image has no shell, curl
/// or wget, so the API's own assembly is the probe; it returns before the host is built (no configuration, no
/// database). The default URL is the first port of <c>ASPNETCORE_HTTP_PORTS</c> (8080 in the .NET images) on loopback.
/// </summary>
internal static class HealthProbe
{
    public const string Command = "healthcheck";

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public static bool IsRequested(IReadOnlyList<string> args) => args is [Command, ..];

    /// <summary>The URL of the probe: the argument after the command, else <c>/health</c> on the first HTTP port.</summary>
    public static Uri ResolveUrl(IReadOnlyList<string> args, string? httpPorts)
    {
        if (args.Count > 1)
        {
            return new Uri(args[1], UriKind.Absolute);
        }

        var port = httpPorts?.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault() ?? "8080";
        return new Uri($"http://127.0.0.1:{port}/health");
    }

    /// <summary>Gets the URL once; 0 on a 2xx answer, 1 otherwise (the reason on <paramref name="error"/>).</summary>
    public static async Task<int> RunAsync(Uri url, TextWriter error, HttpMessageHandler? handler = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(url);
        ArgumentNullException.ThrowIfNull(error);
        using var client = handler is null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        client.Timeout = Timeout;
        try
        {
            using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
            if (response.IsSuccessStatusCode)
            {
                return 0;
            }

            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            await error.WriteLineAsync($"{url}: {(int)response.StatusCode} {body}").ConfigureAwait(false);
            return 1;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            await error.WriteLineAsync($"{url}: {ex.Message}").ConfigureAwait(false);
            return 1;
        }
    }
}
