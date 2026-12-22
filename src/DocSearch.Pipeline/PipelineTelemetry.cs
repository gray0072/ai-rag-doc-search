using System.Diagnostics;

namespace DocSearch.Pipeline;

/// <summary>
/// Spans of the pipeline stages (I19, spec 13), activity source <see cref="SourceName"/>: the agent
/// (<c>invoke_agent</c>, <c>agent.round</c>, <c>execute_tool</c>, GenAI semantic conventions) and the search stages of the
/// service (<c>search</c>, <c>search.embed_query</c>, <c>search.vector</c>, <c>search.rerank</c>). Without a listener (the
/// lab) <see cref="ActivitySource.StartActivity(string, ActivityKind)"/> returns null and nothing is recorded. Spans carry
/// counts, ids and flags, never question or book text unless content capture is on.
/// </summary>
public static class PipelineTelemetry
{
    /// <summary>The activity source of the service's own spans (the name ServiceDefaults listens to).</summary>
    public const string SourceName = "DocSearch";

    public static readonly ActivitySource Source = new(SourceName);

    /// <summary>Sets an error status and the <c>error.type</c> tag (the exception's type name) of a span.</summary>
    public static void Fail(Activity? activity, Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        activity?.SetStatus(ActivityStatusCode.Error, exception.GetType().Name);
        activity?.SetTag("error.type", exception.GetType().FullName);
    }
}
