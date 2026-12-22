using DocSearch.Api.Modules.Answers;
using DocSearch.Infrastructure.Conversations;
using DocSearch.Infrastructure.Reading;
using Microsoft.AspNetCore.Http.HttpResults;

namespace DocSearch.Api.Modules.Conversations;

/// <summary>
/// Conversations module (spec 09 §4 "Conversations", I15): the stored conversations of <c>POST /api/ask</c>.
/// <c>GET /api/conversations</c> lists the latest 50, <c>GET /api/conversations/{id}</c> returns one with its turns
/// (citations resolved from the database as the ask response resolves them), <c>DELETE /api/conversations/{id}</c>
/// deletes one with its turns. An id that is not a stored conversation is 404 <c>conversationNotFound</c>. No owner yet:
/// anyone who can call the API sees every conversation (I18 adds users).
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
            .WithSummary("The latest conversations")
            .WithDescription($"The {ConversationStore.ListLimit} most recently updated conversations: id, title (the first question), number of turns, time of the last turn.");
        group.MapGet("/{id}", GetAsync)
            .WithName("GetConversation")
            .WithSummary("A conversation with its turns")
            .WithDescription(
                "Every turn with the question as asked, the standalone question answered instead of a follow-up, the answer, "
                + "the citations resolved to their paragraphs, the usage, what the request paid, its trace id and the user's rating. "
                + "404: conversationNotFound.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id}", DeleteAsync)
            .WithName("DeleteConversation")
            .WithSummary("Delete a conversation and its turns")
            .WithDescription("204 when deleted; 404: conversationNotFound.")
            .ProducesProblem(StatusCodes.Status404NotFound);
        return app;
    }

    private static async Task<Ok<List<ConversationListItem>>> ListAsync(ConversationStore conversations, CancellationToken cancellationToken)
    {
        var list = await conversations.ListAsync(cancellationToken);
        return TypedResults.Ok(list.Select(c => new ConversationListItem(c.Id.ToString(), c.Title, c.Turns, c.UpdatedAt)).ToList());
    }

    private static async Task<Results<Ok<ConversationResponse>, ProblemHttpResult>> GetAsync(
        string id, ConversationStore conversations, ParagraphReader paragraphs, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(id, out var conversationId) || await conversations.GetAsync(conversationId, cancellationToken) is not { } conversation)
        {
            return AnswersModule.ConversationNotFound(id);
        }

        var resolved = await paragraphs.ResolveAsync(conversation.Turns.SelectMany(t => t.Citations), cancellationToken);
        return TypedResults.Ok(new ConversationResponse(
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
                t.Feedback is { } f ? new TurnFeedback(f.Rating, f.Reason, f.UpdatedAt) : null))]));
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(string id, ConversationStore conversations, CancellationToken cancellationToken) =>
        Guid.TryParse(id, out var conversationId) && await conversations.DeleteAsync(conversationId, cancellationToken)
            ? TypedResults.NoContent()
            : AnswersModule.ConversationNotFound(id);
}
