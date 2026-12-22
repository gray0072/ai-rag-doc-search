namespace DocSearch.Infrastructure.Persistence;

/// <summary>
/// What one answered turn paid (I19, spec 13 §4), kept apart from the turn: the daily budgets sum these rows. Deleting a
/// conversation deletes its turns but not their spend, so a client cannot reset a budget by deleting conversations.
/// Only turns that paid something have a row.
/// </summary>
public sealed class SpendRecord
{
    public Guid Id { get; set; }

    /// <summary>The turn that paid; no foreign key: the row outlives the turn.</summary>
    public Guid TurnId { get; set; }

    /// <summary>Who asked: the client id of the request (<c>user:&lt;id&gt;</c>, the header, or <c>anonymous</c>).</summary>
    public required string ClientId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>USD of the provider calls of the request (<c>turns.paid_usd</c>).</summary>
    public decimal PaidUsd { get; set; }
}
