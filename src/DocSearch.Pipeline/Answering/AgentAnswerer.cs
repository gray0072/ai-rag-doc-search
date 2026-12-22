using System.Diagnostics;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using DocSearch.AI.Chat;
using DocSearch.AI.Prompts;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using Microsoft.Extensions.AI;

namespace DocSearch.Pipeline.Answering;

/// <summary>An agent answer: the passages it saw, the answer, the trace and the time spent in tools.</summary>
public sealed record AgentResult(AnswerContext Context, AnswerResult Answer, AgentTrace Trace, TimeSpan ToolTime);

/// <summary>
/// The agentic mode of spec 06 §6 (EXP-12): the model gets <c>search(query, book?)</c> over the configuration's
/// retrieval pipeline and <c>read(id, n)</c> over the corpus, and decides itself how often to search. Our own loop, as
/// FilmSearch ADR-0006: send the history with the tools; run the calls of a round (at most
/// <see cref="MaxCallsPerStep"/>, searches at the same time); append the results; repeat. A reply without tool calls is
/// the answer: the JSON of <see cref="GroundedAnswer"/>, parsed and checked as in RAG. After <c>steps</c> rounds, or when
/// the reply is not a valid answer, the answer is asked for once more without tools and with the JSON Schema (one retry
/// with the errors), and an answer that is still unusable becomes the fallback refusal. Everything the tools showed is
/// the answer's context: citations are checked and the judge reads against it.
/// <para>
/// Tool results are book text, untrusted data (NFR-6): they go into tool messages, the rules into the system prompt.
/// Invalid arguments, unknown tools and too many calls become an error result the model can read, never an exception.
/// </para>
/// <para>
/// Shared by the lab and the service (ADR-0008): a run can be watched (<see cref="IAgentObserver"/>) and given a token
/// budget (<see cref="AgentRunOptions"/>); without them it is the run of EXP-12, message for message.
/// </para>
/// </summary>
public sealed class AgentAnswerer
{
    public const int MaxCallsPerStep = 4;

    /// <summary>The problem of a run that stopped calling tools at its token budget.</summary>
    public const string BudgetProblem = "agent: token budget reached";

    internal const string LimitNote =
        "The step limit is reached: no more tool calls. Answer now from the passages you have, with only the JSON object.";

    internal const string BudgetNote =
        "The token budget is reached: no more tool calls. Answer now from the passages you have, with only the JSON object.";

    private static readonly JsonSerializerOptions ArgumentJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly IChatClient _client;
    private readonly IRetriever _retriever;
    private readonly Func<string, Edition?> _editions;
    private readonly IReadOnlyList<string> _books;
    private readonly IReadOnlySet<string>? _searchBooks;
    private readonly TimeProvider _timeProvider;
    private readonly string _system;
    private readonly int _depth;
    private readonly int _k;
    private readonly int _budget;

    /// <param name="client">The agent model (temperature 0; responses may be cached, tools are part of the key).</param>
    /// <param name="prompt">The system prompt (<c>agent.v1</c>), rendered with the step limit.</param>
    /// <param name="profile">Chat profile of the model.</param>
    /// <param name="retriever">The retrieval pipeline <c>search</c> runs (the configuration's, reranker included).</param>
    /// <param name="editions">The editions the agent may read (those of the configuration).</param>
    /// <param name="depth">Candidates per search (<c>retrieval.depth</c>; the reranker reorders its top).</param>
    /// <param name="k">Passages per search at most (<c>retrieval.k</c>).</param>
    /// <param name="budget">Tokens of new passages per search (<c>answer.contextBudget</c>).</param>
    /// <param name="steps">The most rounds of tool calls.</param>
    /// <param name="timeProvider">Clock of the timings.</param>
    /// <param name="restrictSearches">
    /// A search without a book searches only the books of <paramref name="editions"/>: the editions are a subset of
    /// what the retriever covers (the service's book filter). False: such a search has no book filter.
    /// </param>
    public AgentAnswerer(
        IChatClient client, PromptTemplate prompt, string profile, IRetriever retriever, IReadOnlyList<Edition> editions,
        int depth, int k, int budget, int steps, TimeProvider timeProvider, bool restrictSearches = false)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ArgumentNullException.ThrowIfNull(editions);
        _client = client;
        _retriever = retriever;
        var byId = editions.ToDictionary(e => e.Id, StringComparer.Ordinal);
        _editions = id => byId.GetValueOrDefault(id);
        _books = [.. editions.Select(e => e.Book).Distinct(StringComparer.Ordinal)];
        _searchBooks = restrictSearches ? _books.ToHashSet(StringComparer.Ordinal) : null;
        _timeProvider = timeProvider;
        _depth = depth;
        _k = k;
        _budget = budget;
        Steps = steps;
        Profile = profile;
        PromptId = prompt.Id;
        _system = prompt.Render(new Dictionary<string, string>
        {
            ["steps"] = steps.ToString(CultureInfo.InvariantCulture),
            ["calls"] = MaxCallsPerStep.ToString(CultureInfo.InvariantCulture),
        });
        Tools = Declarations(_books);
    }

    public string Name => $"agent {Profile} {PromptId} steps {Steps}";

    public string Profile { get; }

    public string PromptId { get; }

    public int Steps { get; }

    /// <summary>The tool declarations sent to the model.</summary>
    public IList<AITool> Tools { get; }

    /// <summary>The books the agent can search and read (the enum of the <c>book</c> argument).</summary>
    public IReadOnlyList<string> Books => _books;

    public Task<AgentResult> AnswerAsync(SearchQuery query, CancellationToken cancellationToken) =>
        AnswerAsync(query, AgentRunOptions.None, cancellationToken);

    /// <param name="query">The question.</param>
    /// <param name="runOptions">An observer and a token budget; <see cref="AgentRunOptions.None"/> is the lab's run.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <remarks>
    /// The run is a span <c>invoke_agent docsearch</c> (I19, GenAI semantic conventions) with a span <c>agent.round</c>
    /// per round of tool calls and an <c>execute_tool</c> span per <c>search</c> and <c>read</c>; the model calls are the
    /// GenAI spans of the chat client inside them. Nothing is recorded without a listener (the lab).
    /// </remarks>
    public async Task<AgentResult> AnswerAsync(SearchQuery query, AgentRunOptions runOptions, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        ArgumentNullException.ThrowIfNull(runOptions);
        if (runOptions.MaxInputTokens is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(runOptions), runOptions.MaxInputTokens, "The token budget must be positive.");
        }

        using var activity = PipelineTelemetry.Source.StartActivity("invoke_agent docsearch");
        activity?.SetTag("gen_ai.operation.name", "invoke_agent");
        activity?.SetTag("gen_ai.agent.name", "docsearch");
        activity?.SetTag("docsearch.agent.profile", Profile);
        activity?.SetTag("docsearch.agent.prompt", PromptId);
        activity?.SetTag("docsearch.agent.max_rounds", Steps);
        try
        {
            var result = await RunAsync(query, runOptions, cancellationToken).ConfigureAwait(false);
            if (activity is not null)
            {
                activity.SetTag("docsearch.agent.rounds", result.Trace.Steps);
                activity.SetTag("docsearch.agent.model_calls", result.Trace.ModelCalls.Count);
                activity.SetTag("docsearch.agent.tool_calls", result.Trace.ToolCalls.Count);
                activity.SetTag("docsearch.agent.limit_hit", result.Trace.LimitHit);
                activity.SetTag("gen_ai.usage.input_tokens", result.Answer.InputTokens);
                activity.SetTag("gen_ai.usage.output_tokens", result.Answer.OutputTokens);
                activity.SetTag("docsearch.answer.answerable", result.Answer.Answer.Answerable);
                activity.SetTag("docsearch.answer.failed", result.Answer.Failed);
            }

            return result;
        }
        catch (Exception ex)
        {
            PipelineTelemetry.Fail(activity, ex);
            throw;
        }
    }

    private async Task<AgentResult> RunAsync(SearchQuery query, AgentRunOptions runOptions, CancellationToken cancellationToken)
    {
        var observer = runOptions.Observer;
        var context = new AgentContext(_editions, O200kTokenCounter.Instance);
        List<ChatMessage> messages = [new(ChatRole.System, _system), new(ChatRole.User, $"Question: {query.Text}")];
        var modelCalls = new List<AgentModelCall>();
        var toolCalls = new List<AgentToolCall>();
        var problems = new List<string>();
        long input = 0, output = 0, cached = 0;
        var modelTime = TimeSpan.Zero;
        var toolTime = TimeSpan.Zero;
        var attempts = 0;
        GroundedAnswer? answer = null;
        IReadOnlyList<string> answerProblems = [];
        var step = 0;
        var limitHit = false;
        var budgetHit = false;

        while (answer is null)
        {
            if (step == Steps)
            {
                limitHit = true;
                break;
            }

            if (input >= runOptions.MaxInputTokens)
            {
                // The budget is checked after a round, so a run always gets its first model call.
                limitHit = budgetHit = true;
                problems.Add(BudgetProblem);
                break;
            }

            step++;
            using var round = PipelineTelemetry.Source.StartActivity("agent.round");
            round?.SetTag("docsearch.agent.round", step);
            var started = _timeProvider.GetTimestamp();
            var response = await _client.GetResponseAsync(messages, new ChatOptions { Tools = Tools, ToolMode = ChatToolMode.Auto }, cancellationToken).ConfigureAwait(false);
            var elapsed = _timeProvider.GetElapsedTime(started);
            modelTime += elapsed;
            input += response.Usage?.InputTokenCount ?? 0;
            output += response.Usage?.OutputTokenCount ?? 0;
            cached += response.Usage?.CachedInputTokenCount ?? 0;
            var calls = response.Messages.SelectMany(m => m.Contents).OfType<FunctionCallContent>().ToList();
            round?.SetTag("docsearch.agent.tool_calls", calls.Count);
            var text = response.Text.Trim();
            var modelCall = new AgentModelCall(
                step, "tools", response.Usage?.InputTokenCount ?? 0, response.Usage?.OutputTokenCount ?? 0, response.Usage?.CachedInputTokenCount ?? 0,
                Math.Round(elapsed.TotalMilliseconds, 3), text.Length == 0 ? null : text);
            modelCalls.Add(modelCall);
            if (observer is not null)
            {
                await observer.ModelCalledAsync(modelCall, cancellationToken).ConfigureAwait(false);
            }

            if (calls.Count == 0)
            {
                // A reply without tools is the answer.
                attempts = 1;
                var parsed = StructuredChat.TryParse<GroundedAnswer>(JsonPart(text), out var parseError);
                answerProblems = parsed is null ? [parseError] : LlmAnswerer.Check(parsed);
                if (answerProblems.Count == 0)
                {
                    answer = parsed;
                    break;
                }

                messages.Add(new ChatMessage(ChatRole.Assistant, text));
                messages.Add(new ChatMessage(
                    ChatRole.User,
                    "Your answer has problems:\n- " + string.Join("\n- ", answerProblems) + "\nAnswer again with only the complete JSON object."));
                break;
            }

            messages.Add(new ChatMessage(ChatRole.Assistant, [.. response.Messages.SelectMany(m => m.Contents).Where(c => c is TextContent or FunctionCallContent)]));
            var toolsStarted = _timeProvider.GetTimestamp();
            var results = await RunToolsAsync(query, step, calls, context, toolCalls, problems, observer, runOptions.CaptureContent, cancellationToken)
                .ConfigureAwait(false);
            toolTime += _timeProvider.GetElapsedTime(toolsStarted);
            messages.Add(new ChatMessage(ChatRole.Tool, [.. results]));
        }

        if (answer is null)
        {
            // The step limit, or a reply that was not a valid answer: ask for the answer without tools, with the schema.
            if (limitHit)
            {
                messages.Add(new ChatMessage(ChatRole.User, budgetHit ? BudgetNote : LimitNote));
            }

            var options = new ChatOptions { ResponseFormat = StructuredChat.FormatFor<GroundedAnswer>("answer", "The answer to the question with its citations.") };
            var started = _timeProvider.GetTimestamp();
            var final = await StructuredChat.GetAsync<GroundedAnswer>(_client, messages, options, LlmAnswerer.Check, cancellationToken).ConfigureAwait(false);
            var elapsed = _timeProvider.GetElapsedTime(started);
            modelTime += elapsed;
            input += final.InputTokens;
            output += final.OutputTokens;
            cached += final.CachedInputTokens;
            attempts += final.Attempts;
            var modelCall = new AgentModelCall(
                step + 1, "answer", final.InputTokens, final.OutputTokens, final.CachedInputTokens, Math.Round(elapsed.TotalMilliseconds, 3),
                final.RawText.Trim() is { Length: > 0 } raw ? raw : null);
            modelCalls.Add(modelCall);
            if (observer is not null)
            {
                await observer.ModelCalledAsync(modelCall, cancellationToken).ConfigureAwait(false);
            }
            answerProblems = final.Problems;
            answer = final.Value is { Answer: { } a } && !string.IsNullOrWhiteSpace(a) ? final.Value : null;
        }

        var usable = answer is not null;
        var grounded = usable
            ? answer! with { Citations = answer!.Citations ?? [], Language = answer.Language ?? "" }
            : new GroundedAnswer { Answerable = false, Answer = LlmAnswerer.FallbackAnswer, Citations = [], Language = "en" };
        problems.AddRange(answerProblems.Select(p => $"answer: {p}"));
        var result = new AnswerResult(grounded, problems, Math.Max(1, attempts), input, output, modelTime)
        {
            Failed = !usable,
            CachedInputTokens = Math.Min(input, cached),
        };
        var trace = new AgentTrace { Steps = toolCalls.Select(c => c.Step).Distinct().Count(), LimitHit = limitHit, ModelCalls = modelCalls, ToolCalls = toolCalls };
        return new AgentResult(context.ToAnswerContext(), result, trace, toolTime);
    }

    /// <summary>
    /// Runs the calls of one round: searches at the same time (each takes the retrieval pipeline's ~1 s), then the
    /// results are added to the context in the model's order, so "shown before" is decided the same way every run.
    /// </summary>
    private async Task<IReadOnlyList<AIContent>> RunToolsAsync(
        SearchQuery question, int step, IReadOnlyList<FunctionCallContent> calls, AgentContext context, List<AgentToolCall> trace, List<string> problems,
        IAgentObserver? observer, bool captureContent, CancellationToken cancellationToken)
    {
        var accepted = calls.Take(MaxCallsPerStep).ToList();
        var searches = await Task.WhenAll(accepted.Select((c, i) => SearchAsync(question, step, i, c, captureContent, cancellationToken))).ConfigureAwait(false);
        var results = new List<AIContent>();
        for (var i = 0; i < accepted.Count; i++)
        {
            var call = accepted[i];
            var arguments = JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>(), ArgumentJson);
            AgentToolResult outcome;
            var ms = 0.0;
            if (call.Exception is not null)
            {
                outcome = Error($"the arguments of {call.Name} are not valid JSON: {call.Exception.Message}");
            }
            else if (call.Name == AgentTools.Search)
            {
                var (ranked, error, elapsed, problem) = searches[i];
                ms = elapsed.TotalMilliseconds;
                outcome = error is not null ? Error(error) : context.AddSearch(ranked!, _k, _budget);
                if (problem is not null)
                {
                    problems.Add(problem);
                }
            }
            else if (call.Name == AgentTools.Read)
            {
                using var span = ToolSpan(call, step, arguments, captureContent);
                var id = Text(call.Arguments, "id");
                outcome = string.IsNullOrWhiteSpace(id)
                    ? Error("read needs \"id\": a paragraph id that a passage showed, e.g. oz/en/c04/p015.")
                    : Integer(call.Arguments, "n", 3) is { } n
                        ? context.AddRead(id, n)
                        : Error("\"n\" must be a whole number of paragraphs (negative: before the id).");
                span?.SetTag("docsearch.tool.passages", outcome.Passages.Count);
                span?.SetTag("docsearch.tool.tokens", outcome.Tokens);
                span?.SetTag("docsearch.tool.error", outcome.Error is not null);
            }
            else
            {
                outcome = Error($"there is no tool '{call.Name}'; the tools are search and read.");
            }

            await AddAsync(new AgentToolCall(step, call.Name, arguments, outcome.Passages, outcome.Tokens, Math.Round(ms, 3), outcome.Error)).ConfigureAwait(false);
            results.Add(new FunctionResultContent(call.CallId, outcome.Text));
        }

        foreach (var call in calls.Skip(MaxCallsPerStep))
        {
            var error = Invariant($"at most {MaxCallsPerStep} tool calls in one round; this call was not run, make it in the next round if you still need it.");
            await AddAsync(new AgentToolCall(step, call.Name, JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>(), ArgumentJson), [], 0, 0, error))
                .ConfigureAwait(false);
            results.Add(new FunctionResultContent(call.CallId, $"Error: {error}"));
        }

        return results;

        async ValueTask AddAsync(AgentToolCall call)
        {
            trace.Add(call);
            if (observer is not null)
            {
                await observer.ToolCalledAsync(call, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private async Task<(IReadOnlyList<Core.Chunking.Chunk>? Ranked, string? Error, TimeSpan Elapsed, string? Problem)> SearchAsync(
        SearchQuery question, int step, int index, FunctionCallContent call, bool captureContent, CancellationToken cancellationToken)
    {
        if (call.Name != AgentTools.Search || call.Exception is not null)
        {
            return (null, null, TimeSpan.Zero, null);
        }

        // The searches of a round run at the same time: each span is a child of the round, around its own retrieval.
        using var span = ToolSpan(call, step, captureContent ? JsonSerializer.Serialize(call.Arguments ?? new Dictionary<string, object?>(), ArgumentJson) : null, captureContent);
        var found = await SearchCoreAsync(question, step, index, call, cancellationToken).ConfigureAwait(false);
        span?.SetTag("docsearch.tool.passages", found.Ranked?.Count ?? 0);
        span?.SetTag("docsearch.tool.error", found.Error is not null);
        if (found.Problem is not null)
        {
            span?.SetTag("docsearch.tool.problem", true);
        }

        return found;
    }

    private async Task<(IReadOnlyList<Core.Chunking.Chunk>? Ranked, string? Error, TimeSpan Elapsed, string? Problem)> SearchCoreAsync(
        SearchQuery question, int step, int index, FunctionCallContent call, CancellationToken cancellationToken)
    {
        var text = Text(call.Arguments, "query")?.Trim();
        if (string.IsNullOrEmpty(text))
        {
            return (null, "search needs \"query\": the words to search for.", TimeSpan.Zero, null);
        }

        var book = Text(call.Arguments, "book")?.Trim();
        if (book is "" or "all" or "any")
        {
            book = null;
        }

        if (book is not null && !_books.Contains(book))
        {
            return (null, $"there is no book '{book}'; books: {string.Join(", ", _books)} (or leave \"book\" out).", TimeSpan.Zero, null);
        }

        var books = book is null ? _searchBooks : new HashSet<string>(StringComparer.Ordinal) { book };
        var query = new SearchQuery(Invariant($"{question.Id}#{step}.{index + 1}"), text, LanguageDetector.Detect(text), books);
        var started = _timeProvider.GetTimestamp();
        var result = await _retriever.SearchAsync(query, _depth, cancellationToken).ConfigureAwait(false);
        var problem = result.Problems is { Count: > 0 } list ? $"search: {string.Join("; ", list)}" : null;
        return ([.. result.Hits.Select(h => h.Chunk)], null, _timeProvider.GetElapsedTime(started), problem);
    }

    /// <summary>
    /// The JSON of a final reply. Without a response format the model often writes a line before it ("The passages
    /// answer it.") and fences the JSON (dev run of EXP-12: 15% of the answers): take the fenced block, or the text from
    /// the first <c>{</c> to the last <c>}</c>.
    /// </summary>
    public static string JsonPart(string text)
    {
        var fence = text.IndexOf("```", StringComparison.Ordinal);
        if (fence >= 0)
        {
            var start = text.IndexOf('\n', fence);
            var end = start < 0 ? -1 : text.IndexOf("```", start, StringComparison.Ordinal);
            if (end > start)
            {
                return text[(start + 1)..end].Trim();
            }
        }

        var open = text.IndexOf('{', StringComparison.Ordinal);
        var close = text.LastIndexOf('}');
        return open > 0 && close > open ? text[open..(close + 1)] : text;
    }

    /// <summary>An <c>execute_tool</c> span of a tool call (GenAI semantic conventions); the arguments only with content capture.</summary>
    private static Activity? ToolSpan(FunctionCallContent call, int step, string? arguments, bool captureContent)
    {
        var span = PipelineTelemetry.Source.StartActivity($"execute_tool {call.Name}");
        if (span is not null)
        {
            span.SetTag("gen_ai.operation.name", "execute_tool");
            span.SetTag("gen_ai.tool.name", call.Name);
            span.SetTag("gen_ai.tool.type", "function");
            span.SetTag("gen_ai.tool.call.id", call.CallId);
            span.SetTag("docsearch.agent.round", step);
            if (captureContent && arguments is not null)
            {
                span.SetTag("gen_ai.tool.call.arguments", arguments);
            }
        }

        return span;
    }

    private static AgentToolResult Error(string message) => new($"Error: {message}", [], 0, message);

    /// <summary>A string argument: a JSON string from the provider, or a plain value (tests, cached responses).</summary>
    internal static string? Text(IDictionary<string, object?>? arguments, string name) =>
        arguments is null || !arguments.TryGetValue(name, out var value) || value is null
            ? null
            : value switch
            {
                JsonElement { ValueKind: JsonValueKind.String } e => e.GetString(),
                JsonElement { ValueKind: JsonValueKind.Null } => null,
                JsonElement e => e.GetRawText(),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture),
            };

    /// <summary>An integer argument (numbers in strings accepted: small models quote them); the default when absent; null when invalid.</summary>
    internal static int? Integer(IDictionary<string, object?>? arguments, string name, int fallback)
    {
        var text = Text(arguments, name);
        return string.IsNullOrWhiteSpace(text)
            ? fallback
            : double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && value == Math.Floor(value) && Math.Abs(value) < 1000
                ? (int)value
                : null;
    }

    private static IList<AITool> Declarations(IReadOnlyList<string> books)
    {
        var search = JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new Dictionary<string, object>
            {
                ["query"] = new Dictionary<string, object> { ["type"] = "string", ["description"] = "What to search for, in English: names, things, places, events." },
                ["book"] = new Dictionary<string, object> { ["type"] = "string", ["enum"] = books, ["description"] = "Search only this book. Leave it out to search all books." },
            },
            ["required"] = new List<string> { "query" },
            ["additionalProperties"] = false,
        });
        var read = JsonSerializer.SerializeToElement(new Dictionary<string, object>
        {
            ["type"] = "object",
            ["properties"] = new Dictionary<string, object>
            {
                ["id"] = new Dictionary<string, object> { ["type"] = "string", ["description"] = "A paragraph id that a passage showed, e.g. oz/en/c04/p015." },
                ["n"] = new Dictionary<string, object>
                {
                    ["type"] = "integer",
                    ["description"] = Invariant($"How many paragraphs after the id to show (default 3, at most {AgentContext.MaxRead}); negative: paragraphs before it."),
                },
            },
            ["required"] = new List<string> { "id" },
            ["additionalProperties"] = false,
        });
        return
        [
            AIFunctionFactory.CreateDeclaration(AgentTools.Search, "Search the books. Returns the best matching passages that were not shown before, each paragraph with its id.", search),
            AIFunctionFactory.CreateDeclaration(AgentTools.Read, "Show a paragraph and the paragraphs after (or before) it in its chapter, each with its id.", read),
        ];
    }

    private static string Invariant(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);
}
