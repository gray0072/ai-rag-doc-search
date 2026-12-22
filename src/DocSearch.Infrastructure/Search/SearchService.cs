using System.Collections.Concurrent;
using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Access;
using DocSearch.Infrastructure.Documents;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Infrastructure.Persistence;
using DocSearch.Pipeline;
using DocSearch.Pipeline.Answering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace DocSearch.Infrastructure.Search;

/// <summary>A search of the service: the detected language, the pipeline's result (hits after the reranker, candidates before it).</summary>
/// <param name="Language">The language of the question (<see cref="LanguageDetector"/>, as <c>lab search</c>).</param>
/// <param name="Result">The pipeline's result, cut to <c>k</c> hits; <see cref="RetrievalResult.Candidates"/> stays the full candidate list.</param>
/// <param name="Books">The books the search was limited to (the request's filter or the router), sorted; null: all.</param>
public sealed record ServiceSearchResult(string Language, RetrievalResult Result, IReadOnlyList<string>? Books);

/// <summary>
/// The served documents a request may read (I18, spec 12 §3): the editions of the served set that the request's
/// <see cref="AccessScope"/> may read, in the search's tie order. Everything a request searches, reads or cites is in it.
/// </summary>
/// <param name="Served">The served set it was cut from.</param>
/// <param name="Editions">The readable editions, the configuration's first in its order (as <see cref="ServedSet.Editions"/>).</param>
public sealed record ReadableSet(ServedSet Served, IReadOnlyList<Edition> Editions)
{
    /// <summary>Edition ids, in order: the <c>@editions</c> of the vector query, so the access filter is inside its SQL.</summary>
    public IReadOnlyList<string> EditionIds { get; } = [.. Editions.Select(e => e.Id)];

    /// <summary>Book ids of the readable editions, in order: what the <c>books</c> filter accepts (an unreadable book is unknown).</summary>
    public IReadOnlyList<string> Books { get; } = [.. Editions.Select(e => e.Book).Distinct(StringComparer.Ordinal)];

    /// <summary>The key of the pipeline built for this set: the served stamp and the readable editions.</summary>
    public string Key { get; } = $"{Served.Stamp}|{string.Join(',', Editions.Select(e => e.Id))}";

    /// <summary>Whether the request may read nothing (then nothing is searched and no model is called).</summary>
    public bool IsEmpty => Editions.Count == 0;
}

/// <summary>
/// The search of the service (spec 09 §4): the configuration's <see cref="RetrievalPipeline"/> (the shared
/// <see cref="PipelineFactory.WrapCandidates"/>: router, query transformation, reranker) around the
/// <see cref="PgVectorRetriever"/>. A pipeline is built at the first search of a <see cref="ReadableSet"/> (it needs the
/// served editions and the AI clients, which need the provider key) and then reused until the served versions change
/// (I17: a new version, an added or deleted document; <see cref="ServedEditions"/>, checked at every search); a build that
/// fails for a missing key is retried at the next search. A reranker whose model cannot be reached keeps the candidate
/// order (<see cref="FallbackReranker"/>) and is reported under the problems.
/// <para>
/// I18 (spec 12 §3): one pipeline per readable set. Its vector query gets only the readable editions as
/// <c>@editions</c> (the filter is inside the SQL, before the <c>LIMIT</c>, so the top <c>depth</c> stays full), and the
/// router, the agent's tool declarations and <c>read</c>, and the citations see only those editions. An anonymous visitor
/// reads the public documents: with the public corpus this is the pipeline of I14–I17, with the lab's cache keys.
/// </para>
/// </summary>
public sealed class SearchService(
    ServicePipeline pipeline,
    ServedEditions served,
    IPipelineAi ai,
    IndexIdentity identity,
    IServiceScopeFactory scopes,
    IOptions<SearchOptions> options,
    TimeProvider timeProvider) : IDisposable
{
    /// <summary>Pipelines kept per served set; more readable sets than this start the cache again (they are cheap to build).</summary>
    private const int MaxPipelines = 64;

    private readonly SemaphoreSlim _buildGate = new(1, 1);
    private readonly ConcurrentDictionary<string, SearchPipeline> _built = new(StringComparer.Ordinal);
    private volatile string? _stamp;
    private volatile IReadOnlyDictionary<(string Edition, int Chapter), string>? _titles;

    /// <summary>The configuration the service runs.</summary>
    public PipelineConfig Config => pipeline.Config;

    /// <summary>The configured path of the configuration file (<c>evals/configs/recommended.json</c>).</summary>
    public string ConfigFile => pipeline.ConfigFile;

    public IndexIdentity Identity => identity;

    /// <summary>Hits of a request without <c>k</c>: <c>retrieval.k</c>.</summary>
    public int DefaultK => pipeline.Config.Retrieval.K;

    /// <summary>The largest <c>k</c>: <c>retrieval.depth</c>, the length of the candidate list.</summary>
    public int MaxK => pipeline.Config.Retrieval.Depth;

    /// <summary>Candidates the reranker reorders; 0 without a reranker.</summary>
    public int RerankDepth => pipeline.Config.Retrieval.Rerank is { Method: not RerankMethods.None } r ? r.Depth : 0;

    /// <summary>
    /// The served editions <paramref name="scope"/> may read (I18): one small query for the served versions
    /// (<see cref="ServedEditions"/>) and one for the readable documents. Before the first import (no document in the
    /// database) every edition of the configuration counts as readable: they are the public corpus, and the search answers
    /// 503 <c>indexNotReady</c> anyway.
    /// </summary>
    public async Task<ReadableSet> ReadableAsync(AccessScope scope, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(scope);
        var set = await served.GetAsync(cancellationToken).ConfigureAwait(false);
        if (set.Versions.Count == 0 || scope.IsAdmin)
        {
            return new ReadableSet(set, set.Editions);
        }

        List<string> readable;
        await using (var scoped = scopes.CreateAsyncScope())
        {
            var db = scoped.ServiceProvider.GetRequiredService<DocSearchDbContext>();
            readable = await db.ReadableEditions(scope).Select(e => e.Edition).ToListAsync(cancellationToken).ConfigureAwait(false);
        }

        var allowed = readable.ToHashSet(StringComparer.Ordinal);
        return new ReadableSet(set, [.. set.Editions.Where(e => allowed.Contains(e.Id))]);
    }

    /// <summary>
    /// Runs the pipeline of <paramref name="readable"/> over the full depth (as the lab's evaluation does, so the
    /// reranker sees the measured candidates) and keeps the first <paramref name="k"/> hits. A request that may read
    /// nothing gets no hits and calls no model.
    /// </summary>
    /// <exception cref="EmbeddingUnavailableException">The question could not be embedded, or the AI clients could not be created (no key).</exception>
    public async Task<ServiceSearchResult> SearchAsync(string question, int k, IReadOnlySet<string>? books, ReadableSet readable, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        ArgumentNullException.ThrowIfNull(readable);
        var language = LanguageDetector.Detect(question);
        var query = new SearchQuery("api", question, language, books is { Count: > 0 } ? books : null);
        if (readable.IsEmpty)
        {
            return new ServiceSearchResult(language, new RetrievalResult([], []) { Candidates = [] }, null);
        }

        var built = await GetPipelineAsync(readable, cancellationToken).ConfigureAwait(false);
        var result = await built.Retriever.SearchAsync(query, MaxK, cancellationToken).ConfigureAwait(false);
        var limitedTo = result.Books ?? (query.Books is null ? null : [.. query.Books.Order(StringComparer.Ordinal)]);
        return new ServiceSearchResult(
            language,
            result with { Hits = [.. result.Hits.Take(k)], Candidates = result.Candidates ?? result.Hits },
            limitedTo);
    }

    /// <summary>The title of a chapter of a served edition; null when unknown.</summary>
    public string? ChapterTitle(string edition, int chapter) =>
        _titles?.GetValueOrDefault((edition, chapter));

    public void Dispose() => _buildGate.Dispose();

    /// <summary>
    /// The retrieval pipeline over the editions of <paramref name="readable"/>, built at the first call for that set and
    /// again when the served versions change. The answers (<c>AnswerService</c>) run over the same objects: the agent's
    /// <c>search</c> tool and the RAG retrieval are exactly this search.
    /// </summary>
    /// <exception cref="EmbeddingUnavailableException">The AI clients could not be created (no key).</exception>
    internal async Task<SearchPipeline> GetPipelineAsync(ReadableSet readable, CancellationToken cancellationToken)
    {
        if (_built.TryGetValue(readable.Key, out var built))
        {
            return built;
        }

        await _buildGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_built.TryGetValue(readable.Key, out var again))
            {
                return again;
            }

            var set = readable.Served;
            if (_stamp != set.Stamp || _built.Count >= MaxPipelines)
            {
                // A new served set: the pipelines of the old one search editions that changed.
                _built.Clear();
                _stamp = set.Stamp;
                _titles = set.Editions
                    .SelectMany(e => e.Chapters.Select(c => (Key: (e.Id, c.Number), c.Title)))
                    .ToDictionary(x => x.Key, x => x.Title);
            }

            var config = pipeline.Config;
            var editions = readable.Editions;

            IRetriever retriever;
            try
            {
                var embedder = IndexEmbedder.Create(config, ai);
                var candidates = new PgVectorRetriever(
                    $"{config.Retrieval.Mode} pgvector {identity.Chunking} {embedder.Label}", scopes, identity, readable.EditionIds, embedder, options.Value, timeProvider);
                // The span "search" around every run (I19): the API's search, the agent's search tool and the RAG retrieval.
                retriever = new TracedRetriever(PipelineFactory.WrapCandidates(config, candidates, editions, evidence: null, ai, timeProvider, rerankFallback: true));
            }
            catch (InvalidOperationException ex)
            {
                // A missing provider key is reported when a client is created (AiOptionsValidator.CheckApiKey).
                throw new EmbeddingUnavailableException($"The AI clients of the configuration could not be created: {ex.Message}", ex);
            }

            built = new SearchPipeline(retriever, editions, set.Stamp, readable.Key);
            _built[readable.Key] = built;
            return built;
        }
        finally
        {
            _buildGate.Release();
        }
    }
}

/// <summary>
/// The search pipeline of the service, built once per readable set (I18) of a served set: the retriever over the
/// readable editions (the configuration's first, in its order), the <see cref="ServedSet.Stamp"/> it was built for, the
/// key of the readable set, and the agents built over it (per book filter, by <c>AnswerService</c>).
/// </summary>
internal sealed record SearchPipeline(IRetriever Retriever, IReadOnlyList<Edition> Editions, string Stamp, string Key)
{
    /// <summary>The agents over this pipeline, per book filter.</summary>
    public ConcurrentDictionary<string, AgentAnswerer> Agents { get; } = new(StringComparer.Ordinal);
}

/// <summary>Registers the search (spec 09 §4).</summary>
public static class SearchSetup
{
    /// <summary>
    /// The <c>Search</c> options (validated at startup) and <see cref="SearchService"/>. Needs <c>AddPipelineAi</c>,
    /// <c>AddServicePipeline</c>, <c>AddDatabase</c> and <c>AddIngestion</c> (the index identity and status).
    /// </summary>
    public static IServiceCollection AddSearch(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        services.AddOptions<SearchOptions>().Bind(configuration.GetSection(SearchOptions.SectionName)).ValidateOnStart();
        services.AddSingleton<IValidateOptions<SearchOptions>, SearchOptions.Validation>();
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<SearchService>();
        return services;
    }
}
