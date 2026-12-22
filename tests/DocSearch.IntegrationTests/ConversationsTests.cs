using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using DocSearch.AI.Prompts;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Conversations;
using DocSearch.Infrastructure.Conversations;
using DocSearch.IntegrationTests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace DocSearch.IntegrationTests;

/// <summary>
/// Conversations (spec 09 §4 "Conversations", I15): every ask is a stored turn; a follow-up is rewritten into a
/// standalone question with the last turns (<c>query-condense</c>) and that question is answered; the list, read and
/// delete endpoints; unknown ids; a failed rewrite answers the follow-up as asked; a failed answer stores nothing.
/// Scripted models over the imported books (<see cref="AnswersApiFixture"/>), no network.
/// </summary>
public sealed class ConversationsTests(AnswersApiFixture fixture) : IClassFixture<AnswersApiFixture>
{
    private const string ReadOz = """{"id":"oz/en/c01/p001","n":1}""";
    private const string Valid = "oz/en/c01/p001";

    private static readonly JsonSerializerOptions Json = JsonSerializerOptions.Web;

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task A_follow_up_is_rewritten_with_the_history_answered_and_stored_as_the_second_turn()
    {
        const string first = "Whom did Dorothy find rusted in the forest?";
        const string followUp = "Why did his axe cut him?";
        const string standalone = "Why did the Tin Woodman's axe cut off parts of his body?";
        ScriptAgent(first, $"She found the Tin Woodman [{Valid}].");
        fixture.ScriptRewrite(followUp, AnswersApiFixture.Standalone(standalone));
        ScriptAgent(standalone, $"The Witch enchanted it [{Valid}].");

        var one = await AskAsync(new { question = first });
        var two = await AskAsync(new { question = followUp, conversationId = one.ConversationId });

        // The first turn starts the conversation without a rewrite.
        one.StandaloneQuestion.ShouldBeNull();
        one.Timings.Select(t => t.Stage).ShouldBe(["model", "tools"]);

        // The rewrite got the earlier turn (the answer without its citation brackets) and the follow-up with its language.
        var rewrite = ChatRequests().Last(r => AnswersApiFixture.IsRewrite(r) && AnswersApiFixture.FollowUpOf(r) == followUp);
        AnswersApiFixture.UserContent(rewrite).ShouldBe(
            $"<history>\n<turn>\n<question>{first}</question>\n<answer>She found the Tin Woodman.</answer>\n</turn>\n</history>\n\n"
            + $"<follow-up language=\"English\">{followUp}</follow-up>");
        rewrite["messages"]![0]!["content"]!.GetValue<string>().ShouldBe(new PromptLibrary().Get("query-condense").Render(new Dictionary<string, string>()));
        rewrite["temperature"]!.GetValue<double>().ShouldBe(0);

        // The standalone question is what the agent answered; the response keeps the question as asked.
        ChatRequests().ShouldContain(r => AnswersApiFixture.QuestionOf(r) == standalone);
        ChatRequests().ShouldNotContain(r => AnswersApiFixture.QuestionOf(r) == followUp);
        two.Question.ShouldBe(followUp);
        two.StandaloneQuestion.ShouldBe(standalone);
        two.ConversationId.ShouldBe(one.ConversationId);
        two.TurnId.ShouldNotBe(one.TurnId);
        two.Answer.Text.ShouldBe($"The Witch enchanted it [{Valid}].");
        two.Citations.ShouldHaveSingleItem().Id.ShouldBe(Valid);

        // Usage: two agent calls and the rewrite call (40 + 10 tokens each in the fake), priced as deepseek-flash.
        two.Usage.ShouldBe(new AskUsage(3, 120, 30, 0, Math.Round((80 * 0.036m + 20 * 0.5m) / 1_000_000m, 6) + Math.Round((40 * 0.036m + 10 * 0.5m) / 1_000_000m, 6)));
        two.Timings.Select(t => t.Stage).ShouldBe(["rewrite", "model", "tools"]);
        two.Problems.ShouldBeNull();

        // Both turns are stored, the citations resolved from the database as the ask response resolved them.
        var conversation = await GetAsync(one.ConversationId);
        conversation.Id.ShouldBe(one.ConversationId);
        conversation.Title.ShouldBe(first);
        conversation.UpdatedAt.ShouldBeGreaterThanOrEqualTo(conversation.CreatedAt);
        conversation.Turns.Select(t => (t.Id, t.Seq, t.Question, t.StandaloneQuestion)).ShouldBe(
            [(one.TurnId, 1, first, null), (two.TurnId, 2, followUp, standalone)]);
        var stored = conversation.Turns[1];
        (stored.Language, stored.Method).ShouldBe(("en", "agent"));
        stored.Answer.ShouldBe(new TurnAnswer(true, two.Answer.Text));
        stored.Citations.ShouldBe(two.Citations);
        stored.Usage.ShouldBe(new TurnUsage(two.Usage.InputTokens, two.Usage.OutputTokens, two.Usage.CostUsd));

        var list = await ListAsync();
        list.ShouldContain(c => c.Id == one.ConversationId && c.Turns == 2 && c.Title == first && c.UpdatedAt == conversation.UpdatedAt);
    }

    [Fact]
    public async Task A_streamed_follow_up_sends_the_rewrite_event_after_started()
    {
        const string first = "Who met Dorothy when her house fell?";
        const string followUp = "What did they give her?";
        const string standalone = "What did the Witch of the North and the Munchkins give Dorothy?";
        ScriptAgent(first, $"The Munchkins and the Witch of the North [{Valid}].");
        fixture.ScriptRewrite(followUp, AnswersApiFixture.Standalone(standalone));
        ScriptAgent(standalone, $"A kiss and the silver shoes [{Valid}].");
        var one = await AskAsync(new { question = first });

        var events = await StreamAsync(new { question = followUp, conversationId = one.ConversationId });

        events.Select(e => e.Name).ShouldBe(["started", "rewrite", "model", "read", "model", "answer", "citations", "usage", "done"]);
        var started = events[0].Data.Deserialize<AskStartedEvent>(Json)!;
        (started.Question, started.ConversationId).ShouldBe((followUp, one.ConversationId));
        events[1].Data.Deserialize<AskRewriteEvent>(Json).ShouldBe(new AskRewriteEvent(standalone));
        events[7].Data.Deserialize<AskUsageEvent>(Json)!.Timings.Select(t => t.Stage).ShouldBe(["rewrite", "model", "tools"]);

        var turn = (await GetAsync(one.ConversationId)).Turns.Single(t => t.Seq == 2);
        turn.Id.ShouldBe(started.TurnId);
        turn.StandaloneQuestion.ShouldBe(standalone);
    }

    [Fact]
    public async Task The_rewrite_reads_only_the_last_history_turns_and_a_kept_question_is_not_a_rewrite()
    {
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["Answers:HistoryTurns"] = "1" });
        const string first = "Who is Toto in the story of Dorothy?";
        const string second = "Where did Toto and Dorothy live?";
        const string third = "How old is Uncle Henry in the story of Dorothy?";

        var one = await AskAsync(new { question = first }, factory);
        await AskAsync(new { question = second, conversationId = one.ConversationId }, factory);
        var three = await AskAsync(new { question = third, conversationId = one.ConversationId }, factory);

        var rewrite = AnswersApiFixture.UserContent(ChatRequests().Last(r => AnswersApiFixture.IsRewrite(r) && AnswersApiFixture.FollowUpOf(r) == third));
        rewrite.ShouldContain($"<question>{second}</question>");
        rewrite.ShouldNotContain(first);

        // The fake keeps the question: nothing is rewritten, and the question is answered as asked.
        three.StandaloneQuestion.ShouldBeNull();
        three.Problems.ShouldBeNull();
        ChatRequests().ShouldContain(r => AnswersApiFixture.QuestionOf(r) == third);
        var conversation = await GetAsync(one.ConversationId, factory);
        conversation.Turns.Select(t => t.Seq).ShouldBe([1, 2, 3]);
        conversation.Turns.ShouldAllBe(t => t.StandaloneQuestion == null);
    }

    [Fact]
    public async Task A_follow_up_that_rewrites_to_an_answered_question_is_a_cache_hit()
    {
        const string asked = "What did the Scarecrow want from the Wizard of Oz?";
        const string followUp = "And what did the straw man want?";
        ScriptAgent(asked, $"Brains [{Valid}].");
        await AskAsync(new { question = asked });
        var other = await AskAsync(new { question = "Who is the Scarecrow?" });
        fixture.ScriptRewrite(followUp, AnswersApiFixture.Standalone(asked));
        var calls = fixture.Fake.Count("/chat/completions");

        var response = await AskAsync(new { question = followUp, conversationId = other.ConversationId });

        // Only the rewrite reached the model: the agent's calls for the standalone question came from the cache.
        fixture.Fake.Count("/chat/completions").ShouldBe(calls + 1);
        response.StandaloneQuestion.ShouldBe(asked);
        response.Answer.Text.ShouldBe($"Brains [{Valid}].");
    }

    [Fact]
    public async Task An_invalid_rewrite_answers_the_follow_up_as_asked_with_a_problem()
    {
        const string followUp = "And why was she sad?";
        var one = await AskAsync(new { question = "Who was Dorothy's aunt?" });
        fixture.ScriptRewrite(followUp, "not json", """{"question":" "}""");

        var response = await AskAsync(new { question = followUp, conversationId = one.ConversationId });

        response.StandaloneQuestion.ShouldBeNull();
        response.Problems.ShouldNotBeNull().ShouldHaveSingleItem().ShouldStartWith("rewrite: \"question\" is empty");
        response.Usage.ModelCalls.ShouldBe(3);
        ChatRequests().ShouldContain(r => AnswersApiFixture.QuestionOf(r) == followUp);
        (await GetAsync(one.ConversationId)).Turns[^1].StandaloneQuestion.ShouldBeNull();
    }

    [Fact]
    public async Task A_rewrite_model_that_cannot_be_reached_answers_the_follow_up_as_asked()
    {
        await using var factory = fixture.CreateFactory(new Dictionary<string, string?> { ["AI:Providers:openrouter:RetryDelayMs"] = "1" });
        const string followUp = "And what was his name?";
        var one = await AskAsync(new { question = "Who was Dorothy's uncle?" }, factory);
        fixture.FailRewrite = true;
        try
        {
            var events = await StreamAsync(new { question = followUp, conversationId = one.ConversationId }, factory);

            events.Select(e => e.Name).ShouldBe(["started", "rewrite", "model", "answer", "citations", "usage", "done"]);
            events[1].Data.Deserialize<AskRewriteEvent>(Json).ShouldBe(new AskRewriteEvent(null));
            var usage = events[5].Data.Deserialize<AskUsageEvent>(Json)!;
            usage.Problems.ShouldNotBeNull().ShouldHaveSingleItem().ShouldStartWith("rewrite: unavailable (");
            usage.ModelCalls.ShouldBe(1);
            ChatRequests().ShouldContain(r => AnswersApiFixture.QuestionOf(r) == followUp);
        }
        finally
        {
            fixture.FailRewrite = false;
        }
    }

    [Fact]
    public async Task Unknown_conversations_are_404_for_ask_get_and_delete()
    {
        using var client = fixture.Factory.CreateClient();
        var unknown = Guid.CreateVersion7().ToString();
        var requests = fixture.Fake.Requests.Count;

        foreach (var id in new[] { unknown, "not-a-guid" })
        {
            await ShouldBeNotFoundAsync(await client.PostAsJsonAsync("/api/ask", new { question = "Who is Toto?", conversationId = id }, Ct));
            using var stream = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(new { question = "Who is Toto?", conversationId = id }) };
            stream.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
            await ShouldBeNotFoundAsync(await client.SendAsync(stream, Ct));
            await ShouldBeNotFoundAsync(await client.GetAsync($"/api/conversations/{id}", Ct));
            await ShouldBeNotFoundAsync(await client.DeleteAsync($"/api/conversations/{id}", Ct));
        }

        fixture.Fake.Requests.Count.ShouldBe(requests);
    }

    [Fact]
    public async Task Delete_removes_the_conversation_and_its_turns()
    {
        var one = await AskAsync(new { question = "What colour were the Munchkins' clothes?" });
        await AskAsync(new { question = "And their houses?", conversationId = one.ConversationId });
        using var client = fixture.Factory.CreateClient();

        var deleted = await client.DeleteAsync($"/api/conversations/{one.ConversationId}", Ct);

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await ShouldBeNotFoundAsync(await client.GetAsync($"/api/conversations/{one.ConversationId}", Ct));
        await ShouldBeNotFoundAsync(await client.PostAsJsonAsync("/api/ask", new { question = "And the roofs?", conversationId = one.ConversationId }, Ct));
        (await ListAsync()).ShouldNotContain(c => c.Id == one.ConversationId);
    }

    [Fact]
    public async Task A_failed_answer_stores_no_turn_and_no_new_conversation()
    {
        fixture.FailChat = true;
        List<(string Name, JsonNode Data)> events;
        try
        {
            events = await StreamAsync(new { question = "Why did the Lion have no courage?" });
        }
        finally
        {
            fixture.FailChat = false;
        }

        events.Select(e => e.Name).ShouldBe(["started", "error"]);
        var started = events[0].Data.Deserialize<AskStartedEvent>(Json)!;
        using var client = fixture.Factory.CreateClient();
        await ShouldBeNotFoundAsync(await client.GetAsync($"/api/conversations/{started.ConversationId}", Ct));
    }

    [Fact]
    public async Task A_long_first_question_is_cut_to_an_80_character_title()
    {
        var question = "Why " + string.Join(' ', Enumerable.Repeat("did the Cowardly Lion", 8)) + " want courage?";

        var response = await AskAsync(new { question });

        var title = (await GetAsync(response.ConversationId)).Title;
        title.Length.ShouldBe(ConversationStore.MaxTitleLength);
        title.ShouldEndWith("…");
        question.ShouldStartWith(title[..^1]);
        ConversationStore.Title("  Who   is\nToto? ").ShouldBe("Who is Toto?");

        // A cut never splits a surrogate pair: a lone surrogate is not valid UTF-8 and the save would fail.
        ConversationStore.Title(new string('a', 78) + "\U0001F981 roars").ShouldBe(new string('a', 78) + "…");
    }

    [Fact]
    public async Task Concurrent_turns_of_a_conversation_get_the_next_seq_and_a_deleted_conversation_stores_none()
    {
        var services = fixture.Factory.Services;
        var conversationId = Guid.CreateVersion7();
        (await SaveAsync(Turn(conversationId, newConversation: true, "Who is the Tin Woodman?"))).ShouldBeTrue();

        // Three follow-ups finish at the same time: each reads the same last seq, the unique index refuses all but one,
        // and the others count again (spec 09 §4: a unique violation is retried).
        var saved = await Task.WhenAll(Enumerable.Range(1, 3).Select(i => SaveAsync(Turn(conversationId, newConversation: false, $"Follow-up {i}?"))));

        saved.ShouldAllBe(s => s);
        var conversation = await GetAsync(conversationId.ToString());
        conversation.Turns.Select(t => t.Seq).ShouldBe([1, 2, 3, 4]);
        conversation.Turns.Skip(1).Select(t => t.Question).ShouldBe(["Follow-up 1?", "Follow-up 2?", "Follow-up 3?"], ignoreOrder: true);

        // A conversation deleted while a follow-up was answered stays deleted: the turn is not stored.
        using (var scope = services.CreateScope())
        {
            (await scope.ServiceProvider.GetRequiredService<ConversationStore>().DeleteAsync(fixture.Factory.Visitor, conversationId, Ct)).ShouldBeTrue();
        }

        (await SaveAsync(Turn(conversationId, newConversation: false, "Follow-up 4?"))).ShouldBeFalse();
        using var client = fixture.Factory.CreateClient();
        await ShouldBeNotFoundAsync(await client.GetAsync($"/api/conversations/{conversationId}", Ct));

        async Task<bool> SaveAsync(NewTurn turn)
        {
            using var scope = services.CreateScope();
            return await scope.ServiceProvider.GetRequiredService<ConversationStore>().SaveTurnAsync(turn, Ct);
        }

        // The turns of the factory's anonymous visitor, so its clients read them (I18: conversations per owner).
        NewTurn Turn(Guid conversationId, bool newConversation, string question) =>
            new(conversationId, newConversation, Guid.CreateVersion7(), question, null, "en", "agent", "An answer.", true, [], 40, 10, null, OwnerId: fixture.Factory.Visitor);
    }

    /// <summary>The agent reads the first paragraphs of Oz, then answers with <paramref name="answer"/> citing them.</summary>
    private void ScriptAgent(string question, string answer) =>
        fixture.Script(question, FakeOpenAIProvider.ToolCalls(("read", ReadOz)), AnswersApiFixture.Answer(answer, "en", Valid));

    private List<JsonNode> ChatRequests() =>
        [.. fixture.Fake.Requests.Where(r => r.Path.EndsWith("/chat/completions", StringComparison.Ordinal)).Select(r => JsonNode.Parse(r.Body)!)];

    private async Task<AskResponse> AskAsync(object body, DocSearchApiFactory? factory = null)
    {
        using var client = (factory ?? fixture.Factory).CreateClient();
        var response = await client.PostAsJsonAsync("/api/ask", body, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<AskResponse>(Json, Ct)).ShouldNotBeNull();
    }

    private async Task<ConversationResponse> GetAsync(string id, DocSearchApiFactory? factory = null)
    {
        using var client = (factory ?? fixture.Factory).CreateClient();
        var response = await client.GetAsync($"/api/conversations/{id}", Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<ConversationResponse>(Json, Ct)).ShouldNotBeNull();
    }

    private async Task<List<ConversationListItem>> ListAsync()
    {
        using var client = fixture.Factory.CreateClient();
        return (await client.GetFromJsonAsync<List<ConversationListItem>>("/api/conversations", Json, Ct)).ShouldNotBeNull();
    }

    private async Task<List<(string Name, JsonNode Data)>> StreamAsync(object body, DocSearchApiFactory? factory = null)
    {
        using var client = (factory ?? fixture.Factory).CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ask") { Content = JsonContent.Create(body) };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/event-stream"));
        var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.OK, await response.Content.ReadAsStringAsync(Ct));
        var events = new List<(string, JsonNode)>();
        foreach (var block in (await response.Content.ReadAsStringAsync(Ct)).Split("\n\n", StringSplitOptions.RemoveEmptyEntries))
        {
            var lines = block.Split('\n');
            events.Add((lines[0]["event: ".Length..], JsonNode.Parse(lines[1]["data: ".Length..])!));
        }

        return events;
    }

    private static async Task ShouldBeNotFoundAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.StatusCode.ShouldBe(HttpStatusCode.NotFound, body);
        JsonNode.Parse(body)!["code"]!.GetValue<string>().ShouldBe(AnswersModule.Codes.ConversationNotFound);
    }
}
