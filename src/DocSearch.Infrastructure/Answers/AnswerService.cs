using System.ClientModel;
using System.Collections.Concurrent;
using System.Text.Encodings.Web;
using System.Text.Json;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Search;
using DocSearch.Infrastructure.Telemetry;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Answers;

/// <summary>A question to answer, after the API's validation.</summary>
/// <param name="Question">The question as answered (trimmed).</param>
/// <param name="Language">The language of the question (<c>en</c>, <c>ru</c>, <c>sv</c>): given or detected; used by the answer checks.</param>
/// <param name="Method"><c>agent</c> or <c>rag</c>.</param>
/// <param name="Books">Book filter; null: all books.</param>
public sealed record AskInput(string Question, string Language, string Method, IReadOnlySet<string>? Books);

/// <summary>A valid citation of an answer, resolved to its paragraph in the service's editions.</summary>
public sealed record ResolvedCitation(
    string Id, string Book, string Edition, string BookTitle, string ChapterId, int ChapterNumber, string ChapterTitle, int Start, int End, string Text);

/// <summary>The time of one stage of an answer: <c>retrieve</c> and <c>answer</c> (RAG), <c>model</c> and <c>tools</c> (agent).</summary>
public sealed record AnswerTiming(string Stage, TimeSpan Elapsed);

/// <summary>An answer of the service with everything the API returns.</summary>
/// <param name="Method"><c>agent</c> or <c>rag</c>.</param>
/// <param name="Config">The configuration whose <c>answer</c> section ran (the main file, or the RAG file).</param>
/// <param name="ConfigFile">Its configured path.</param>
/// <param name="Context">What the model read: the RAG passages, or everything the agent's tools showed.</param>
/// <param name="Answer">The answer call(s): the answer, problems, tokens, time.</param>
/// <param name="Checked">The lab's citation and quote checks against the context.</param>
/// <param name="Citations">The valid citations, resolved, in order of first mention.</param>
/// <param name="Steps">The agent's tool calls; RAG: one <c>search</c> entry for its retrieval.</param>
/// <param name="Trace">The agent's trace; null for RAG.</param>
/// <param name="ModelCalls">Answer-model calls: the agent's model calls, or the RAG answer's attempts.</param>
/// <param name="CostUsd">The answer tokens priced with <c>AI:Pricing</c> of the profile's model; null without a price.</param>
/// <param name="Timings">Stage times.</param>
/// <param name="Problems">Retrieval and answer problems the run survived.</param>
public sealed record ServiceAnswer(
    string Method,
    PipelineConfig Config,
    string ConfigFile,
    AnswerContext Context,
    AnswerResult Answer,
    CheckedAnswer Checked,
    IReadOnlyList<ResolvedCitation> Citations,
    IReadOnlyList<AgentToolCall> Steps,
    AgentTrace? Trace,
    int ModelCalls,
    decimal? CostUsd,
    IReadOnlyList<AnswerTiming> Timings,
    IReadOnlyList<string> Problems);

/// <summary>
/// The rewrite of a follow-up (spec 09 §4 "Conversations"): the standalone question that was answered instead of the
/// follow-up (null when the model kept the question, or the rewrite failed), the problem of a failed rewrite, and the
/// cost of the call.
/// </summary>
/// <param name="StandaloneQuestion">The rewritten question; null: the follow-up is answered as asked.</param>
/// <param name="Problem"><c>rewrite: …</c> when the rewrite failed (an invalid answer, or the model could not be reached); null: none.</param>
/// <param name="ModelCalls">Calls of the rewrite model (0 when it could not be reached).</param>
/// <param name="InputTokens">Input tokens of the calls.</param>
/// <param name="OutputTokens">Output tokens of the calls.</param>
/// <param name="CachedInputTokens">Input tokens the provider read from its prompt cache.</param>
/// <param name="CostUsd">The tokens priced with <c>AI:Pricing</c>; null without a price.</param>
/// <param name="Elapsed">Time of the rewrite.</param>
public sealed record ServiceRewrite(
    string? StandaloneQuestion, string? Problem, int ModelCalls, long InputTokens, long OutputTokens, long CachedInputTokens, decimal? CostUsd, TimeSpan Elapsed);

/// <summary>The answer model could not be reached after the provider's retries (HTTP error, timeout, no key).</summary>
public sealed class AnswerModelUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);

/// <summary>
/// The answers of the service (spec 09 §4, "How the service answers"): the agent or single-shot RAG of the shared
/// <see cref="AnswerFactory"/>, over the <see cref="SearchService"/> pipeline. The agent's <c>search</c> tool and the
/// RAG retrieval are exactly the service's search (pgvector candidates, the configuration's reranker with the
/// fallback); <c>read</c>, the passage rendering and the citations use the editions the search loaded.
/// <para>
/// Parity (FR-S10): for the same question text and configuration this sends the model the lab's messages and tools
/// (<c>AnswerPipeline</c> of the lab: the same factory, the same context assembly, the same prompts), so answers the lab
/// has cached are cache hits. The query ids never enter a prompt or a cache key: they name a query only in the lab's
/// reports and in the oracle and random modes, which the service refuses.
/// </para>
/// </summary>
public sealed partial class AnswerService(
    ServicePipeline pipeline,
    SearchService search,
    IPipelineAi ai,
    IOptions<AnswersOptions> options,
    IOptions<TelemetryOptions> telemetry,
    TimeProvider timeProvider,
    ILogger<AnswerService> logger) : IDisposable
{
    /// <summary>The id of the service's queries; it reaches no prompt and no cache key.</summary>
    public const string QueryId = "api";

    private const int MaxProblemMessage = 200;

    private static readonly JsonSerializerOptions ArgumentJson = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly SemaphoreSlim _running = new(options.Value.MaxConcurrent, options.Value.MaxConcurrent);
    // The agents of the current search pipeline, per book filter; a new served set (I17) builds a new pipeline, whose
    // editions and books the agents' read tool and tool declarations use, so the agents are built again.
    private volatile AgentCache? _agents;

    // The answerers are built at first use, from concurrent requests: once each (each build creates HTTP clients).
    private readonly Lock _buildLock = new();
    private volatile LlmAnswerer? _rag;
    private volatile QuestionCondenser? _condenser;

    /// <summary>The method of a request without one: the main configuration's <c>answer.method</c>.</summary>
    public string DefaultMethod => pipeline.Config.Answer!.Method;

    /// <summary>The methods the service answers with: <c>agent</c> (when the main configuration is the agent) and <c>rag</c>.</summary>
    public IReadOnlyList<string> Methods =>
        DefaultMethod == AnswerMethods.Agent ? [AnswerMethods.Agent, AnswerMethods.Rag] : [AnswerMethods.Rag];

    /// <summary>Book ids the <c>books</c> filter accepts (those of the configuration's editions).</summary>
    public IReadOnlyList<string> Books => search.Books;

    public IndexIdentity Identity => search.Identity;

    /// <summary>The configuration whose answer section serves <paramref name="method"/>.</summary>
    public PipelineConfig ConfigFor(string method) => method == AnswerMethods.Rag ? pipeline.RagConfig : pipeline.Config;

    /// <summary>The configured path of that configuration.</summary>
    public string ConfigFileFor(string method) => method == AnswerMethods.Rag ? pipeline.RagConfigFile : pipeline.ConfigFile;

    /// <summary>
    /// A slot of <c>Answers:MaxConcurrent</c>, or null when all are taken (the request gets 429). Dispose it when the
    /// answer is done.
    /// </summary>
    public IDisposable? TryStart() => _running.Wait(0) ? new Slot(_running) : null;

    /// <summary>Answers a validated question. The observer sees each model and tool call (RAG: its one retrieval as a <c>search</c>).</summary>
    /// <exception cref="EmbeddingUnavailableException">The question, or a query of the agent, could not be embedded.</exception>
    /// <exception cref="AnswerModelUnavailableException">The answer model could not be reached.</exception>
    public async Task<ServiceAnswer> AskAsync(AskInput input, IAgentObserver? observer, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (!Methods.Contains(input.Method))
        {
            throw new ArgumentException($"The service does not answer with '{input.Method}'.", nameof(input));
        }

        var built = await search.GetPipelineAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var answer = input.Method == AnswerMethods.Agent
                ? await AgentAsync(input, built, observer, cancellationToken).ConfigureAwait(false)
                : await RagAsync(input, built, observer, cancellationToken).ConfigureAwait(false);
            LogAnswer(logger, answer.Method, answer.ModelCalls, answer.Answer.InputTokens, answer.Answer.OutputTokens, answer.CostUsd, answer.Problems.Count);
            return answer;
        }
        catch (Exception ex) when (IsModelFailure(ex, cancellationToken))
        {
            throw new AnswerModelUnavailableException(
                $"The answer model '{ConfigFor(input.Method).Answer!.Profile}' could not be reached: {ex.GetType().Name}: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Rewrites a follow-up into a standalone question with <c>query-condense</c> and the main configuration's answer
    /// profile (spec 09 §4 "Conversations"). Never fails for the model: an invalid answer or a model that cannot be
    /// reached gives the problem <c>rewrite: …</c>, and the caller answers the follow-up as asked.
    /// </summary>
    /// <param name="history">The last turns of the conversation, oldest first.</param>
    /// <param name="question">The follow-up as asked.</param>
    /// <param name="language">Its language.</param>
    /// <param name="cancellationToken">The request's token (client gone, time limit).</param>
    public async Task<ServiceRewrite> RewriteAsync(IReadOnlyList<ConversationTurn> history, string question, string language, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(history);
        var profile = pipeline.Config.Answer!.Profile;
        var started = timeProvider.GetTimestamp();

        // The span of the rewrite (I19): its model call is a child; the follow-up and the rewrite only with content capture.
        using var activity = PipelineTelemetry.Source.StartActivity("query.rewrite");
        activity?.SetTag("docsearch.rewrite.history_turns", history.Count);
        try
        {
            var condensed = await Condenser().CondenseAsync(history, question, language, cancellationToken).ConfigureAwait(false);
            activity?.SetTag("docsearch.rewrite.rewritten", condensed.Rewritten);
            activity?.SetTag("docsearch.rewrite.failed", condensed.Problem is not null);
            if (telemetry.Value.CaptureContent && condensed.Rewritten)
            {
                activity?.SetTag("docsearch.rewrite.question", condensed.Question);
            }

            var rewrite = new ServiceRewrite(
                condensed.Rewritten ? condensed.Question : null,
                condensed.Problem is null ? null : $"rewrite: {condensed.Problem}; the follow-up is answered as asked",
                condensed.Attempts,
                condensed.InputTokens,
                condensed.OutputTokens,
                condensed.CachedInputTokens,
                Cost(profile, condensed.InputTokens, condensed.OutputTokens, condensed.CachedInputTokens),
                condensed.Elapsed);
            LogRewrite(logger, condensed.Attempts, rewrite.StandaloneQuestion is not null, rewrite.Problem);
            return rewrite;
        }
        catch (Exception ex) when (ex is AnswerModelUnavailableException || IsModelFailure(ex, cancellationToken))
        {
            var message = ex.Message.ReplaceLineEndings(" ");
            if (message.Length > MaxProblemMessage)
            {
                message = message[..MaxProblemMessage] + "…";
            }

            var problem = $"rewrite: {FallbackReranker.Unavailable} ({ex.GetType().Name}: {message}); the follow-up is answered as asked";
            PipelineTelemetry.Fail(activity, ex);
            activity?.SetTag("docsearch.rewrite.failed", true);
            LogRewrite(logger, 0, false, problem);
            return new ServiceRewrite(null, problem, 0, 0, 0, 0, null, timeProvider.GetElapsedTime(started));
        }
    }

    public void Dispose() => _running.Dispose();

    /// <summary>
    /// The RAG of the lab's <c>AnswerPipeline.AskAsync</c>: the configuration's retrieval over the full depth, the top
    /// <c>k</c> chunks assembled within the context budget, one answer call, the checks.
    /// </summary>
    private async Task<ServiceAnswer> RagAsync(AskInput input, SearchPipeline built, IAgentObserver? observer, CancellationToken cancellationToken)
    {
        var config = pipeline.RagConfig;
        var answerConfig = config.Answer!;
        var editions = built.Editions.ToDictionary(e => e.Id, StringComparer.Ordinal);
        var query = new SearchQuery(QueryId, input.Question, input.Language, input.Books);

        var started = timeProvider.GetTimestamp();
        var retrieval = await built.Retriever.SearchAsync(query, config.Retrieval.Depth, cancellationToken).ConfigureAwait(false);
        var context = ContextAssembler.Assemble(
            [.. retrieval.Hits.Select(h => h.Chunk)], editions.GetValueOrDefault, config.Retrieval.K, answerConfig.ContextBudget!.Value, answerConfig.Order!,
            O200kTokenCounter.Instance, answerConfig.Neighbors ?? 0);
        var retrieveTime = timeProvider.GetElapsedTime(started);

        var arguments = new Dictionary<string, object> { ["query"] = input.Question };
        if (input.Books is { Count: > 0 } books)
        {
            arguments["books"] = books.Order(StringComparer.Ordinal).ToList();
        }

        var step = new AgentToolCall(
            1, AgentTools.Search, JsonSerializer.Serialize(arguments, ArgumentJson), [.. context.Passages.Select(p => p.Chunk.Id)], context.Tokens,
            Math.Round(retrieveTime.TotalMilliseconds, 3));
        if (observer is not null)
        {
            await observer.ToolCalledAsync(step, cancellationToken).ConfigureAwait(false);
        }

        var answer = await RagAnswerer().AnswerAsync(input.Question, context, cancellationToken).ConfigureAwait(false);
        var check = AnswerChecks.Check(answer.Answer, context, input.Language);
        return new ServiceAnswer(
            AnswerMethods.Rag,
            config,
            pipeline.RagConfigFile,
            context,
            answer,
            check,
            Resolve(check.Citations, editions),
            [step],
            null,
            answer.Attempts,
            Cost(answerConfig.Profile, answer),
            [new AnswerTiming("retrieve", retrieveTime), new AnswerTiming("answer", answer.Elapsed)],
            [.. retrieval.Problems ?? [], .. answer.Problems]);
    }

    /// <summary>The agent of the lab's <c>AnswerPipeline.AskAsync</c>, watched by the observer, with the step cap and the token budget.</summary>
    private async Task<ServiceAnswer> AgentAsync(AskInput input, SearchPipeline built, IAgentObserver? observer, CancellationToken cancellationToken)
    {
        var config = pipeline.Config;
        var agent = Agent(built, input.Books);
        var query = new SearchQuery(QueryId, input.Question, input.Language);
        var run = new AgentRunOptions { Observer = observer, MaxInputTokens = options.Value.MaxInputTokens, CaptureContent = telemetry.Value.CaptureContent };
        var result = await agent.AnswerAsync(query, run, cancellationToken).ConfigureAwait(false);
        var check = AnswerChecks.Check(result.Answer.Answer, result.Context, input.Language);
        return new ServiceAnswer(
            AnswerMethods.Agent,
            config,
            pipeline.ConfigFile,
            result.Context,
            result.Answer,
            check,
            Resolve(check.Citations, built.Editions.ToDictionary(e => e.Id, StringComparer.Ordinal)),
            result.Trace.ToolCalls,
            result.Trace,
            result.Trace.ModelCalls.Count,
            Cost(config.Answer!.Profile, result.Answer),
            [new AnswerTiming("model", result.Answer.Elapsed), new AnswerTiming("tools", result.ToolTime)],
            result.Answer.Problems);
    }

    /// <summary>
    /// The agent for a book filter, built once per filter. Without a filter (or with every book) it is the lab's agent:
    /// the same tool declarations and system prompt, so the same cache keys. A filter changes the declarations (the
    /// <c>book</c> enum), so such answers do not share the lab's cache (spec 09 §4).
    /// </summary>
    private AgentAnswerer Agent(SearchPipeline built, IReadOnlySet<string>? books)
    {
        var all = books is null || built.Editions.Select(e => e.Book).All(books.Contains);
        var key = all ? "" : string.Join(',', books!.Order(StringComparer.Ordinal));
        if (_agents is { } cache && ReferenceEquals(cache.Built, built) && cache.Agents.TryGetValue(key, out var agent))
        {
            return agent;
        }

        lock (_buildLock)
        {
            if (_agents is not { } current || !ReferenceEquals(current.Built, built))
            {
                _agents = current = new AgentCache(built, new ConcurrentDictionary<string, AgentAnswerer>(StringComparer.Ordinal));
            }

            return current.Agents.GetOrAdd(key, _ => Create(() => AnswerFactory.CreateAgent(
                pipeline.Config, ai, built.Retriever, built.Editions, timeProvider, all ? null : books, options.Value.MaxSteps)));
        }
    }

    private LlmAnswerer RagAnswerer()
    {
        if (_rag is { } rag)
        {
            return rag;
        }

        lock (_buildLock)
        {
            return _rag ??= Create(() => AnswerFactory.CreateAnswerer(pipeline.RagConfig, ai, timeProvider));
        }
    }

    private QuestionCondenser Condenser()
    {
        if (_condenser is { } condenser)
        {
            return condenser;
        }

        lock (_buildLock)
        {
            return _condenser ??= Create(() => AnswerFactory.CreateCondenser(pipeline.Config, ai, timeProvider));
        }
    }

    private static T Create<T>(Func<T> create)
    {
        try
        {
            return create();
        }
        catch (InvalidOperationException ex)
        {
            // A missing provider key is reported when a client is created (AiOptionsValidator.CheckApiKey).
            throw new AnswerModelUnavailableException($"The answer model's client could not be created: {ex.Message}", ex);
        }
    }

    private decimal? Cost(string profile, AnswerResult answer) => Cost(profile, answer.InputTokens, answer.OutputTokens, answer.CachedInputTokens);

    private decimal? Cost(string profile, long inputTokens, long outputTokens, long cachedInputTokens)
    {
        var aiOptions = ai.Providers.Options;
        var model = aiOptions.ChatProfiles.TryGetValue(profile, out var chat) ? chat.Model : null;
        return model is not null && aiOptions.FindPricing(model) is { } price
            ? Math.Round(price.Estimate(inputTokens, outputTokens, cachedInputTokens), 6)
            : null;
    }

    private static List<ResolvedCitation> Resolve(IReadOnlyList<string> citations, Dictionary<string, Edition> editions)
    {
        var resolved = new List<ResolvedCitation>();
        foreach (var id in citations)
        {
            // A valid citation was in the context, so it is a paragraph of an edition of the configuration.
            if (!ParagraphId.TryParse(id, out var paragraphId)
                || !editions.TryGetValue(paragraphId.Edition, out var edition)
                || edition.FindParagraph(paragraphId) is not { } paragraph)
            {
                continue;
            }

            var chapter = edition.GetChapter(paragraph);
            resolved.Add(new ResolvedCitation(
                paragraph.Id.ToString(), paragraphId.Book, edition.Id, edition.Title, paragraphId.ChapterId, chapter.Number, chapter.Title,
                paragraph.Start, paragraph.End, paragraph.Text));
        }

        return resolved;
    }

    /// <summary>
    /// A failure of the answer model: an HTTP error or a timeout after the provider's retries (the OpenAI client throws
    /// <see cref="ClientResultException"/> for an HTTP error status). A cancellation of the request is not one, and an
    /// embedding failure has its own exception.
    /// </summary>
    internal static bool IsModelFailure(Exception ex, CancellationToken cancellationToken) =>
        ex is HttpRequestException or TimeoutException or ClientResultException
        || (ex is OperationCanceledException && !cancellationToken.IsCancellationRequested);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Answer {Method}: {ModelCalls} model calls, {InputTokens} input / {OutputTokens} output tokens, ${CostUsd}, {Problems} problems")]
    private static partial void LogAnswer(ILogger logger, string method, int modelCalls, long inputTokens, long outputTokens, decimal? costUsd, int problems);

    [LoggerMessage(Level = LogLevel.Information, Message = "Follow-up rewrite: {ModelCalls} model calls, rewritten {Rewritten}, problem {Problem}")]
    private static partial void LogRewrite(ILogger logger, int modelCalls, bool rewritten, string? problem);

    /// <summary>The agents built over one search pipeline, per book filter.</summary>
    private sealed record AgentCache(SearchPipeline Built, ConcurrentDictionary<string, AgentAnswerer> Agents);

    private sealed class Slot(SemaphoreSlim semaphore) : IDisposable
    {
        private int _released;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _released, 1) == 0)
            {
                semaphore.Release();
            }
        }
    }
}

/// <summary>Registers the answers (spec 09 §4).</summary>
public static class AnswersSetup
{
    /// <summary>The <c>Answers</c> options (validated at startup) and <see cref="AnswerService"/>. Needs <c>AddSearch</c>.</summary>
    public static IServiceCollection AddAnswers(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<AnswersOptions>().Bind(configuration.GetSection(AnswersOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<AnswersOptions>, AnswersOptions.Validation>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<AnswerService>();
        return services;
    }
}
