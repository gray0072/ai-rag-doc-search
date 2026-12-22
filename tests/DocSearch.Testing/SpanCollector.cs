using System.Collections.Concurrent;
using System.Diagnostics;

namespace DocSearch.Testing;

/// <summary>
/// The stopped spans of one test (I19): the constructor starts a root span (source <c>DocSearch.Tests</c>) that is current
/// in the test's async flow, and only spans of its trace are kept, so tests that run at the same time do not mix. Listens
/// to the given sources (all when none is given).
/// </summary>
public sealed class SpanCollector : IDisposable
{
    private const string TestSourceName = "DocSearch.Tests";

    private static readonly ActivitySource TestSource = new(TestSourceName);

    private readonly ActivityListener _listener;
    private readonly ConcurrentQueue<Activity> _spans = new();
    private readonly Activity _root;

    public SpanCollector(params string[] sources)
    {
        var names = sources.ToHashSet(StringComparer.Ordinal);
        _listener = new ActivityListener
        {
            // By name: the static source may be created while the listener is added (its first use is in this lambda).
            ShouldListenTo = source => source.Name == TestSourceName || names.Count == 0 || names.Contains(source.Name),
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
            ActivityStopped = activity =>
            {
                if (_root is { } root && activity.TraceId == root.TraceId && activity != root)
                {
                    _spans.Enqueue(activity);
                }
            },
        };
        ActivitySource.AddActivityListener(_listener);
        _root = TestSource.StartActivity("test") ?? throw new InvalidOperationException("The test source has no listener.");
    }

    /// <summary>The root span of the test; every span the test causes is in its trace.</summary>
    public Activity Root => _root;

    /// <summary>The stopped spans of the trace, in the order they stopped.</summary>
    public IReadOnlyList<Activity> Spans => [.. _spans];

    /// <summary>The stopped spans with this name.</summary>
    public IReadOnlyList<Activity> Named(string name) => [.. _spans.Where(s => s.DisplayName == name || s.OperationName == name)];

    /// <summary>The direct children of a span.</summary>
    public IReadOnlyList<Activity> ChildrenOf(Activity parent) => [.. _spans.Where(s => s.ParentSpanId == parent.SpanId)];

    /// <summary>Every tag value of every span, as text: to check that no content was recorded.</summary>
    public IEnumerable<string> TagValues => _spans.SelectMany(s => s.TagObjects).Select(t => Convert.ToString(t.Value, System.Globalization.CultureInfo.InvariantCulture) ?? "");

    public void Dispose()
    {
        Root.Dispose();
        _listener.Dispose();
    }
}
