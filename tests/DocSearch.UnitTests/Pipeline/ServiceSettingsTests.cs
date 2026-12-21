using System.Text.Json.Nodes;
using DocSearch.Pipeline;

namespace DocSearch.UnitTests.Pipeline;

/// <summary>
/// The API's <c>AI</c> section holds only the profiles it uses, and each must equal the lab's (spec 09 §5): the cache key
/// of an embedding or a chat response includes the endpoint, the model and every output-changing option, so a profile
/// that drifts makes the service pay for the corpus again and breaks the parity run.
/// </summary>
public sealed class ServiceSettingsTests
{
    private static readonly string Root = RepositoryPaths.FindRoot();

    [Theory]
    [InlineData("Providers")]
    [InlineData("ChatProfiles")]
    [InlineData("EmbeddingProfiles")]
    [InlineData("RerankProfiles")]
    [InlineData("Pricing")]
    public void Api_AI_entries_equal_the_lab_entries(string section)
    {
        var lab = LoadAi("src/DocSearch.Lab/appsettings.json")[section]?.AsObject();
        var api = LoadAi("src/DocSearch.Api/appsettings.json")[section]?.AsObject();

        foreach (var (name, value) in api ?? [])
        {
            var labValue = lab?[name];
            labValue.ShouldNotBeNull($"AI:{section}:{name} of the API is not in the lab");
            JsonNode.DeepEquals(value, labValue).ShouldBeTrue($"AI:{section}:{name} of the API differs from the lab");
        }
    }

    [Fact]
    public void Api_cache_path_equals_the_lab_cache_path() =>
        LoadAi("src/DocSearch.Api/appsettings.json")["CachePath"]!.GetValue<string>()
            .ShouldBe(LoadAi("src/DocSearch.Lab/appsettings.json")["CachePath"]!.GetValue<string>());

    private static JsonObject LoadAi(string relativePath) =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(Root, relativePath)))!["AI"]!.AsObject();
}
