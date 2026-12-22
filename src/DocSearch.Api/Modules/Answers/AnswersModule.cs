using System.Diagnostics;
using System.Globalization;
using DocSearch.AI.Usage;
using DocSearch.Api.Hosting;
using DocSearch.Api.Modules.Search;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Answers;
using DocSearch.Infrastructure.Conversations;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Infrastructure.Search;
using DocSearch.Infrastructure.Telemetry;
using DocSearch.Infrastructure.Usage;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace DocSearch.Api.Modules.Answers;

/// <summary>
/// Answers module (spec 09 §4, I15): <c>POST /api/ask</c>, an answer with citations by the agent or single-shot RAG
/// (<see cref="AnswerService"/>). One endpoint, two forms: <c>Accept: text/event-stream</c> gets Server-Sent Events
/// (progress, then the answer), anything else the JSON <see cref="AskResponse"/>. Validation, an unknown conversation,
/// 429 and <c>indexNotReady</c> are Problem Details before any model call, for both forms; a failure after the stream
/// started is an <c>error</c> event. <c>Answers:TimeoutSeconds</c> bounds the whole request; a client that disconnects
/// cancels it. Every answer is a turn of a stored conversation (<see cref="ConversationStore"/>): a request without
/// <c>conversationId</c> starts one; a follow-up is first rewritten into a standalone question
/// (<see cref="AnswerService.RewriteAsync"/>), which is what the agent or RAG answers. The turn is stored when the answer
/// is complete, before the answer is sent: a request that fails or is cancelled before that stores nothing.
/// <para>
/// I19 (spec 13): the client of the request (<see cref="IClientIdResolver"/>, the <c>X-Client-Id</c> header until I18) and
/// the daily budgets are checked before any model call (429 <c>budgetExceeded</c>); the answer is a span
/// <c>ask {method}</c> with everything it calls inside, its AI usage is counted in an <see cref="AiUsageScope"/>, and the
/// turn stores what the request paid, its trace id and the client. Metrics: <see cref="ServiceMetrics"/>.
/// </para>
/// </summary>
public static partial class AnswersModule
{
    /// <summary>The <c>code</c> of each Problem Details response and <c>error</c> event of the answers.</summary>
    public static class Codes
    {
        public const string QuestionRequired = SearchModule.Codes.QuestionRequired;
        public const string QuestionTooLong = SearchModule.Codes.QuestionTooLong;
        public const string UnknownMethod = "unknownMethod";
        public const string UnknownBook = SearchModule.Codes.UnknownBook;
        public const string UnknownLanguage = "unknownLanguage";
        public const string ConversationNotFound = "conversationNotFound";
        public const string TooManyRequests = "tooManyRequests";
        public const string InvalidClientId = "invalidClientId";
        public const string BudgetExceeded = "budgetExceeded";
        public const string NoReadableDocuments = "noReadableDocuments";
        public const string IndexNotReady = SearchModule.Codes.IndexNotReady;
        public const string EmbeddingUnavailable = SearchModule.Codes.EmbeddingUnavailable;
        public const string AnswerModelUnavailable = "answerModelUnavailable";
        public const string AnswerTimeout = "answerTimeout";

        // Codes of the error event of a stream.
        public const string Timeout = "timeout";
        public const string AnswerFailed = "answerFailed";
        public const string Internal = "internal";
    }

    public static readonly IReadOnlyList<string> Languages = ["en", "ru", "sv"];

    public static IServiceCollection AddAnswersModule(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.TryAddSingleton<IClientIdResolver, HeaderClientIdResolver>();
        return services.AddAnswers(configuration).AddConversations().AddUsage(configuration);
    }

    public static IEndpointRouteBuilder MapAnswersEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.MapPost("/api/ask", AskAsync)
            .WithName("Ask")
            .WithTags("Answers")
            .WithSummary("Answer a question with citations: the agent or single-shot RAG, as JSON or as Server-Sent Events")
            .WithDescription(
                "Answers a question in English, Russian or Swedish with the service's pipeline: method agent (the default of "
                + "recommended.json: search and read tools over the service's search) or rag (one retrieval, then one answer). "
                + "Every valid citation is resolved to its paragraph text and offsets. With 'Accept: text/event-stream' the "
                + "response is a stream of events: started, rewrite (follow-ups), model / search / read while the agent works, "
                + "answer, citations, usage and done; a failure after the start is an error event (timeout, answerFailed, "
                + "embeddingUnavailable, internal). Without conversationId the answer starts a new conversation; with it the "
                + "question is a follow-up, rewritten into a standalone question with the last turns first; only the owner of a "
                + "conversation (the signed-in account or the anonymous visitor's cookie) may continue it. The answer uses only the "
                + "documents the visitor may read (spec 12). The daily budgets count the signed-in user, else the optional X-Client-Id "
                + "header (default anonymous). 400: invalid request (code questionRequired, questionTooLong, unknownMethod, "
                + "unknownBook, unknownLanguage, invalidClientId); 403: noReadableDocuments; 404: conversationNotFound; 429: "
                + "budgetExceeded (a daily budget is spent; Retry-After), tooManyRequests; 503: indexNotReady, "
                + "embeddingUnavailable, answerModelUnavailable; 504: answerTimeout.")
            .Accepts<AskRequest>("application/json")
            .Produces<AskResponse>(StatusCodes.Status200OK, "application/json", AskEventStream.ContentType)
            .AddOpenApiOperationTransformer((operation, _, _) =>
            {
                // The stream is not an AskResponse: a text of events (spec 09 §4).
                if (operation.Responses?.TryGetValue("200", out var ok) == true && ok.Content?.TryGetValue(AskEventStream.ContentType, out var stream) == true)
                {
                    stream.Schema = new OpenApiSchema
                    {
                        Type = JsonSchemaType.String,
                        Description = "Server-Sent Events: started, rewrite, model, search, read, answer, citations, usage, done; or error.",
                    };
                }

                return Task.CompletedTask;
            })
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable)
            .ProducesProblem(StatusCodes.Status504GatewayTimeout);
        return app;
    }

    private static async Task<IResult> AskAsync(
        AskRequest request,
        HttpContext http,
        AnswerService answers,
        IndexStatus status,
        DocSearchDbContext db,
        ConversationStore conversations,
        IOptions<AnswersOptions> options,
        IOptions<JsonOptions> json,
        TimeProvider timeProvider,
        ILoggerFactory loggers,
        IClientIdResolver clientIds,
        UsageStore usage,
        ServiceMetrics metrics,
        IOptions<TelemetryOptions> telemetry,
        SearchService search,
        Visitor visitor)
    {
        var started = timeProvider.GetTimestamp();
        var aborted = http.RequestAborted;
        var client = clientIds.Resolve(http);

        // I18 (spec 12): the documents the visitor may read. A book outside them is "unknown", as one that does not exist.
        var readable = await search.ReadableAsync(visitor.Scope, aborted);
        if (Validate(request, answers, readable.Books, client, out var input) is { } invalid)
        {
            return invalid;
        }

        if (readable.IsEmpty)
        {
            return Problem(
                StatusCodes.Status403Forbidden,
                Codes.NoReadableDocuments,
                "No document can be read.",
                visitor.UserId is null
                    ? "No document is public; sign in to ask about the documents you may read."
                    : "No document is shared with this account.");
        }

        // A follow-up reads the last turns of its conversation; without one, a new conversation starts with this turn.
        IReadOnlyList<ConversationTurn>? history = null;
        Guid conversationId;
        Guid owner;
        if (request.ConversationId is { } requested)
        {
            // I18: only the owner of a conversation (the account, or the anonymous cookie) may continue it.
            owner = visitor.ExistingOwnerId ?? Guid.Empty;
            if (Guid.TryParse(requested, out conversationId) && owner != Guid.Empty)
            {
                history = await conversations.HistoryAsync(owner, conversationId, options.Value.HistoryTurns, aborted);
            }

            if (history is null)
            {
                return ConversationNotFound(requested);
            }
        }
        else
        {
            owner = visitor.OwnerId();
            conversationId = conversations.NewId();
        }

        var turn = new AskTurn(conversationId, conversations.NewId(), history);

        // I19: the daily budgets, before any model call (spec 13 §4).
        if (await usage.CheckAsync(client.ClientId!, aborted) is { } refusal)
        {
            metrics.BudgetRefused(refusal.Scope);
            return BudgetExceeded(http, refusal, timeProvider);
        }

        using var slot = answers.TryStart();
        if (slot is null)
        {
            return Problem(
                StatusCodes.Status429TooManyRequests,
                Codes.TooManyRequests,
                "Too many answers in progress.",
                $"{options.Value.MaxConcurrent} answers are already running (Answers:MaxConcurrent); try again later.");
        }

        if (!await status.IsReadyAsync(db, aborted))
        {
            return Problem(
                StatusCodes.Status503ServiceUnavailable,
                Codes.IndexNotReady,
                "The search index is not ready.",
                $"The database holds no complete index of '{answers.Identity}' yet; import the books first (spec 09 §3).");
        }

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(options.Value.TimeoutSeconds), timeProvider);
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(aborted, timeout.Token);
        var logger = loggers.CreateLogger(typeof(AnswersModule).FullName!);
        var serializer = json.Value.SerializerOptions;
        var run = new AskRun(input, turn, answers, conversations, started, timeProvider)
        {
            Readable = readable,
            OwnerId = owner,
            ClientId = client.ClientId!,
            TraceId = Activity.Current is { } current && current.TraceId != default ? current.TraceId.ToHexString() : null,
            Metrics = metrics,
            Timeout = timeout,
            Aborted = aborted,
            CaptureContent = telemetry.Value.CaptureContent,
        };
        return AskEventStream.IsRequested(http.Request)
            ? await StreamAsync(http, run, serializer, timeout, logger, linked.Token)
            : await JsonAsync(run, timeout, linked.Token, aborted);
    }

    /// <summary>
    /// The 429 of a spent daily budget (spec 13 §4): which budget (<c>service</c> or <c>client</c>), its limit, today's
    /// spend and when the next UTC day starts; <c>Retry-After</c> in seconds until then.
    /// </summary>
    internal static Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult BudgetExceeded(HttpContext http, BudgetRefusal refusal, TimeProvider timeProvider)
    {
        var wait = Math.Max(1, (int)Math.Ceiling((refusal.ResetsAt - timeProvider.GetUtcNow()).TotalSeconds));
        http.Response.Headers.RetryAfter = wait.ToString(CultureInfo.InvariantCulture);
        var what = refusal.Scope == "service" ? "The service's" : "This client's";
        return TypedResults.Problem(
            statusCode: StatusCodes.Status429TooManyRequests,
            title: "The daily budget is spent.",
            detail: string.Create(
                CultureInfo.InvariantCulture,
                $"{what} daily budget of {refusal.LimitUsd} USD is spent ({refusal.SpentUsd} USD today); questions are answered again from {refusal.ResetsAt:yyyy-MM-dd HH:mm} UTC."),
            extensions: new Dictionary<string, object?>
            {
                ["code"] = Codes.BudgetExceeded,
                ["scope"] = refusal.Scope,
                ["limitUsd"] = refusal.LimitUsd,
                ["spentUsd"] = refusal.SpentUsd,
                ["resetsAt"] = refusal.ResetsAt,
            });
    }

    /// <summary>The 404 of a <c>conversationId</c> that is not a stored conversation (also one that is not a Guid).</summary>
    internal static Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult ConversationNotFound(string id) =>
        Problem(StatusCodes.Status404NotFound, Codes.ConversationNotFound, "The conversation was not found.", $"There is no conversation '{id}'.");

    private static async Task<IResult> JsonAsync(AskRun run, CancellationTokenSource timeout, CancellationToken cancellationToken, CancellationToken aborted)
    {
        try
        {
            return TypedResults.Ok(await run.AnswerAsync(stream: null, cancellationToken));
        }
        catch (EmbeddingUnavailableException ex)
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, Codes.EmbeddingUnavailable, "A query could not be embedded.", ex.Message);
        }
        catch (AnswerModelUnavailableException ex)
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, Codes.AnswerModelUnavailable, "The answer model could not be reached.", ex.Message);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested && !aborted.IsCancellationRequested)
        {
            return Problem(StatusCodes.Status504GatewayTimeout, Codes.AnswerTimeout, "The answer took too long.", TimeoutDetail);
        }
    }

    /// <summary>
    /// The event stream: <c>started</c>, the agent's progress, then <c>answer</c>, <c>citations</c>, <c>usage</c> and
    /// <c>done</c>. A failure after the start is one <c>error</c> event and the end of the stream; a client that went away
    /// gets nothing more.
    /// </summary>
    private static async Task<IResult> StreamAsync(
        HttpContext http, AskRun run, System.Text.Json.JsonSerializerOptions json, CancellationTokenSource timeout, ILogger logger, CancellationToken cancellationToken)
    {
        var aborted = http.RequestAborted;
        var stream = new AskEventStream(http.Response, json);
        AskErrorEvent? error = null;
        try
        {
            var input = run.Input;
            await stream.WriteAsync(
                "started",
                new AskStartedEvent(input.Question, input.Language, input.Method, run.Turn.ConversationId.ToString(), run.Turn.TurnId.ToString(), run.TraceId),
                cancellationToken);
            var response = await run.AnswerAsync(stream, cancellationToken);

            // The answer is complete and stored: the time limit no longer applies, only the client leaving stops the rest.
            await stream.WriteAsync("answer", response.Answer, aborted);
            await stream.WriteAsync("citations", new AskCitationsEvent(response.Citations, response.InvalidCitations, response.Uncited, response.Misquotes), aborted);
            var usage = response.Usage;
            await stream.WriteAsync(
                "usage",
                new AskUsageEvent(
                    usage.ModelCalls, usage.InputTokens, usage.OutputTokens, usage.CachedInputTokens, usage.CostUsd, response.Timings,
                    Math.Round(run.TimeProvider.GetElapsedTime(run.Started).TotalMilliseconds, 1), response.Problems, response.Paid),
                aborted);
            await stream.WriteAsync("done", new AskDoneEvent(), aborted);
        }
        catch (Exception) when (aborted.IsCancellationRequested)
        {
            // The client went away: the work is cancelled, and there is nobody to tell.
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            error = new AskErrorEvent(Codes.Timeout, TimeoutDetail);
        }
        catch (EmbeddingUnavailableException ex)
        {
            error = new AskErrorEvent(Codes.EmbeddingUnavailable, ex.Message);
        }
        catch (AnswerModelUnavailableException ex)
        {
            error = new AskErrorEvent(Codes.AnswerFailed, ex.Message);
        }
        catch (Exception ex)
        {
            LogStreamFailed(logger, ex);
            error = new AskErrorEvent(Codes.Internal, "The answer failed; see the service log.");
        }

        if (error is not null)
        {
            try
            {
                // The request's own token: the timeout must not stop the event that reports it.
                await stream.WriteAsync("error", error, aborted);
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException)
            {
                // The client went away meanwhile.
            }
        }

        return Results.Empty;
    }

    /// <summary>The request rules of spec 09 §4; the <c>code</c> is that of the first broken rule.</summary>
    private static Microsoft.AspNetCore.Http.HttpResults.ValidationProblem? Validate(
        AskRequest request, AnswerService answers, IReadOnlyList<string> readableBooks, ClientIdentity client, out AskInput input)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        string? code = null;
        void Fail(string field, string message, string errorCode)
        {
            errors[field] = [message];
            code ??= errorCode;
        }

        var question = request.Question?.Trim() ?? "";
        if (question.Length == 0)
        {
            Fail("question", "The question is required.", Codes.QuestionRequired);
        }
        else if (question.Length > SearchModule.MaxQuestionLength)
        {
            Fail("question", $"The question has {question.Length} characters; at most {SearchModule.MaxQuestionLength} are allowed.", Codes.QuestionTooLong);
        }

        var method = request.Method ?? answers.DefaultMethod;
        if (!answers.Methods.Contains(method, StringComparer.Ordinal))
        {
            Fail("method", $"Unknown method '{method}'. Methods: {string.Join(", ", answers.Methods)}.", Codes.UnknownMethod);
        }

        IReadOnlySet<string>? books = null;
        if (request.Books is { Count: > 0 } requested)
        {
            var unknown = requested.Where(b => !readableBooks.Contains(b, StringComparer.Ordinal)).ToList();
            if (unknown.Count > 0)
            {
                Fail(
                    "books",
                    $"Unknown book(s): {string.Join(", ", unknown.Select(b => $"'{b}'"))}. Books: {string.Join(", ", readableBooks)}.",
                    Codes.UnknownBook);
            }
            else
            {
                books = new HashSet<string>(requested, StringComparer.Ordinal);
            }
        }

        var language = request.Language;
        if (language is not null && !Languages.Contains(language, StringComparer.Ordinal))
        {
            Fail("language", $"Unknown language '{language}'. Languages: {string.Join(", ", Languages)}.", Codes.UnknownLanguage);
        }

        if (client.Error is { } clientError)
        {
            Fail(HeaderClientIdResolver.HeaderName, clientError, Codes.InvalidClientId);
        }

        input = new AskInput(question, language ?? (question.Length > 0 ? LanguageDetector.Detect(question) : "en"), method, books);
        return code is null
            ? null
            : TypedResults.ValidationProblem(errors, title: "The ask request is invalid.", extensions: new Dictionary<string, object?> { ["code"] = code });
    }

    private static Microsoft.AspNetCore.Http.HttpResults.ProblemHttpResult Problem(int status, string code, string title, string detail) =>
        TypedResults.Problem(statusCode: status, title: title, detail: detail, extensions: new Dictionary<string, object?> { ["code"] = code });

    private const string TimeoutDetail =
        "The request took longer than Answers:TimeoutSeconds; the calls made so far are in the AI cache.";

    /// <summary>
    /// The response of an answered turn: <paramref name="input"/> is the question as asked, <paramref name="rewrite"/>
    /// the rewrite of a follow-up (its call is added to the usage, its time to the timings, its problem to the problems).
    /// </summary>
    internal static AskResponse ToResponse(
        AskInput input, ServiceRewrite? rewrite, AskTurn turn, ServiceAnswer answer, AnswerService answers, TimeSpan elapsed, AiUsageSummary? paid = null,
        string? traceId = null)
    {
        var config = answer.Config;
        var grounded = answer.Answer.Answer;
        decimal? cost = answer.CostUsd is null && rewrite?.CostUsd is null ? null : (answer.CostUsd ?? 0) + (rewrite?.CostUsd ?? 0);
        IReadOnlyList<AnswerTiming> timings = rewrite is null ? answer.Timings : [new AnswerTiming("rewrite", rewrite.Elapsed), .. answer.Timings];
        IReadOnlyList<string> problems = rewrite?.Problem is { } rewriteProblem ? [rewriteProblem, .. answer.Problems] : answer.Problems;
        return new AskResponse(
            input.Question,
            input.Language,
            answer.Method,
            rewrite?.StandaloneQuestion,
            turn.ConversationId.ToString(),
            turn.TurnId.ToString(),
            new AskConfiguration(config.Name, answer.ConfigFile, answers.Identity.Chunking, answers.Identity.EmbeddingProfile, config.Answer!.Profile, config.Answer.Prompt ?? ""),
            new AskAnswer(grounded.Answerable, grounded.Answer, grounded.Language, answer.Answer.Failed),
            [.. answer.Citations.Select(c => new AskCitation(
                c.Id, c.Book, c.Edition, c.BookTitle, new AskChapter(c.ChapterId, c.ChapterNumber, c.ChapterTitle), c.Start, c.End, c.Text))],
            answer.Checked.Hallucinated,
            answer.Checked.Uncited,
            answer.Checked.Misquotes,
            [.. answer.Context.Passages.Select(p => new AskPassage(
                p.Number, p.Chunk.Id, p.Chunk.Edition, [.. p.Segments.Select(s => s.Paragraph.ToString()).Distinct(StringComparer.Ordinal)], p.Chunk.Start, p.Chunk.End,
                p.Tokens, p.Text))],
            [.. answer.Steps.Select(s => new AskStep(s.Step, s.Tool, s.Arguments, s.Passages, s.Tokens, Math.Round(s.Ms, 1), s.Error))],
            new AskUsage(
                answer.ModelCalls + (rewrite?.ModelCalls ?? 0),
                answer.Answer.InputTokens + (rewrite?.InputTokens ?? 0),
                answer.Answer.OutputTokens + (rewrite?.OutputTokens ?? 0),
                answer.Answer.CachedInputTokens + (rewrite?.CachedInputTokens ?? 0),
                cost),
            [.. timings.Select(t => new AskTiming(t.Stage, Math.Round(t.Elapsed.TotalMilliseconds, 1)))],
            Math.Round(elapsed.TotalMilliseconds, 1),
            problems.Count > 0 ? problems : null,
            paid is null ? null : new AskPaid(Math.Round(paid.PaidUsd, 8), paid.ProviderCalls, paid.CacheHits),
            traceId);
    }

    /// <summary>
    /// The conversation of a request: the ids the turn is stored under and, for a follow-up, the last turns the rewrite
    /// reads (null: the first turn of a new conversation).
    /// </summary>
    internal sealed record AskTurn(Guid ConversationId, Guid TurnId, IReadOnlyList<ConversationTurn>? History);

    /// <summary>
    /// One answered turn, the same for JSON and the stream: the rewrite of a follow-up (and its <c>rewrite</c> event),
    /// the answer of the standalone question, then the turn stored. The turn is stored with no cancellation once the
    /// answer is ready, before anything is sent, so an answer that was paid for is kept even if the client went away
    /// while it was sent; a request that fails or is cancelled before stores nothing.
    /// <para>
    /// I19: the run is the span <c>ask {method}</c> (the rewrite, the searches, the model calls and the SQL of the save
    /// inside), its AI calls are counted in an <see cref="AiUsageScope"/>, and the outcome goes to the metrics.
    /// </para>
    /// </summary>
    private sealed record AskRun(AskInput Input, AskTurn Turn, AnswerService Answers, ConversationStore Conversations, long Started, TimeProvider TimeProvider)
    {
        /// <summary>The documents the visitor may read (I18): the agent's tools and the RAG search see only these.</summary>
        public required ReadableSet Readable { get; init; }

        /// <summary>The owner of the conversation (I18): the account, or the anonymous visitor's cookie.</summary>
        public required Guid OwnerId { get; init; }

        /// <summary>Who asked (the budgets and the stored turn).</summary>
        public required string ClientId { get; init; }

        /// <summary>The trace of the request; null without tracing.</summary>
        public required string? TraceId { get; init; }

        public required ServiceMetrics Metrics { get; init; }

        /// <summary>The time limit of the request: a cancellation it caused is the outcome <c>timeout</c>.</summary>
        public required CancellationTokenSource Timeout { get; init; }

        /// <summary>The client's token: a cancellation it caused is the outcome <c>cancelled</c>.</summary>
        public required CancellationToken Aborted { get; init; }

        /// <summary>The span carries the question and the answer (Development only, <c>Telemetry:CaptureContent</c>).</summary>
        public required bool CaptureContent { get; init; }

        public async Task<AskResponse> AnswerAsync(AskEventStream? stream, CancellationToken cancellationToken)
        {
            using var usage = AiUsageScope.Begin();
            using var activity = PipelineTelemetry.Source.StartActivity($"ask {Input.Method}");
            if (activity is not null)
            {
                activity.SetTag("docsearch.ask.method", Input.Method);
                activity.SetTag("docsearch.ask.language", Input.Language);
                activity.SetTag("docsearch.ask.follow_up", Turn.History is not null);
                activity.SetTag("docsearch.conversation.id", Turn.ConversationId.ToString());
                activity.SetTag("docsearch.turn.id", Turn.TurnId.ToString());
                activity.SetTag("docsearch.client.id", ClientId);
                if (Input.Books is { Count: > 0 } books)
                {
                    activity.SetTag("docsearch.ask.books", string.Join(',', books.Order(StringComparer.Ordinal)));
                }

                if (CaptureContent)
                {
                    activity.SetTag("docsearch.ask.question", Input.Question);
                }
            }

            try
            {
                var (response, answer) = await AnswerCoreAsync(stream, usage, cancellationToken);
                var outcome = answer.Answer.Failed
                    ? ServiceMetrics.Outcomes.Failed
                    : answer.Answer.Answer.Answerable ? ServiceMetrics.Outcomes.Answered : ServiceMetrics.Outcomes.Refused;
                var paid = response.Paid!;
                Metrics.AnswerCompleted(Input.Method, outcome, TimeProvider.GetElapsedTime(Started), answer.ModelCalls, paid.Usd, answer.Steps);
                if (activity is not null)
                {
                    activity.SetTag("docsearch.answer.outcome", outcome);
                    activity.SetTag("docsearch.answer.answerable", response.Answer.Answerable);
                    activity.SetTag("docsearch.answer.citations", response.Citations.Count);
                    activity.SetTag("docsearch.answer.invalid_citations", response.InvalidCitations.Count);
                    activity.SetTag("docsearch.answer.model_calls", response.Usage.ModelCalls);
                    activity.SetTag("gen_ai.usage.input_tokens", response.Usage.InputTokens);
                    activity.SetTag("gen_ai.usage.output_tokens", response.Usage.OutputTokens);
                    activity.SetTag("docsearch.answer.cost_usd", (double)(response.Usage.CostUsd ?? 0));
                    activity.SetTag("docsearch.paid.usd", (double)paid.Usd);
                    activity.SetTag("docsearch.paid.provider_calls", paid.ProviderCalls);
                    activity.SetTag("docsearch.paid.cache_hits", paid.CacheHits);
                    if (response.Problems is { Count: > 0 } problems)
                    {
                        activity.SetTag("docsearch.answer.problems", problems.Count);
                    }

                    if (CaptureContent)
                    {
                        activity.SetTag("docsearch.answer.text", response.Answer.Text);
                        activity.SetTag("docsearch.ask.standalone_question", response.StandaloneQuestion);
                    }
                }

                return response;
            }
            catch (Exception ex)
            {
                var outcome = Outcome(ex);
                activity?.SetTag("docsearch.answer.outcome", outcome);
                PipelineTelemetry.Fail(activity, ex);
                Metrics.AnswerFailed(Input.Method, outcome, TimeProvider.GetElapsedTime(Started));
                throw;
            }
        }

        private async Task<(AskResponse Response, ServiceAnswer Answer)> AnswerCoreAsync(AskEventStream? stream, AiUsageScope usage, CancellationToken cancellationToken)
        {
            ServiceRewrite? rewrite = null;
            var answered = Input;
            if (Turn.History is { } history)
            {
                rewrite = await Answers.RewriteAsync(history, Input.Question, Input.Language, cancellationToken);
                if (stream is not null)
                {
                    await stream.WriteAsync("rewrite", new AskRewriteEvent(rewrite.StandaloneQuestion), cancellationToken);
                }

                if (rewrite.StandaloneQuestion is { } standalone)
                {
                    answered = Input with { Question = standalone };
                }
            }

            var answer = await Answers.AskAsync(answered, Readable, stream, cancellationToken);
            var paid = usage.Summary();
            var response = ToResponse(Input, rewrite, Turn, answer, Answers, TimeProvider.GetElapsedTime(Started), paid, TraceId);
            var tokens = response.Usage;
            await Conversations.SaveTurnAsync(
                new NewTurn(
                    Turn.ConversationId,
                    Turn.History is null,
                    Turn.TurnId,
                    Input.Question,
                    rewrite?.StandaloneQuestion,
                    Input.Language,
                    answer.Method,
                    response.Answer.Text,
                    response.Answer.Answerable,
                    [.. response.Citations.Select(c => c.Id)],
                    tokens.InputTokens,
                    tokens.OutputTokens,
                    tokens.CostUsd,
                    response.Paid!.Usd,
                    paid.ProviderCalls,
                    paid.CacheHits,
                    TraceId,
                    ClientId,
                    OwnerId),
                CancellationToken.None);
            return (response, answer);
        }

        /// <summary>The <c>outcome</c> of a failed answer: the error code the client gets, or <c>cancelled</c>.</summary>
        private string Outcome(Exception ex) => ex switch
        {
            EmbeddingUnavailableException => Codes.EmbeddingUnavailable,
            AnswerModelUnavailableException => Codes.AnswerModelUnavailable,
            OperationCanceledException when Timeout.IsCancellationRequested && !Aborted.IsCancellationRequested => Codes.Timeout,
            OperationCanceledException => ServiceMetrics.Outcomes.Cancelled,
            _ => Codes.Internal,
        };
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "An answer stream failed after it started")]
    private static partial void LogStreamFailed(ILogger logger, Exception exception);
}
