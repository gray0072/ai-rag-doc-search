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
        config.Retrieval.Depth.ShouldBe(100);
        config.Retrieval.Bm25.ShouldBe(new Bm25Config { K1 = 0.9, B = 0.75 });

        var json = PipelineConfigLoader.ToJson(config);
        json.ShouldContain("\"depth\": 100");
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
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "scene" } }, "retrieval": { "mode": "bm25" } }""", "Unknown chunking strategy")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "dense" } }""", "needs 'index.embedding'")]
    [InlineData("""{ "name": "x", "editions": [], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "sparse" } }""", "Unknown retrieval mode 'sparse'")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed", "size": 100, "overlap": 100 } }, "retrieval": { "mode": "bm25" } }""", "overlap < size")]
    [InlineData("""{ "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" } }, "retrieval": { "mode": "bm25" } }""", "name")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" }, "dimensions": 128 }, "retrieval": { "mode": "bm25" } }""", "'index.dimensions' needs")]
    [InlineData("""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed" }, "embedding": "e", "dimensions": 0 }, "retrieval": { "mode": "dense" } }""", "'index.dimensions' needs")]
    public void Invalid_files_fail_with_the_path_and_the_reason(string json, string reason)
    {
        var path = Write("bad.json", json);
        var ex = Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path));
        ex.Message.ShouldContain(path);
        ex.Message.ShouldContain(reason);
    }

    [Fact]
    public void Another_chunking_strategy_replaces_the_base_object_and_gets_its_defaults()
    {
        Write("base.json", """{ "name": "b", "editions": ["oz/en"], "index": { "chunking": { "strategy": "fixed", "size": 256, "overlap": 32 } }, "retrieval": { "mode": "bm25" } }""");
        var pack = Write("pack.json", """{ "base": "base.json", "name": "p", "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 384 } } }""");
        var same = Write("same.json", """{ "base": "base.json", "name": "s", "index": { "chunking": { "strategy": "fixed", "overlap": 0 } } }""");

        PipelineConfigLoader.Load(pack).Index.Chunking.ShouldBe(new ChunkingConfig { Strategy = "paragraph-pack", MaxTokens = 384, OverlapParagraphs = 0 });
        PipelineConfigLoader.Load(same).Index.Chunking.ShouldBe(new ChunkingConfig { Strategy = "fixed", Size = 256, Overlap = 0 });
        PipelineConfigLoader.Load(pack, ["""index.chunking={"strategy":"parent-child"}"""]).Index.Chunking
            .ShouldBe(new ChunkingConfig { Strategy = "parent-child", ChildTokens = 128, ParentTokens = 1024 });
        var json = PipelineConfigLoader.ToJson(PipelineConfigLoader.Load(pack));
        json.ShouldContain("\"overlapParagraphs\": 0");
        json.ShouldNotContain("\"size\"");
    }

    [Theory]
    [InlineData("""{ "strategy": "paragraph-pack", "size": 256 }""", "'size' is not a parameter of 'paragraph-pack'")]
    [InlineData("""{ "strategy": "sentence-window", "window": -1 }""", "window ≥ 0")]
    [InlineData("""{ "strategy": "parent-child", "childTokens": 512, "parentTokens": 256 }""", "childTokens ≤ parentTokens")]
    [InlineData("""{ "strategy": "paragraph", "minTokens": 600 }""", "minTokens ≤ maxTokens")]
    [InlineData("""{ "strategy": "semantic", "breakpointPercentile": 100 }""", "1..99")]
    [InlineData("""{ "strategy": "semantic" }""", "needs 'index.embedding'")]
    public void Chunking_parameters_are_checked_per_strategy(string chunking, string reason)
    {
        var path = Write("bad.json", $$"""{ "name": "x", "editions": ["oz/en"], "index": { "chunking": {{chunking}} }, "retrieval": { "mode": "bm25" } }""");
        Should.Throw<InvalidDataException>(() => PipelineConfigLoader.Load(path)).Message.ShouldContain(reason);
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
            var config = PipelineConfigLoader.Load(file);
            config.Editions.ShouldNotBeEmpty();

            // The baseline reranks since I07; the configurations of earlier experiments pin "rerank": none. EXP-07
            // answers on the reranked baseline, except the runs that measure retrieval without it. EXP-08/09 rerank
            // except their "-dense" runs. EXP-10 pins the reranked baseline in every run. EXP-11 reranks except its "-dense"
            // and BM25 runs. EXP-12 searches (and its agent searches) with the reranked baseline. EXP-13 reranks except
            // its "-dense" runs, and so does the recommended pipeline.
            var name = Path.GetFileName(file);
            var reranks = name is "baseline.json" or "recommended.json"
                || (InFolder(file, "exp-13") && !name.EndsWith("-dense.json", StringComparison.Ordinal))
                || InFolder(file, "exp-10")
                || InFolder(file, "exp-12")
                || (InFolder(file, "exp-06") && name is not ("base.json" or "none.json"))
                || (InFolder(file, "exp-07") && name is not ("deepseek-flash-no-rerank.json" or "deepseek-flash-oracle.json"))
                || ((InFolder(file, "exp-08") || InFolder(file, "exp-09")) && !name.EndsWith("-dense.json", StringComparison.Ordinal))
                || (InFolder(file, "exp-11") && !name.EndsWith("-dense.json", StringComparison.Ordinal) && !name.StartsWith("bm25", StringComparison.Ordinal));
            (config.Retrieval.Rerank is not null).ShouldBe(reranks, file);
        }
    }

    private static bool InFolder(string file, string folder) =>
        file.Contains($"{Path.DirectorySeparatorChar}{folder}{Path.DirectorySeparatorChar}", StringComparison.Ordinal);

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
