using DocSearch.Infrastructure.Persistence;
using DocSearch.Pipeline.Answering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace DocSearch.Infrastructure.Conversations;

/// <summary>A conversation in the list: its id, title, number of turns and the time of the last turn.</summary>
public sealed record ConversationSummary(Guid Id, string Title, int Turns, DateTimeOffset UpdatedAt);

/// <summary>A stored turn (spec 09 §2 <c>turns</c>).</summary>
public sealed record StoredTurn(
    Guid Id,
    int Seq,
    string Question,
    string? StandaloneQuestion,
    string Language,
    string Method,
    string Answer,
    bool Answerable,
    IReadOnlyList<string> Citations,
    long InputTokens,
    long OutputTokens,
    decimal? CostUsd,
    DateTimeOffset CreatedAt,
    decimal PaidUsd = 0,
    int ProviderCalls = 0,
    int CacheHits = 0,
    string? TraceId = null,
    StoredFeedback? Feedback = null);

/// <summary>The rating of a turn (I19): <c>up</c> or <c>down</c>, the reason and when it was given.</summary>
public sealed record StoredFeedback(string Rating, string? Reason, DateTimeOffset UpdatedAt);

/// <summary>A conversation with its turns in order.</summary>
public sealed record StoredConversation(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, IReadOnlyList<StoredTurn> Turns);

/// <summary>
/// An answered question to store as the next turn of its conversation; with <paramref name="NewConversation"/> the
/// conversation is created with it (the title is the question). I19 added what the request paid
/// (<paramref name="PaidUsd"/>, <paramref name="ProviderCalls"/>, <paramref name="CacheHits"/>), its trace id and who asked.
/// I18: <paramref name="OwnerId"/> owns a new conversation; a follow-up is stored only in a conversation of that owner.
/// </summary>
public sealed record NewTurn(
    Guid ConversationId,
    bool NewConversation,
    Guid TurnId,
    string Question,
    string? StandaloneQuestion,
    string Language,
    string Method,
    string Answer,
    bool Answerable,
    IReadOnlyList<string> Citations,
    long InputTokens,
    long OutputTokens,
    decimal? CostUsd,
    decimal PaidUsd = 0,
    int ProviderCalls = 0,
    int CacheHits = 0,
    string? TraceId = null,
    string ClientId = "anonymous",
    Guid OwnerId = default);

/// <summary>
/// The stored conversations (I15, spec 09 §2 and §4 "Conversations"): the history a follow-up rewrite reads, the turn
/// written after an answer, and the list, read and delete of the conversation endpoints. Scoped (the request's
/// <see cref="DocSearchDbContext"/>). A turn is written only when its answer is complete: a request that fails or whose
/// client goes away before the answer leaves nothing, and a new conversation exists only with its first turn.
/// <para>
/// I18 (spec 12 §5): every conversation has an owner (the user id, or the anonymous id of the <c>ds_anon</c> cookie).
/// The methods that take an owner see only that owner's conversations: another owner's conversation is "not found", the
/// same answer as one that does not exist. The admin list and read take no owner.
/// </para>
/// </summary>
public sealed partial class ConversationStore(DocSearchDbContext db, TimeProvider timeProvider, ILogger<ConversationStore> logger)
{
    /// <summary>Conversations in the list.</summary>
    public const int ListLimit = 50;

    /// <summary>The longest title: the first question, cut here.</summary>
    public const int MaxTitleLength = 80;

    private const int SaveAttempts = 3;

    /// <summary>A new key: Guid v7 with the <see cref="TimeProvider"/> time (spec 09 §2).</summary>
    public Guid NewId() => Guid.CreateVersion7(timeProvider.GetUtcNow());

    /// <summary>The title of a conversation: its first question, at most <see cref="MaxTitleLength"/> characters.</summary>
    public static string Title(string question)
    {
        ArgumentNullException.ThrowIfNull(question);
        var text = string.Join(' ', question.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (text.Length <= MaxTitleLength)
        {
            return text;
        }

        // Never cut a surrogate pair (an emoji): a lone surrogate is not valid UTF-8, and Npgsql refuses to send it.
        var cut = MaxTitleLength - 1;
        if (char.IsHighSurrogate(text[cut - 1]))
        {
            cut--;
        }

        return text[..cut].TrimEnd() + "…";
    }

    /// <summary>
    /// The last <paramref name="turns"/> turns of a conversation, oldest first, as the rewrite reads them (the question
    /// as asked and the answer text); null when there is no such conversation.
    /// </summary>
    public async Task<IReadOnlyList<ConversationTurn>?> HistoryAsync(Guid ownerId, Guid conversationId, int turns, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(turns);
        if (!await ExistsAsync(ownerId, conversationId, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        var last = await db.Turns.AsNoTracking()
            .Where(t => t.ConversationId == conversationId)
            .OrderByDescending(t => t.Seq)
            .Take(turns)
            .Select(t => new { t.Seq, t.Question, t.Answer })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return [.. last.OrderBy(t => t.Seq).Select(t => new ConversationTurn(t.Question, t.Answer))];
    }

    /// <summary>
    /// Writes the turn (and its conversation when it is new) with the next <c>seq</c>. Two follow-ups of one
    /// conversation that finish together both get a number (a unique violation is retried). Returns false, with a log
    /// line, when the conversation was deleted while the question was answered.
    /// </summary>
    public async Task<bool> SaveTurnAsync(NewTurn turn, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(turn);
        for (var attempt = 1; ; attempt++)
        {
            db.ChangeTracker.Clear();
            var now = timeProvider.GetUtcNow();
            int seq;
            if (turn.NewConversation)
            {
                db.Conversations.Add(new ConversationRecord
                {
                    Id = turn.ConversationId,
                    Title = Title(turn.Question),
                    OwnerId = turn.OwnerId,
                    CreatedAt = now,
                    UpdatedAt = now,
                });
                seq = 1;
            }
            else
            {
                var conversation = await db.Conversations
                    .FirstOrDefaultAsync(c => c.Id == turn.ConversationId && c.OwnerId == turn.OwnerId, cancellationToken).ConfigureAwait(false);
                if (conversation is null)
                {
                    LogConversationGone(logger, turn.ConversationId);
                    return false;
                }

                conversation.UpdatedAt = now;
                seq = (await db.Turns.Where(t => t.ConversationId == turn.ConversationId).MaxAsync(t => (int?)t.Seq, cancellationToken).ConfigureAwait(false) ?? 0) + 1;
            }

            db.Turns.Add(new TurnRecord
            {
                Id = turn.TurnId,
                ConversationId = turn.ConversationId,
                Seq = seq,
                Question = turn.Question,
                StandaloneQuestion = turn.StandaloneQuestion,
                Language = turn.Language,
                Method = turn.Method,
                Answer = turn.Answer,
                Answerable = turn.Answerable,
                Citations = [.. turn.Citations],
                InputTokens = turn.InputTokens,
                OutputTokens = turn.OutputTokens,
                CostUsd = turn.CostUsd,
                CreatedAt = now,
                PaidUsd = turn.PaidUsd,
                ProviderCalls = turn.ProviderCalls,
                CacheHits = turn.CacheHits,
                TraceId = turn.TraceId,
                ClientId = turn.ClientId,
            });

            // The budgets count the spend, which outlives the turn (deleting a conversation must not reset a budget).
            if (turn.PaidUsd > 0)
            {
                db.Spend.Add(new SpendRecord { Id = Guid.CreateVersion7(now), TurnId = turn.TurnId, ClientId = turn.ClientId, CreatedAt = now, PaidUsd = turn.PaidUsd });
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } && attempt < SaveAttempts)
            {
                // Another turn of the conversation took this seq meanwhile: count again.
            }
            catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException
                || ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
            {
                // The conversation row was deleted after it was read (no row to update, or no row to refer to).
                LogConversationGone(logger, turn.ConversationId);
                return false;
            }
            finally
            {
                db.ChangeTracker.Clear();
            }
        }
    }

    /// <summary>Whether <paramref name="ownerId"/> owns the conversation.</summary>
    public Task<bool> ExistsAsync(Guid ownerId, Guid conversationId, CancellationToken cancellationToken) =>
        db.Conversations.AsNoTracking().AnyAsync(c => c.Id == conversationId && c.OwnerId == ownerId, cancellationToken);

    /// <summary>
    /// The latest <see cref="ListLimit"/> conversations of <paramref name="ownerId"/>, the most recently updated first;
    /// null: of every owner (the admin list).
    /// </summary>
    public async Task<IReadOnlyList<ConversationSummary>> ListAsync(Guid? ownerId, CancellationToken cancellationToken) =>
        await db.Conversations.AsNoTracking()
            .Where(c => ownerId == null || c.OwnerId == ownerId)
            .OrderByDescending(c => c.UpdatedAt)
            .ThenByDescending(c => c.Id)
            .Take(ListLimit)
            .Select(c => new ConversationSummary(c.Id, c.Title, c.Turns.Count, c.UpdatedAt))
            .ToListAsync(cancellationToken).ConfigureAwait(false);

    /// <summary>A conversation of <paramref name="ownerId"/> (null: of any owner) with all its turns; null when there is none.</summary>
    public async Task<StoredConversation?> GetAsync(Guid? ownerId, Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations.AsNoTracking()
            .Where(c => c.Id == conversationId && (ownerId == null || c.OwnerId == ownerId))
            .Select(c => new { c.Id, c.Title, c.CreatedAt, c.UpdatedAt })
            .FirstOrDefaultAsync(cancellationToken).ConfigureAwait(false);
        if (conversation is null)
        {
            return null;
        }

        var turns = await db.Turns.AsNoTracking()
            .Where(t => t.ConversationId == conversationId)
            .OrderBy(t => t.Seq)
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        var turnIds = turns.Select(t => t.Id).ToList();
        var feedback = await db.Feedback.AsNoTracking()
            .Where(f => turnIds.Contains(f.TurnId))
            .ToDictionaryAsync(f => f.TurnId, f => new StoredFeedback(f.Rating, f.Reason, f.UpdatedAt), cancellationToken).ConfigureAwait(false);
        return new StoredConversation(
            conversation.Id,
            conversation.Title,
            conversation.CreatedAt,
            conversation.UpdatedAt,
            [.. turns.Select(t => new StoredTurn(
                t.Id, t.Seq, t.Question, t.StandaloneQuestion, t.Language, t.Method, t.Answer, t.Answerable, t.Citations, t.InputTokens, t.OutputTokens, t.CostUsd,
                t.CreatedAt, t.PaidUsd, t.ProviderCalls, t.CacheHits, t.TraceId, feedback.GetValueOrDefault(t.Id)))]);
    }

    /// <summary>Deletes a conversation of <paramref name="ownerId"/> and its turns (cascade); false when there is none.</summary>
    public async Task<bool> DeleteAsync(Guid ownerId, Guid conversationId, CancellationToken cancellationToken) =>
        await db.Conversations.Where(c => c.Id == conversationId && c.OwnerId == ownerId).ExecuteDeleteAsync(cancellationToken).ConfigureAwait(false) > 0;

    /// <summary>
    /// Moves the conversations of an anonymous visitor to the account they signed in to (I18, spec 12 §5); returns how
    /// many moved. Their turns read only public documents, so the account may read everything they cite.
    /// </summary>
    public async Task<int> MoveAsync(Guid fromOwnerId, Guid toOwnerId, CancellationToken cancellationToken) =>
        fromOwnerId == toOwnerId || fromOwnerId == Guid.Empty
            ? 0
            : await db.Conversations.Where(c => c.OwnerId == fromOwnerId)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.OwnerId, toOwnerId), cancellationToken).ConfigureAwait(false);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Conversation {ConversationId} was deleted while a turn was answered; the turn is not stored")]
    private static partial void LogConversationGone(ILogger logger, Guid conversationId);
}

/// <summary>Registers the conversation store (I15).</summary>
public static class ConversationsSetup
{
    /// <summary><see cref="ConversationStore"/>, scoped. Needs <c>AddDatabase</c>.</summary>
    public static IServiceCollection AddConversations(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<ConversationStore>();
        return services;
    }
}
