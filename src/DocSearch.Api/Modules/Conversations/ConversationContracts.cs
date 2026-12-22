using DocSearch.Api.Modules.Answers;

namespace DocSearch.Api.Modules.Conversations;

// The JSON of the conversation endpoints (spec 09 §4 "Conversations", I15), camelCase.

/// <summary>A conversation in the list: its id, title (the first question, at most 80 characters), turns and the time of the last turn.</summary>
public sealed record ConversationListItem(string Id, string Title, int Turns, DateTimeOffset UpdatedAt);

/// <summary>The stored answer of a turn: whether it answers, and its text with the citation brackets.</summary>
public sealed record TurnAnswer(bool Answerable, string Text);

/// <summary>The stored cost of a turn: the answer-model calls and the rewrite, priced with <c>AI:Pricing</c> (null: no price).</summary>
public sealed record TurnUsage(long InputTokens, long OutputTokens, decimal? CostUsd);

/// <summary>The rating of a turn (I19): <c>up</c> or <c>down</c>, the reason, when it was given.</summary>
public sealed record TurnFeedback(string Rating, string? Reason, DateTimeOffset UpdatedAt);

/// <summary>
/// A turn: the question as asked, the standalone question that was answered instead (null when it was not rewritten),
/// its language and method, the answer, the valid citations resolved as in the ask response (a cited paragraph the
/// database no longer has is left out), the usage and the time it was stored. I19: <c>paid</c> what the request paid to
/// the providers, <c>traceId</c> its trace, <c>feedback</c> the user's rating (null: none).
/// </summary>
public sealed record ConversationTurnItem(
    string Id,
    int Seq,
    string Question,
    string? StandaloneQuestion,
    string Language,
    string Method,
    TurnAnswer Answer,
    IReadOnlyList<AskCitation> Citations,
    TurnUsage Usage,
    DateTimeOffset CreatedAt,
    AskPaid? Paid = null,
    string? TraceId = null,
    TurnFeedback? Feedback = null);

/// <summary>A conversation with its turns in order.</summary>
public sealed record ConversationResponse(string Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, IReadOnlyList<ConversationTurnItem> Turns);
