using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;

namespace DocSearch.Pipeline.Answering;

/// <summary>
/// Builds the answer side of a configuration the same way for the lab and the service (ADR-0008): the single-shot
/// answerer (RAG, closed-book, long-context), the agent and the follow-up rewrite. The answer model's client caches its responses
/// (temperature 0) and reads the cache unless the run is cold, as the lab always did: the same messages give the same
/// cache keys in both hosts.
/// </summary>
public static class AnswerFactory
{
    /// <summary>
    /// The single-shot answerer of a configuration with an answer section. In <c>agent</c> mode it is built with the
    /// latest <c>answer</c> prompt (the agent's own prompt is for the tool loop), as the lab built it.
    /// </summary>
    /// <param name="config">A configuration with an answer section.</param>
    /// <param name="ai">The providers and prompts.</param>
    /// <param name="timeProvider">Clock of the timings.</param>
    /// <param name="coldQueries">The answer calls skip the cache read: real latency.</param>
    public static LlmAnswerer CreateAnswerer(PipelineConfig config, IPipelineAi ai, TimeProvider timeProvider, bool coldQueries = false)
    {
        var answer = AnswerOf(config);
        ArgumentNullException.ThrowIfNull(ai);
        var prompt = answer.Method == AnswerMethods.Agent ? ai.Prompts.Get("answer") : ai.Prompts.GetById(answer.Prompt!);
        return new LlmAnswerer(
            ai.Providers.CreateChatClient(answer.Profile, cacheResponses: true, readCache: !coldQueries), prompt, answer.Profile, answer.Method, timeProvider);
    }

    /// <summary>The agent of a configuration with <c>answer.method: agent</c> (spec 06 §6).</summary>
    /// <param name="config">A configuration whose answer method is <c>agent</c>.</param>
    /// <param name="ai">The providers and prompts.</param>
    /// <param name="retriever">The retrieval pipeline each <c>search</c> runs (the configuration's, reranker included).</param>
    /// <param name="editions">The editions of the configuration, in its order.</param>
    /// <param name="timeProvider">Clock of the timings.</param>
    /// <param name="books">
    /// Only these books (the service's book filter): the agent reads and names only their editions, and a search
    /// without a book searches only them. Null, or every book of <paramref name="editions"/>: all of them, unfiltered.
    /// </param>
    /// <param name="maxSteps">A cap on the rounds of tool calls (the smaller of it and <c>answer.steps</c>); null: <c>answer.steps</c>.</param>
    /// <param name="coldQueries">The agent's model calls skip the cache read: real latency.</param>
    public static AgentAnswerer CreateAgent(
        PipelineConfig config, IPipelineAi ai, IRetriever retriever, IReadOnlyList<Edition> editions, TimeProvider timeProvider,
        IReadOnlyCollection<string>? books = null, int? maxSteps = null, bool coldQueries = false)
    {
        var answer = AnswerOf(config);
        ArgumentNullException.ThrowIfNull(ai);
        ArgumentNullException.ThrowIfNull(retriever);
        ArgumentNullException.ThrowIfNull(editions);
        if (answer.Method != AnswerMethods.Agent)
        {
            throw new ArgumentException($"Configuration '{config.Name}' answers with '{answer.Method}', not with the agent.", nameof(config));
        }

        if (maxSteps is <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxSteps), maxSteps, "The step cap must be positive.");
        }

        var chosen = editions;
        var restrict = false;
        if (books is not null)
        {
            if (books.Count == 0)
            {
                throw new ArgumentException("The book filter names no book; pass null for all books.", nameof(books));
            }

            var unknown = books.Where(b => !editions.Any(e => e.Book == b)).ToList();
            if (unknown.Count > 0)
            {
                throw new ArgumentException($"No edition of the configuration has the book(s) {string.Join(", ", unknown)}.", nameof(books));
            }

            chosen = [.. editions.Where(e => books.Contains(e.Book))];
            restrict = chosen.Count < editions.Count;
        }

        var steps = Math.Min(answer.Steps!.Value, maxSteps ?? int.MaxValue);
        return new AgentAnswerer(
            ai.Providers.CreateChatClient(answer.Profile, cacheResponses: true, readCache: !coldQueries),
            ai.Prompts.GetById(answer.Prompt!),
            answer.Profile,
            retriever,
            chosen,
            config.Retrieval.Depth,
            config.Retrieval.K,
            answer.ContextBudget!.Value,
            steps,
            timeProvider,
            restrict);
    }

    /// <summary>
    /// The follow-up rewrite of a conversation (<c>query-condense</c>, latest version), with the chat profile
    /// <paramref name="profile"/> or the configuration's answer profile; cached responses, temperature 0.
    /// </summary>
    /// <param name="config">The configuration; its answer profile is the default.</param>
    /// <param name="ai">The providers and prompts.</param>
    /// <param name="timeProvider">Clock of the timings.</param>
    /// <param name="profile">A chat profile; null: <c>answer.profile</c> of the configuration.</param>
    /// <param name="coldQueries">The calls skip the cache read: real latency.</param>
    public static QuestionCondenser CreateCondenser(
        PipelineConfig config, IPipelineAi ai, TimeProvider timeProvider, string? profile = null, bool coldQueries = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(ai);
        var chosen = profile ?? config.Answer?.Profile
            ?? throw new ArgumentException($"Configuration '{config.Name}' has no 'answer' section: name the rewrite's chat profile.", nameof(profile));
        return new QuestionCondenser(
            ai.Providers.CreateChatClient(chosen, cacheResponses: true, readCache: !coldQueries), ai.Prompts.Get(QuestionCondenser.PromptName), chosen, timeProvider);
    }

    private static AnswerConfig AnswerOf(PipelineConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        return config.Answer ?? throw new ArgumentException($"Configuration '{config.Name}' has no 'answer' section.", nameof(config));
    }
}
