using DocSearch.Infrastructure.Answers;
using DocSearch.Infrastructure.Hosting;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DocSearch.IntegrationTests;

/// <summary>The API checks its pipeline configuration files and the <c>Answers</c> limits at startup (spec 09 §4, §5).</summary>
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

    [Fact]
    public async Task Startup_refuses_an_answer_method_the_service_does_not_serve()
    {
        var file = WriteConfig($$"""
            { "base": {{Quote(Recommended)}}, "name": "closed", "answer": { "method": "closed-book", "profile": "deepseek-flash", "prompt": "answer-closed-book.v1", "steps": null, "contextBudget": null } }
            """);

        var error = await StartAsync(file);

        error.Message.ShouldContain("answer.method 'closed-book' is not served");
    }

    [Fact]
    public async Task Startup_refuses_a_rag_file_with_another_retrieval()
    {
        var rag = WriteConfig($$"""{ "base": {{Quote(Baseline)}}, "name": "rag-no-rerank", "retrieval": { "rerank": { "method": "none" } } }""");

        var error = await StartAsync(Recommended, rag);

        error.Message.ShouldContain("Pipeline:RagConfigFile");
        error.Message.ShouldContain("its retrieval differ from Pipeline:ConfigFile 'recommended'");
    }

    [Fact]
    public async Task Startup_refuses_a_rag_file_that_does_not_answer_with_rag()
    {
        var error = await StartAsync(Recommended, Recommended);

        error.Message.ShouldContain("Pipeline:RagConfigFile");
        error.Message.ShouldContain("answer.method is 'agent'");
    }

    [Fact]
    public async Task Startup_refuses_answers_limits_below_one()
    {
        await using var factory = new DocSearchApiFactory(postgres, settings: new Dictionary<string, string?> { ["Answers:MaxConcurrent"] = "0" });

        var error = Should.Throw<OptionsValidationException>(() => factory.CreateClient());

        error.Message.ShouldContain("Answers:MaxConcurrent must be at least 1");
    }

    [Fact]
    public async Task A_rag_configuration_is_its_own_rag_file()
    {
        await using var factory = new DocSearchApiFactory(postgres, settings: new Dictionary<string, string?> { ["Pipeline:ConfigFile"] = Baseline });
        using var client = factory.CreateClient();

        var pipeline = factory.Services.GetRequiredService<ServicePipeline>();

        pipeline.RagConfig.ShouldBeSameAs(pipeline.Config);
        pipeline.RagConfigFile.ShouldBe(Baseline);
        factory.Services.GetRequiredService<AnswerService>().Methods.ShouldBe(["rag"]);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static string Baseline => Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "baseline.json");

    private static string Recommended => Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs", "recommended.json");

    private static string Quote(string path) => System.Text.Json.JsonSerializer.Serialize(path);

    private string WriteConfig(string json)
    {
        var path = Path.Combine(_folder, $"{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        return path;
    }

    private async Task<OptionsValidationException> StartAsync(string configFile, string? ragConfigFile = null)
    {
        await using var factory = new DocSearchApiFactory(
            postgres,
            settings: new Dictionary<string, string?> { ["Pipeline:ConfigFile"] = configFile, ["Pipeline:RagConfigFile"] = ragConfigFile ?? Baseline });
        return Should.Throw<OptionsValidationException>(() => factory.CreateClient());
    }
}
