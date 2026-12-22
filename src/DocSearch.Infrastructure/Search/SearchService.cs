using DocSearch.Core.Corpus;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Infrastructure.Documents;
using DocSearch.Infrastructure.Hosting;
using DocSearch.Infrastructure.Ingestion;
using DocSearch.Pipeline;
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
/// The search of the service (spec 09 §4): the configuration's <see cref="RetrievalPipeline"/> (the shared
/// <see cref="PipelineFactory.WrapCandidates"/>: router, query transformation, reranker) around the
/// <see cref="PgVectorRetriever"/>. The pipeline is built at the first search (it needs the served editions and the AI
/// clients, which need the provider key) and then reused until the served versions change (I17: a new version, an added
/// or deleted document; <see cref="ServedEditions"/>, checked at every search); a build that fails for a missing key is
/// retried at the next search. A reranker whose model cannot be reached keeps the candidate order
/// (<see cref="FallbackReranker"/>) and is reported under the problems.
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
    private readonly SemaphoreSlim _buildGate = new(1, 1);
    private volatile SearchPipeline? _built;

    /// <summary>The configuration the service runs.</summary>
    public PipelineConfig Config => pipeline.Config;

    /// <summary>The configured path of the configuration file (<c>evals/configs/recommended.json</c>).</summary>
    public string ConfigFile => pipeline.ConfigFile;

    public IndexIdentity Identity => identity;

    private readonly IReadOnlyList<string> _configBooks = [.. pipeline.Config.Editions.Select(BookOf).Distinct(StringComparer.Ordinal)];

    /// <summary>
    /// Book ids of the served documents, in the search's order (the configuration's editions first): what the
    /// <c>books</c> filter accepts. Before the served set is first read, the books of the configuration's editions.
    /// </summary>
    public IReadOnlyList<string> Books => served.Current is { Versions.Count: > 0 } set ? set.Books : _configBooks;

    /// <summary>Hits of a request without <c>k</c>: <c>retrieval.k</c>.</summary>
    public int DefaultK => pipeline.Config.Retrieval.K;

    /// <summary>The largest <c>k</c>: <c>retrieval.depth</c>, the length of the candidate list.</summary>
    public int MaxK => pipeline.Config.Retrieval.Depth;

    /// <summary>Candidates the reranker reorders; 0 without a reranker.</summary>
    public int RerankDepth => pipeline.Config.Retrieval.Rerank is { Method: not RerankMethods.None } r ? r.Depth : 0;

    /// <summary>
    /// Runs the pipeline over the full depth (as the lab's evaluation does, so the reranker sees the measured candidates)
    /// and keeps the first <paramref name="k"/> hits.
    /// </summary>
    /// <exception cref="EmbeddingUnavailableException">The question could not be embedded, or the AI clients could not be created (no key).</exception>
    public async Task<ServiceSearchResult> SearchAsync(string question, int k, IReadOnlySet<string>? books, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(question);
        var built = await GetPipelineAsync(cancellationToken).ConfigureAwait(false);
        var language = LanguageDetector.Detect(question);
        var query = new SearchQuery("api", question, language, books is { Count: > 0 } ? books : null);
        var result = await built.Retriever.SearchAsync(query, MaxK, cancellationToken).ConfigureAwait(false);
        var limitedTo = result.Books ?? (query.Books is null ? null : [.. query.Books.Order(StringComparer.Ordinal)]);
        return new ServiceSearchResult(
            language,
            result with { Hits = [.. result.Hits.Take(k)], Candidates = result.Candidates ?? result.Hits },
            limitedTo);
    }

    /// <summary>The title of a chapter of an edition of the configuration; null when unknown.</summary>
    public string? ChapterTitle(string edition, int chapter) =>
        _built?.ChapterTitles.GetValueOrDefault((edition, chapter));

    public void Dispose() => _buildGate.Dispose();

    /// <summary>
    /// The retrieval pipeline and the served editions, built at the first call and again when the served versions change.
    /// The answers (<c>AnswerService</c>) run over the same objects: the agent's <c>search</c> tool and the RAG retrieval
    /// are exactly this search.
    /// </summary>
    /// <exception cref="EmbeddingUnavailableException">The AI clients could not be created (no key).</exception>
    internal async Task<SearchPipeline> GetPipelineAsync(CancellationToken cancellationToken)
    {
        var set = await served.GetAsync(cancellationToken).ConfigureAwait(false);
        if (_built is { } built && built.Stamp == set.Stamp)
        {
            return built;
        }

        await _buildGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_built is { } again && again.Stamp == set.Stamp)
            {
                return again;
            }

            var config = pipeline.Config;
            var editions = set.Editions;

            IRetriever retriever;
            try
            {
                var embedder = IndexEmbedder.Create(config, ai);
                var candidates = new PgVectorRetriever(
                    $"{config.Retrieval.Mode} pgvector {identity.Chunking} {embedder.Label}", scopes, identity, set.EditionIds, embedder, options.Value, timeProvider);
                // The span "search" around every run (I19): the API's search, the agent's search tool and the RAG retrieval.
                retriever = new TracedRetriever(PipelineFactory.WrapCandidates(config, candidates, editions, evidence: null, ai, timeProvider, rerankFallback: true));
            }
            catch (InvalidOperationException ex)
            {
                // A missing provider key is reported when a client is created (AiOptionsValidator.CheckApiKey).
                throw new EmbeddingUnavailableException($"The AI clients of the configuration could not be created: {ex.Message}", ex);
            }

            var titles = editions
                .SelectMany(e => e.Chapters.Select(c => (Key: (e.Id, c.Number), c.Title)))
                .ToDictionary(x => x.Key, x => x.Title);
            _built = new SearchPipeline(retriever, editions, titles, set.Stamp, set.Versions.ToDictionary(v => v.Edition, v => v.Version, StringComparer.Ordinal));
            return _built;
        }
        finally
        {
            _buildGate.Release();
        }
    }

    private static string BookOf(string edition) => edition[..edition.IndexOf('/', StringComparison.Ordinal)];
}

/// <summary>
/// The search pipeline of the service, built once per served set: the retriever, the served editions (the
/// configuration's first, in its order), their chapter titles, the <see cref="ServedSet.Stamp"/> it was built for and the
/// served version of each edition.
/// </summary>
internal sealed record SearchPipeline(
    IRetriever Retriever,
    IReadOnlyList<Edition> Editions,
    IReadOnlyDictionary<(string Edition, int Chapter), string> ChapterTitles,
    string Stamp,
    IReadOnlyDictionary<string, int> Versions);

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
