using System.Security.Cryptography;
using System.Text;
using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Pipeline;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;

namespace DocSearch.Lab.Answering;

/// <summary>One question through the whole pipeline: what was retrieved, the passages, the answer and its checks.</summary>
public sealed record AskResult(RetrievalResult? Retrieval, AnswerContext Context, AnswerResult Answer, CheckedAnswer Checked)
{
    /// <summary>Agent mode: what the agent did; null otherwise.</summary>
    public AgentTrace? Agent { get; init; }

    /// <summary>Agent mode: wall time of the tool calls (searches and reads).</summary>
    public TimeSpan? ToolTime { get; init; }

    /// <summary>The <c>routed-book</c> scope: the books the router named (null: all) and its time.</summary>
    public BookRoute? Route { get; init; }

    /// <summary>Wall time of the book router of the <c>routed-book</c> scope.</summary>
    public TimeSpan? RouteTime { get; init; }
}

/// <summary>What the golden set knows about a question: its book and evidence (the oracle scopes of the long-context mode need them).</summary>
public sealed record QuestionHint(string Book, IReadOnlyList<EvidenceSpan> Evidence);

/// <summary>
/// A configuration with an <c>answer</c> section, ready to answer (spec 06): the index and retrieval pipeline of the
/// configuration (none in <c>closed-book</c> mode and for the long-context scopes that read whole books), context
/// assembly, the answer model and the citation checks. In <c>agent</c> mode the agent searches the index itself.
/// </summary>
public sealed class AnswerPipeline
{
    private readonly BookCorpus _corpus;
    private readonly IReadOnlyList<Edition> _editions;
    private readonly LongContextAssembler _long = new(O200kTokenCounter.Instance);
    private readonly IBookRouter? _router;
    private readonly TimeProvider _timeProvider;

    private AnswerPipeline(
        PipelineConfig config, IReadOnlyList<Edition> editions, BuiltIndex? index, LlmAnswerer answerer, AgentAnswerer? agent, BookCorpus corpus, IBookRouter? router,
        TimeProvider timeProvider)
    {
        Config = config;
        Index = index;
        Answerer = answerer;
        Agent = agent;
        _corpus = corpus;
        _router = router;
        _timeProvider = timeProvider;
        _editions = editions;
    }

    public PipelineConfig Config { get; }

    public AnswerConfig Answer => Config.Answer!;

    /// <summary>Null in closed-book mode.</summary>
    public BuiltIndex? Index { get; }

    public LlmAnswerer Answerer { get; }

    /// <summary>The agent of the <c>agent</c> method; null otherwise.</summary>
    public AgentAnswerer? Agent { get; }

    /// <summary>The answerer's name for logs: method, profile, prompt.</summary>
    public string AnswererName => Agent?.Name ?? Answerer.Name;

    public bool ClosedBook => Answer.Method == AnswerMethods.ClosedBook;

    public bool LongContext => Answer.Method == AnswerMethods.LongContext;

    /// <summary>Answers through a service instead (<c>lab eval answers --api</c>); null: in memory.</summary>
    private Func<SearchQuery, CancellationToken, Task<AskResult>>? Remote { get; init; }

    /// <summary>
    /// The same configuration answered by <paramref name="ask"/> (the service of <c>lab eval answers --api</c>, spec 09
    /// §6): the evaluator then checks, scores and judges its results exactly as this pipeline's own. Only the
    /// <c>rag</c> and <c>agent</c> methods, whose judge reads the answer's own context.
    /// </summary>
    public AnswerPipeline Through(Func<SearchQuery, CancellationToken, Task<AskResult>> ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        return Answer.Method is AnswerMethods.Rag or AnswerMethods.Agent
            ? new AnswerPipeline(Config, _editions, Index, Answerer, Agent, _corpus, _router, _timeProvider) { Remote = ask }
            : throw new ArgumentException($"Only the 'rag' and 'agent' methods can answer through the API, not '{Answer.Method}' ({Config.Name}).");
    }

    /// <param name="config">A configuration with an answer section.</param>
    /// <param name="corpus">The corpus.</param>
    /// <param name="evidence">Evidence spans (the oracle retrieval mode and book filter need them).</param>
    /// <param name="ai">The AI session.</param>
    /// <param name="timeProvider">Clock of the timings.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    /// <param name="cold">Query-time calls (retrieval and answer) skip the cache read: real latency.</param>
    public static async Task<AnswerPipeline> BuildAsync(
        PipelineConfig config, BookCorpus corpus, EvidenceSpans? evidence, LabAiSession ai, TimeProvider timeProvider, CancellationToken cancellationToken, bool cold = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ai);
        var answer = config.Answer ?? throw new ArgumentException($"Configuration '{config.Name}' has no 'answer' section.");
        var agent = answer.Method == AnswerMethods.Agent;
        if (agent && (config.Retrieval.Mode == RetrievalModes.Oracle || config.Retrieval.Books?.Filter == BookFilters.Oracle))
        {
            throw new ArgumentException("The agent writes its own searches: the oracle retrieval mode and book filter cannot serve them.");
        }

        var needsIndex = answer.Method is AnswerMethods.Rag or AnswerMethods.Agent || (answer.Method == AnswerMethods.LongContext && LongContextScopes.UsesRetrieval(answer.Scope!));
        var index = needsIndex
            ? await IndexBuilder.BuildAsync(config, corpus, evidence, ai, timeProvider, cancellationToken, cold).ConfigureAwait(false)
            : null;
        var editions = config.Editions.Select(id => corpus.FindEdition(id) ?? throw new ArgumentException($"No edition '{id}' in the corpus.")).ToList();
        var answerer = AnswerFactory.CreateAnswerer(config, ai, timeProvider, cold);
        var agentAnswerer = agent ? AnswerFactory.CreateAgent(config, ai, index!.Retriever, editions, timeProvider, coldQueries: cold) : null;
        IBookRouter? router = null;
        if (answer.Method == AnswerMethods.LongContext && LongContextScopes.UsesRouter(answer.Scope!))
        {
            var books = config.Retrieval.Books ?? throw new ArgumentException($"The long-context scope '{answer.Scope}' needs a book router: 'retrieval.books' with filter 'router'.");
            router = new LlmBookRouter(ai.Providers.CreateChatClient(books.Profile, cacheResponses: true, readCache: !cold), ai.Prompts.GetById(books.Prompt!), editions, books.Profile!);
        }

        return new AnswerPipeline(config, editions, index, answerer, agentAnswerer, corpus, router, timeProvider);
    }

    /// <param name="query">The question.</param>
    /// <param name="cancellationToken">Cancels the calls.</param>
    /// <param name="hint">Book and evidence of a golden question; the <c>oracle-chapter</c> and <c>book</c> scopes need it.</param>
    public async Task<AskResult> AskAsync(SearchQuery query, CancellationToken cancellationToken, QuestionHint? hint = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (Remote is not null)
        {
            return await Remote(query, cancellationToken).ConfigureAwait(false);
        }

        if (Agent is not null)
        {
            var agent = await Agent.AnswerAsync(query, cancellationToken).ConfigureAwait(false);
            return new AskResult(null, agent.Context, agent.Answer, AnswerChecks.Check(agent.Answer.Answer, agent.Context, query.Language))
            {
                Agent = agent.Trace,
                ToolTime = agent.ToolTime,
            };
        }

        RetrievalResult? retrieval = null;
        var context = AnswerContext.Empty;
        BookRoute? route = null;
        TimeSpan? routeTime = null;
        if (_router is not null)
        {
            // routed-book: the router names the book, the answer reads all of it; anything but one known book reads all books.
            var started = _timeProvider.GetTimestamp();
            route = await _router.RouteAsync(query, cancellationToken).ConfigureAwait(false);
            routeTime = _timeProvider.GetElapsedTime(started);
            var books = route.Books;
            var editions = books is null ? _editions : [.. _editions.Where(e => books.Contains(e.Book))];
            context = _long.Assemble(LongContextAssembler.AllChapters(editions.Count > 0 ? editions : _editions));
        }
        else if (LongContext)
        {
            (retrieval, context) = await LongContextAsync(query, hint, cancellationToken).ConfigureAwait(false);
        }
        else if (Index is not null)
        {
            // The full depth, as in the retrieval suite: the reranker reorders the first rerank.depth of these.
            retrieval = await Index.Retriever.SearchAsync(query, Config.Retrieval.Depth, cancellationToken).ConfigureAwait(false);
            context = ContextAssembler.Assemble(
                [.. retrieval.Hits.Select(h => h.Chunk)], _corpus.FindEdition, Config.Retrieval.K, Answer.ContextBudget!.Value, Answer.Order!, O200kTokenCounter.Instance,
                Answer.Neighbors ?? 0);
        }

        var answer = await Answerer.AnswerAsync(query.Text, context, cancellationToken).ConfigureAwait(false);
        return new AskResult(retrieval, context, answer, AnswerChecks.Check(answer.Answer, context, query.Language)) { Route = route, RouteTime = routeTime };
    }

    /// <summary>
    /// What the faithfulness judge reads: the passages of a RAG answer, all of a small long-context (chapters), and for a
    /// whole book or more only the chapters the answer cites. Judging a claim against 170k tokens would cost more than
    /// the answer and is beyond what a cheap judge reads reliably; a true claim from a chapter the answer does not cite
    /// is then unsupported, as an uncited claim is in RAG.
    /// </summary>
    public AnswerContext JudgeContext(AskResult asked)
    {
        ArgumentNullException.ThrowIfNull(asked);
        return LongContext && !LongContextScopes.IsSmall(Answer.Scope!)
            ? _long.Assemble(LongContextAssembler.ChaptersOf(_editions, asked.Checked.Citations))
            : asked.Context;
    }

    private async Task<(RetrievalResult? Retrieval, AnswerContext Context)> LongContextAsync(SearchQuery query, QuestionHint? hint, CancellationToken cancellationToken)
    {
        var scope = Answer.Scope!;
        if (scope == LongContextScopes.All)
        {
            return (null, _long.Assemble(LongContextAssembler.AllChapters(_editions)));
        }

        if (scope == LongContextScopes.Book)
        {
            var known = hint ?? throw new InvalidOperationException("The long-context scope 'book' answers golden questions only (it needs the question's book).");
            var books = known.Evidence.Select(s => s.Edition[..s.Edition.IndexOf('/', StringComparison.Ordinal)]).Append(known.Book).ToHashSet(StringComparer.Ordinal);
            return (null, _long.Assemble(LongContextAssembler.AllChapters(_editions.Where(e => books.Contains(e.Book)))));
        }

        if (scope == LongContextScopes.OracleChapter)
        {
            var known = hint ?? throw new InvalidOperationException("The long-context scope 'oracle-chapter' answers golden questions only (it needs the evidence).");
            var chapters = LongContextAssembler.ChaptersOf(_editions, known.Evidence);
            if (chapters.Count > 0)
            {
                return (null, _long.Assemble(chapters));
            }
        }

        // retrieved-chapter, and the oracle chapter of a question without evidence: the chapter of the top hit.
        var retrieval = await Index!.Retriever.SearchAsync(query, Config.Retrieval.Depth, cancellationToken).ConfigureAwait(false);
        if (retrieval.Hits.Count == 0)
        {
            return (retrieval, AnswerContext.Empty);
        }

        var top = retrieval.Hits[0].Chunk;
        var edition = _editions.First(e => e.Id == top.Edition);
        return (retrieval, _long.Assemble([(edition, edition.Chapters[top.Chapter - 1])]));
    }
}

/// <summary>
/// The <c>answers</c> suite of spec 07 §2: every golden question in every language through an answer pipeline, then
/// the checks, the judge and the metrics. Queries run <c>parallel</c> at a time (cloud calls take seconds); latencies of
/// a parallel run include waiting for a shared local model, so time a local model with one at a time. With
/// <paramref name="names"/> the answers also get the <c>names</c> metric.
/// </summary>
public sealed class AnswerEvaluator(BookCorpus corpus, EvidenceSpans evidence, AnswerJudge? judge, NameForms? names = null)
{
    public async Task<IReadOnlyList<AnswerOutcome>> RunAsync(
        AnswerPipeline pipeline,
        IReadOnlyList<GoldenQuestion> questions,
        IReadOnlyList<string> languages,
        int parallel,
        Action<AnswerOutcome>? progress,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(pipeline);
        ArgumentNullException.ThrowIfNull(questions);
        ArgumentNullException.ThrowIfNull(languages);
        var queries = questions.SelectMany(q => languages.Select(l => (Question: q, Language: l))).ToList();
        var outcomes = new AnswerOutcome[queries.Count];
        await Parallel.ForEachAsync(
            Enumerable.Range(0, queries.Count),
            new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, parallel), CancellationToken = cancellationToken },
            async (i, ct) =>
            {
                outcomes[i] = await RunOneAsync(pipeline, queries[i].Question, queries[i].Language, ct).ConfigureAwait(false);
                progress?.Invoke(outcomes[i]);
            }).ConfigureAwait(false);
        return outcomes;
    }

    private async Task<AnswerOutcome> RunOneAsync(AnswerPipeline pipeline, GoldenQuestion question, string language, CancellationToken ct)
    {
        var query = new SearchQuery($"{question.Id}/{language}", question.Question.Get(language), language);
        var spans = evidence.For(question.Id);
        var asked = await pipeline.AskAsync(query, ct, new QuestionHint(question.Book, spans)).ConfigureAwait(false);
        var answerable = question.Answerable && spans.Count > 0;
        var context = pipeline.ClosedBook ? null : asked.Context;
        var judgeContext = pipeline.ClosedBook || asked.Checked.Refused ? null : pipeline.JudgeContext(asked);

        // Null when the run is not judged: then correctness is missing, not 0.
        var verdict = judge is null ? null : new JudgeVerdict();
        JudgeResult? judged = null;
        if (judge is not null && !asked.Checked.Refused && (answerable || context is not null))
        {
            judged = await judge.JudgeAsync(query.Text, answerable ? question.Answer : null, judgeContext, asked.Answer.Answer.Answer, ct).ConfigureAwait(false);
            verdict = judged.Verdict;
        }

        var timings = (asked.Retrieval?.Timings ?? [])
            .GroupBy(t => t.Stage, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(t => t.Elapsed.TotalMilliseconds), 3), StringComparer.Ordinal);
        timings["answer"] = Math.Round(asked.Answer.Elapsed.TotalMilliseconds, 3);
        if (asked.ToolTime is { } tools)
        {
            timings["tools"] = Math.Round(tools.TotalMilliseconds, 3);
        }

        if (asked.RouteTime is { } routing)
        {
            timings["route"] = Math.Round(routing.TotalMilliseconds, 3);
        }
        if (judged is not null)
        {
            timings["judge"] = Math.Round(judged.Elapsed.TotalMilliseconds, 3);
        }

        var problems = (asked.Retrieval?.Problems ?? []).Concat(asked.Answer.Problems).Concat(judged?.Problems ?? []).ToList();
        if (asked.Route?.Problem is { Length: > 0 } routeProblem)
        {
            problems.Insert(0, $"book router: {routeProblem}");
        }

        return new AnswerOutcome
        {
            Query = query.Id,
            Question = question.Id,
            Language = language,
            Type = question.Type,
            Book = question.Book,
            Split = question.Split,
            Answerable = question.Answerable,
            Passages = [.. asked.Context.Passages.Select(p => p.Chunk.Id)],
            ContextTokens = asked.Context.Tokens,
            ContextHash = asked.Context.Passages.Count == 0 ? null : HashOf(asked.Context.Render()),
            Refused = asked.Checked.Refused,
            Answer = asked.Answer.Answer.Answer,
            Citations = asked.Checked.Citations,
            Hallucinated = asked.Checked.Hallucinated.Count > 0 ? asked.Checked.Hallucinated : null,
            Misquotes = asked.Checked.Misquotes.Count > 0 ? asked.Checked.Misquotes : null,
            Grade = verdict?.Grade,
            GradeReason = verdict?.GradeReason,
            Claims = verdict?.Claims,
            Metrics = AnswerMetrics.Compute(question, language, spans, context, asked.Checked, verdict, corpus, names)
                .ToDictionary(m => m.Key, m => Math.Round(m.Value, 4), StringComparer.Ordinal),
            InputTokens = asked.Answer.InputTokens,
            CachedInputTokens = asked.Answer.CachedInputTokens,
            OutputTokens = asked.Answer.OutputTokens,
            EvidenceDepth = pipeline.LongContext && asked.Context.Passages.Count > 1 && EvidencePosition.Depth(asked.Context, spans) is { } depth ? Math.Round(depth, 4) : null,
            Agent = asked.Agent,
            Attempts = asked.Answer.Attempts,
            TimingsMs = timings,
            Problems = problems.Count > 0 ? problems : null,
        };
    }

    /// <summary>The first 16 hex digits of the SHA-256 of a text (<see cref="AnswerOutcome.ContextHash"/>).</summary>
    public static string HashOf(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
