namespace DocSearch.Infrastructure.Persistence;

/// <summary>
/// A user's rating of an answered turn (I19, spec 13 §4): thumbs up or down with an optional reason. One per turn: a
/// new rating replaces the old one. Deleting the conversation deletes it (cascade through the turn).
/// </summary>
public sealed class FeedbackRecord
{
    public Guid Id { get; set; }

    public Guid TurnId { get; set; }

    /// <summary><c>up</c> or <c>down</c>.</summary>
    public required string Rating { get; set; }

    /// <summary>The user's words, at most 1000 characters; null: none.</summary>
    public string? Reason { get; set; }

    /// <summary>Who rated: the client id of the request (the signed-in user from I18).</summary>
    public required string ClientId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The time of the last change of the rating.</summary>
    public DateTimeOffset UpdatedAt { get; set; }
}
