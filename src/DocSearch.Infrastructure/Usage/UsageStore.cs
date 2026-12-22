using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Telemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Usage;

/// <summary>A spent budget: <c>service</c> or <c>client</c>, its limit, what was spent today and when the next UTC day starts.</summary>
public sealed record BudgetRefusal(string Scope, decimal LimitUsd, decimal SpentUsd, DateTimeOffset ResetsAt);

/// <summary>The budgets and today's spend of the service and of one client (0 limit: none).</summary>
public sealed record BudgetStatus(decimal ServiceDailyUsd, decimal ServiceSpentUsd, decimal ClientDailyUsd, decimal ClientSpentUsd, DateTimeOffset ResetsAt);

/// <summary>The answers of one UTC day: count, AI calls, tokens, the answer cost (<c>cost_usd</c>) and what was paid (<c>paid_usd</c>).</summary>
public sealed record DailyUsage(
    DateOnly Day, int Answers, int Clients, int ProviderCalls, int CacheHits, long InputTokens, long OutputTokens, decimal CostUsd, decimal PaidUsd);

/// <summary>One answered turn with its cost and trace: the rows of the "most expensive answers" list.</summary>
public sealed record TurnCost(
    Guid ConversationId, Guid TurnId, int Seq, string Question, string Method, bool Answerable, string ClientId, decimal? CostUsd, decimal PaidUsd,
    int ProviderCalls, int CacheHits, string? TraceId, DateTimeOffset CreatedAt);

/// <summary>
/// The cost of the answers (I19, spec 13 §4): the daily budgets checked before an answer (from the <c>spend</c> rows, which
/// outlive deleted conversations), the usage per day and the most expensive answers (from the stored turns). Scoped (the request's <see cref="DocSearchDbContext"/>). A day is a UTC day.
/// <para>
/// A turn is stored only when its answer is complete (spec 09 §4), so a request that failed after paying for some calls
/// is not counted here (the metric <c>docsearch.ai.cost</c> counts it); the guardrails of NFR-9 bound its cost. Answers
/// running at the same time are checked against the same spend, so a budget can be passed by at most
/// <c>Answers:MaxConcurrent</c> answers.
/// </para>
/// </summary>
public sealed class UsageStore(DocSearchDbContext db, IOptions<BudgetOptions> options, TimeProvider timeProvider)
{
    /// <summary>The longest usage report.</summary>
    public const int MaxDays = 90;

    /// <summary>The longest list of expensive answers.</summary>
    public const int MaxTurns = 100;

    /// <summary>
    /// The first budget the day's spend has reached: the service's, then the client's; null when the question may be
    /// answered. Two small SQL sums over today's spend rows.
    /// </summary>
    public async Task<BudgetRefusal?> CheckAsync(string clientId, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        var budgets = options.Value;
        var (today, resetsAt) = Today();
        if (budgets.ServiceDailyUsd > 0)
        {
            var spent = await SpentAsync(today, null, cancellationToken).ConfigureAwait(false);
            if (spent >= budgets.ServiceDailyUsd)
            {
                return new BudgetRefusal("service", budgets.ServiceDailyUsd, spent, resetsAt);
            }
        }

        if (budgets.ClientDailyUsd > 0)
        {
            var spent = await SpentAsync(today, clientId, cancellationToken).ConfigureAwait(false);
            if (spent >= budgets.ClientDailyUsd)
            {
                return new BudgetRefusal("client", budgets.ClientDailyUsd, spent, resetsAt);
            }
        }

        return null;
    }

    /// <summary>The budgets and today's spend of the service and of <paramref name="clientId"/>.</summary>
    public async Task<BudgetStatus> StatusAsync(string clientId, CancellationToken cancellationToken)
    {
        var budgets = options.Value;
        var (today, resetsAt) = Today();
        return new BudgetStatus(
            budgets.ServiceDailyUsd,
            await SpentAsync(today, null, cancellationToken).ConfigureAwait(false),
            budgets.ClientDailyUsd,
            await SpentAsync(today, clientId, cancellationToken).ConfigureAwait(false),
            resetsAt);
    }

    /// <summary>The usage of the last <paramref name="days"/> UTC days (today included), the latest first; days without answers are left out.</summary>
    public async Task<IReadOnlyList<DailyUsage>> DailyAsync(int days, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, MaxDays);
        var (today, _) = Today();
        var from = today.AddDays(1 - days);

        // Grouped in memory: EF Core cannot group by the UTC date of a timestamptz; a day holds few turns here.
        var rows = await db.Turns.AsNoTracking()
            .Where(t => t.CreatedAt >= from)
            .Select(t => new { t.CreatedAt, t.ClientId, t.ProviderCalls, t.CacheHits, t.InputTokens, t.OutputTokens, t.CostUsd, t.PaidUsd })
            .ToListAsync(cancellationToken).ConfigureAwait(false);
        return
        [
            .. rows
                .GroupBy(r => DateOnly.FromDateTime(r.CreatedAt.UtcDateTime))
                .OrderByDescending(g => g.Key)
                .Select(g => new DailyUsage(
                    g.Key,
                    g.Count(),
                    g.Select(r => r.ClientId).Distinct(StringComparer.Ordinal).Count(),
                    g.Sum(r => r.ProviderCalls),
                    g.Sum(r => r.CacheHits),
                    g.Sum(r => r.InputTokens),
                    g.Sum(r => r.OutputTokens),
                    g.Sum(r => r.CostUsd ?? 0),
                    g.Sum(r => r.PaidUsd))),
        ];
    }

    /// <summary>The answers of the last <paramref name="days"/> UTC days that paid the most, then the latest.</summary>
    public async Task<IReadOnlyList<TurnCost>> TopTurnsAsync(int days, int limit, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(days, MaxDays);
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(limit, MaxTurns);
        var (today, _) = Today();
        var from = today.AddDays(1 - days);
        return await db.Turns.AsNoTracking()
            .Where(t => t.CreatedAt >= from)
            .OrderByDescending(t => t.PaidUsd).ThenByDescending(t => t.CreatedAt)
            .Take(limit)
            .Select(t => new TurnCost(
                t.ConversationId, t.Id, t.Seq, t.Question, t.Method, t.Answerable, t.ClientId, t.CostUsd, t.PaidUsd, t.ProviderCalls, t.CacheHits, t.TraceId,
                t.CreatedAt))
            .ToListAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>The start of today (UTC) and of tomorrow, when the budgets start again.</summary>
    private (DateTimeOffset Today, DateTimeOffset Tomorrow) Today()
    {
        var today = new DateTimeOffset(timeProvider.GetUtcNow().UtcDateTime.Date, TimeSpan.Zero);
        return (today, today.AddDays(1));
    }

    private async Task<decimal> SpentAsync(DateTimeOffset from, string? clientId, CancellationToken cancellationToken)
    {
        // The spend rows, not the turns: a deleted conversation still counts.
        var spend = db.Spend.AsNoTracking().Where(s => s.CreatedAt >= from);
        if (clientId is not null)
        {
            spend = spend.Where(s => s.ClientId == clientId);
        }

        return await spend.SumAsync(s => s.PaidUsd, cancellationToken).ConfigureAwait(false);
    }
}

/// <summary>Registers the cost, budgets, feedback and metrics of the answers (I19).</summary>
public static class UsageSetup
{
    /// <summary>The <c>Budgets</c> options (validated at startup), <see cref="UsageStore"/> and <see cref="FeedbackStore"/> (scoped), <see cref="ServiceMetrics"/>.</summary>
    public static IServiceCollection AddUsage(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<BudgetOptions>().Bind(configuration.GetSection(BudgetOptions.SectionName)).ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<BudgetOptions>, BudgetOptions.Validation>());
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<ServiceMetrics>();
        services.TryAddScoped<UsageStore>();
        services.TryAddScoped<FeedbackStore>();
        return services;
    }
}
