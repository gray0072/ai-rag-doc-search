using DocSearch.AI.Caching;
using DocSearch.AI.Prompts;
using DocSearch.Core.Retrieval;
using DocSearch.Pipeline;
using DocSearch.UnitTests.AI;
using static DocSearch.UnitTests.Retrieval.RetrieverTests;

namespace DocSearch.UnitTests.Pipeline;

/// <summary>
/// The shared pipeline code over a plain <see cref="PipelineAi"/>, as the service creates it (ADR-0008): no lab session,
/// the query side of a configuration around a candidate retriever of the host.
/// </summary>
public sealed class PipelineFactoryTests : IDisposable
{
    private readonly TempDirectory _folder = new();
    private readonly FakeOpenAIProvider _fake = new();
    private readonly SqliteAiCache _cache = SqliteAiCache.Open(":memory:");

    public void Dispose()
    {
        _cache.Dispose();
        _folder.Dispose();
    }

    [Fact]
    public async Task The_factory_wraps_any_candidate_retriever_in_the_configured_reranker()
    {
        using var providers = TestAi.Providers(_fake, _cache);
        var ai = new PipelineAi(providers, new PromptLibrary());
        var config = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense", "rerank": { "method": "llm", "profile": "chat", "depth": 3 } }"""));
        SearchHit[] hits = [.. Enumerable.Range(1, 4).Select(i => new SearchHit(Chunk($"oz/en/c01#00{i}", $"Passage {i}.", start: i * 20), 1.0 - (i / 10.0)))];
        var candidates = new FixedRetriever(hits);

        var retriever = PipelineFactory.WrapCandidates(config, candidates, [], null, ai, TimeProvider.System);
        _fake.ChatAnswers.Enqueue("""{"ranking":[3,1,2]}""");
        var result = await retriever.SearchAsync(new SearchQuery("q/en", "Which passage?", "en"), 10, TestContext.Current.CancellationToken);

        retriever.ShouldBeOfType<RetrievalPipeline>().Name.ShouldBe("fixed | llm chat rerank-listwise.v1 @3");
        result.Hits.Select(h => h.Chunk.Id).ShouldBe(["oz/en/c01#003", "oz/en/c01#001", "oz/en/c01#002", "oz/en/c01#004"]);
        result.Candidates.ShouldNotBeNull().Select(h => (h.Chunk.Id, h.Score)).ShouldBe(hits.Select(h => (h.Chunk.Id, h.Score)));
        result.Timings.Select(t => t.Stage).ShouldBe(["search", "rerank"]);

        var plain = PipelineConfigLoader.Load(WriteConfig("""{ "mode": "dense" }"""));
        PipelineFactory.WrapCandidates(plain, candidates, [], null, null, TimeProvider.System).ShouldBeSameAs(candidates);
        IndexEmbedder.Create(plain, ai).Label.ShouldBe("embed");
    }

    private string WriteConfig(string retrieval)
    {
        var path = _folder.File($"c{Guid.NewGuid():N}.json");
        File.WriteAllText(path, $$"""
            {
              "name": "c",
              "editions": ["oz/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 256 }, "embedding": "embed" },
              "retrieval": {{retrieval}}
            }
            """);
        return path;
    }

    private sealed class FixedRetriever(IReadOnlyList<SearchHit> hits) : IRetriever
    {
        public string Name => "fixed";

        public Task<RetrievalResult> SearchAsync(SearchQuery query, int depth, CancellationToken cancellationToken) =>
            Task.FromResult(new RetrievalResult([.. hits.Take(depth)], [new StageTiming("search", TimeSpan.FromMilliseconds(1))]));
    }
}
