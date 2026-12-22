using DocSearch.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DocSearch.Infrastructure.Usage;

/// <summary>The ratings a turn can get.</summary>
public static class Ratings
{
    public const string Up = "up";

    public const string Down = "down";

    public static readonly IReadOnlyList<string> All = [Up, Down];
}

/// <summary>A turn of a conversation, by its <c>seq</c> (1, 2, …) or by its id.</summary>
public readonly record struct TurnRef(int? Seq, Guid? Id)
{
    /// <summary>A number is a <c>seq</c>, a GUID a turn id; anything else: null.</summary>
    public static TurnRef? Parse(string text) =>
        int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var seq) && seq > 0
            ? new TurnRef(seq, null)
            : Guid.TryParse(text, out var id) ? new TurnRef(null, id) : null;
}

/// <summary>A stored rating: the turn it rates and whether this request created it (false: it replaced an earlier one).</summary>
public sealed record FeedbackSaved(Guid TurnId, int Seq, string Rating, string? Reason, bool Created, string? TraceId, DateTimeOffset UpdatedAt);

/// <summary>A rating in the owner's list, with the turn it rates: what was asked and answered, its cost and trace.</summary>
public sealed record FeedbackItem(
    Guid ConversationId,
    Guid TurnId,
    int Seq,
    string Question,
    string? StandaloneQuestion,
    string Method,
    string Answer,
    bool Answerable,
    string Rating,
    string? Reason,
    string ClientId,
    decimal? CostUsd,
    decimal PaidUsd,
    string? TraceId,
    DateTimeOffset UpdatedAt);

/// <summary>
/// The users' ratings of answers (I19, spec 13 §4): thumbs up or down with an optional reason, one per turn (a new rating
/// replaces the old one), and the owner's list, the latest first. Scoped (the request's <see cref="DocSearchDbContext"/>).
/// </summary>
public sealed class FeedbackStore(DocSearchDbContext db, TimeProvider timeProvider)
{
    /// <summary>The longest reason.</summary>
    public const int MaxReasonLength = 1000;

    /// <summary>The longest list.</summary>
    public const int MaxList = 200;

    /// <summary>Stores the rating of a turn; null when the conversation has no such turn.</summary>
    public async Task<FeedbackSaved?> RateAsync(
        Guid conversationId, TurnRef turn, string rating, string? reason, string clientId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(rating);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        var turns = db.Turns.AsNoTracking().Where(t => t.ConversationId == conversationId);
        turns = turn.Seq is { } seq ? turns.Where(t => t.Seq == seq) : turns.Where(t => t.Id == turn.Id);
        var found = await turns.Select(t => new { t.Id, t.Seq, t.TraceId }).FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (found is null)
        {
            return null;
        }

        for (var attempt = 1; ; attempt++)
        {
            db.ChangeTracker.Clear();
            // PostgreSQL keeps microseconds: the response shows the time as it is stored.
            var utc = timeProvider.GetUtcNow();
            var now = utc.AddTicks(-(utc.Ticks % 10));
            var record = await db.Feedback.FirstOrDefaultAsync(f => f.TurnId == found.Id, cancellationToken).ConfigureAwait(false);
            var created = record is null;
            if (record is null)
            {
                record = new FeedbackRecord
                {
                    Id = Guid.CreateVersion7(now),
                    TurnId = found.Id,
                    Rating = rating,
                    ClientId = clientId,
                    CreatedAt = now,
                };
                db.Feedback.Add(record);
            }

            record.Rating = rating;
            record.Reason = reason;
            record.ClientId = clientId;
            record.UpdatedAt = now;
            try
            {
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return new FeedbackSaved(found.Id, found.Seq, rating, reason, created, found.TraceId, now);
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } && attempt < 2)
            {
                // Another rating of the turn was stored meanwhile: replace it.
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                // The conversation was deleted meanwhile.
                return null;
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    /// <summary>The latest ratings (only <paramref name="rating"/> when given), with their turns.</summary>
    public async Task<IReadOnlyList<FeedbackItem>> ListAsync(string? rating, int limit, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, MaxList);
        var feedback = db.Feedback.AsNoTracking();
        if (rating is not null)
        {
            feedback = feedback.Where(f => f.Rating == rating);
        }

        return await feedback
            .Join(db.Turns, f => f.TurnId, t => t.Id, (f, t) => new { f, t })
            .OrderByDescending(x => x.f.UpdatedAt).ThenByDescending(x => x.f.Id)
            .Take(limit)
            .Select(x => new FeedbackItem(
                x.t.ConversationId, x.t.Id, x.t.Seq, x.t.Question, x.t.StandaloneQuestion, x.t.Method, x.t.Answer, x.t.Answerable, x.f.Rating, x.f.Reason,
                x.f.ClientId, x.t.CostUsd, x.t.PaidUsd, x.t.TraceId, x.f.UpdatedAt))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
