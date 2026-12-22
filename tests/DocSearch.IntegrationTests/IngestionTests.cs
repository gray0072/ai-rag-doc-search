using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using DocSearch.Core.Corpus;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DocSearch.IntegrationTests;

/// <summary>
/// The import of the books (spec 09 §3) over the real <c>data/books</c> (the three English editions of the recommended
/// configuration: 930 chunks in a few seconds, so no fixture corpus is needed), with the fake OpenAI provider for the
/// Gemini vectors (3072 dimensions) and an in-memory AI cache. Each test has its own database.
/// </summary>
public sealed class IngestionTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const string Chunking = "paragraph-pack-256-o1";
    private const string Model = "google/gemini-embedding-001";
    private const int Dimensions = 3072;
    private static readonly string[] EnglishBooks = ["oz", "alice", "jungle-book"];

    private readonly FakeOpenAIProvider _fake = new() { Dimensions = Dimensions };
    private readonly List<DocSearchApiFactory> _factories = [];
    private readonly List<string> _folders = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Import_builds_the_index_of_the_three_english_books_and_a_second_import_changes_nothing()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();

        var first = await ImportAsync(client);

        var corpus = await BookCorpus.LoadAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books"), Ct);
        var editions = EnglishBooks.Select(book => corpus.FindEdition($"{book}/en")!).ToList();
        var chapters = editions.Sum(e => e.Chapters.Count);
        var paragraphs = editions.Sum(e => e.Paragraphs.Count);
        first["documentsAdded"]!.GetValue<int>().ShouldBe(3);
        first["chaptersWritten"]!.GetValue<int>().ShouldBe(chapters);
        first["paragraphsWritten"]!.GetValue<int>().ShouldBe(paragraphs);
        first["chunksWritten"]!.GetValue<int>().ShouldBe(930);
        first["embeddingsWritten"]!.GetValue<int>().ShouldBe(930);
        first["chunking"]!.GetValue<string>().ShouldBe(Chunking);
        first["changed"]!.GetValue<bool>().ShouldBeTrue();
        first["embedding"]!["providerRequests"]!.GetValue<int>().ShouldBe(_fake.Count("/embeddings"));

        var before = await SnapshotAsync(factory);
        before.Documents.ShouldBe(3);
        before.Chapters.ShouldBe(chapters);
        before.Paragraphs.ShouldBe(paragraphs);
        before.Chunks.ShouldBe(930);
        before.Embeddings.ShouldBe(930);
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            (await db.Chunks.Select(c => c.Chunking).Distinct().ToListAsync(Ct)).ShouldBe([Chunking]);
            (await db.ChunkEmbeddings.Select(e => new { e.Model, e.Dimensions }).Distinct().ToListAsync(Ct))
                .ShouldBe([new { Model, Dimensions }]);
            var chunk = await db.Chunks.Include(c => c.Embeddings).OrderBy(c => c.CorpusId).FirstAsync(c => c.CorpusId.StartsWith("oz/en/c02"), Ct);
            chunk.ParagraphIds.ShouldNotBeEmpty();
            chunk.ParagraphIds[0].ShouldStartWith("oz/en/c02/p");
            chunk.Embeddings.Single().Vector.ToArray().ShouldBe(FakeOpenAIProvider.VectorFor(chunk.Text, Dimensions), tolerance: 1e-6);
            (await IndexStatus.CountAsync(db, factory.Services.GetRequiredService<IndexIdentity>(), Ct)).Ready.ShouldBeTrue();
        }

        var requests = _fake.Requests.Count;
        var second = await ImportAsync(client);

        second["changed"]!.GetValue<bool>().ShouldBeFalse();
        second["documentsUnchanged"]!.GetValue<int>().ShouldBe(3);
        second["chunksKept"]!.GetValue<int>().ShouldBe(930);
        second["embeddingsKept"]!.GetValue<int>().ShouldBe(930);
        second["embedding"]!["texts"]!.GetValue<int>().ShouldBe(0);
        _fake.Requests.Count.ShouldBe(requests);
        (await SnapshotAsync(factory)).ShouldBe(before);
    }

    [Fact]
    public async Task Changed_content_adds_a_served_version_keeps_the_old_one_and_reuses_the_unchanged_vectors()
    {
        var books = CopyEnglishBooks();
        var factory = await CreateFactoryAsync(new() { ["Corpus:BooksPath"] = books });
        using var client = await factory.CreateAdminClientAsync();
        await ImportAsync(client);
        var before = await DocumentsAsync(factory);

        var oz = Path.Combine(books, "oz", "en.md");
        await File.WriteAllTextAsync(oz, (await File.ReadAllTextAsync(oz, Ct)).Replace("Aunt Em", "Aunt Emma", StringComparison.Ordinal), Ct);
        var report = await ImportAsync(client);

        report["documentsUpdated"]!.GetValue<int>().ShouldBe(1);
        report["documentsUnchanged"]!.GetValue<int>().ShouldBe(2);
        var updated = report["documents"]!.AsArray().Single(d => d!["outcome"]!.GetValue<string>() == DocumentOutcomes.Updated)!;
        updated["edition"]!.GetValue<string>().ShouldBe("oz/en");
        updated["version"]!.GetValue<int>().ShouldBe(2);
        updated["changes"]!["changed"]!.GetValue<int>().ShouldBeGreaterThan(0);
        updated["changes"]!["added"]!.GetValue<int>().ShouldBe(0);
        // Chunks without "Aunt Em" have the same text as before: their vectors are copied from the stored rows, and only
        // the others reach the embedder (the in-memory AI cache has none of them).
        var written = updated["embeddings"]!.GetValue<int>();
        var reused = updated["embeddingsReused"]!.GetValue<int>();
        reused.ShouldBeGreaterThan(0);
        reused.ShouldBeLessThan(written);
        report["embedding"]!["texts"]!.GetValue<int>().ShouldBe(written - reused);
        report["embedding"]!["fromCache"]!.GetValue<int>().ShouldBe(0);

        var after = await DocumentsAsync(factory);
        after.Count.ShouldBe(3);
        after["oz/en"].Id.ShouldNotBe(before["oz/en"].Id);
        after["oz/en"].ContentHash.ShouldNotBe(before["oz/en"].ContentHash);
        after["alice/en"].ShouldBe(before["alice/en"]);
        after["jungle-book/en"].ShouldBe(before["jungle-book/en"]);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        // The old version stays (citable) but is retired; only the served version is in the index status.
        var old = await db.Documents.SingleAsync(d => d.Id == before["oz/en"].Id, Ct);
        old.Version.ShouldBe(1);
        old.RetiredAt.ShouldNotBeNull();
        (await db.Paragraphs.CountAsync(p => p.DocumentId == old.Id, Ct)).ShouldBeGreaterThan(0);
        (await db.Chunks.AnyAsync(c => c.DocumentId == after["oz/en"].Id && c.Text.Contains("Aunt Emma"), Ct)).ShouldBeTrue();
        var counts = await IndexStatus.CountAsync(db, factory.Services.GetRequiredService<IndexIdentity>(), Ct);
        counts.Documents.ShouldBe(3);
        counts.Chunks.ShouldBe(930);
        counts.Embeddings.ShouldBe(counts.Chunks);

        // A third import of the same files writes nothing.
        (await ImportAsync(client))["changed"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public async Task A_second_import_while_one_runs_gets_409()
    {
        var factory = await CreateFactoryAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        factory.Transport = () => new GateHandler(entered, release.Task) { InnerHandler = _fake.CreateHandler() };
        using var client = await factory.CreateAdminClientAsync();

        var first = client.PostAsync("/api/admin/import", null, Ct);
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(60), Ct);
        var second = await client.PostAsync("/api/admin/import", null, Ct);
        release.SetResult();

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        second.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        var problem = JsonNode.Parse(await second.Content.ReadAsStringAsync(Ct))!;
        problem["code"]!.GetValue<string>().ShouldBe("importRunning");
        (await first).StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_import_needs_the_admin_role_in_every_environment()
    {
        // I18 (spec 12 §2): /api/admin is mapped in every environment, behind the admin role (before I18: Development only).
        var factory = await CreateFactoryAsync(environment: "Production");
        using var anonymous = factory.CreateClient();
        using var user = await factory.CreateUserClientAsync("reader@docsearch.test");

        var withoutUser = await anonymous.PostAsync("/api/admin/import", null, Ct);
        var withoutRole = await user.PostAsync("/api/admin/import", null, Ct);

        withoutUser.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        withoutRole.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        _fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task Startup_import_fills_the_index_before_requests_are_served()
    {
        var factory = await CreateFactoryAsync(new() { [IngestionSetup.ImportOnStartupKey] = "true" });

        var status = factory.Services.GetRequiredService<IndexStatus>();

        status.State.ShouldBe(ImportState.Succeeded);
        status.LastReport!.ChunksWritten.ShouldBe(930);
        await using var scope = factory.Services.CreateAsyncScope();
        (await status.IsReadyAsync(scope.ServiceProvider.GetRequiredService<DocSearchDbContext>(), Ct)).ShouldBeTrue();
    }

    [Fact]
    public async Task A_failed_startup_import_leaves_the_api_running_and_the_index_not_ready()
    {
        var factory = await CreateFactoryAsync(new() { [IngestionSetup.ImportOnStartupKey] = "true" }, fakeProvider: false);
        using var client = factory.CreateClient();

        var health = await client.GetAsync("/health", Ct);

        health.StatusCode.ShouldBe(HttpStatusCode.OK);
        var status = factory.Services.GetRequiredService<IndexStatus>();
        status.State.ShouldBe(ImportState.Failed);
        status.LastError.ShouldNotBeNullOrWhiteSpace();
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        (await status.IsReadyAsync(db, Ct)).ShouldBeFalse();
        (await db.Documents.CountAsync(Ct)).ShouldBe(0);
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        foreach (var factory in _factories)
        {
            await factory.DisposeAsync();
        }

        foreach (var folder in _folders)
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private async Task<DocSearchApiFactory> CreateFactoryAsync(
        Dictionary<string, string?>? settings = null, string environment = "Testing", bool fakeProvider = true)
    {
        var connectionString = await postgres.CreateDatabaseAsync($"ingest_{Guid.NewGuid():N}");
        var factory = new DocSearchApiFactory(postgres, connectionString, settings, environment: environment);
        if (fakeProvider)
        {
            factory.Transport = _fake.CreateHandler;
        }

        _factories.Add(factory);
        return factory;
    }

    private static async Task<JsonNode> ImportAsync(HttpClient client)
    {
        var response = await client.PostAsync("/api/admin/import", null, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonNode>(Ct))!;
    }

    /// <summary>A copy of the three English books in a temp folder, for a test that edits one.</summary>
    private string CopyEnglishBooks()
    {
        var folder = Directory.CreateTempSubdirectory("docsearch-books-").FullName;
        _folders.Add(folder);
        foreach (var book in EnglishBooks)
        {
            Directory.CreateDirectory(Path.Combine(folder, book));
            File.Copy(Path.Combine(RepositoryPaths.FindRoot(), "data", "books", book, "en.md"), Path.Combine(folder, book, "en.md"));
        }

        return folder;
    }

    /// <summary>The served version of each document.</summary>
    private static async Task<Dictionary<string, DocumentRow>> DocumentsAsync(DocSearchApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        return await (
            from e in db.Editions
            join d in db.Documents on e.ServedDocumentId equals d.Id
            select new DocumentRow(d.Edition, d.Id, d.ContentHash, d.ImportedAt))
            .ToDictionaryAsync(d => d.Edition, StringComparer.Ordinal, Ct);
    }

    /// <summary>Row counts, the newest timestamps and a fingerprint of the ids: equal when nothing was written.</summary>
    private static async Task<Snapshot> SnapshotAsync(DocSearchApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var ids = await db.ChunkEmbeddings.OrderBy(e => e.Id).Select(e => e.Id).ToListAsync(Ct);
        return new Snapshot(
            await db.Documents.CountAsync(Ct),
            await db.Chapters.CountAsync(Ct),
            await db.Paragraphs.CountAsync(Ct),
            await db.Chunks.CountAsync(Ct),
            ids.Count,
            await db.Documents.MaxAsync(d => d.ImportedAt, Ct),
            await db.ChunkEmbeddings.MaxAsync(e => e.CreatedAt, Ct),
            string.Join(",", ids).GetHashCode(StringComparison.Ordinal));
    }

    private sealed record DocumentRow(string Edition, Guid Id, string ContentHash, DateTimeOffset ImportedAt);

    private sealed record Snapshot(
        int Documents, int Chapters, int Paragraphs, int Chunks, int Embeddings, DateTimeOffset LastImport, DateTimeOffset LastEmbedding, int EmbeddingIds);

    /// <summary>Holds the first AI request until the test releases it, so an import is surely running.</summary>
    private sealed class GateHandler(TaskCompletionSource entered, Task release) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            entered.TrySetResult();
            await release.WaitAsync(cancellationToken);
            return await base.SendAsync(request, cancellationToken);
        }
    }
}
