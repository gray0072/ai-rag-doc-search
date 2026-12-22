using System.Collections.Concurrent;

namespace DocSearch.AI.Usage;

/// <summary>
/// The AI usage of one unit of work, such as one answer of the service (I19, spec 13): every entry the ledger records
/// while the scope is current in the async flow (the calls of parallel tool calls included) is added to it, and to the
/// scopes around it. The service opens one per <c>POST /api/ask</c>, so the cost of the request (the rerank calls inside
/// its searches and the query embeddings too) is known when the turn is stored.
/// <code>using var usage = AiUsageScope.Begin(); … var summary = usage.Summary();</code>
/// </summary>
public sealed class AiUsageScope : IDisposable
{
    private static readonly AsyncLocal<AiUsageScope?> CurrentScope = new();

    private readonly AiUsageScope? _parent;
    private readonly ConcurrentQueue<AiUsageEntry> _entries = new();
    private int _disposed;

    private AiUsageScope(AiUsageScope? parent) => _parent = parent;

    /// <summary>The innermost scope of the current async flow; null: none.</summary>
    public static AiUsageScope? Current => CurrentScope.Value;

    /// <summary>A new scope, current until it is disposed (or until the async method that began it returns).</summary>
    public static AiUsageScope Begin()
    {
        var scope = new AiUsageScope(CurrentScope.Value);
        CurrentScope.Value = scope;
        return scope;
    }

    public IReadOnlyList<AiUsageEntry> Entries => [.. _entries];

    /// <summary>The totals of the entries so far.</summary>
    public AiUsageSummary Summary()
    {
        var entries = Entries;
        return new AiUsageSummary(
            entries.Sum(e => e.Requests),
            entries.Sum(e => e.CachedItems),
            entries.Sum(e => e.InputTokens),
            entries.Sum(e => e.OutputTokens),
            entries.Sum(e => e.CostUsd ?? 0));
    }

    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) == 0 && ReferenceEquals(CurrentScope.Value, this))
        {
            CurrentScope.Value = _parent;
        }
    }

    /// <summary>Adds the entry to this scope and the scopes around it (a disposed scope keeps counting: a late call still belongs to it).</summary>
    internal void Record(AiUsageEntry entry)
    {
        _entries.Enqueue(entry);
        _parent?.Record(entry);
    }
}

/// <summary>
/// What a unit of work paid: <see cref="ProviderCalls"/> calls that reached a provider, <see cref="CacheHits"/> chat
/// responses and embeddings read from the AI cache, the tokens of the provider calls, and <see cref="PaidUsd"/>, their
/// cost with <c>AI:Pricing</c> (0 for a model without a price, and for cache hits).
/// </summary>
public sealed record AiUsageSummary(int ProviderCalls, int CacheHits, long InputTokens, long OutputTokens, decimal PaidUsd)
{
    public static AiUsageSummary None { get; } = new(0, 0, 0, 0, 0);
}
