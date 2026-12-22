using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Auth;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Conversations;
using DocSearch.Infrastructure.Reading;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocSearch.Api.Modules.Conversations;

/// <summary>
/// Conversations module (spec 09 §4 "Conversations", I15): the stored conversations of <c>POST /api/ask</c>.
/// <c>GET /api/conversations</c> lists the latest 50, <c>GET /api/conversations/{id}</c> returns one with its turns
/// (citations resolved from the database as the ask response resolves them), <c>DELETE /api/conversations/{id}</c>
/// deletes one with its turns. An id that is not a stored conversation is 404 <c>conversationNotFound</c>.
/// <para>
/// I18 (spec 12 §5): only the owner's conversations (the signed-in user, or the anonymous <c>ds_anon</c> cookie);
/// another owner's conversation is 404, like one that does not exist. The citations are resolved with the reader's
/// access: a document the reader may no longer read drops out. Administrators read every conversation under
/// <c>/api/admin/conversations</c> (<c>lab eval live</c>).
/// </para>
/// </summary>
public static class ConversationsModule
{
    public static IServiceCollection AddConversationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        return services.AddConversations().AddReading();
    }

    public static IEndpointRouteBuilder MapConversationsEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var group = app.MapGroup("/api/conversations").WithTags("Conversations");
        group.MapGet("/", ListAsync)
            .WithName("ListConversations")
            .WithSummary("The latest conversations of the visitor")
            .WithDescription(
                $"The {ConversationStore.ListLimit} most recently updated conversations of the signed-in user (or of the anonymous "
                + "visitor's cookie): id, title (the first question), number of turns, time of the last turn.");
        group.MapGet("/{id}", GetAsync)
            .WithName("GetConversation")
            .WithSummary("A conversation of the visitor with its turns")
            .WithDescription(
                "Every turn with the question as asked, the standalone question answered instead of a follow-up, the answer, "
                + "the citations resolved to their paragraphs (those the visitor may read), the usage, what the request paid, its "
                + "trace id and the user's rating. 404: conversationNotFound (also another visitor's conversation).")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id}", DeleteAsync)
            .WithName("DeleteConversation")
            .WithSummary("Delete a conversation of the visitor and its turns")
            .WithDescription("204 when deleted; 404: conversationNotFound.")
            .ProducesProblem(StatusCodes.Status404NotFound);

        var admin = app.MapAdminGroup();
        admin.MapGet("/conversations", ListAllAsync)
            .WithName("ListAllConversations")
            .WithSummary("The latest conversations of every owner (admin)")
            .WithDescription($"The {ConversationStore.ListLimit} most recently updated conversations of all users and anonymous visitors (lab eval live).");
        admin.MapGet("/conversations/{id}", GetAnyAsync)
            .WithName("GetAnyConversation")
            .WithSummary("Any conversation with its turns (admin)")
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<Ok<List<ConversationListItem>>> ListAsync(ConversationStore conversations, Visitor visitor, CancellationToken cancellationToken)
    {
        // A visitor without an owner id (no cookie yet) has no conversations; none is issued here.
        if (visitor.ExistingOwnerId is not { } owner)
        {
            return TypedResults.Ok(new List<ConversationListItem>());
        }

        return TypedResults.Ok(Items(await conversations.ListAsync(owner, cancellationToken)));
    }

    private static async Task<Ok<List<ConversationListItem>>> ListAllAsync(ConversationStore conversations, CancellationToken cancellationToken) =>
        TypedResults.Ok(Items(await conversations.ListAsync(null, cancellationToken)));

    private static async Task<Results<Ok<ConversationResponse>, ProblemHttpResult>> GetAsync(
        string id, ConversationStore conversations, ParagraphReader paragraphs, Visitor visitor, CancellationToken cancellationToken)
    {
        if (visitor.ExistingOwnerId is not { } owner
            || !Guid.TryParse(id, out var conversationId)
            || await conversations.GetAsync(owner, conversationId, cancellationToken) is not { } conversation)
        {
            return AnswersModule.ConversationNotFound(id);
        }

        return TypedResults.Ok(await ToResponseAsync(conversation, paragraphs, visitor.Scope, cancellationToken));
    }

    private static async Task<Results<Ok<ConversationResponse>, ProblemHttpResult>> GetAnyAsync(
        string id, ConversationStore conversations, ParagraphReader paragraphs, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var conversationId) || await conversations.GetAsync(null, conversationId, cancellationToken) is not { } conversation)
        {
            return AnswersModule.ConversationNotFound(id);
        }

        return TypedResults.Ok(await ToResponseAsync(conversation, paragraphs, AccessScope.Everything, cancellationToken));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(string id, ConversationStore conversations, Visitor visitor, CancellationToken cancellationToken) =>
        visitor.ExistingOwnerId is { } owner && Guid.TryParse(id, out var conversationId) && await conversations.DeleteAsync(owner, conversationId, cancellationToken)
            ? TypedResults.NoContent()
            : AnswersModule.ConversationNotFound(id);

    private static List<ConversationListItem> Items(IReadOnlyList<ConversationSummary> list) =>
        [.. list.Select(c => new ConversationListItem(c.Id.ToString(), c.Title, c.Turns, c.UpdatedAt))];

    private static async Task<ConversationResponse> ToResponseAsync(
        StoredConversation conversation, ParagraphReader paragraphs, AccessScope scope, CancellationToken cancellationToken)
    {
        var resolved = await paragraphs.ResolveAsync(conversation.Turns.SelectMany(t => t.Citations), scope, cancellationToken);
        return new ConversationResponse(
            conversation.Id.ToString(),
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            [.. conversation.Turns.Select(t => new ConversationTurnItem(
                t.Id.ToString(),
                t.Seq,
                t.Question,
                t.StandaloneQuestion,
                t.Language,
                t.Method,
                new TurnAnswer(t.Answerable, t.Answer),
                [.. t.Citations.Where(resolved.ContainsKey).Select(c => resolved[c]).Select(c => new AskCitation(
                    c.Id, c.Book, c.Edition, c.BookTitle, new AskChapter(c.ChapterId, c.ChapterNumber, c.ChapterTitle), c.Start, c.End, c.Text))],
                new TurnUsage(t.InputTokens, t.OutputTokens, t.CostUsd),
                t.CreatedAt,
                new AskPaid(t.PaidUsd, t.ProviderCalls, t.CacheHits),
                t.TraceId,
                t.Feedback is { } f ? new TurnFeedback(f.Rating, f.Reason, f.UpdatedAt) : null))]);
    }
}
