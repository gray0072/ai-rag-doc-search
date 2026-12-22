using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Jobs;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Search;
using DocSearch.IntegrationTests.Infrastructure;
using DocSearch.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DocSearch.IntegrationTests;

/// <summary>
/// Documents, versions and jobs (I17, spec 11): uploads through the admin API, incremental re-indexing by the hash of the
/// embedded text, the atomic switch of the served version, old versions that stay citable, validation, deletes, the
/// side-by-side re-index and the job queue. Each test has its own database; most use a small generated edition
/// (<c>tiny/en</c>) instead of the books, so they need no import.
/// </summary>
public sealed class DocumentsTests(PostgresFixture postgres) : IAsyncLifetime
{
    private const int Dimensions = 3072;
    private const string Chunking = "paragraph-pack-256-o1";

    private readonly FakeOpenAIProvider _fake = new() { Dimensions = Dimensions };
    private readonly List<DocSearchApiFactory> _factories = [];
    private readonly List<string> _files = [];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_upload_adds_a_document_whose_served_version_is_listed_and_citable()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();

        var job = await UploadAsync(client, "tiny/en", Tiny());

        job["state"]!.GetValue<string>().ShouldBe(JobStates.Succeeded, job.ToJsonString());
        job["kind"]!.GetValue<string>().ShouldBe(JobKinds.Upload);
        var document = job["result"]!["documents"]!.AsArray().Single()!;
        document["outcome"]!.GetValue<string>().ShouldBe(DocumentOutcomes.Added);
        document["version"]!.GetValue<int>().ShouldBe(1);
        document["embeddingsReused"]!.GetValue<int>().ShouldBe(0);
        job["result"]!["embedding"]!["texts"]!.GetValue<int>().ShouldBe(document["embeddings"]!.GetValue<int>());

        var list = await client.GetFromJsonAsync<JsonArray>("/api/admin/documents", Ct);
        var entry = list!.Single()!;
        entry["edition"]!.GetValue<string>().ShouldBe("tiny/en");
        entry["servedVersion"]!.GetValue<int>().ShouldBe(1);
        entry["origin"]!.GetValue<string>().ShouldBe(DocumentOrigins.Upload);
        entry["title"]!.GetValue<string>().ShouldBe("A Tiny Book");

        var details = await client.GetFromJsonAsync<JsonNode>("/api/admin/documents/tiny/en", Ct);
        var version = details!["versions"]!.AsArray().Single()!;
        version["served"]!.GetValue<bool>().ShouldBeTrue();
        version["chunks"]!.GetValue<int>().ShouldBe(document["chunks"]!.GetValue<int>());
        version["embeddings"]!.GetValue<int>().ShouldBe(version["chunks"]!.GetValue<int>());

        var paragraph = await client.GetFromJsonAsync<JsonNode>("/api/paragraphs/tiny/en/c02/p003", Ct);
        paragraph!["version"]!.GetValue<int>().ShouldBe(1);
        paragraph["served"]!.GetValue<bool>().ShouldBeTrue();
        paragraph["paragraphs"]!.AsArray().Single(p => p!["target"]!.GetValue<bool>())!["text"]!.GetValue<string>().ShouldBe(Paragraph(2, 3));
    }

    [Fact]
    public async Task A_one_paragraph_change_embeds_only_the_changed_chunks_switches_atomically_and_keeps_the_old_version_citable()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();
        await UploadAsync(client, "tiny/en", Tiny());
        var embedRequests = _fake.Count("/embeddings");

        const string Changed = "The lighthouse keeper painted every step of the tower blue.";
        var job = await UploadAsync(client, "tiny/en", Tiny(changed: (2, 3, Changed)));

        job["state"]!.GetValue<string>().ShouldBe(JobStates.Succeeded, job.ToJsonString());
        var document = job["result"]!["documents"]!.AsArray().Single()!;
        document["outcome"]!.GetValue<string>().ShouldBe(DocumentOutcomes.Updated);
        document["version"]!.GetValue<int>().ShouldBe(2);
        var changes = document["changes"]!;
        (changes["same"]!.GetValue<int>(), changes["changed"]!.GetValue<int>(), changes["added"]!.GetValue<int>(), changes["removed"]!.GetValue<int>())
            .ShouldBe((14, 1, 0, 0));
        var chunks = document["chunks"]!.GetValue<int>();
        var reused = document["embeddingsReused"]!.GetValue<int>();
        var texts = job["result"]!["embedding"]!["texts"]!.GetValue<int>();
        document["embeddings"]!.GetValue<int>().ShouldBe(chunks);
        (reused + texts).ShouldBe(chunks);
        _fake.Count("/embeddings").ShouldBe(embedRequests + 1);

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var versions = await db.Documents.Where(d => d.Edition == "tiny/en").OrderBy(d => d.Version).ToListAsync(Ct);
        versions.Select(v => v.Version).ShouldBe([1, 2]);
        versions[0].RetiredAt.ShouldNotBeNull();
        versions[1].RetiredAt.ShouldBeNull();
        (await db.Editions.SingleAsync(Ct)).ServedDocumentId.ShouldBe(versions[1].Id);

        // Only the chunks that show the changed paragraph were embedded; every vector of v2 is the vector of its text.
        var newChunks = await db.Chunks.Include(c => c.Embeddings).Where(c => c.DocumentId == versions[1].Id).ToListAsync(Ct);
        texts.ShouldBe(newChunks.Count(c => c.ParagraphIds.Contains("tiny/en/c02/p003")));
        texts.ShouldBeGreaterThan(0);
        foreach (var chunk in newChunks)
        {
            chunk.Embeddings.Single().Vector.ToArray().ShouldBe(FakeOpenAIProvider.VectorFor(chunk.Text, Dimensions), tolerance: 1e-6);
        }

        // The vector query sees only the served version: the old text is gone from search, the new one is there.
        var identity = factory.Services.GetRequiredService<IndexIdentity>();
        var rows = await SearchAsync(db, identity, FakeOpenAIProvider.VectorFor(Paragraph(2, 3), Dimensions), ["tiny/en"]);
        rows.Count.ShouldBe(newChunks.Count);
        rows.ShouldNotContain(r => r.Text.Contains(Paragraph(2, 3), StringComparison.Ordinal));
        rows.ShouldContain(r => r.Text.Contains(Changed, StringComparison.Ordinal));

        // The old version stays citable with ?version= until it is deleted.
        var served = await client.GetFromJsonAsync<JsonNode>("/api/paragraphs/tiny/en/c02/p003?before=0&after=0", Ct);
        served!["paragraphs"]![0]!["text"]!.GetValue<string>().ShouldBe(Changed);
        served["version"]!.GetValue<int>().ShouldBe(2);
        var old = await client.GetFromJsonAsync<JsonNode>("/api/paragraphs/tiny/en/c02/p003?before=0&after=0&version=1", Ct);
        old!["paragraphs"]![0]!["text"]!.GetValue<string>().ShouldBe(Paragraph(2, 3));
        old["served"]!.GetValue<bool>().ShouldBeFalse();

        var servedDelete = await client.DeleteAsync("/api/admin/documents/tiny/en/versions/2", Ct);
        servedDelete.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await Problem(servedDelete))["code"]!.GetValue<string>().ShouldBe("versionServed");

        var delete = await client.DeleteAsync("/api/admin/documents/tiny/en/versions/1?wait=true", Ct);
        delete.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await delete.Content.ReadFromJsonAsync<JsonNode>(Ct))!["result"]!["versionsDeleted"]!.GetValue<int>().ShouldBe(1);
        (await client.GetAsync("/api/paragraphs/tiny/en/c02/p003?version=1", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/api/paragraphs/tiny/en/c02/p003", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);

        var deleteDocument = await client.DeleteAsync("/api/admin/documents/tiny/en?wait=true", Ct);
        (await deleteDocument.Content.ReadFromJsonAsync<JsonNode>(Ct))!["state"]!.GetValue<string>().ShouldBe(JobStates.Succeeded);
        (await client.GetAsync("/api/admin/documents/tiny/en", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/api/paragraphs/tiny/en/c02/p003", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        db.ChangeTracker.Clear();
        (await db.Documents.CountAsync(Ct)).ShouldBe(0);
        (await db.Chunks.CountAsync(Ct)).ShouldBe(0);
        (await db.ChunkEmbeddings.CountAsync(Ct)).ShouldBe(0);
    }

    [Fact]
    public async Task The_same_content_again_is_unchanged_and_embeds_nothing()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();
        await UploadAsync(client, "tiny/en", Tiny());
        var requests = _fake.Requests.Count;

        var job = await UploadAsync(client, "tiny/en", Tiny());

        var document = job["result"]!["documents"]!.AsArray().Single()!;
        document["outcome"]!.GetValue<string>().ShouldBe(DocumentOutcomes.Unchanged);
        document["version"]!.GetValue<int>().ShouldBe(1);
        job["result"]!["changed"]!.GetValue<bool>().ShouldBeFalse();
        _fake.Requests.Count.ShouldBe(requests);
    }

    [Fact]
    public async Task An_invalid_upload_gets_problem_details_and_queues_no_job()
    {
        var factory = await CreateFactoryAsync(new() { ["Documents:MaxUploadBytes"] = "2000" });
        using var client = await factory.CreateAdminClientAsync();

        var broken = await PutAsync(client, "/api/admin/documents/tiny/en", "# A Tiny Book\n\nText before the first chapter.\n\n## One\n\nA paragraph.\n");
        broken.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await Problem(broken);
        problem["code"]!.GetValue<string>().ShouldBe("invalidMarkdown");
        problem["line"]!.GetValue<int>().ShouldBe(3);
        problem["reason"]!.GetValue<string>().ShouldNotBeNullOrWhiteSpace();

        var language = await PutAsync(client, "/api/admin/documents/tiny/en", "# A Tiny Book\n\n<!-- language: sv -->\n\n## One\n\nA paragraph.\n");
        (await Problem(language))["code"]!.GetValue<string>().ShouldBe("invalidMarkdown");

        var edition = await PutAsync(client, "/api/admin/documents/Tiny/english", Tiny(chapters: 1));
        edition.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem(edition))["code"]!.GetValue<string>().ShouldBe("invalidEdition");

        var empty = await PutAsync(client, "/api/admin/documents/tiny/en", "  \n");
        (await Problem(empty))["code"]!.GetValue<string>().ShouldBe("markdownRequired");

        var large = await PutAsync(client, "/api/admin/documents/tiny/en", Tiny());
        large.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
        (await Problem(large))["code"]!.GetValue<string>().ShouldBe("documentTooLarge");

        (await client.GetFromJsonAsync<JsonArray>("/api/admin/jobs", Ct))!.ShouldBeEmpty();
        (await client.GetAsync("/api/admin/documents/tiny/en", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync($"/api/admin/jobs/{Guid.NewGuid()}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        _fake.Requests.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_second_job_for_a_document_with_an_active_job_gets_409()
    {
        var factory = await CreateFactoryAsync();
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        factory.Transport = () => new GateHandler(entered, release.Task) { InnerHandler = _fake.CreateHandler() };
        using var client = await factory.CreateAdminClientAsync();

        var first = await PutAsync(client, "/api/admin/documents/tiny/en", Tiny());
        first.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        first.Headers.Location!.ToString().ShouldStartWith("/api/admin/jobs/");
        await entered.Task.WaitAsync(TimeSpan.FromSeconds(60), Ct);
        var second = await PutAsync(client, "/api/admin/documents/tiny/en", Tiny(chapters: 2));
        var other = await PutAsync(client, "/api/admin/documents/other/en", Tiny(chapters: 2));
        release.SetResult();

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await Problem(second);
        problem["code"]!.GetValue<string>().ShouldBe("jobActive");
        // Another document is queued and runs after the first job (one job at a time).
        other.StatusCode.ShouldBe(HttpStatusCode.Accepted);
        var otherJob = (await other.Content.ReadFromJsonAsync<JsonNode>(Ct))!["id"]!.GetValue<Guid>();
        await using var scope = factory.Services.CreateAsyncScope();
        var jobs = scope.ServiceProvider.GetRequiredService<JobStore>();
        (await jobs.WaitAsync(otherJob, Ct))!.State.ShouldBe(JobStates.Succeeded);
        var firstJob = (await first.Content.ReadFromJsonAsync<JsonNode>(Ct))!["id"]!.GetValue<Guid>();
        (await jobs.WaitAsync(firstJob, Ct))!.State.ShouldBe(JobStates.Succeeded);
    }

    [Fact]
    public async Task The_corpus_import_keeps_an_uploaded_version_of_one_of_its_editions()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();
        (await client.PostAsync("/api/admin/import", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        var oz = await File.ReadAllTextAsync(Path.Combine(RepositoryPaths.FindRoot(), "data", "books", "oz", "en.md"), Ct);

        var upload = await UploadAsync(client, "oz/en", oz.Replace("Aunt Em", "Aunt Emma", StringComparison.Ordinal));
        upload["result"]!["documents"]![0]!["version"]!.GetValue<int>().ShouldBe(2);
        var import = await client.PostAsync("/api/admin/import", null, Ct);

        var report = (await import.Content.ReadFromJsonAsync<JsonNode>(Ct))!;
        var document = report["documents"]!.AsArray().Single(d => d!["edition"]!.GetValue<string>() == "oz/en")!;
        document["outcome"]!.GetValue<string>().ShouldBe(DocumentOutcomes.KeptUpload);
        document["version"]!.GetValue<int>().ShouldBe(2);
        report["changed"]!.GetValue<bool>().ShouldBeFalse();
    }

    [Fact]
    public async Task A_reindex_with_another_configuration_writes_its_index_beside_the_served_one()
    {
        var factory = await CreateFactoryAsync();
        using var client = await factory.CreateAdminClientAsync();
        await UploadAsync(client, "tiny/en", Tiny());
        var config = WriteConfig("""
            {
              "name": "i17-reindex-test",
              "editions": ["oz/en", "alice/en", "jungle-book/en"],
              "index": { "chunking": { "strategy": "paragraph-pack", "maxTokens": 512, "overlapParagraphs": 0 }, "headers": "none", "embedding": "gemini-embedding" },
              "retrieval": { "mode": "dense", "k": 10, "depth": 100 },
              "answer": { "method": "rag", "profile": "deepseek-flash", "prompt": "answer.v1", "contextBudget": 2000 }
            }
            """);

        var response = await client.PostAsJsonAsync("/api/admin/reindex?wait=true", new { configFile = config }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var job = (await response.Content.ReadFromJsonAsync<JsonNode>(Ct))!;
        job["state"]!.GetValue<string>().ShouldBe(JobStates.Succeeded, job.ToJsonString());
        job["result"]!["chunking"]!.GetValue<string>().ShouldBe("paragraph-pack-512");
        var document = job["result"]!["documents"]!.AsArray().Single()!;
        document["chunks"]!.GetValue<int>().ShouldBeGreaterThan(0);
        (document["embeddingsReused"]!.GetValue<int>() + job["result"]!["embedding"]!["texts"]!.GetValue<int>())
            .ShouldBe(document["embeddings"]!.GetValue<int>());

        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        (await db.Chunks.Select(c => c.Chunking).Distinct().OrderBy(c => c).ToListAsync(Ct)).ShouldBe([Chunking, "paragraph-pack-512"]);
        (await db.ChunkEmbeddings.CountAsync(Ct)).ShouldBe(await db.Chunks.CountAsync(Ct));
        // The served index is untouched: the search still counts only its own chunking.
        var counts = await IndexStatus.CountAsync(db, factory.Services.GetRequiredService<IndexIdentity>(), Ct);
        counts.Chunks.ShouldBe(await db.Chunks.CountAsync(c => c.Chunking == Chunking, Ct));

        var invalid = await client.PostAsJsonAsync("/api/admin/reindex", new { configFile = "evals/configs/no-such-file.json" }, Ct);
        invalid.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await Problem(invalid))["code"]!.GetValue<string>().ShouldBe("invalidConfiguration");
    }

    [Fact]
    public async Task A_job_of_a_lost_worker_is_claimed_again_and_failed_after_its_attempts()
    {
        var factory = await CreateFactoryAsync(new() { ["Jobs:PollIntervalMs"] = "50" });
        _ = factory.CreateClient();
        var stale = DateTimeOffset.UtcNow.AddMinutes(-5);
        await using var scope = factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DocSearchDbContext>();
        var lost = LostJob("lost/en", attempts: 1, stale);
        var spent = LostJob("spent/en", attempts: 3, stale);
        db.Jobs.AddRange(lost, spent);
        await db.SaveChangesAsync(Ct);

        var jobs = scope.ServiceProvider.GetRequiredService<JobStore>();
        var retried = await jobs.WaitAsync(lost.Id, Ct).WaitAsync(TimeSpan.FromSeconds(60), Ct);
        var failed = await jobs.WaitAsync(spent.Id, Ct).WaitAsync(TimeSpan.FromSeconds(60), Ct);

        retried!.State.ShouldBe(JobStates.Succeeded);
        retried.Attempts.ShouldBe(2);
        retried.WorkerId.ShouldNotBe("gone");
        failed!.State.ShouldBe(JobStates.Failed);
        failed.Error!.ShouldContain("stopped sending heartbeats");
    }

    [Fact]
    public async Task The_I17_migration_gives_rows_of_earlier_imports_a_document_with_a_served_version()
    {
        var connectionString = await postgres.CreateDatabaseAsync($"migrate_{Guid.NewGuid():N}");
        var builder = new DbContextOptionsBuilder<DocSearchDbContext>();
        DatabaseSetup.Configure(builder, connectionString);
        await using var db = new DocSearchDbContext(builder.Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("20261222112049_I15_AddConversations", Ct);
        var document = Guid.CreateVersion7();
        var chapter = Guid.CreateVersion7();
        await db.Database.ExecuteSqlAsync($"""
            INSERT INTO docs.documents (id, book, edition, language, title, version, content_hash, imported_at)
            VALUES ({document}, 'oz', 'oz/en', 'en', 'The Wonderful Wizard of Oz', 1, 'abc', now());
            INSERT INTO docs.chapters (id, document_id, corpus_id, number, title, start_offset, end_offset)
            VALUES ({chapter}, {document}, 'oz/en/c01', 1, 'Introduction', 0, 100);
            INSERT INTO docs.paragraphs (id, document_id, chapter_id, corpus_id, ordinal, kind, text, start_offset, end_offset)
            VALUES ({Guid.CreateVersion7()}, {document}, {chapter}, 'oz/en/c01/p001', 0, 'Prose', 'Folklore, legends, myths and fairy tales — «ёлка».', 14, 60);
            """, Ct);

        await migrator.MigrateAsync(cancellationToken: Ct);

        var edition = await db.Editions.SingleAsync(Ct);
        (edition.Edition, edition.Book, edition.Language, edition.ServedDocumentId).ShouldBe(("oz/en", "oz", "en", (Guid?)document));
        var row = await db.Documents.SingleAsync(Ct);
        (row.Origin, row.Markdown, row.RetiredAt).ShouldBe((DocumentOrigins.Corpus, (string?)null, (DateTimeOffset?)null));
        (await db.Paragraphs.SingleAsync(Ct)).ContentHash.ShouldBe(IndexIdentity.Hash("Folklore, legends, myths and fairy tales — «ёлка»."));
    }

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        foreach (var factory in _factories)
        {
            await factory.DisposeAsync();
        }

        foreach (var file in _files)
        {
            File.Delete(file);
        }
    }

    /// <summary>The text of paragraph <paramref name="p"/> of chapter <paramref name="c"/> of <see cref="Tiny"/>: about 70 tokens, unique words per paragraph.</summary>
    private static string Paragraph(int c, int p) =>
        string.Create(CultureInfo.InvariantCulture, $"In chapter {c}, paragraph {p}, the traveller counted {c * 100 + p} stones by the river. ")
        + string.Join(' ', Enumerable.Range(0, 6).Select(i => string.Create(
            CultureInfo.InvariantCulture, $"Stone {c}-{p}-{i} was grey and round, and the wind of the valley moved over it.")));

    /// <summary>A small edition in the format of spec 03: <paramref name="chapters"/> chapters of 5 paragraphs, about 2 chunks each.</summary>
    private static string Tiny(int chapters = 3, (int Chapter, int Paragraph, string Text)? changed = null)
    {
        var text = new StringBuilder("# A Tiny Book\n\n<!-- author: Test -->\n<!-- language: en -->\n");
        for (var c = 1; c <= chapters; c++)
        {
            text.Append(CultureInfo.InvariantCulture, $"\n## Chapter {c}\n");
            for (var p = 1; p <= 5; p++)
            {
                text.Append('\n').Append(changed is { } x && x.Chapter == c && x.Paragraph == p ? x.Text : Paragraph(c, p)).Append('\n');
            }
        }

        return text.ToString();
    }

    private static JobRecord LostJob(string edition, int attempts, DateTimeOffset heartbeat) => new()
    {
        Id = Guid.CreateVersion7(),
        Kind = JobKinds.Delete,
        Target = edition,
        State = JobStates.Running,
        Trigger = JobTriggers.Admin,
        Parameters = $$"""{"edition":"{{edition}}","version":null}""",
        Attempts = attempts,
        WorkerId = "gone",
        LeaseId = Guid.NewGuid(),
        QueuedAt = heartbeat,
        StartedAt = heartbeat,
        HeartbeatAt = heartbeat,
    };

    private static async Task<IReadOnlyList<VectorRow>> SearchAsync(DocSearchDbContext db, IndexIdentity identity, float[] vector, string[] editions)
    {
        await db.Database.OpenConnectionAsync(Ct);
        try
        {
            var filter = new VectorFilter(identity.Chunking, identity.Model, identity.Dimensions, editions);
            return await VectorQuery.RunAsync((NpgsqlConnection)db.Database.GetDbConnection(), vector, filter, 100, new SearchOptions(), Ct);
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    private async Task<DocSearchApiFactory> CreateFactoryAsync(Dictionary<string, string?>? settings = null)
    {
        var connectionString = await postgres.CreateDatabaseAsync($"documents_{Guid.NewGuid():N}");
        var factory = new DocSearchApiFactory(postgres, connectionString, settings) { Transport = _fake.CreateHandler };
        _factories.Add(factory);
        return factory;
    }

    private string WriteConfig(string json)
    {
        var path = Path.Combine(Path.GetTempPath(), $"docsearch-i17-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, json);
        _files.Add(path);
        return path;
    }

    private static Task<HttpResponseMessage> PutAsync(HttpClient client, string url, string markdown) =>
        client.PutAsync(url, new StringContent(markdown, Encoding.UTF8, "text/markdown"), Ct);

    /// <summary>Uploads and waits for the job; returns the finished job.</summary>
    private static async Task<JsonNode> UploadAsync(HttpClient client, string edition, string markdown)
    {
        var response = await PutAsync(client, $"/api/admin/documents/{edition}?wait=true", markdown);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<JsonNode>(Ct))!;
    }

    private static async Task<JsonNode> Problem(HttpResponseMessage response)
    {
        response.Content.Headers.ContentType?.MediaType.ShouldBe("application/problem+json");
        return JsonNode.Parse(await response.Content.ReadAsStringAsync(Ct))!;
    }

    /// <summary>Holds the first AI request until the test releases it, so a job is surely running.</summary>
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
