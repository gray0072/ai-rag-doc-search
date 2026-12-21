namespace DocSearch.Core.Answering;

/// <summary>
/// What an agent did for one question (spec 06 §6, EXP-12), stored in the answer report: the model calls, every tool
/// call with its arguments and what it showed, and whether the step limit stopped it.
/// </summary>
public sealed record AgentTrace
{
    /// <summary>Rounds of tool calls (model calls that asked for tools); at most the step limit.</summary>
    public required int Steps { get; init; }

    /// <summary>The step limit stopped the agent: the answer was asked for without tools.</summary>
    public required bool LimitHit { get; init; }

    public required IReadOnlyList<AgentModelCall> ModelCalls { get; init; }

    public required IReadOnlyList<AgentToolCall> ToolCalls { get; init; }

    public int Searches => ToolCalls.Count(c => c.Tool == AgentTools.Search);

    public int Reads => ToolCalls.Count(c => c.Tool == AgentTools.Read);
}

/// <summary>One call of the agent model.</summary>
/// <param name="Step">The round (1-based); the answer call after the last round has the next number.</param>
/// <param name="Kind"><c>tools</c> (the model may call tools) or <c>answer</c> (the final answer, asked for without tools).</param>
/// <param name="InputTokens">Provider tokens.</param>
/// <param name="OutputTokens">Provider tokens.</param>
/// <param name="CachedInputTokens">Input the provider read from its prompt cache.</param>
/// <param name="Ms">Wall time of the call.</param>
/// <param name="Text">What the model wrote besides tool calls (its plan, or the answer JSON); null when nothing.</param>
public sealed record AgentModelCall(int Step, string Kind, long InputTokens, long OutputTokens, long CachedInputTokens, double Ms, string? Text);

/// <summary>One tool call of the agent.</summary>
/// <param name="Step">The round it belongs to.</param>
/// <param name="Tool"><c>search</c> or <c>read</c> (or what the model asked for when it named an unknown tool).</param>
/// <param name="Arguments">The arguments as the model sent them (JSON).</param>
/// <param name="Passages">Chunk ids of the new passages it showed.</param>
/// <param name="Tokens">Tokens of the new passages.</param>
/// <param name="Ms">Wall time of the tool (the retrieval pipeline of a search).</param>
/// <param name="Error">Why it was refused; null when it ran.</param>
public sealed record AgentToolCall(int Step, string Tool, string Arguments, IReadOnlyList<string> Passages, int Tokens, double Ms, string? Error = null);

public static class AgentTools
{
    public const string Search = "search";
    public const string Read = "read";
}
