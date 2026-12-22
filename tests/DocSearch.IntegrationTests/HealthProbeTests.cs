using System.Net;
using DocSearch.Api.Hosting;
using DocSearch.IntegrationTests.Infrastructure;

namespace DocSearch.IntegrationTests;

/// <summary>The container health check (I21): <c>dotnet DocSearch.Api.dll healthcheck</c>.</summary>
public sealed class HealthProbeTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly DocSearchApiFactory _factory = new(postgres);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Probe_of_the_running_api_exits_0()
    {
        using var handler = _factory.Server.CreateHandler();
        using var error = new StringWriter();

        var code = await HealthProbe.RunAsync(new Uri("http://localhost/health"), error, handler, Ct);

        code.ShouldBe(0, error.ToString());
    }

    [Fact]
    public async Task Probe_of_an_unhealthy_api_exits_1_with_the_status()
    {
        using var handler = new StaticHandler(HttpStatusCode.ServiceUnavailable, "Unhealthy");
        using var error = new StringWriter();

        var code = await HealthProbe.RunAsync(new Uri("http://127.0.0.1:8080/health"), error, handler, Ct);

        code.ShouldBe(1);
        error.ToString().ShouldContain("503 Unhealthy");
    }

    [Fact]
    public async Task Probe_of_an_api_that_is_not_listening_exits_1()
    {
        using var handler = new StaticHandler(new HttpRequestException("Connection refused"));
        using var error = new StringWriter();

        var code = await HealthProbe.RunAsync(new Uri("http://127.0.0.1:8080/health"), error, handler, Ct);

        code.ShouldBe(1);
        error.ToString().ShouldContain("Connection refused");
    }

    [Theory]
    [InlineData(null, "http://127.0.0.1:8080/health")]
    [InlineData("8080", "http://127.0.0.1:8080/health")]
    [InlineData("5000;5001", "http://127.0.0.1:5000/health")]
    public void Url_is_health_on_the_first_http_port(string? ports, string expected)
    {
        HealthProbe.ResolveUrl(["healthcheck"], ports).ShouldBe(new Uri(expected));
    }

    [Fact]
    public void Url_argument_wins()
    {
        HealthProbe.ResolveUrl(["healthcheck", "http://127.0.0.1:9000/alive"], "8080").ShouldBe(new Uri("http://127.0.0.1:9000/alive"));
        HealthProbe.IsRequested(["healthcheck"]).ShouldBeTrue();
        HealthProbe.IsRequested(["--environment=Testing"]).ShouldBeFalse();
        HealthProbe.IsRequested([]).ShouldBeFalse();
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();

    private sealed class StaticHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _body = "";
        private readonly Exception? _exception;

        public StaticHandler(HttpStatusCode status, string body) => (_status, _body) = (status, body);

        public StaticHandler(Exception exception) => _exception = exception;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            _exception is not null
                ? Task.FromException<HttpResponseMessage>(_exception)
                : Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_body) });
    }
}
