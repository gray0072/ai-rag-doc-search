using DocSearch.Core.Answering;

namespace DocSearch.Pipeline.Answering;

/// <summary>
/// Watches an agent run while it happens (the service streams it, spec 09): one call after each model call and one after
/// each tool call, in the order of the trace. The observer only observes: it cannot change the run. An exception it
/// throws stops the run.
/// </summary>
public interface IAgentObserver
{
    /// <summary>After a model call: the same record the trace gets (step, kind <c>tools</c> or <c>answer</c>, tokens, ms, text).</summary>
    ValueTask ModelCalledAsync(AgentModelCall modelCall, CancellationToken cancellationToken);

    /// <summary>After a tool call: the same record the trace gets (step, tool, arguments, passages, tokens, ms, error).</summary>
    ValueTask ToolCalledAsync(AgentToolCall toolCall, CancellationToken cancellationToken);
}

/// <summary>Per-run extras of <see cref="AgentAnswerer.AnswerAsync(DocSearch.Core.Retrieval.SearchQuery, AgentRunOptions, CancellationToken)"/>; the defaults are the lab's run.</summary>
public sealed record AgentRunOptions
{
    /// <summary>The default: no observer, no token budget.</summary>
    public static AgentRunOptions None { get; } = new();

    /// <summary>Called after each model call and each tool call; null: nobody watches.</summary>
    public IAgentObserver? Observer { get; init; }

    /// <summary>
    /// The token budget of the run: when the input tokens of its model calls reach it after a round, the agent makes no
    /// more tool calls and is asked for the answer, as at the step limit (<see cref="AgentTrace.LimitHit"/>, the problem
    /// <see cref="AgentAnswerer.BudgetProblem"/>). Null: no budget.
    /// </summary>
    public int? MaxInputTokens { get; init; }

    /// <summary>
    /// The spans of the run carry the tool arguments (the agent's queries, derived from the question) as
    /// <c>gen_ai.tool.call.arguments</c> (I19, spec 13). Off: counts and ids only. It never changes the run.
    /// </summary>
    public bool CaptureContent { get; init; }
}
