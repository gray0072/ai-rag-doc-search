using System.Collections.Concurrent;

namespace DocSearch.AI.Usage;

public enum AiOperation
{
    Chat,
    Embedding,

    /// <summary>A cross-encoder call; <see cref="AiUsageEntry.Items"/> are scored documents.</summary>
    Rerank,
}

/// <summary>
/// One line of the ledger. <see cref="Requests"/> are calls that reached the provider; <see cref="Items"/> are texts
/// embedded or chat calls made, of which <see cref="CachedItems"/> came from the cache and cost nothing.
/// <see cref="CachedInputTokens"/> are the part of <see cref="InputTokens"/> the provider read from its own prompt cache
/// (a repeated prompt prefix, billed at a lower price): another cache than ours.
/// </summary>
public sealed record AiUsageEntry(
    string Profile,
    string Model,
    AiOperation Operation,
    int Requests,
    int Items,
    int CachedItems,
    long InputTokens,
    long OutputTokens,
    decimal? CostUsd,
    TimeSpan Elapsed,
    long CachedInputTokens = 0);

/// <summary>Totals of one profile and operation.</summary>
public sealed record AiUsageTotal(
    string Profile,
    string Model,
    AiOperation Operation,
    int Requests,
    int Items,
    int CachedItems,
    long InputTokens,
    long OutputTokens,
    decimal? CostUsd,
    TimeSpan Elapsed,
    long CachedInputTokens = 0);

/// <summary>
/// Cost accounting of a run (research rule "report cost next to quality"): tokens as the provider reports them, cost
/// from <c>AI:Pricing</c>, time spent waiting for the provider, cache hits. Thread-safe; one ledger per lab command or
/// evaluation run. Every entry also goes to the current <see cref="AiUsageScope"/> (the cost of one answer of the
/// service) and to <paramref name="onRecord"/> (the service's metrics, I19).
/// </summary>
/// <param name="onRecord">Called with every entry; null: nothing.</param>
/// <param name="keepEntries">Keep the entries for <see cref="Entries"/> and <see cref="Totals"/> (a lab run). The
/// service passes false: it runs for weeks, counts with <see cref="AiUsageScope"/> and the metrics, and a ledger that
/// kept every call would only grow.</param>
public sealed class AiUsageLedger(Action<AiUsageEntry>? onRecord = null, bool keepEntries = true)
{
    private readonly ConcurrentQueue<AiUsageEntry> _entries = new();

    public void Record(AiUsageEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        if (keepEntries)
        {
            _entries.Enqueue(entry);
        }

        AiUsageScope.Current?.Record(entry);
        onRecord?.Invoke(entry);
    }

    public IReadOnlyList<AiUsageEntry> Entries => [.. _entries];

    /// <summary>"0.000123 USD", or "no price" for a model without an <c>AI:Pricing</c> entry.</summary>
    public static string FormatCost(decimal? usd) =>
        usd is { } value ? value.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture) + " USD" : "no price";

    /// <summary>
    /// Totals per profile and operation. The cost is null when no call of the profile had a price (a local model); a
    /// priced profile sums its known costs.
    /// </summary>
    public IReadOnlyList<AiUsageTotal> Totals() =>
    [
        .. _entries
            .GroupBy(e => (e.Profile, e.Model, e.Operation))
            .OrderBy(g => g.Key.Operation).ThenBy(g => g.Key.Profile, StringComparer.Ordinal)
            .Select(g => new AiUsageTotal(
                g.Key.Profile,
                g.Key.Model,
                g.Key.Operation,
                g.Sum(e => e.Requests),
                g.Sum(e => e.Items),
                g.Sum(e => e.CachedItems),
                g.Sum(e => e.InputTokens),
                g.Sum(e => e.OutputTokens),
                g.Any(e => e.CostUsd is not null) ? g.Sum(e => e.CostUsd ?? 0) : null,
                TimeSpan.FromTicks(g.Sum(e => e.Elapsed.Ticks)),
                g.Sum(e => e.CachedInputTokens))),
    ];
}
