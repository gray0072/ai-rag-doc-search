using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Auth;
using DocSearch.IntegrationTests.Infrastructure;

namespace DocSearch.IntegrationTests;

/// <summary>
/// The imported books and one private upload, <see cref="Edition"/>, with a fact no public book has (<see cref="Secret"/>).
/// <see cref="GrantedEmail"/> may read it directly, <see cref="MemberEmail"/> through the group <see cref="Group"/>;
/// <see cref="OtherEmail"/> and anonymous visitors may not. Scripted models as in <see cref="AnswersApiFixture"/>.
/// </summary>
public sealed class AccessFixture(PostgresFixture postgres) : IAsyncLifetime
{
    public const string Edition = "vault/en";
    public const string Paragraph = "vault/en/c01/p001";
    public const string Secret = "ZEPHYR-4471";
    public const string Group = "vault-readers";
    public const string GrantedEmail = "granted@access.test";
    public const string MemberEmail = "member@access.test";
    public const string OtherEmail = "other@access.test";

    /// <summary>
    /// The only paragraph of the hidden document, so its only chunk. A question with exactly this text has the same fake
    /// embedding: the hidden chunk is the first candidate of every visitor who may read it.
    /// </summary>
    public const string SecretText = $"The door code of the Emerald Archive under the old mill is {Secret}, and only the keeper knows it.";

    /// <summary>
    /// A question that is <see cref="SecretText"/> without the secret (11 characters of 100 differ): its fake embedding is
    /// nearly the hidden chunk's, so a reader's search ranks the chunk first, and the question itself carries no secret.
    /// </summary>
    public const string Probe = "The door code of the Emerald Archive under the old mill is WHAT-IS-IT?, and only the keeper knows it.";

    public AnswersApiFixture Answers { get; } = new(postgres);

    public DocSearchApiFactory Factory => Answers.Factory;

    public HttpClient Admin { get; private set; } = null!;

    public HttpClient Granted { get; private set; } = null!;

    public HttpClient Member { get; private set; } = null!;

    public HttpClient Other { get; private set; } = null!;

    public async ValueTask InitializeAsync()
    {
        await Answers.InitializeAsync();
        Admin = await Factory.CreateAdminClientAsync();
        Granted = await Factory.CreateUserClientAsync(GrantedEmail);
        Member = await Factory.CreateUserClientAsync(MemberEmail);
        Other = await Factory.CreateUserClientAsync(OtherEmail);

        var markdown = $"# The Archive\n\n<!-- author: Test -->\n<!-- language: en -->\n\n## The Door\n\n{SecretText}\n";
        var upload = await Admin.PutAsync($"/api/admin/documents/{Edition}?wait=true", new StringContent(markdown, Encoding.UTF8, "text/markdown"));
        upload.StatusCode.ShouldBe(HttpStatusCode.OK, await upload.Content.ReadAsStringAsync());

        await ExpectOkAsync(Admin.PutAsync($"/api/admin/groups/{Group}", null));
        await ExpectOkAsync(Admin.PutAsync($"/api/admin/groups/{Group}/members/{MemberEmail}", null));
        await ExpectOkAsync(Admin.PutAsync($"/api/admin/documents/{Edition}/access/users/{GrantedEmail}", null));
        await ExpectOkAsync(Admin.PutAsync($"/api/admin/documents/{Edition}/access/groups/{Group}", null));
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var client in new[] { Admin, Granted, Member, Other })
        {
            client?.Dispose();
        }

        await Answers.DisposeAsync();
    }

    public static async Task ExpectOkAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }
}

/// <summary>
/// The leakage suite (I18, spec 12 §8): a private document must not reach a visitor without access through any read
/// path — search, the agent's search and read tools, RAG, citations, a follow-up, paragraphs (also an old version),
/// chapters, the library list, another visitor's conversations and feedback — and a model answer cached for a reader
/// must not be served to a visitor who may not read its passages. A reader (directly or through a group) gets it.
/// </summary>
public sealed class AccessTests(AccessFixture fixture) : IClassFixture<AccessFixture>
{
    private static readonly string[] VaultBook = ["vault"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private AnswersApiFixture Answers => fixture.Answers;

    public static TheoryData<string> Outsiders => ["anonymous", "other"];

    public static TheoryData<string> Readers => ["granted", "member", "admin"];

    [Theory]
    [MemberData(nameof(Outsiders))]
    public async Task Search_never_returns_the_hidden_document_to_an_outsider(string who)
    {
        var client = Client(who);
        var requests = Answers.Fake.Requests.Count;

        var body = await PostOkAsync(client, "/api/search", new { question = AccessFixture.Probe, k = 100 });

        body.ShouldNotContain(AccessFixture.Secret);
        body.ShouldNotContain("vault/");
        NewModelRequests(requests).ShouldAllBe(r => !r.Contains(AccessFixture.Secret));

        // The book filter: the hidden book is "unknown", like a book that does not exist, and is not listed.
        var filtered = await client.PostAsJsonAsync("/api/search", new { question = "Who keeps the door?", books = VaultBook }, Ct);
        var problem = JsonNode.Parse(await ProblemAsync(filtered, HttpStatusCode.BadRequest, AnswersModule.Codes.UnknownBook))!;
        var listed = problem["errors"]!["books"]![0]!.GetValue<string>().Split("Books: ")[1];
        listed.ShouldNotContain("vault");
        listed.ShouldContain("oz");
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public async Task Search_returns_the_hidden_document_to_a_reader(string who)
    {
        var body = JsonNode.Parse(await PostOkAsync(Client(who), "/api/search", new { question = AccessFixture.Probe, k = 100 }))!;

        // The nearest candidate of all books, put back among the first 20 by the fake reranker (it reverses them).
        var hit = body["hits"]!.AsArray().Single(h => h!["edition"]!.GetValue<string>() == AccessFixture.Edition)!;
        hit["candidateRank"]!.GetValue<int>().ShouldBe(1);
        hit["text"]!.GetValue<string>().ShouldContain(AccessFixture.Secret);
    }

    [Theory]
    [MemberData(nameof(Outsiders))]
    public async Task The_agent_cannot_search_read_or_cite_the_hidden_document_for_an_outsider(string who)
    {
        var question = $"What is the door code of the Emerald Archive? ({who})";
        Answers.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("search", """{"query":"door code of the Emerald Archive"}"""), ("read", $$"""{"id":"{{AccessFixture.Paragraph}}","n":1}""")),
            AnswersApiFixture.Answer($"The code is {AccessFixture.Secret} [{AccessFixture.Paragraph}].", "en", AccessFixture.Paragraph));
        var requests = Answers.Fake.Requests.Count;

        var response = JsonNode.Parse(await PostOkAsync(Client(who), "/api/ask", new { question, method = "agent" }))!;

        // The model saw no hidden passage: not in the tool results, not in the tool declarations.
        var calls = NewModelRequests(requests);
        calls.ShouldNotBeEmpty();
        calls.ShouldAllBe(r => !r.Contains(AccessFixture.Secret) && !r.Contains("keeper knows") && !r.Contains("\"vault\""));
        response["passages"]!.ToJsonString().ShouldNotContain(AccessFixture.Secret);
        response["steps"]!.AsArray().Single(s => s!["tool"]!.GetValue<string>() == "read")!["error"].ShouldNotBeNull();

        // The citation of the hidden paragraph is not resolved, so its text is not shown.
        response["citations"]!.AsArray().ShouldBeEmpty();
        response["invalidCitations"]!.AsArray().Select(c => c!.GetValue<string>()).ShouldBe([AccessFixture.Paragraph]);
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public async Task The_agent_reads_and_cites_the_hidden_document_for_a_reader(string who)
    {
        var question = $"What is the door code of the Emerald Archive? ({who})";
        Answers.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("read", $$"""{"id":"{{AccessFixture.Paragraph}}","n":1}""")),
            AnswersApiFixture.Answer($"The code is {AccessFixture.Secret} [{AccessFixture.Paragraph}].", "en", AccessFixture.Paragraph));

        var response = JsonNode.Parse(await PostOkAsync(Client(who), "/api/ask", new { question, method = "agent" }))!;

        var citation = response["citations"]!.AsArray().ShouldHaveSingleItem()!;
        citation["id"]!.GetValue<string>().ShouldBe(AccessFixture.Paragraph);
        citation["text"]!.GetValue<string>().ShouldContain(AccessFixture.Secret);
    }

    [Theory]
    [MemberData(nameof(Outsiders))]
    public async Task Rag_context_has_no_hidden_passage_for_an_outsider(string who)
    {
        var question = $"{AccessFixture.Probe} ({who})";
        var requests = Answers.Fake.Requests.Count;

        var response = JsonNode.Parse(await PostOkAsync(Client(who), "/api/ask", new { question, method = "rag" }))!;

        response["passages"]!.AsArray().ShouldNotBeEmpty();
        response["passages"]!.ToJsonString().ShouldNotContain(AccessFixture.Secret);
        NewModelRequests(requests).ShouldAllBe(r => !r.Contains(AccessFixture.Secret));
    }

    [Fact]
    public async Task A_cached_answer_of_a_reader_is_never_served_to_an_outsider()
    {
        // The reader asks first: the rerank call and the answer call that saw the hidden passage are cached. The same
        // question of an anonymous visitor sends other passages, so other cache keys: new provider calls, without the secret.
        const string question = $"{AccessFixture.Probe} (cache)";
        Answers.Script(
            question,
            AnswersApiFixture.Answer($"The code is {AccessFixture.Secret} [{AccessFixture.Paragraph}].", "en", AccessFixture.Paragraph),
            AnswersApiFixture.Answer("The passages do not say.", "en"));

        var reader = JsonNode.Parse(await PostOkAsync(fixture.Granted, "/api/ask", new { question, method = "rag" }))!;
        reader["answer"]!["text"]!.GetValue<string>().ShouldContain(AccessFixture.Secret);
        var requests = Answers.Fake.Requests.Count;

        var outsider = await PostOkAsync(fixture.Factory.CreateAnonymousClient(), "/api/ask", new { question, method = "rag" });

        outsider.ShouldNotContain(AccessFixture.Secret);
        var calls = NewModelRequests(requests);
        calls.Count(r => r.Contains("\"ranking\"")).ShouldBe(1);
        calls.Count(r => !r.Contains("\"ranking\"")).ShouldBe(1);
        calls.ShouldAllBe(r => !r.Contains(AccessFixture.Secret));

        // The same holds for the search alone: the reader's cached rerank answer is not the outsider's.
        (await PostOkAsync(fixture.Member, "/api/search", new { question = $"{AccessFixture.Probe} (search cache)", k = 100 })).ShouldContain(AccessFixture.Secret);
        requests = Answers.Fake.Requests.Count;
        (await PostOkAsync(fixture.Other, "/api/search", new { question = $"{AccessFixture.Probe} (search cache)", k = 100 })).ShouldNotContain(AccessFixture.Secret);
        var rerank = NewModelRequests(requests).ShouldHaveSingleItem();
        rerank.ShouldContain("\"ranking\"");
        rerank.ShouldNotContain(AccessFixture.Secret);
    }

    [Fact]
    public async Task A_follow_up_and_the_conversation_belong_to_their_owner()
    {
        const string question = "What is the door code of the Emerald Archive? (owner)";
        Answers.Script(
            question,
            FakeOpenAIProvider.ToolCalls(("read", $$"""{"id":"{{AccessFixture.Paragraph}}","n":1}""")),
            AnswersApiFixture.Answer($"The code is {AccessFixture.Secret} [{AccessFixture.Paragraph}].", "en", AccessFixture.Paragraph));
        var first = JsonNode.Parse(await PostOkAsync(fixture.Granted, "/api/ask", new { question }))!;
        var id = first["conversationId"]!.GetValue<string>();
        var turnId = first["turnId"]!.GetValue<string>();
        var requests = Answers.Fake.Requests.Count;

        foreach (var outsider in new[] { fixture.Other, fixture.Member, fixture.Factory.CreateClient(), fixture.Factory.CreateAnonymousClient() })
        {
            // A follow-up in someone else's conversation would send their history (with the secret) to the rewrite model.
            var followUp = await outsider.PostAsJsonAsync("/api/ask", new { question = "And who knows it?", conversationId = id }, Ct);
            await ProblemAsync(followUp, HttpStatusCode.NotFound, AnswersModule.Codes.ConversationNotFound);
            (await outsider.GetAsync($"/api/conversations/{id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await outsider.GetStringAsync("/api/conversations", Ct)).ShouldNotContain(id);
            (await outsider.DeleteAsync($"/api/conversations/{id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
            var feedback = await outsider.PostAsJsonAsync($"/api/conversations/{id}/turns/{turnId}/feedback", new { rating = "down" }, Ct);
            feedback.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        }

        NewModelRequests(requests).ShouldBeEmpty();
        (await fixture.Granted.GetStringAsync($"/api/conversations/{id}", Ct)).ShouldContain(AccessFixture.Secret);
        (await fixture.Granted.GetStringAsync("/api/conversations", Ct)).ShouldContain(id);
        (await fixture.Admin.GetStringAsync($"/api/admin/conversations/{id}", Ct)).ShouldContain(AccessFixture.Secret);
    }

    [Theory]
    [MemberData(nameof(Outsiders))]
    public async Task Paragraphs_chapters_and_the_library_hide_the_document_from_an_outsider(string who)
    {
        var client = Client(who);

        await ProblemAsync(await client.GetAsync($"/api/paragraphs/{AccessFixture.Paragraph}", Ct), HttpStatusCode.NotFound, "paragraphNotFound");
        await ProblemAsync(await client.GetAsync($"/api/paragraphs/{AccessFixture.Paragraph}?version=1", Ct), HttpStatusCode.NotFound, "paragraphNotFound");
        await ProblemAsync(await client.GetAsync("/api/chapters/vault/en/c01", Ct), HttpStatusCode.NotFound, "chapterNotFound");
        var books = await client.GetStringAsync("/api/books", Ct);
        books.ShouldNotContain("vault");
        books.ShouldContain("oz/en");
    }

    [Theory]
    [MemberData(nameof(Readers))]
    public async Task Paragraphs_chapters_and_the_library_show_the_document_to_a_reader(string who)
    {
        var client = Client(who);

        (await client.GetStringAsync($"/api/paragraphs/{AccessFixture.Paragraph}?version=1", Ct)).ShouldContain(AccessFixture.Secret);
        (await client.GetStringAsync("/api/chapters/vault/en/c01", Ct)).ShouldContain(AccessFixture.Secret);
        (await client.GetStringAsync("/api/books", Ct)).ShouldContain(AccessFixture.Edition);
    }

    [Fact]
    public async Task Admin_endpoints_need_the_admin_role()
    {
        foreach (var path in new[] { "/api/admin/documents", "/api/admin/users", "/api/admin/groups", $"/api/admin/documents/{AccessFixture.Edition}/access", "/api/admin/conversations", "/api/admin/usage", "/api/admin/feedback", "/api/admin/jobs" })
        {
            (await fixture.Factory.CreateAnonymousClient().GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized, path);
            (await fixture.Granted.GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.Forbidden, path);
            (await fixture.Admin.GetAsync(path, Ct)).StatusCode.ShouldBe(HttpStatusCode.OK, path);
        }

        var access = JsonNode.Parse(await fixture.Admin.GetStringAsync($"/api/admin/documents/{AccessFixture.Edition}/access", Ct))!;
        access["public"]!.GetValue<bool>().ShouldBeFalse();
        access["users"]!.AsArray().Select(u => u!["name"]!.GetValue<string>()).ShouldContain(AccessFixture.GrantedEmail);
        access["groups"]!.AsArray().Select(g => g!["name"]!.GetValue<string>()).ShouldBe([AccessFixture.Group]);
        (await fixture.Admin.GetStringAsync("/api/admin/documents", Ct)).ShouldContain(AccessFixture.Edition);
    }

    [Fact]
    public async Task Revoking_a_grant_and_leaving_a_group_take_effect_on_the_next_request()
    {
        const string email = "revoked@access.test";
        using var user = await fixture.Factory.CreateUserClientAsync(email);
        await AccessFixture.ExpectOkAsync(fixture.Admin.PutAsync($"/api/admin/documents/{AccessFixture.Edition}/access/users/{email}", null, Ct));
        (await user.GetAsync($"/api/paragraphs/{AccessFixture.Paragraph}", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        (await PostOkAsync(user, "/api/search", new { question = AccessFixture.Probe, k = 100 })).ShouldContain(AccessFixture.Secret);

        await AccessFixture.ExpectOkAsync(fixture.Admin.DeleteAsync($"/api/admin/documents/{AccessFixture.Edition}/access/users/{email}", Ct));

        (await user.GetAsync($"/api/paragraphs/{AccessFixture.Paragraph}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await PostOkAsync(user, "/api/search", new { question = AccessFixture.Probe, k = 100 })).ShouldNotContain(AccessFixture.Secret);

        // Group membership: in, then out.
        await AccessFixture.ExpectOkAsync(fixture.Admin.PutAsync($"/api/admin/groups/{AccessFixture.Group}/members/{email}", null, Ct));
        (await user.GetAsync("/api/chapters/vault/en/c01", Ct)).StatusCode.ShouldBe(HttpStatusCode.OK);
        await AccessFixture.ExpectOkAsync(fixture.Admin.DeleteAsync($"/api/admin/groups/{AccessFixture.Group}/members/{email}", Ct));
        (await user.GetAsync("/api/chapters/vault/en/c01", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_visitor_who_may_read_nothing_gets_403_from_ask_and_no_hits_from_search()
    {
        string[] corpus = ["oz/en", "alice/en", "jungle-book/en"];
        try
        {
            foreach (var edition in corpus)
            {
                await AccessFixture.ExpectOkAsync(fixture.Admin.PutAsJsonAsync($"/api/admin/documents/{edition}/access", new { @public = false }, Ct));
            }

            var requests = Answers.Fake.Requests.Count;
            using var anonymous = fixture.Factory.CreateAnonymousClient();

            await ProblemAsync(await anonymous.PostAsJsonAsync("/api/ask", new { question = "Who is Toto?" }, Ct), HttpStatusCode.Forbidden, AnswersModule.Codes.NoReadableDocuments);
            JsonNode.Parse(await PostOkAsync(anonymous, "/api/search", new { question = "Who is Toto?" }))!["hits"]!.AsArray().ShouldBeEmpty();
            (await anonymous.GetStringAsync("/api/books", Ct)).ShouldBe("[]");
            NewModelRequests(requests).ShouldBeEmpty();
        }
        finally
        {
            foreach (var edition in corpus)
            {
                await AccessFixture.ExpectOkAsync(fixture.Admin.PutAsJsonAsync($"/api/admin/documents/{edition}/access", new { @public = true }, CancellationToken.None));
            }
        }
    }

    [Fact]
    public async Task Sign_in_moves_the_anonymous_conversations_to_the_account_and_sign_out_ends_the_session()
    {
        const string question = "Who is Toto? (moved)";
        Answers.Script(question, AnswersApiFixture.Answer("Dorothy's dog.", "en"));
        using var browser = fixture.Factory.CreateBrowserClient();

        (await browser.GetFromJsonAsync<JsonNode>("/api/auth/me", Ct))!["authenticated"]!.GetValue<bool>().ShouldBeFalse();
        var asked = await browser.PostAsJsonAsync("/api/ask", new { question, method = "agent" }, Ct);
        asked.StatusCode.ShouldBe(HttpStatusCode.OK, await asked.Content.ReadAsStringAsync(Ct));
        asked.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith("ds_anon=", StringComparison.Ordinal) && c.Contains("httponly", StringComparison.OrdinalIgnoreCase) && c.Contains("secure", StringComparison.OrdinalIgnoreCase));
        var id = (await asked.Content.ReadFromJsonAsync<JsonNode>(Ct))!["conversationId"]!.GetValue<string>();

        var register = await browser.PostAsJsonAsync("/api/auth/register", new { email = "mover@access.test", password = DocSearchApiFactory.UserPassword }, Ct);
        register.StatusCode.ShouldBe(HttpStatusCode.OK, await register.Content.ReadAsStringAsync(Ct));
        register.Headers.GetValues("Set-Cookie").ShouldContain(c => c.StartsWith(AuthModule.AuthCookieName + "=", StringComparison.Ordinal) && c.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase));

        var me = (await browser.GetFromJsonAsync<JsonNode>("/api/auth/me", Ct))!;
        (me["authenticated"]!.GetValue<bool>(), me["email"]!.GetValue<string>()).ShouldBe((true, "mover@access.test"));
        (await browser.GetStringAsync("/api/conversations", Ct)).ShouldContain(id);

        (await browser.PostAsync("/api/auth/logout", null, Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await browser.GetFromJsonAsync<JsonNode>("/api/auth/me", Ct))!["authenticated"]!.GetValue<bool>().ShouldBeFalse();
        (await browser.GetAsync($"/api/conversations/{id}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        // Errors: a wrong password, a taken email, a short password.
        await ProblemAsync(await browser.PostAsJsonAsync("/api/auth/login", new { email = "mover@access.test", password = "wrong-password" }, Ct), HttpStatusCode.Unauthorized, AuthErrorCodes.InvalidCredentials);
        await ProblemAsync(await browser.PostAsJsonAsync("/api/auth/register", new { email = "mover@access.test", password = DocSearchApiFactory.UserPassword }, Ct), HttpStatusCode.Conflict, AuthErrorCodes.EmailTaken);
        var weak = await browser.PostAsJsonAsync("/api/auth/register", new { email = "weak@access.test", password = "short" }, Ct);
        weak.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await weak.Content.ReadFromJsonAsync<JsonNode>(Ct))!["errors"]!["Password"].ShouldNotBeNull();
    }

    [Fact]
    public async Task The_cookie_keys_are_kept_in_the_configured_folder()
    {
        // I21 deployment: DataProtection:KeysPath is a volume, so a restart keeps everyone signed in.
        var folder = Directory.CreateTempSubdirectory("docsearch-keys-").FullName;
        try
        {
            await using (var factory = Answers.CreateFactory(new Dictionary<string, string?> { [AuthModule.KeysPathKey] = folder }))
            {
                using var admin = await factory.CreateAdminClientAsync();
                Directory.GetFiles(folder, "key-*.xml").ShouldHaveSingleItem();
            }

            // A second host over the same folder (a restart) accepts the cookie of the first.
            string cookie;
            await using (var first = Answers.CreateFactory(new Dictionary<string, string?> { [AuthModule.KeysPathKey] = folder }))
            {
                using var signedIn = await first.CreateAdminClientAsync();
                cookie = signedIn.DefaultRequestHeaders.GetValues("Cookie").Single();
            }

            await using var second = Answers.CreateFactory(new Dictionary<string, string?> { [AuthModule.KeysPathKey] = folder });
            using var client = second.CreateAnonymousClient();
            client.DefaultRequestHeaders.Remove("Cookie");
            client.DefaultRequestHeaders.Add("Cookie", cookie);
            (await client.GetFromJsonAsync<JsonNode>("/api/auth/me", Ct))!["email"]!.GetValue<string>().ShouldBe(DocSearchApiFactory.AdminEmail);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    private HttpClient Client(string who) => who switch
    {
        "anonymous" => fixture.Factory.CreateClient(),
        "other" => fixture.Other,
        "granted" => fixture.Granted,
        "member" => fixture.Member,
        "admin" => fixture.Admin,
        _ => throw new ArgumentOutOfRangeException(nameof(who)),
    };

    /// <summary>The bodies of the AI provider requests after the first <paramref name="from"/>.</summary>
    private List<string> NewModelRequests(int from) => [.. Answers.Fake.Requests.Skip(from).Select(r => r.Body)];

    private static async Task<string> PostOkAsync(HttpClient client, string path, object body)
    {
        using var response = await client.PostAsJsonAsync(path, body, Ct);
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, text);
        return text;
    }

    private static async Task<string> ProblemAsync(HttpResponseMessage response, HttpStatusCode status, string code)
    {
        var text = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(status, text);
        response.Content.Headers.ContentType.ShouldBe(MediaTypeHeaderValue.Parse("application/problem+json"));
        JsonNode.Parse(text)!["code"]!.GetValue<string>().ShouldBe(code);
        return text;
    }
}
