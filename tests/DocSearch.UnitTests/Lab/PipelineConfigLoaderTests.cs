using DocSearch.Lab;
using DocSearch.Lab.Pipeline;
using DocSearch.UnitTests.AI;

namespace DocSearch.UnitTests.Lab;

public sealed class PipelineConfigLoaderTests : IDisposable
{
    private readonly TempDirectory _folder = new();

    public void Dispose() => _folder.Dispose();

    [Fact]
    public void A_file_overrides_its_base_key_by_key_and_set_overrides_both()
    {
        var path = Write("exp/bm25.json", """{ "base": "../base.json", "name": "bm25", "retrieval": { "mode": "bm25" } }""");
        Write("base.json", """
            {
              // comments are allowed
              "name": "baseline",
              "editions": ["oz/en", "alice/en"],
              "index": { "chunking": { "strategy": "fixed", "size": 512 }, "embedding": "embed" },
              "retrieval": { "mode": "dense", "k": 10 },
            }
            """);

        var config = PipelineConfigLoader.Load(path, ["retrieval.k=8", "index.chunking.overlap=64", "retrieval.bm25.k1=0.9"]);

        config.Name.ShouldBe("bm25 [retrieval.k=8, index.chunking.overlap=64, retrieval.bm25.k1=0.9]");
        config.Editions.ShouldBe(["oz/en", "alice/en"]);
        config.Index.Chunking.ShouldBe(new ChunkingConfig { Strategy = "fixed", Size = 512, Overlap = 64 });
        config.Index.Embedding.ShouldBe("embed");
        config.Retrieval.Mode.ShouldBe("bm25");
        config.Retrieval.K.ShouldBe(8);
        config.Retrieval.Depth.ShouldBe(50);
        config.Retrieval.Bm25.ShouldBe(new Bm25Config { K1 = 0.9, B = 0.75 });

        var json = PipelineConfigLoader.ToJson(config);
        json.ShouldContain("\"depth\": 50");
        json.ShouldNotContain("base");
    }

    [Fact]
    public void A_set_of_the_name_replaces_it()
    {
        var path = Write("a.json", Minimal("a"));
        PipelineConfigLoader.Load(path, ["name=b", "retrieval.mode=bm25"]).Name.ShouldBe("b");
    }

    [Theory]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed", "sise": 5 } }, "retrieval": { "mode": "bm25" } }""", "sise")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "paragraph-pack" } }, "retrieval": { "mode": "bm25" } }""", "not implemented")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "dense" } }""", "needs 'index.embedding'")]
    [InlineData("""{ "name": "x", "editions": [], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "hybrid" } }""", "Unknown retrieval mode 'hybrid'")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed", "size": 100, "overlap": 100 } }, "retrieval": { "mode": "bm25" } }""", "overlap < size")]
    [InlineData("""{ "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "bm25" } }""", "name")]
    public void Invalid_files_fail_with_the_path_and_the_reason(string json, string reason)
    {
        var path = Write("bad.json", json);
        var ex = Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path));
        ex.Message.ShouldContain(path);
        ex.Message.ShouldContain(reason);
    }

    [Fact]
    public void Base_cycles_missing_files_and_bad_overrides_fail()
    {
        var a = Write("a.json", """{ "base": "b.json" }""");
        Write("b.json", """{ "base": "a.json" }""");
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(a)).Message.ShouldContain("cycle");
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(_folder.File("none.json"))).Message.ShouldContain("not found");
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(Write("c.json", Minimal("c")), ["retrieval.k"])).Message.ShouldContain("path=value");
    }

    [Fact]
    public void Every_committed_configuration_loads()
    {
        var folder = Path.Combine(RepositoryPaths.FindRoot(), "evals", "configs");
        var files = Directory.GetFiles(folder, "*.json", SearchOption.AllDirectories);
        files.ShouldNotBeEmpty();
        foreach (var file in files)
        {
            PipelineConfigLoader.Load(file).Editions.ShouldNotBeEmpty();
        }
    }

    private static string Minimal(string name) =>
        $$"""{ "name": "{{name}}", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "bm25" } }""";

    private string Write(string name, string json)
    {
        var path = _folder.File(name);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
        return path;
    }
}
