using System.Net;
using System.Text.Json.Nodes;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Persistence;
using DocSearch.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DocSearch.IntegrationTests;

public sealed class ApiSmokeTests(PostgresFixture postgres) : IAsyncLifetime
{
    private readonly DocSearchApiFactory _factory = new(postgres);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Health_returns_200_when_database_is_reachable()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/health", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Alive_returns_200()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/alive", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(Ct)).ShouldBe("Healthy");
    }

    [Fact]
    public async Task Migrations_create_the_vector_extension_and_the_docs_tables()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();

        var extensions = await db.Database
            .SqlQuery<string>($"SELECT extname AS \"Value\" FROM pg_extension")
            .ToListAsync(Ct);
        var tables = await db.Database
            .SqlQuery<string>($"SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'docs'")
            .ToListAsync(Ct);
        var identityTables = await db.Database
            .SqlQuery<string>($"SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'identity'")
            .ToListAsync(Ct);
        var vectorType = await db.Database
            .SqlQuery<string>($"""
                SELECT udt_name AS "Value" FROM information_schema.columns
                WHERE table_schema = 'docs' AND table_name = 'chunk_embeddings' AND column_name = 'vector'
                """)
            .SingleAsync(Ct);

        var hnsw = await db.Database
            .SqlQuery<string>($"SELECT indexdef AS \"Value\" FROM pg_indexes WHERE schemaname = 'docs' AND indexname = 'ix_chunk_embeddings_hnsw_3072'")
            .SingleAsync(Ct);

        extensions.ShouldContain("vector");
        // ADR-0009: a partial expression HNSW index on halfvec for the 3072-dimension vectors.
        hnsw.ShouldContain("USING hnsw (((vector)::halfvec(3072)) halfvec_cosine_ops)");
        hnsw.ShouldContain("WHERE (dimensions = 3072)");
        tables.Order(StringComparer.Ordinal).ShouldBe(
            ["__ef_migrations_history", "chapters", "chunk_embeddings", "chunks", "conversations", "documents", "edition_readers", "editions", "feedback", "group_members", "groups", "jobs", "paragraphs", "spend", "turns"]);
        // I18: ASP.NET Core Identity in its own schema.
        identityTables.Order(StringComparer.Ordinal).ShouldBe(["role_claims", "roles", "user_claims", "user_logins", "user_roles", "user_tokens", "users"]);
        vectorType.ShouldBe("vector");
        (await db.Database.GetPendingMigrationsAsync(Ct)).ShouldBeEmpty();
        // The model matches the last migration: a model change without `dotnet ef migrations add` fails here (and in CI).
        db.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task Vector_column_stores_a_full_gemini_vector_without_an_index()
    {
        // 3072 dimensions: more than an HNSW index on `vector` allows (2000), but the column itself has no such limit.
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var vector = new Pgvector.Vector(Enumerable.Range(0, 3072).Select(i => (float)Math.Sin(i)).ToArray());

        var distance = await db.Database
            .SqlQuery<double>($"SELECT {vector} <=> {vector} AS \"Value\"")
            .SingleAsync(Ct);

        distance.ShouldBe(0, tolerance: 1e-6);
    }

    [Fact]
    public async Task OpenApi_document_is_served()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var document = JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
        document["openapi"]!.GetValue<string>().ShouldStartWith("3.");
    }

    [Fact]
    public async Task Unknown_api_route_returns_problem_details()
    {
        using var client = _factory.CreateClient();

        var response = await client.GetAsync("/api/does-not-exist", Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
    }

    [Fact]
    public void Service_runs_the_recommended_configuration_by_default()
    {
        var pipeline = _factory.Services.GetRequiredService<ServicePipeline>();

        pipeline.ConfigFile.ShouldBe("evals/configs/recommended.json");
        pipeline.Config.Name.ShouldBe("recommended");
        pipeline.Config.Retrieval.Mode.ShouldBe("dense");
        pipeline.Config.Index.Embedding.ShouldBe("gemini-embedding");
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public ValueTask DisposeAsync() => _factory.DisposeAsync();
}
