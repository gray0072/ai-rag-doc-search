using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using DocSearch.Api.Modules.Search;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Search;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DocSearch.IntegrationTests;

/// <summary>
/// One database with the imported books (the fake provider's 3072-dimension vectors) for the read-only search tests,
/// and a switch that makes the fake provider fail embeddings or chat calls. The fake reranker answers every listwise
/// call with the 20 passages in reverse order, so the reranker's work is visible in the hits.
/// </summary>
public sealed class SearchApiFixture(PostgresFixture postgres) : IAsyncLifetime
{
    public const int Dimensions = 3072;

    public FakeOpenAIProvider Fake { get; } = new()
    {
        Dimensions = Dimensions,
        ChatAnswer = $$"""{"ranking":[{{string.Join(",", Enumerable.Range(1, 20).Reverse())}}]}""",
    };

    public bool FailEmbeddings { get; set; }

    public bool FailChat { get; set; }

    public DocSearchApiFactory Factory { get; private set; } = null!;

    /// <summary>The database with the imported books.</summary>
    public string ConnectionString { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"search_{Guid.NewGuid():N}");
        ConnectionString = connectionString;
        Factory = new DocSearchApiFactory(postgres, connectionString) { Transport = () => new SwitchHandler(this) { InnerHandler = Fake.CreateHandler() } };
        using var client = await Factory.CreateAdminClientAsync();
        var import = await client.PostAsync("/api/admin/import", null, TestContext.Current.CancellationToken);
        import.StatusCode.ShouldBe(HttpStatusCode.OK, await import.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
    }

    public async ValueTask DisposeAsync() => await Factory.DisposeAsync();

    private sealed class SwitchHandler(SearchApiFixture fixture) : DelegatingHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var path = request.RequestUri!.AbsolutePath;
            var fail = (fixture.FailEmbeddings && path.EndsWith("/embeddings", StringComparison.Ordinal))
                || (fixture.FailChat && path.EndsWith("/chat/completions", StringComparison.Ordinal));
            return fail
                ? Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError) { Content = new StringContent("""{"error":{"message":"down"}}""") })
                : base.SendAsync(request, cancellationToken);
        }
    }
}

/// <summary>
/// <c>POST /api/search</c> (spec 09 §4) over the imported books: hits with paragraph ids and offsets, the reranker's
/// order next to the candidate order, <c>k</c>, the books filter, the 400 and 503 Problem Details, and the vector query.
/// No network: the fake provider embeds and reranks.
/// </summary>
public sealed class SearchTests(SearchApiFixture fixture, PostgresFixture postgres) : IClassFixture<SearchApiFixture>
{
    private const string Question = "What did Dorothy wear on her feet to go home?";
    private static readonly string[] Alice = ["alice"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Search_returns_reranked_hits_with_paragraph_ids_and_offsets()
    {
        var response = await SearchAsync(new { question = Question });

        response.Question.ShouldBe(Question);
        response.Language.ShouldBe("en");
        response.Configuration.ShouldBe(new SearchConfiguration("recommended", "evals/configs/recommended.json", "paragraph-pack-256-o1", "gemini-embedding"));
        response.Books.ShouldBeNull();
        response.Problems.ShouldBeNull();
        response.Timings.Select(t => t.Stage).ShouldBe(["embed", "search", "rerank"]);
        response.TotalMs.ShouldBeGreaterThan(0);

        response.Hits.Count.ShouldBe(10);
        response.Hits.Select(h => h.Rank).ShouldBe(Enumerable.Range(1, 10));
        // The fake reranker reverses the top 20 candidates.
        response.Hits.Select(h => h.CandidateRank).ShouldBe(Enumerable.Range(11, 10).Reverse());
        response.Hits.ShouldAllBe(h => h.Reranked);
        response.Hits[0].Score.ShouldBe(1.0);
        response.Hits[1].Score.ShouldBe(0.5);

        var corpus = await BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books"), Ct);
        foreach (var hit in response.Hits)
        {
            var edition = corpus.FindEdition(hit.Edition).ShouldNotBeNull();
            hit.Book.ShouldBe(hit.Edition.Split('/')[0]);
            hit.ChunkId.ShouldStartWith($"{hit.Edition}/c{hit.Chapter.Number:00}#");
            hit.Chapter.Title.ShouldBe(edition.Chapters.Single(c => c.Number == hit.Chapter.Number).Title);
            hit.Text.ShouldBe(edition.Text[hit.Start..hit.End]);
            hit.Tokens.ShouldBeGreaterThan(0);
            hit.ParagraphIds.ShouldNotBeEmpty();
            hit.ParagraphIds.ShouldAllBe(p => p.StartsWith($"{hit.Edition}/c{hit.Chapter.Number:00}/p", StringComparison.Ordinal));
            hit.Similarity.ShouldBeInRange(-1, 1);
        }
    }

    [Fact]
    public async Task Candidates_are_the_exact_cosine_ranking_of_the_in_memory_index()
    {
        var response = await SearchAsync(new { question = Question, k = 100 });

        response.Hits.Count.ShouldBe(100);
        response.Hits.Skip(20).ShouldAllBe(h => !h.Reranked && h.CandidateRank == h.Rank && h.Score == h.Similarity);
        var candidates = response.Hits.OrderBy(h => h.CandidateRank).ToList();
        candidates.Select(h => h.CandidateRank).ShouldBe(Enumerable.Range(1, 100));

        // The lab's in-memory index over the same chunks and (fake) vectors: same order, same cosine.
        var config = fixture.Factory.Services.GetRequiredService<ServicePipeline>().Config;
        var corpus = await BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books"), Ct);
        var chunker = PipelineFactory.CreateChunker(config.Index.Chunking);
        var chunks = config.Editions.SelectMany(e => chunker.Split(corpus.FindEdition(e)!)).ToList();
        var index = new DenseIndex(chunks, [.. chunks.Select(c => (ReadOnlyMemory<float>)FakeOpenAIProvider.VectorFor(c.IndexText, SearchApiFixture.Dimensions))]);
        var expected = index.Search(FakeOpenAIProvider.VectorFor(Question, SearchApiFixture.Dimensions), 100);

        candidates.Select(h => h.ChunkId).ShouldBe(expected.Select(h => h.Chunk.Id));
        for (var i = 0; i < expected.Count; i++)
        {
            candidates[i].Similarity.ShouldBe(expected[i].Score, tolerance: 1e-5);
        }
    }

    [Fact]
    public async Task K_limits_the_hits()
    {
        var response = await SearchAsync(new { question = Question, k = 3 });

        response.Hits.Count.ShouldBe(3);
        response.Hits.Select(h => h.CandidateRank).ShouldBe([20, 19, 18]);
    }

    [Fact]
    public async Task Books_filter_limits_the_search_to_those_books()
    {
        var response = await SearchAsync(new { question = "Who was the Mock Turtle?", books = Alice });

        response.Books.ShouldBe(["alice"]);
        response.Hits.Count.ShouldBe(10);
        response.Hits.ShouldAllBe(h => h.Book == "alice" && h.Edition == "alice/en");
    }

    [Theory]
    [InlineData("""{"question":""}""", "question", SearchModule.Codes.QuestionRequired)]
    [InlineData("""{"question":"   "}""", "question", SearchModule.Codes.QuestionRequired)]
    [InlineData("""{"k":5}""", "question", SearchModule.Codes.QuestionRequired)]
    [InlineData("""{"question":"Who is Toto?","k":0}""", "k", SearchModule.Codes.KOutOfRange)]
    [InlineData("""{"question":"Who is Toto?","k":101}""", "k", SearchModule.Codes.KOutOfRange)]
    [InlineData("""{"question":"Who is Toto?","books":["oz","narnia"]}""", "books", SearchModule.Codes.UnknownBook)]
    public async Task Invalid_requests_are_400_with_a_code(string body, string field, string code)
    {
        using var client = fixture.Factory.CreateClient();
        var requests = fixture.Fake.Requests.Count;

        var response = await client.PostAsync("/api/search", new StringContent(body, System.Text.Encoding.UTF8, "application/json"), Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        problem["code"]!.GetValue<string>().ShouldBe(code);
        problem["errors"]![field].ShouldNotBeNull();
        fixture.Fake.Requests.Count.ShouldBe(requests);
    }

    [Fact]
    public async Task A_too_long_question_is_400()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search", new { question = new string('a', SearchModule.MaxQuestionLength + 1) }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!["code"]!.GetValue<string>().ShouldBe(SearchModule.Codes.QuestionTooLong);
    }

    [Fact]
    public async Task An_embedding_failure_is_503_embedding_unavailable()
    {
        fixture.FailEmbeddings = true;
        try
        {
            using var client = fixture.Factory.CreateClient();

            var response = await client.PostAsJsonAsync("/api/search", new { question = "Why did the Tin Woodman want a heart?" }, Ct);

            response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
            response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
            JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!["code"]!.GetValue<string>().ShouldBe(SearchModule.Codes.EmbeddingUnavailable);
        }
        finally
        {
            fixture.FailEmbeddings = false;
        }
    }

    [Fact]
    public async Task A_reranker_failure_keeps_the_candidate_order_and_is_reported()
    {
        fixture.FailChat = true;
        try
        {
            var response = await SearchAsync(new { question = "Who taught Mowgli the Law of the Jungle?" });

            var problem = response.Problems.ShouldHaveSingleItem();
            problem.ShouldStartWith("rerank: unavailable (");
            response.Timings.Select(t => t.Stage).ShouldContain("rerank");
            response.Hits.Count.ShouldBe(10);
            response.Hits.ShouldAllBe(h => !h.Reranked && h.CandidateRank == h.Rank && h.Score == h.Similarity);
        }
        finally
        {
            fixture.FailChat = false;
        }
    }

    [Fact]
    public async Task Search_is_503_while_the_index_is_not_ready()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"empty_{Guid.NewGuid():N}");
        var fake = new FakeOpenAIProvider { Dimensions = SearchApiFixture.Dimensions };
        await using var factory = new DocSearchApiFactory(postgres, connectionString) { Transport = fake.CreateHandler };
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search", new { question = Question }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!["code"]!.GetValue<string>().ShouldBe(SearchModule.Codes.IndexNotReady);
        fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task The_vector_query_is_an_exact_scan_ordered_by_distance()
    {
        var identity = fixture.Factory.Services.GetRequiredService<IndexIdentity>();
        var config = fixture.Factory.Services.GetRequiredService<ServicePipeline>().Config;
        var filter = new VectorFilter(identity.Chunking, identity.Model, identity.Dimensions, config.Editions, Books: ["oz"]);
        var query = FakeOpenAIProvider.VectorFor(Question, SearchApiFixture.Dimensions);
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        await db.Database.OpenConnectionAsync(Ct);
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();

        await db.Database.ExecuteSqlRawAsync("ANALYZE", Ct);
        var plan = await ExplainAsync(connection, query, filter);
        var rows = await VectorQuery.RunAsync(connection, query, filter, 100, new SearchOptions(), Ct);

        // Exact scan: every vector of the filter is compared and the distances sorted (top-N sort under the limit);
        // the vector literal is shortened in the diagnostic output. The HNSW index of the migration does not match the
        // exact query's expression, so it is never used here.
        TestContext.Current.SendDiagnosticMessage("Plan of the exact scan:\n{0}", Shorten(plan));
        plan.ShouldStartWith("Limit");
        plan.ShouldContain("Sort Key: ((e.vector <=> ");
        plan.ShouldContain("Seq Scan on chunk_embeddings");
        plan.ShouldNotContain(VectorQuery.HnswIndexName(SearchApiFixture.Dimensions));
        rows.Count.ShouldBe(100);
        rows.ShouldAllBe(r => r.Edition == "oz/en");
        rows.Select(r => r.Distance).ShouldBeInOrder(SortDirection.Ascending);
    }

    [Fact]
    public async Task The_hnsw_vector_query_uses_the_index()
    {
        // ADR-0009, as FilmSearch's plan check: the partial expression index on halfvec(3072) is used only when the query
        // repeats its expression and predicate. At 930 vectors the planner alone estimates a scan as cheaper (the plan
        // without the planner settings, printed); the settings of the Hnsw transaction (VectorQuery.SetHnswAsync, the
        // same call RunAsync makes) must make it take the index. The books filter keeps a third of the vectors, so the
        // 100 rows need the iterative scan past ef_search candidates.
        var identity = fixture.Factory.Services.GetRequiredService<IndexIdentity>();
        var config = fixture.Factory.Services.GetRequiredService<ServicePipeline>().Config;
        var filter = new VectorFilter(identity.Chunking, identity.Model, identity.Dimensions, config.Editions, Books: ["oz"]);
        var query = FakeOpenAIProvider.VectorFor(Question, SearchApiFixture.Dimensions);
        var hnsw = new SearchOptions { VectorIndex = VectorIndexMode.Hnsw };
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        await db.Database.OpenConnectionAsync(Ct);
        var connection = (NpgsqlConnection)db.Database.GetDbConnection();
        await db.Database.ExecuteSqlRawAsync("ANALYZE", Ct);

        string plannerPlan, indexPlan;
        await using (var transaction = await connection.BeginTransactionAsync(Ct))
        {
            plannerPlan = await ExplainAsync(connection, query, filter, hnsw, transaction);
            await VectorQuery.SetHnswAsync(connection, transaction, hnsw.EfSearchFor(100), Ct);
            indexPlan = await ExplainAsync(connection, query, filter, hnsw, transaction);
            await transaction.RollbackAsync(Ct);
        }

        var rows = await VectorQuery.RunAsync(connection, query, filter, 100, hnsw, Ct);
        var exact = await VectorQuery.RunAsync(connection, query, filter, 100, new SearchOptions(), Ct);

        TestContext.Current.SendDiagnosticMessage("Plan without the settings:\n{0}\nPlan of the Hnsw transaction:\n{1}", Shorten(plannerPlan), Shorten(indexPlan));
        indexPlan.ShouldContain($"Index Scan using {VectorQuery.HnswIndexName(SearchApiFixture.Dimensions)} on chunk_embeddings");
        indexPlan.ShouldContain("Order By: ((vector)::halfvec(3072) <=> ");
        indexPlan.ShouldNotContain("Seq Scan on chunk_embeddings");
        rows.Count.ShouldBe(100);
        rows.ShouldAllBe(r => r.Edition == "oz/en");
        rows.Select(r => r.Distance).ShouldBeInOrder(SortDirection.Ascending);

        // The distances are the exact ones of the full vectors: a chunk both lists hold has the same distance.
        var exactDistances = exact.ToDictionary(r => r.ChunkId, r => r.Distance);
        foreach (var row in rows.Where(r => exactDistances.ContainsKey(r.ChunkId)))
        {
            row.Distance.ShouldBe(exactDistances[row.ChunkId], tolerance: 1e-9);
        }
    }

    [Fact]
    public async Task Search_in_hnsw_mode_returns_reranked_hits()
    {
        await using var factory = new DocSearchApiFactory(
            postgres, fixture.ConnectionString, new Dictionary<string, string?> { ["Search:VectorIndex"] = "Hnsw" })
        {
            Transport = fixture.Fake.CreateHandler,
        };
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/search", new { question = Question }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var body = (await response.Content.ReadFromJsonAsync<SearchResponse>(JsonSerializerOptions.Web, Ct)).ShouldNotBeNull();
        body.Hits.Count.ShouldBe(10);
        body.Hits.ShouldAllBe(h => h.Reranked);
        body.Problems.ShouldBeNull();
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1001")]
    public async Task Startup_refuses_an_ef_search_out_of_range(string efSearch)
    {
        await using var factory = new DocSearchApiFactory(
            postgres, fixture.ConnectionString, new Dictionary<string, string?> { ["Search:HnswEfSearch"] = efSearch });

        var error = Should.Throw<Microsoft.Extensions.Options.OptionsValidationException>(() => factory.CreateClient());

        error.Message.ShouldContain("Search:HnswEfSearch");
    }

    private static string Shorten(string plan) => Regex.Replace(plan, @"'\[[^\]]*\]'", "'[...]'");

    private static async Task<string> ExplainAsync(
        NpgsqlConnection connection, ReadOnlyMemory<float> query, VectorFilter filter, SearchOptions? options = null, NpgsqlTransaction? transaction = null)
    {
        await using var command = VectorQuery.Create(connection, query, filter, 100, options);
        command.Transaction = transaction;
        command.CommandText = "EXPLAIN (COSTS OFF) " + command.CommandText;
        var lines = new List<string>();
        await using var reader = await command.ExecuteReaderAsync(Ct);
        while (await reader.ReadAsync(Ct))
        {
            lines.Add(reader.GetString(0));
        }

        return string.Join('\n', lines);
    }

    private async Task<SearchResponse> SearchAsync(object body)
    {
        using var client = fixture.Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/search", body, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<SearchResponse>(JsonSerializerOptions.Web, Ct)).ShouldNotBeNull();
    }
}
