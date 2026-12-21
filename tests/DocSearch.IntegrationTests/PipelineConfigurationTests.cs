using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using Microsoft.Extensions.Options;

namespace DocSearch.IntegrationTests;

/// <summary>The API checks its pipeline configuration file at startup (spec 09 §5).</summary>
public sealed class PipelineConfigurationTests(PostgresFixture postgres) : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("docsearch-config-").FullName;

    [Theory]
    [InlineData("bm25")]
    [InlineData("hybrid")]
    [InlineData("random")]
    [InlineData("oracle")]
    public async Task Startup_refuses_retrieval_modes_that_need_an_in_memory_index(string mode)
    {
        var file = WriteConfig($$"""{ "base": {{Quote(Recommended)}}, "name": "in-memory", "retrieval": { "mode": "{{mode}}" } }""");

        var error = await StartAsync(file);

        error.Message.ShouldContain($"retrieval.mode '{mode}' needs an in-memory index");
    }

    [Fact]
    public async Task Startup_refuses_a_profile_the_service_does_not_configure()
    {
        var file = WriteConfig($$"""{ "base": {{Quote(Recommended)}}, "name": "local", "index": { "embedding": "embeddinggemma" } }""");

        var error = await StartAsync(file);

        error.Message.ShouldContain("index.embedding 'embeddinggemma' is not in AI:EmbeddingProfiles");
    }

    [Fact]
    public async Task Startup_reports_a_missing_file()
    {
        var error = await StartAsync(Path.Combine(_folder, "missing.json"));

        error.Message.ShouldContain("Pipeline:ConfigFile");
        error.Message.ShouldContain("missing.json");
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Recommended => Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "recommended.json");

    private static string Quote(string path) => System.Text.Json.JsonSerializer.Serialize(path);

    private string WriteConfig(string json)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private async Task<OptionsValidationException> StartAsync(string configFile)
    {
        await using var factory = new DocSearchApiFactory(
            postgres, settings: new Dictionary<string, string?> { ["Pipeline:ConfigFile"] = configFile });
        return Should.Throw<OptionsValidationException>(() => factory.CreateClient());
    }
}
