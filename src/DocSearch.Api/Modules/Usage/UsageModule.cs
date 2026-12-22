using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Answers;
using DocSearch.Infrastructure.Usage;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DocSearch.Api.Modules.Usage;

/// <summary>The daily budgets (0: none) and today's spend of the service and of the calling client, in USD; when the next UTC day starts.</summary>
public sealed record BudgetResponse(decimal ServiceDailyUsd, decimal ServiceSpentUsd, decimal ClientDailyUsd, decimal ClientSpentUsd, string ClientId, DateTimeOffset ResetsAt);

/// <summary>
/// The answers of one UTC day: how many, from how many clients, the AI calls that reached a provider, the cache hits,
/// the tokens and cost of the answer models (<c>costUsd</c>, as in the ask response) and what was paid (<c>paidUsd</c>).
/// </summary>
public sealed record DailyUsageItem(
    DateOnly Day, int Answers, int Clients, int ProviderCalls, int CacheHits, long InputTokens, long OutputTokens, decimal CostUsd, decimal PaidUsd);

/// <summary>An answer with its cost and trace, for the list of the most expensive answers.</summary>
public sealed record AnswerCostItem(
    string ConversationId, string TurnId, int Seq, string Question, string Method, bool Answerable, string ClientId, decimal? CostUsd, decimal PaidUsd,
    int ProviderCalls, int CacheHits, string? TraceId, DateTimeOffset CreatedAt);

/// <summary>The usage report: budgets, the days (latest first) and the answers that paid the most.</summary>
public sealed record UsageResponse(BudgetResponse Budgets, IReadOnlyList<DailyUsageItem> Days, IReadOnlyList<AnswerCostItem> TopAnswers);

/// <summary>
/// Usage module (I19, spec 13 §4): <c>GET /api/admin/usage</c>, the cost of the answers per day and per answer, and the
/// daily budgets, from the stored turns. Development and tests only until I18 adds an owner role (like
/// <c>/api/admin/import</c>).
/// </summary>
public static class UsageModule
{
    public const string DaysOutOfRange = "daysOutOfRange";

    public const string TopOutOfRange = "topOutOfRange";

    public static IServiceCollection AddUsageModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.TryAddSingleton<IClientIdResolver, HeaderClientIdResolver>();
        return services.AddUsage(configuration);
    }

    public static IEndpointRouteBuilder MapUsageEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (!app.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopmentOrTesting())
        {
            return app;
        }

        app.MapGet("/api/admin/usage", GetAsync)
            .WithName("GetUsage")
            .WithTags("Admin")
            .WithSummary("Cost of the answers per day and the most expensive answers, with the daily budgets (Development only until I18)")
            .WithDescription(
                $"days 1-{UsageStore.MaxDays} (default 7, UTC days, today included); top 0-{UsageStore.MaxTurns} (default 10): the answers that paid "
                + "the most, each with its trace id. The client budget is that of the request's X-Client-Id. 400: daysOutOfRange, topOutOfRange, "
                + "invalidClientId.")
            .ProducesValidationProblem();
        return app;
    }

    private static async Task<Results<Ok<UsageResponse>, ValidationProblem>> GetAsync(
        HttpContext http, IClientIdResolver clientIds, UsageStore usage, int days = 7, int top = 10, CancellationToken cancellationToken = default)
    {
        if (days is < 1 or > UsageStore.MaxDays)
        {
            return Invalid("days", $"days must be 1-{UsageStore.MaxDays}; it is {days}.", DaysOutOfRange);
        }

        if (top is < 0 or > UsageStore.MaxTurns)
        {
            return Invalid("top", $"top must be 0-{UsageStore.MaxTurns}; it is {top}.", TopOutOfRange);
        }

        var client = clientIds.Resolve(http);
        if (client.Error is { } error)
        {
            return Invalid(HeaderClientIdResolver.HeaderName, error, AnswersModule.Codes.InvalidClientId);
        }

        var budget = await usage.StatusAsync(client.ClientId!, cancellationToken);
        var daily = await usage.DailyAsync(days, cancellationToken);
        var turns = top == 0 ? [] : await usage.TopTurnsAsync(days, top, cancellationToken);
        return TypedResults.Ok(new UsageResponse(
            new BudgetResponse(budget.ServiceDailyUsd, budget.ServiceSpentUsd, budget.ClientDailyUsd, budget.ClientSpentUsd, client.ClientId!, budget.ResetsAt),
            [.. daily.Select(d => new DailyUsageItem(d.Day, d.Answers, d.Clients, d.ProviderCalls, d.CacheHits, d.InputTokens, d.OutputTokens, d.CostUsd, d.PaidUsd))],
            [.. turns.Select(t => new AnswerCostItem(
                t.ConversationId.ToString(), t.TurnId.ToString(), t.Seq, t.Question, t.Method, t.Answerable, t.ClientId, t.CostUsd, t.PaidUsd, t.ProviderCalls,
                t.CacheHits, t.TraceId, t.CreatedAt))]));
    }

    private static ValidationProblem Invalid(string field, string message, string code) =>
        TypedResults.ValidationProblem(
            new Dictionary<string, string[]> { [field] = [message] },
            title: "The request is invalid.",
            extensions: new Dictionary<string, object?> { ["code"] = code });
}
