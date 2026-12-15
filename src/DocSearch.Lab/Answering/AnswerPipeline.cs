using DocSearch.Core.Answering;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;
using DocSearch.Lab.Pipeline;

namespace DocSearch.Lab.Answering;

/// <summary>One question through the whole pipeline: what was retrieved, the passages, the answer and its checks.</summary>
public sealed record AskResult(RetrievalResult? Retrieval, AnswerContext Context, AnswerResult Answer, CheckedAnswer Checked);

/// <summary>
/// A configuration with an <c>answer</c> section, ready to answer (spec 06): the index and retrieval pipeline of the
/// configuration (none in <c>closed-book</c> mode), context assembly, the answer model and the citation checks.
/// </summary>
public sealed class AnswerPipeline
{
    private readonly BookCorpus _corpus;

    private AnswerPipeline(PipelineConfig config, BuiltIndex? index, LlmAnswerer answerer, BookCorpus corpus)
    {
        Config = config;
        Index = index;
        Answerer = answerer;
        _corpus = corpus;
    }

    public PipelineConfig Config { get; }

    public AnswerConfig Answer => Config.Answer!;

    /// <summary>Null in closed-book mode.</summary>
    public BuiltIndex? Index { get; }

    public LlmAnswerer Answerer { get; }

    public bool ClosedBook => Answer.Method == AnswerMethods.ClosedBook;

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
        var index = answer.Method == AnswerMethods.ClosedBook
            ? null
            : await IndexBuilder.BuildAsync(config, corpus, evidence, ai, timeProvider, cancellationToken, cold).ConfigureAwait(false);
        var answerer = new LlmAnswerer(
            ai.Providers.CreateChatClient(answer.Profile, cacheResponses: true, readCache: !cold),
            ai.Prompts.GetById(answer.Prompt!),
            answer.Profile,
            answer.Method,
            timeProvider);
        return new AnswerPipeline(config, index, answerer, corpus);
    }

    public async Task<AskResult> AskAsync(SearchQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        RetrievalResult? retrieval = null;
        var context = AnswerContext.Empty;
        if (Index is not null)
        {
            // The full depth, as in the retrieval suite: the reranker reorders the first rerank.depth of these.
            retrieval = await Index.Retriever.SearchAsync(query, Config.Retrieval.Depth, cancellationToken).ConfigureAwait(false);
            context = ContextAssembler.Assemble(
                [.. retrieval.Hits.Select(h => h.Chunk)], _corpus.FindEdition, Config.Retrieval.K, Answer.ContextBudget!.Value, Answer.Order!, O200kTokenCounter.Instance,
                Answer.Neighbors ?? 0);
        }

        var answer = await Answerer.AnswerAsync(query.Text, context, cancellationToken).ConfigureAwait(false);
        return new AskResult(retrieval, context, answer, AnswerChecks.Check(answer.Answer, context, query.Language));
    }
}

/// <summary>
/// The <c>answers</c> suite of spec 07 §2: every golden question in every language through an answer pipeline, then
/// the checks, the judge and the metrics. Queries run <c>parallel</c> at a time (cloud calls take seconds); latencies of
/// a parallel run include waiting for a shared local model, so time a local model with one at a time.
/// </summary>
public sealed class AnswerEvaluator(BookCorpus corpus, EvidenceSpans evidence, AnswerJudge? judge)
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
        var asked = await pipeline.AskAsync(query, ct).ConfigureAwait(false);
        var spans = evidence.For(question.Id);
        var answerable = question.Answerable && spans.Count > 0;
        var context = pipeline.ClosedBook ? null : asked.Context;

        // Null when the run is not judged: then correctness is missing, not 0.
        var verdict = judge is null ? null : new JudgeVerdict();
        JudgeResult? judged = null;
        if (judge is not null && !asked.Checked.Refused && (answerable || context is not null))
        {
            judged = await judge.JudgeAsync(query.Text, answerable ? question.Answer : null, context, asked.Answer.Answer.Answer, ct).ConfigureAwait(false);
            verdict = judged.Verdict;
        }

        var timings = (asked.Retrieval?.Timings ?? [])
            .GroupBy(t => t.Stage, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => Math.Round(g.Sum(t => t.Elapsed.TotalMilliseconds), 3), StringComparer.Ordinal);
        timings["answer"] = Math.Round(asked.Answer.Elapsed.TotalMilliseconds, 3);
        if (judged is not null)
        {
            timings["judge"] = Math.Round(judged.Elapsed.TotalMilliseconds, 3);
        }

        var problems = (asked.Retrieval?.Problems ?? []).Concat(asked.Answer.Problems).Concat(judged?.Problems ?? []).ToList();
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
            Refused = asked.Checked.Refused,
            Answer = asked.Answer.Answer.Answer,
            Citations = asked.Checked.Citations,
            Hallucinated = asked.Checked.Hallucinated.Count > 0 ? asked.Checked.Hallucinated : null,
            Misquotes = asked.Checked.Misquotes.Count > 0 ? asked.Checked.Misquotes : null,
            Grade = verdict?.Grade,
            GradeReason = verdict?.GradeReason,
            Claims = verdict?.Claims,
            Metrics = AnswerMetrics.Compute(question, language, spans, context, asked.Checked, verdict, corpus)
                .ToDictionary(m => m.Key, m => Math.Round(m.Value, 4), StringComparer.Ordinal),
            InputTokens = asked.Answer.InputTokens,
            OutputTokens = asked.Answer.OutputTokens,
            Attempts = asked.Answer.Attempts,
            TimingsMs = timings,
            Problems = problems.Count > 0 ? problems : null,
        };
    }
}
