using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using DocSearch.Core.Answering;
using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Answering;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;

namespace DocSearch.Lab.Eval;

/// <summary>
/// The configuration a service reports with every answer (spec 09 §4): what <c>lab eval answers --api</c> checks
/// against the <c>-c</c> configuration and writes into the report.
/// </summary>
public sealed record ApiAnswerConfiguration(string Name, string File, string Chunking, string Embedding, string AnswerProfile, string Prompt);

/// <summary>The service a run answered through (<c>--api</c>): its base URL, the method asked for and the configuration it reported.</summary>
public sealed record ApiAnswerRun(string Url, string Method, ApiAnswerConfiguration Configuration);

/// <summary>
/// Answers each question through <c>POST {url}/api/ask</c> of the service (spec 09 §6, the answer parity of I15) and
/// rebuilds an <see cref="AskResult"/> from the JSON response, so the lab checks, scores and judges it like an
/// in-memory answer: the context from <c>passages</c> (search passages are the lab's chunks by id, <c>read</c> passages
/// are rebuilt from their paragraphs as <see cref="AgentContext.ReadPassage"/> builds them), the agent's tool calls
/// from <c>steps</c>, the answer, the tokens and the stage times.
/// </summary>
/// <remarks>
/// The request is <c>{ question, method, language }</c>: the configuration's method (<c>agent</c> or <c>rag</c>), the
/// golden language, no book filter (an agent with a filter has other tool declarations, so other cache keys) and no
/// conversation. The first response must name the expected configuration (name, chunking, embedding, answer profile,
/// prompt); every passage must be one the lab renders to the same text, or the service's index or editions differ and
/// the run stops. The JSON has no per-call detail of the agent's model calls: the rebuilt trace has one model call per
/// call the service counted (<c>usage.modelCalls</c>), with its round and kind but no tokens or time.
/// </remarks>
public sealed class ApiAnswerer(
    HttpClient http, string url, PipelineConfig config, string chunking, Func<string, Chunk?> chunks, Func<string, Edition?> editions, TimeProvider timeProvider)
{
    /// <summary>Attempts of a request the service refuses with 429 (its <c>Answers:MaxConcurrent</c> is reached).</summary>
    private const int BusyAttempts = 10;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Uri _endpoint = new(url.TrimEnd('/') + "/api/ask", UriKind.Absolute);
    private readonly AnswerConfig _answer = config.Answer ?? throw new ArgumentException($"Configuration '{config.Name}' has no 'answer' section.", nameof(config));
    private readonly object _lock = new();
    private ApiAnswerConfiguration? _configuration;

    /// <summary>The method sent with every question: the configuration's.</summary>
    public string Method => _answer.Method;

    /// <summary>The configuration of the first response; null before it.</summary>
    public ApiAnswerConfiguration? Configuration
    {
        get
        {
            lock (_lock)
            {
                return _configuration;
            }
        }
    }

    public async Task<AskResult> AskAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var started = timeProvider.GetTimestamp();
        var body = await PostAsync(query, cancellationToken).ConfigureAwait(false);
        var roundTrip = timeProvider.GetElapsedTime(started);
        Check(body.Configuration);
        if (body.Method != Method)
        {
            throw new InvalidDataException($"POST {_endpoint} ({query.Id}): the service answered with '{body.Method}', not '{Method}'.");
        }

        var context = Context(body.Passages, query.Id);
        var problems = new List<string>(body.Problems ?? []);
        var cited = body.Citations.Select(c => c.Id).Concat(body.InvalidCitations).ToList();
        var grounded = new GroundedAnswer { Answerable = body.Answer.Answerable, Answer = body.Answer.Text, Citations = cited, Language = body.Answer.Language };
        var checkedAnswer = AnswerChecks.Check(grounded, context, query.Language);
        if (!checkedAnswer.Citations.SequenceEqual(body.Citations.Select(c => c.Id), StringComparer.Ordinal)
            || !checkedAnswer.Hallucinated.SequenceEqual(body.InvalidCitations, StringComparer.Ordinal)
            || checkedAnswer.Uncited != body.Uncited
            || !checkedAnswer.Misquotes.SequenceEqual(body.Misquotes, StringComparer.Ordinal))
        {
            // Scored with the lab's checks over the rebuilt context, as an in-memory answer; the difference is shown.
            problems.Add("api: the service's citation checks differ from the lab's");
        }

        var timings = body.Timings.ToDictionary(t => t.Stage, t => TimeSpan.FromMilliseconds(t.Ms), StringComparer.Ordinal);
        var agent = Method == AnswerMethods.Agent;
        var trace = agent ? Trace(body, problems) : null;
        var attempts = agent ? Math.Max(1, body.Usage.ModelCalls - trace!.Steps) : Math.Max(1, body.Usage.ModelCalls);
        var answer = new AnswerResult(
            grounded, problems, attempts, body.Usage.InputTokens, body.Usage.OutputTokens, timings.GetValueOrDefault(agent ? "model" : "answer"))
        {
            Failed = body.Answer.Failed,
            CachedInputTokens = body.Usage.CachedInputTokens,
        };

        // The retrieval of RAG and the transport as stages; the hits stay in the service (the passages are the context).
        List<StageTiming> stages = [.. timings.Where(t => t.Key == "retrieve").Select(t => new StageTiming(t.Key, t.Value))];
        stages.Add(new StageTiming("http", TimeSpan.FromMilliseconds(Math.Max(0, roundTrip.TotalMilliseconds - body.TotalMs))));
        return new AskResult(new RetrievalResult([], stages), context, answer, checkedAnswer)
        {
            Agent = trace,
            ToolTime = agent ? timings.GetValueOrDefault("tools") : null,
        };
    }

    private async Task<AskResponse> PostAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        var books = query.Books?.Order(StringComparer.Ordinal).ToList();
        for (var attempt = 1; ; attempt++)
        {
            HttpResponseMessage response;
            try
            {
                response = await http.PostAsJsonAsync(_endpoint, new AskRequest(query.Text, Method, query.Language, books), Json, cancellationToken).ConfigureAwait(false);
            }
            catch (HttpRequestException ex)
            {
                throw new HttpRequestException($"POST {_endpoint}: {ex.Message} Is the API running (dotnet run --project src/DocSearch.AppHost)?", ex);
            }

            using (response)
            {
                if (response.StatusCode == HttpStatusCode.TooManyRequests && attempt < BusyAttempts)
                {
                    // More questions at once than the service's Answers:MaxConcurrent: wait and ask again.
                    await Task.Delay(TimeSpan.FromSeconds(attempt), timeProvider, cancellationToken).ConfigureAwait(false);
                    continue;
                }

                if (!response.IsSuccessStatusCode)
                {
                    var problem = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                    throw new HttpRequestException($"POST {_endpoint} ({query.Id}): {(int)response.StatusCode} {response.ReasonPhrase}: {problem}", null, response.StatusCode);
                }

                return await response.Content.ReadFromJsonAsync<AskResponse>(Json, cancellationToken).ConfigureAwait(false)
                    ?? throw new InvalidDataException($"POST {_endpoint} ({query.Id}): empty response.");
            }
        }
    }

    /// <summary>Refuses a service that answers with another configuration: its answers would not be comparable.</summary>
    private void Check(ApiAnswerConfiguration? reported)
    {
        lock (_lock)
        {
            if (_configuration is not null && reported == _configuration)
            {
                return;
            }

            if (reported is null)
            {
                throw new InvalidDataException($"POST {_endpoint}: the response names no configuration.");
            }

            var differences = new List<string>();
            void Compare(string what, string actual, string? expected, StringComparison comparison = StringComparison.Ordinal)
            {
                if (!string.Equals(actual, expected, comparison))
                {
                    differences.Add($"{what} '{actual}', expected '{expected ?? "none"}'");
                }
            }

            Compare("name", reported.Name, config.Name);
            Compare("chunking", reported.Chunking, chunking);
            Compare("embedding", reported.Embedding, config.Index.Embedding, StringComparison.OrdinalIgnoreCase);
            Compare("answer profile", reported.AnswerProfile, _answer.Profile);
            Compare("prompt", reported.Prompt, _answer.Prompt);
            if (differences.Count > 0)
            {
                throw new ArgumentException($"The API at {url} answers '{Method}' with another configuration ({reported.File}): {string.Join("; ", differences)}.");
            }

            _configuration = reported;
        }
    }

    /// <summary>
    /// The context the model read, rebuilt from the lab's chunks and editions and checked against the service's text of
    /// every passage. A passage shows the pieces of its chunk's paragraphs that were not shown before; which ones is in
    /// its <c>paragraphIds</c>.
    /// </summary>
    private AnswerContext Context(IReadOnlyList<AskPassage> shown, string queryId)
    {
        var neighbors = _answer.Method == AnswerMethods.Rag ? _answer.Neighbors ?? 0 : 0;
        var passages = new List<Passage>();
        foreach (var p in shown.OrderBy(p => p.Number))
        {
            var edition = editions(p.Edition)
                ?? throw new InvalidDataException($"The API's passage {p.ChunkId} for {queryId} is from edition {p.Edition}, which the lab's corpus does not have.");
            var ids = p.ParagraphIds.ToHashSet(StringComparer.Ordinal);
            Chunk chunk;
            IReadOnlyList<PassageSegment> segments;
            if (p.ChunkId.StartsWith("read:", StringComparison.Ordinal))
            {
                var paragraphs = p.ParagraphIds
                    .Select(id => ParagraphId.TryParse(id, out var pid) ? edition.FindParagraph(pid) : null)
                    .ToList();
                if (paragraphs.Count == 0 || paragraphs.Any(x => x is null))
                {
                    throw new InvalidDataException($"The API's read passage {p.ChunkId} for {queryId} names paragraphs that {p.Edition} does not have.");
                }

                (chunk, segments) = AgentContext.ReadPassage(edition, edition.GetChapter(paragraphs[0]!), [.. paragraphs.Select(x => x!)]);
            }
            else
            {
                chunk = chunks(p.ChunkId)
                    ?? throw new InvalidDataException($"The API returned chunk {p.ChunkId} for {queryId}, which the lab's chunking ({chunking}) does not have: the API's index differs.");
                segments = [.. ContextAssembler.Segments(chunk, edition, neighbors).Where(s => ids.Contains(s.Paragraph.ToString()))];
            }

            if (chunk.Id != p.ChunkId || chunk.Edition != p.Edition || chunk.Start != p.Start || chunk.End != p.End)
            {
                throw new InvalidDataException(
                    $"The API's passage {p.ChunkId} for {queryId} is {p.Edition} {p.Start}..{p.End}, the lab's {chunk.Id} {chunk.Edition} {chunk.Start}..{chunk.End}: the API's index differs.");
            }

            var text = ContextAssembler.RenderPassage(p.Number, edition, chunk, segments);
            if (text != p.Text)
            {
                throw new InvalidDataException(
                    $"The API's passage {p.Number} ({p.ChunkId}) for {queryId} is not the text the lab renders from its paragraphs {string.Join(", ", p.ParagraphIds)}: the API's editions differ.");
            }

            passages.Add(new Passage(p.Number, chunk, p.Number, edition.Title, edition.Chapters[chunk.Chapter - 1].Title, segments, text, O200kTokenCounter.Instance.CountTokens(text)));
        }

        var tokens = passages.Sum(p => p.Tokens);
        return _answer.Method == AnswerMethods.Rag
            ? new AnswerContext(passages, tokens, _answer.ContextBudget ?? tokens, _answer.Order ?? PassageOrders.Rank)
            : new AnswerContext(passages, tokens, tokens, PassageOrders.Rank);
    }

    /// <summary>
    /// The agent's trace from <c>steps</c>: the tool calls as the service ran them; rounds as the agent counts them; the
    /// limit hit when the rounds reached the configuration's steps or the token budget stopped the agent; the model calls
    /// by their round and kind as <see cref="AgentAnswerer"/> makes them (rounds with tools, then the reply that was the
    /// answer or, after the limit or an invalid reply, the answer call).
    /// </summary>
    private AgentTrace Trace(AskResponse body, IReadOnlyList<string> problems)
    {
        var toolCalls = body.Steps.Select(s => new AgentToolCall(s.Step, s.Tool, s.Arguments, s.Passages, s.Tokens, s.Ms, s.Error)).ToList();
        var rounds = toolCalls.Select(c => c.Step).Distinct().Count();
        var limitHit = rounds >= (_answer.Steps ?? int.MaxValue) || problems.Contains(AgentAnswerer.BudgetProblem);
        var modelCalls = Enumerable.Range(1, rounds).Select(step => new AgentModelCall(step, "tools", 0, 0, 0, 0, null)).ToList();
        var rest = Math.Max(1, body.Usage.ModelCalls - rounds);
        if (limitHit)
        {
            modelCalls.Add(new AgentModelCall(rounds + 1, "answer", 0, 0, 0, 0, null));
        }
        else
        {
            modelCalls.Add(new AgentModelCall(rounds + 1, "tools", 0, 0, 0, 0, null));
            if (rest > 1)
            {
                modelCalls.Add(new AgentModelCall(rounds + 2, "answer", 0, 0, 0, 0, null));
            }
        }

        return new AgentTrace { Steps = rounds, LimitHit = limitHit, ModelCalls = modelCalls, ToolCalls = toolCalls };
    }

    // The JSON of POST /api/ask that the lab reads (the API's contracts, spec 09 §4; the lab does not reference the API).
    private sealed record AskRequest(string Question, string Method, string Language, IReadOnlyList<string>? Books);

    private sealed record AskAnswer(bool Answerable, string Text, string Language, bool Failed);

    private sealed record AskCitation(string Id);

    private sealed record AskPassage(int Number, string ChunkId, string Edition, IReadOnlyList<string> ParagraphIds, int Start, int End, int Tokens, string Text);

    private sealed record AskStep(int Step, string Tool, string Arguments, IReadOnlyList<string> Passages, int Tokens, double Ms, string? Error);

    private sealed record AskUsage(int ModelCalls, long InputTokens, long OutputTokens, long CachedInputTokens, decimal? CostUsd);

    private sealed record AskTiming(string Stage, double Ms);

    private sealed record AskResponse(
        string Method,
        ApiAnswerConfiguration? Configuration,
        AskAnswer Answer,
        IReadOnlyList<AskCitation> Citations,
        IReadOnlyList<string> InvalidCitations,
        bool Uncited,
        IReadOnlyList<string> Misquotes,
        IReadOnlyList<AskPassage> Passages,
        IReadOnlyList<AskStep> Steps,
        AskUsage Usage,
        IReadOnlyList<AskTiming> Timings,
        double TotalMs,
        IReadOnlyList<string>? Problems);
}
