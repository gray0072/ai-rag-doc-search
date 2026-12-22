using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Answers;
using DocSearch.Api.Modules.Auth;
using DocSearch.Infrastructure.Conversations;
using DocSearch.Infrastructure.Telemetry;
using DocSearch.Infrastructure.Usage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocSearch.Api.Modules.Feedback;

/// <summary>A rating of an answer: <c>up</c> or <c>down</c>, and an optional reason (at most 1000 characters).</summary>
public sealed record FeedbackRequest(string? Rating, string? Reason = null);

/// <summary>
/// The stored rating: the turn it rates (id and seq), the rating and reason, whether this request created it (false: it
/// replaced an earlier rating), the trace id of the rated answer, and when it was stored.
/// </summary>
public sealed record FeedbackResponse(
    string ConversationId, string TurnId, int Seq, string Rating, string? Reason, bool Created, string? TraceId, DateTimeOffset UpdatedAt);

/// <summary>A rating in the owner's list, with the turn it rates: the question, the answer, what it paid and its trace.</summary>
public sealed record FeedbackListItem(
    string ConversationId,
    string TurnId,
    int Seq,
    string Rating,
    string? Reason,
    string ClientId,
    string Question,
    string? StandaloneQuestion,
    string Method,
    bool Answerable,
    string Answer,
    decimal? CostUsd,
    decimal PaidUsd,
    string? TraceId,
    DateTimeOffset UpdatedAt);

/// <summary>
/// Feedback module (I19, spec 13 §4): <c>POST /api/conversations/{id}/turns/{turn}/feedback</c> rates an answered turn
/// (thumbs up or down with an optional reason; one rating per turn, a new one replaces it), and
/// <c>GET /api/admin/feedback</c> lists the ratings with their turns for the operator (admin role, I18). I18: only the
/// owner of a conversation rates its turns. A rating is counted in the metric <c>docsearch.feedback</c>, and the
/// response names the trace of the rated answer, so a thumbs-down leads to its trace (runbook).
/// </summary>
public static class FeedbackModule
{
    /// <summary>The <c>code</c> of each Problem Details response of the feedback.</summary>
    public static class Codes
    {
        public const string InvalidRating = "invalidRating";
        public const string ReasonTooLong = "reasonTooLong";
        public const string InvalidClientId = AnswersModule.Codes.InvalidClientId;
        public const string ConversationNotFound = AnswersModule.Codes.ConversationNotFound;
        public const string TurnNotFound = "turnNotFound";
        public const string LimitOutOfRange = "limitOutOfRange";
    }

    public static IServiceCollection AddFeedbackModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.TryAddSingleton<IClientIdResolver, HeaderClientIdResolver>();
        return services.AddUsage(configuration);
    }

    public static IEndpointRouteBuilder MapFeedbackEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapPost("/api/conversations/{id}/turns/{turn}/feedback", RateAsync)
            .WithName("RateTurn")
            .WithTags("Conversations")
            .WithSummary("Rate an answer: thumbs up or down with an optional reason")
            .WithDescription(
                "turn is the turn's seq (1, 2, ...) or its id (turnId of the ask response). One rating per turn: a new rating replaces "
                + "the old one. The optional X-Client-Id header names who rated. 400: invalidRating, reasonTooLong, invalidClientId; "
                + "404: conversationNotFound, turnNotFound.")
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        // I18: behind the admin role (ADR-0015).
        app.MapAdminGroup().MapGet("/feedback", ListAsync)
            .WithName("ListFeedback")
            .WithSummary("The latest ratings with their answers")
            .WithDescription(
                "rating: up or down (default both); limit 1-200 (default 50). Each item has the question, the answer, what it paid "
                + "and its trace id. 400: invalidRating, limitOutOfRange.")
            .ProducesValidationProblem();

        return app;
    }

    private static async Task<Results<Ok<FeedbackResponse>, ValidationProblem, ProblemHttpResult>> RateAsync(
        string id, string turn, FeedbackRequest request, HttpContext http, IClientIdResolver clientIds, FeedbackStore feedback, ServiceMetrics metrics,
        Visitor visitor, ConversationStore conversations, CancellationToken cancellationToken)
    {
        var rating = request.Rating?.Trim().ToLowerInvariant();
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim();
        var client = clientIds.Resolve(http);
        if (rating is null || !Ratings.All.Contains(rating))
        {
            return Invalid("rating", $"The rating must be one of: {string.Join(", ", Ratings.All)}.", Codes.InvalidRating);
        }

        if (reason is { Length: > FeedbackStore.MaxReasonLength })
        {
            return Invalid("reason", $"The reason has {reason.Length} characters; at most {FeedbackStore.MaxReasonLength} are allowed.", Codes.ReasonTooLong);
        }

        if (client.Error is { } clientError)
        {
            return Invalid(HeaderClientIdResolver.HeaderName, clientError, Codes.InvalidClientId);
        }

        // I18: only the owner of the conversation rates its turns; another owner's conversation is "not found".
        if (!Guid.TryParse(id, out var conversationId)
            || visitor.ExistingOwnerId is not { } owner
            || !await conversations.ExistsAsync(owner, conversationId, cancellationToken))
        {
            return AnswersModule.ConversationNotFound(id);
        }

        if (TurnRef.Parse(turn) is not { } turnRef
            || await feedback.RateAsync(conversationId, turnRef, rating, reason, client.ClientId!, cancellationToken) is not { } saved)
        {
            return TypedResults.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "The turn was not found.",
                detail: $"Conversation '{id}' has no turn '{turn}' (a seq 1, 2, ... or a turn id).",
                extensions: new Dictionary<string, object?> { ["code"] = Codes.TurnNotFound });
        }

        metrics.Feedback(rating);
        return TypedResults.Ok(new FeedbackResponse(
            conversationId.ToString(), saved.TurnId.ToString(), saved.Seq, saved.Rating, saved.Reason, saved.Created, saved.TraceId, saved.UpdatedAt));
    }

    private static async Task<Results<Ok<List<FeedbackListItem>>, ValidationProblem>> ListAsync(
        FeedbackStore feedback, string? rating = null, int limit = 50, CancellationToken cancellationToken = default)
    {
        var normalized = rating?.Trim().ToLowerInvariant();
        if (normalized is not null && !Ratings.All.Contains(normalized))
        {
            return Invalid("rating", $"The rating must be one of: {string.Join(", ", Ratings.All)}.", Codes.InvalidRating);
        }

        if (limit is < 1 or > FeedbackStore.MaxList)
        {
            return Invalid("limit", $"limit must be 1-{FeedbackStore.MaxList}; it is {limit}.", Codes.LimitOutOfRange);
        }

        var items = await feedback.ListAsync(normalized, limit, cancellationToken);
        return TypedResults.Ok(items.Select(f => new FeedbackListItem(
            f.ConversationId.ToString(), f.TurnId.ToString(), f.Seq, f.Rating, f.Reason, f.ClientId, f.Question, f.StandaloneQuestion, f.Method, f.Answerable, f.Answer,
            f.CostUsd, f.PaidUsd, f.TraceId, f.UpdatedAt)).ToList());
    }

    private static ValidationProblem Invalid(string field, string message, string code) =>
        TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [field] = [message] },
            title: "The request is invalid.",
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
