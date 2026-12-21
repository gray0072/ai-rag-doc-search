using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;
using DocSearch.Lab.Ai;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// What an index build produced and cost (the cost side of a report). <see cref="Chunks"/> counts index entries;
/// the token statistics describe the distinct returned chunks (a parent of <c>parent-child</c> counts once), and
/// <see cref="IndexedTokens"/> is what was embedded, enrichment included. <see cref="Enrichment"/> names the header and
/// the context writer (null: none); <see cref="EnrichSeconds"/> is the time of writing the contexts (a cache read when
/// warm), <see cref="ContextProblems"/> the chunks left without one.
/// </summary>
public sealed record IndexStats(
    string Chunker,
    int Chunks,
    int Tokens,
    int MinTokens,
    double AverageTokens,
    int MaxTokens,
    double ChunkSeconds,
    double EmbedSeconds,
    string? EmbeddingProfile,
    string? EmbeddingModel,
    int Passages = 0,
    int IndexedTokens = 0,
    int? Dimensions = null,
    bool? Prefixes = null,
    string? Enrichment = null,
    double EnrichSeconds = 0,
    int ContextProblems = 0);

public sealed record BuiltIndex(PipelineConfig Config, IReadOnlyList<Chunk> Chunks, IRetriever Retriever, IndexStats Stats)
{
    public Chunk? FindChunk(string id) => Chunks.FirstOrDefault(c => c.Id == id);
}

/// <summary>
/// Builds the in-memory index of a configuration (ADR-0002): chunk the editions, embed the chunks through the cache
/// (a warm cache makes this a SQLite read), and wrap the result in the retriever of the mode; a book filter or a
/// reranker wraps that in a <see cref="RetrievalPipeline"/>.
/// </summary>
public static class IndexBuilder
{
    /// <param name="config">The configuration.</param>
    /// <param name="corpus">The loaded corpus.</param>
    /// <param name="evidence">Evidence spans; the oracle mode needs them.</param>
    /// <param name="ai">The AI session; the dense mode needs it.</param>
    /// <param name="timeProvider">Clock for build and query timings.</param>
    /// <param name="cancellationToken">Cancels the build.</param>
    /// <param name="coldQueries">Query-time model calls (query embeddings, router, reranker) skip the cache read: real latency.</param>
    public static async Task<BuiltIndex> BuildAsync(
        PipelineConfig config, BookCorpus corpus, EvidenceSpans? evidence, LabAiSession? ai, TimeProvider timeProvider, CancellationToken cancellationToken,
        bool coldQueries = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(corpus);

        var started = timeProvider.GetTimestamp();
        var editions = config.Editions
            .Select(id => corpus.FindEdition(id) ?? throw new ArgumentException($"Configuration '{config.Name}': no edition '{id}' in the corpus."))
            .ToList();
        var chunker = await CreateChunkerAsync(config, editions, ai, cancellationToken).ConfigureAwait(false);
        var chunks = editions.SelectMany(chunker.Split).ToList();
        var chunkSeconds = timeProvider.GetElapsedTime(started).TotalSeconds;

        var enrichStarted = timeProvider.GetTimestamp();
        var (enriched, contextProblems) = await EnrichAsync(config, editions, chunks, ai, cancellationToken).ConfigureAwait(false);
        chunks = enriched;
        var enrichSeconds = timeProvider.GetElapsedTime(enrichStarted).TotalSeconds;
        var name = $"{config.Retrieval.Mode} {chunker.Name}";
        IRetriever retriever;
        double embedSeconds = 0;
        string? model = null;
        IndexEmbedder? indexEmbedder = null;
        switch (config.Retrieval.Mode)
        {
            case RetrievalModes.Dense:
            case RetrievalModes.Hybrid:
                if (ai is null)
                {
                    throw new InvalidOperationException($"The {config.Retrieval.Mode} mode needs an AI session.");
                }

                indexEmbedder = IndexEmbedder.Create(config, ai, readQueryCache: !coldQueries);
                model = indexEmbedder.Embedder.Model;
                var embedStarted = timeProvider.GetTimestamp();
                var vectors = await indexEmbedder.EmbedDocumentsAsync([.. chunks.Select(c => c.IndexText)], cancellationToken).ConfigureAwait(false);
                embedSeconds = timeProvider.GetElapsedTime(embedStarted).TotalSeconds;
                retriever = new DenseRetriever($"{name} {indexEmbedder.Label}", new DenseIndex(chunks, vectors), indexEmbedder, timeProvider);
                if (config.Retrieval.Fusion is { } f)
                {
                    var bm25 = new Bm25Retriever($"bm25 {chunker.Name}", chunks, config.Retrieval.Bm25.K1, config.Retrieval.Bm25.B, timeProvider);
                    var settings = new FusionSettings(f.Method == "weighted" ? FusionMethod.Weighted : FusionMethod.Rrf, f.K, f.DenseWeight, f.Candidates);
                    retriever = new HybridRetriever($"{name} {indexEmbedder.Label} {f.Method}", retriever, bm25, settings, timeProvider);
                }

                break;
            case RetrievalModes.Bm25:
                retriever = new Bm25Retriever(name, chunks, config.Retrieval.Bm25.K1, config.Retrieval.Bm25.B, timeProvider);
                break;
            case RetrievalModes.Random:
                retriever = new RandomRetriever(name, chunks, config.Retrieval.Seed);
                break;
            case RetrievalModes.Oracle:
                retriever = new OracleRetriever(name, chunks, evidence ?? throw new InvalidOperationException("The oracle mode needs the evidence of the golden set."));
                break;
            default:
                throw new ArgumentException($"Unknown retrieval mode '{config.Retrieval.Mode}'.");
        }

        retriever = WrapPipeline(config, retriever, editions, evidence, ai, timeProvider, coldQueries);

        var tokens = chunks.DistinctBy(c => (c.Edition, c.Start, c.End)).Select(c => c.Tokens).DefaultIfEmpty(0).ToList();
        var stats = new IndexStats(
            chunker.Name,
            chunks.Count,
            tokens.Sum(),
            tokens.Min(),
            Math.Round(tokens.Average(), 1),
            tokens.Max(),
            Math.Round(chunkSeconds, 3),
            Math.Round(embedSeconds, 3),
            RetrievalModes.UsesEmbeddings(config.Retrieval.Mode) ? config.Index.Embedding : null,
            model,
            chunks.Count == 0 ? 0 : tokens.Count,
            chunks.Sum(c => c.IndexTokens),
            indexEmbedder?.Dimensions,
            indexEmbedder?.Embedder.Prefixes,
            Enrichment(config),
            Math.Round(enrichSeconds, 3),
            contextProblems);
        return new BuiltIndex(config, chunks, retriever, stats);
    }

    /// <summary>The enrichment of a configuration in a few words: <c>book-chapter + context deepseek-flash chunk-context.v1</c>; null: none.</summary>
    public static string? Enrichment(PipelineConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        var parts = new List<string>();
        if (config.Index.Headers != ChunkHeaders.None)
        {
            parts.Add(config.Index.Headers);
        }

        if (config.Index.Context is { } c)
        {
            parts.Add($"context {c.Profile} {c.Prompt}");
        }

        return parts.Count == 0 ? null : string.Join(" + ", parts);
    }

    /// <summary>
    /// The chunks with their index prefix (spec 04 §3): the header line, then the LLM-written context. Returns the number
    /// of chunks the writer left without a context.
    /// </summary>
    private static async Task<(List<Chunk> Chunks, int Problems)> EnrichAsync(
        PipelineConfig config, IReadOnlyList<Edition> editions, List<Chunk> chunks, LabAiSession? ai, CancellationToken cancellationToken)
    {
        if (config.Index.Headers == ChunkHeaders.None && config.Index.Context is null)
        {
            return (chunks, 0);
        }

        IReadOnlyDictionary<string, string> contexts = new Dictionary<string, string>();
        var problems = 0;
        if (config.Index.Context is { } c)
        {
            if (ai is null)
            {
                throw new InvalidOperationException("Chunk contexts need an AI session.");
            }

            var writer = new ChunkContextWriter(ai.Providers.CreateChatClient(c.Profile, cacheResponses: true), ai.Prompts.GetById(c.Prompt), c.Parallel, c.MaxTokens);
            var written = await writer.WriteAsync(editions, chunks, cancellationToken).ConfigureAwait(false);
            contexts = written.ById;
            problems = written.Problems.Count;
        }

        var byId = editions.ToDictionary(e => e.Id, StringComparer.Ordinal);
        var tokens = O200kTokenCounter.Instance;
        return (
        [
            .. chunks.Select(chunk =>
            {
                var prefix = string.Join("\n", new[] { ChunkHeaders.For(config.Index.Headers, byId[chunk.Edition], chunk), contexts.GetValueOrDefault(chunk.Id) }
                    .Where(p => !string.IsNullOrEmpty(p)));
                return prefix.Length == 0 ? chunk : chunk.WithIndexPrefix(prefix, tokens.CountTokens(prefix));
            }),
        ], problems);
    }

    /// <summary>The book filter and the reranker of a configuration around its candidate retriever; the retriever itself without them.</summary>
    private static IRetriever WrapPipeline(
        PipelineConfig config, IRetriever candidates, IReadOnlyList<Edition> editions, EvidenceSpans? evidence, LabAiSession? ai, TimeProvider timeProvider, bool coldQueries)
    {
        var r = config.Retrieval;
        var languages = r.EditionLanguages ?? EditionLanguages.Any;
        if (r.Books is null && r.Rerank is null && r.Query is null && languages == EditionLanguages.Any)
        {
            return candidates;
        }

        LabAiSession Ai() => ai ?? throw new InvalidOperationException("A query transformation, a book router or a reranker needs an AI session.");
        var query = r.Query is { } q
            ? new QueryStage(
                new LlmQueryTransformer(
                    Ai().Providers.CreateChatClient(q.Profile, cacheResponses: true, readCache: !coldQueries),
                    Ai().Prompts.GetById(q.Prompt!),
                    editions,
                    q.Method,
                    q.Profile!,
                    q.Count!.Value),
                q.Original!.Value,
                q.FusionK)
            : null;
        IBookRouter? router = r.Books?.Filter switch
        {
            null or BookFilters.None => null,
            BookFilters.Oracle => new OracleBookRouter(evidence ?? throw new InvalidOperationException("The oracle book filter needs the evidence of the golden set.")),
            BookFilters.Vote => new VoteBookRouter(candidates, r.Books.Votes!.Value, r.Books.Share!.Value),
            BookFilters.Router => new LlmBookRouter(
                Ai().Providers.CreateChatClient(r.Books.Profile, cacheResponses: true, readCache: !coldQueries),
                Ai().Prompts.GetById(r.Books.Prompt!),
                editions,
                r.Books.Profile!),
            _ => throw new ArgumentException($"Unknown book filter '{r.Books.Filter}'."),
        };
        IReranker? reranker = r.Rerank?.Method switch
        {
            null or RerankMethods.None => null,
            RerankMethods.CrossEncoder => new CrossEncoderReranker(Ai().Providers.CreateReranker(r.Rerank.Profile!, readCache: !coldQueries)),
            RerankMethods.Llm => new LlmListwiseReranker(
                Ai().Providers.CreateChatClient(r.Rerank.Profile, cacheResponses: true, readCache: !coldQueries),
                Ai().Prompts.GetById(r.Rerank.Prompt!),
                r.Rerank.Profile!),
            _ => throw new ArgumentException($"Unknown rerank method '{r.Rerank.Method}'."),
        };
        var name = string.Join(" | ", new[]
        {
            languages == EditionLanguages.Any ? null : $"editions {languages}",
            router?.Name, query is null ? null : $"{query.Transformer.Name}{(query.Original ? " +original" : "")}", candidates.Name,
            reranker is null ? null : $"{reranker.Name} @{r.Rerank!.Depth}",
        }.OfType<string>());
        return new RetrievalPipeline(name, candidates, router, reranker, r.Rerank?.Depth ?? 0, timeProvider, query, languages);
    }

    /// <summary>
    /// The chunker of a configuration. <c>semantic</c> first embeds every sentence of the editions with the index's
    /// embedding profile (through the cache; the same sentence texts as <c>sentence-window</c>, so the two share it).
    /// </summary>
    public static async Task<IChunker> CreateChunkerAsync(PipelineConfig config, IReadOnlyList<Edition> editions, LabAiSession? ai, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(editions);
        var c = ChunkingStrategies.WithDefaults(config.Index.Chunking);
        if (!ChunkingStrategies.NeedsEmbeddings(c))
        {
            return CreateChunker(c);
        }

        if (ai is null || config.Index.Embedding is null)
        {
            throw new InvalidOperationException($"'{c.Strategy}' chunking needs an AI session and an embedding profile.");
        }

        var embedder = IndexEmbedder.Create(config, ai);
        var texts = SemanticChunker.SentenceTexts(editions, O200kTokenCounter.Instance);
        var vectors = await embedder.EmbedDocumentsAsync(texts, cancellationToken).ConfigureAwait(false);
        var lookup = new Dictionary<string, ReadOnlyMemory<float>>(StringComparer.Ordinal);
        for (var i = 0; i < texts.Count; i++)
        {
            lookup[texts[i]] = vectors[i];
        }

        return new SemanticChunker(c.BreakpointPercentile!.Value, c.MinTokens!.Value, c.MaxTokens!.Value, O200kTokenCounter.Instance, t => lookup[t]);
    }

    /// <summary>The chunker of a strategy that needs no model.</summary>
    public static IChunker CreateChunker(ChunkingConfig chunking)
    {
        ArgumentNullException.ThrowIfNull(chunking);
        var c = ChunkingStrategies.WithDefaults(chunking);
        var tokens = O200kTokenCounter.Instance;
        return c.Strategy switch
        {
            ChunkingStrategies.Fixed => new FixedTokenChunker(c.Size!.Value, c.Overlap!.Value, tokens),
            ChunkingStrategies.SentencePack => new SentencePackChunker(c.MaxTokens!.Value, c.OverlapSentences!.Value, tokens),
            ChunkingStrategies.ParagraphPack => new ParagraphPackChunker(c.MaxTokens!.Value, c.OverlapParagraphs!.Value, tokens),
            ChunkingStrategies.Paragraph => new ParagraphChunker(c.MinTokens!.Value, c.MaxTokens!.Value, tokens),
            ChunkingStrategies.SentenceWindow => new SentenceWindowChunker(c.Window!.Value, tokens),
            ChunkingStrategies.ParentChild => new ParentChildChunker(c.ChildTokens!.Value, c.ParentTokens!.Value, tokens),
            _ => throw new ArgumentException($"Chunking strategy '{c.Strategy}' needs a model or is not implemented."),
        };
    }
}
