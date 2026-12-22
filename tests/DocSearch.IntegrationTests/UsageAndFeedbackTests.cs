using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Conversations;
using DocSearch.Api.Modules.Feedback;
using DocSearch.Api.Modules.Usage;
using DocSearch.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DocSearch.IntegrationTests;

/// <summary>
/// Cost per answer, budgets and feedback (I19, spec 13 §4): what an answer paid and its trace id are stored with the
/// turn, a spent daily budget is a 429 before any model call, and a user rates a turn. The fake provider answers (RAG:
/// a query embedding, a rerank and an answer call, each priced with the API's <c>AI:Pricing</c>); no network.
/// </summary>
public sealed class UsageAndFeedbackTests(AnswersApiFixture fixture) : IClassFixture<AnswersApiFixture>
{
    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task An_answer_stores_what_it_paid_and_its_trace_id_with_the_turn()
    {
        const string question = "What colour were the shoes of the Wicked Witch of the East?";
        using var client = Client(fixture.Factory, "reader-1");

        var first = await AskAsync(client, new { question, method = "rag" });

        // A query embedding, a rerank call and an answer call reached the provider.
        first.Paid.ShouldNotBeNull();
        (first.Paid.ProviderCalls, first.Paid.CacheHits).ShouldBe((3, 0));
        first.Paid.Usd.ShouldBeGreaterThan(0m);
        first.TraceId.ShouldNotBeNull().Length.ShouldBe(32);

        var conversation = await client.GetFromJsonAsync<ConversationResponse>($"/api/conversations/{first.ConversationId}", Json, Ct);
        var turn = conversation!.Turns.ShouldHaveSingleItem();
        (turn.Paid, turn.TraceId, turn.Feedback).ShouldBe((first.Paid, first.TraceId, null));

        // The same question again: everything is a cache hit, so nothing is paid.
        var again = await AskAsync(client, new { question, method = "rag" });
        again.Paid.ShouldBe(new AskPaid(0, 0, 3));
        again.TraceId.ShouldNotBe(first.TraceId);

        // The owner's usage report (admin role, I18): today's row, and the answer among the most expensive with its client and trace.
        using var admin = await fixture.Factory.CreateAdminClientAsync();
        var usage = await admin.GetFromJsonAsync<UsageResponse>("/api/admin/usage?days=1&top=100", Json, Ct);
        var today = usage!.Days.ShouldHaveSingleItem();
        today.Day.ShouldBe(DateOnly.FromDateTime(DateTime.UtcNow));
        today.Answers.ShouldBeGreaterThanOrEqualTo(2);
        today.PaidUsd.ShouldBeGreaterThanOrEqualTo(first.Paid.Usd);
        var top = usage.TopAnswers.Single(a => a.TurnId == first.TurnId);
        (top.ClientId, top.TraceId, top.PaidUsd, top.ProviderCalls).ShouldBe(("reader-1", first.TraceId, first.Paid.Usd, 3));
        usage.TopAnswers.ShouldNotContain(a => a.TurnId == again.TurnId && a.PaidUsd > 0);
        // The budget is that of the request's client: the signed-in admin.
        usage.Budgets.ClientId.ShouldStartWith(UserClientIdResolver.UserPrefix);
        (await client.GetAsync("/api/admin/usage", Ct)).StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        usage.Budgets.ServiceDailyUsd.ShouldBe(1.00m);
        usage.Budgets.ResetsAt.ShouldBe(new DateTimeOffset(DateTime.UtcNow.Date.AddDays(1), TimeSpan.Zero));
    }

    [Fact]
    public async Task A_spent_client_budget_refuses_the_next_question_of_that_client_before_any_model_call()
    {
        var budgetClient = $"budget-{Guid.NewGuid():N}";
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Budgets:ClientDailyUsd"] = "0.000001" });
        using var client = Client(factory, budgetClient);

        var paid = await AskAsync(client, new { question = "Who lived in the little house on the Kansas prairie?", method = "rag" });
        paid.Paid!.Usd.ShouldBeGreaterThan(0.000001m);

        // Deleting the conversation does not give the money back: the budget counts the spend, not the turns.
        (await client.DeleteAsync($"/api/conversations/{paid.ConversationId}", Ct)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        var calls = fixture.Fake.Requests.Count;
        using var refused = await client.PostAsJsonAsync("/api/ask", new { question = "Who was Uncle Henry?", method = "rag" }, Ct);

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter!.Delta!.Value.ShouldBeGreaterThan(TimeSpan.Zero);
        refused.Headers.RetryAfter.Delta.Value.ShouldBeLessThanOrEqualTo(TimeSpan.FromDays(1));
        var problem = await ProblemAsync(refused);
        problem.GetProperty("code").GetString().ShouldBe(AnswersModule.Codes.BudgetExceeded);
        problem.GetProperty("scope").GetString().ShouldBe("client");
        problem.GetProperty("limitUsd").GetDecimal().ShouldBe(0.000001m);
        problem.GetProperty("spentUsd").GetDecimal().ShouldBe(paid.Paid.Usd);
        fixture.Fake.Requests.Count.ShouldBe(calls);

        // The stream is refused the same way, before the event stream starts.
        using var stream = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(new { question = "Who was Aunt Em?" }) };
        stream.Headers.Accept.ParseAdd("text/event-stream");
        using var streamed = await client.SendAsync(stream, Ct);
        streamed.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        streamed.Content.Headers.ContentType!.MediaType.ShouldBe("application/problem+json");

        // Another client has its own budget.
        using var other = Client(factory, $"other-{Guid.NewGuid():N}");
        (await AskAsync(other, new { question = "Who was Uncle Henry?", method = "rag" })).Answer.ShouldNotBeNull();
    }

    [Fact]
    public async Task A_spent_service_budget_refuses_every_client()
    {
        // One paid answer today in this database (a new cache: nothing is a hit).
        await using (var unlimited = fixture.CreateFactory(new Dictionary<string, string?> { ["Budgets:ServiceDailyUsd"] = "0" }))
        {
            using var first = Client(unlimited, "service-1");
            (await AskAsync(first, new { question = "Where did the cyclone carry the house?", method = "rag" })).Paid!.Usd.ShouldBeGreaterThan(0m);
        }

        await using var factory = fixture.CreateFactory(new Dictionary<string, string?>
        {
            ["Budgets:ServiceDailyUsd"] = "0.000001",
            ["Budgets:ClientDailyUsd"] = "0",
        });
        using var client = Client(factory, $"fresh-{Guid.NewGuid():N}");

        using var refused = await client.PostAsJsonAsync("/api/ask", new { question = "Who was the Good Witch of the North?" }, Ct);

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        var problem = await ProblemAsync(refused);
        (problem.GetProperty("code").GetString(), problem.GetProperty("scope").GetString()).ShouldBe((AnswersModule.Codes.BudgetExceeded, "service"));
        problem.GetProperty("spentUsd").GetDecimal().ShouldBeGreaterThan(0.000001m);
    }

    [Fact]
    public async Task An_invalid_client_id_is_a_400()
    {
        using var client = Client(fixture.Factory, "user:42");

        using var response = await client.PostAsJsonAsync("/api/ask", new { question = "Who is Toto?" }, Ct);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await ProblemAsync(response);
        problem.GetProperty("code").GetString().ShouldBe(AnswersModule.Codes.InvalidClientId);
        problem.GetProperty("errors").TryGetProperty(HeaderClientIdResolver.HeaderName, out _).ShouldBeTrue();
    }

    [Fact]
    public async Task A_user_rates_a_turn_by_seq_or_id_and_the_owner_lists_the_ratings()
    {
        using var client = Client(fixture.Factory, "rater");
        var answer = await AskAsync(client, new { question = "What did the Munchkins wear on their heads?", method = "rag" });
        var url = $"/api/conversations/{answer.ConversationId}/turns";

        var up = await RateAsync(client, $"{url}/1/feedback", new FeedbackRequest("up", "  Clear answer.  "));
        (up.TurnId, up.Seq, up.Rating, up.Reason, up.Created, up.TraceId).ShouldBe((answer.TurnId, 1, "up", "Clear answer.", true, answer.TraceId));

        // A second rating of the same turn (by its id) replaces the first.
        var down = await RateAsync(client, $"{url}/{answer.TurnId}/feedback", new FeedbackRequest("DOWN", "It does not cite the hats."));
        (down.Rating, down.Created).ShouldBe(("down", false));

        var conversation = await client.GetFromJsonAsync<ConversationResponse>($"/api/conversations/{answer.ConversationId}", Json, Ct);
        conversation!.Turns.Single().Feedback.ShouldBe(new TurnFeedback("down", "It does not cite the hats.", down.UpdatedAt));

        using var admin = await fixture.Factory.CreateAdminClientAsync();
        var list = await admin.GetFromJsonAsync<List<FeedbackListItem>>("/api/admin/feedback?rating=down", Json, Ct);
        var item = list!.Single(f => f.TurnId == answer.TurnId);
        (item.ClientId, item.Question, item.Method, item.TraceId, item.Reason).ShouldBe(
            ("rater", "What did the Munchkins wear on their heads?", "rag", answer.TraceId, "It does not cite the hats."));
        item.PaidUsd.ShouldBe(answer.Paid!.Usd);
        (await admin.GetFromJsonAsync<List<FeedbackListItem>>("/api/admin/feedback?rating=up", Json, Ct))!.ShouldNotContain(f => f.TurnId == answer.TurnId);

        // Errors: a bad rating or reason (400), an unknown turn or conversation (404), a bad list query (400).
        await ExpectAsync(client, $"{url}/1/feedback", new FeedbackRequest("meh"), HttpStatusCode.BadRequest, FeedbackModule.Codes.InvalidRating);
        await ExpectAsync(client, $"{url}/1/feedback", new FeedbackRequest("up", new string('x', 1001)), HttpStatusCode.BadRequest, FeedbackModule.Codes.ReasonTooLong);
        await ExpectAsync(client, $"{url}/2/feedback", new FeedbackRequest("up"), HttpStatusCode.NotFound, FeedbackModule.Codes.TurnNotFound);
        await ExpectAsync(client, $"{url}/{Guid.NewGuid()}/feedback", new FeedbackRequest("up"), HttpStatusCode.NotFound, FeedbackModule.Codes.TurnNotFound);
        // I18: an unknown conversation, like another owner's, is conversationNotFound.
        await ExpectAsync(client, $"/api/conversations/{Guid.NewGuid()}/turns/1/feedback", new FeedbackRequest("up"), HttpStatusCode.NotFound, FeedbackModule.Codes.ConversationNotFound);
        await ExpectAsync(client, "/api/conversations/not-a-guid/turns/1/feedback", new FeedbackRequest("up"), HttpStatusCode.NotFound, FeedbackModule.Codes.ConversationNotFound);
        using var badLimit = await admin.GetAsync("/api/admin/feedback?limit=0", Ct);
        (await ProblemAsync(badLimit)).GetProperty("code").GetString().ShouldBe(FeedbackModule.Codes.LimitOutOfRange);
        using var badDays = await admin.GetAsync("/api/admin/usage?days=0", Ct);
        badDays.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await ProblemAsync(badDays)).GetProperty("code").GetString().ShouldBe(UsageModule.DaysOutOfRange);
    }

    [Fact]
    public void The_client_id_header_is_optional_and_checked()
    {
        var resolver = new HeaderClientIdResolver();

        resolver.Resolve(Request()).ShouldBe(new ClientIdentity("anonymous", null));
        resolver.Resolve(Request("  ")).ShouldBe(new ClientIdentity("anonymous", null));
        resolver.Resolve(Request(" reader.1@example_x-y ")).ShouldBe(new ClientIdentity("reader.1@example_x-y", null));
        resolver.Resolve(Request(new string('a', 64))).ClientId.ShouldBe(new string('a', 64));
        resolver.Resolve(Request(new string('a', 65))).Error.ShouldNotBeNull();
        resolver.Resolve(Request("user:1")).Error.ShouldNotBeNull();
        resolver.Resolve(Request("a", "b")).Error.ShouldNotBeNull();

        static DefaultHttpContext Request(params string[] values)
        {
            var context = new DefaultHttpContext();
            if (values.Length > 0)
            {
                context.Request.Headers[HeaderClientIdResolver.HeaderName] = values;
            }

            return context;
        }
    }

    [Fact]
    public void A_negative_budget_stops_the_service_at_startup()
    {
        using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Budgets:ClientDailyUsd"] = "-1" });

        Should.Throw<OptionsValidationException>(() => factory.CreateClient()).Message.ShouldContain("Budgets:ClientDailyUsd must be 0 (no limit) or more");
    }

    private static HttpClient Client(DocSearchApiFactory factory, string clientId)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(HeaderClientIdResolver.HeaderName, clientId);
        return client;
    }

    private static async Task<AskResponse> AskAsync(HttpClient client, object body)
    {
        using var response = await client.PostAsJsonAsync("/api/ask", body, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<AskResponse>(Json, Ct))!;
    }

    private static async Task<FeedbackResponse> RateAsync(HttpClient client, string url, FeedbackRequest request)
    {
        using var response = await client.PostAsJsonAsync(url, request, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<FeedbackResponse>(Json, Ct))!;
    }

    private static async Task ExpectAsync(HttpClient client, string url, FeedbackRequest request, HttpStatusCode status, string code)
    {
        using var response = await client.PostAsJsonAsync(url, request, Ct);
        response.StatusCode.ShouldBe(status, url);
        (await ProblemAsync(response)).GetProperty("code").GetString().ShouldBe(code, url);
    }

    private static async Task<JsonElement> ProblemAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>(Json, Ct)).Clone();
}
