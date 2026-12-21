using DocSearch.Core.Chunking;
using DocSearch.Core.Corpus;
using DocSearch.Core.Evaluation;
using DocSearch.Core.Retrieval;
using DocSearch.Core.Text;

namespace DocSearch.Pipeline;

/// <summary>
/// Builds the parts of a configuration that the lab and the service share (ADR-0008): the chunker, the enrichment of
/// the chunks (index prefixes) and the <see cref="RetrievalPipeline"/> (edition languages, book router, query
/// transformation, reranker) around a candidate retriever. The candidates come from the host: the lab's in-memory
/// index, the service's database.
/// </summary>
public static class PipelineFactory
{
    /// <summary>
    /// The chunker of a configuration. <c>semantic</c> first embeds every sentence of the editions with the index's
    /// embedding profile (through the cache; the same sentence texts as <c>sentence-window</c>, so the two share it).
    /// </summary>
    public static async Task<IChunker> CreateChunkerAsync(PipelineConfig config, IReadOnlyList<Edition> editions, IPipelineAi? ai, CancellationToken cancellationToken)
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
    /// The chunks with their index prefix (spec 04 §3): the header line, then the LLM-written context. Returns the
    /// chunks unchanged when the configuration has no enrichment, and the number of chunks the writer left without a
    /// context.
    /// </summary>
    public static async Task<(IReadOnlyList<Chunk> Chunks, int Problems)> EnrichAsync(
        PipelineConfig config, IReadOnlyList<Edition> editions, IReadOnlyList<Chunk> chunks, IPipelineAi? ai, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(editions);
        ArgumentNullException.ThrowIfNull(chunks);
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

    /// <summary>
    /// The query side of a configuration around its candidate retriever: the edition language filter, the book filter,
    /// the query transformation and the reranker, as a <see cref="RetrievalPipeline"/>; the candidate retriever itself
    /// when the configuration has none of them.
    /// </summary>
    /// <param name="config">The configuration.</param>
    /// <param name="candidates">The candidate retriever (dense, hybrid, ...).</param>
    /// <param name="editions">The editions of the index; the router and the transformations list their books.</param>
    /// <param name="evidence">Evidence spans; the oracle book filter needs them.</param>
    /// <param name="ai">The providers and prompts; the LLM stages need them.</param>
    /// <param name="timeProvider">Clock of the stage timings.</param>
    /// <param name="coldQueries">Query-time model calls (router, transformation, reranker) skip the cache read: real latency.</param>
    /// <param name="rerankFallback">
    /// A reranker whose model cannot be reached keeps the candidate order and reports a problem
    /// (<see cref="FallbackReranker"/>) instead of failing the search: the service. The lab stops instead.
    /// </param>
    public static IRetriever WrapCandidates(
        PipelineConfig config, IRetriever candidates, IReadOnlyList<Edition> editions, EvidenceSpans? evidence, IPipelineAi? ai, TimeProvider timeProvider,
        bool coldQueries = false, bool rerankFallback = false)
    {
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(editions);
        var r = config.Retrieval;
        var languages = r.EditionLanguages ?? EditionLanguages.Any;
        if (r.Books is null && r.Rerank is null && r.Query is null && languages == EditionLanguages.Any)
        {
            return candidates;
        }

        IPipelineAi Ai() => ai ?? throw new InvalidOperationException("A query transformation, a book router or a reranker needs an AI session.");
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
        if (reranker is not null && rerankFallback)
        {
            reranker = new FallbackReranker(reranker);
        }

        var name = string.Join(" | ", new[]
        {
            languages == EditionLanguages.Any ? null : $"editions {languages}",
            router?.Name, query is null ? null : $"{query.Transformer.Name}{(query.Original ? " +original" : "")}", candidates.Name,
            reranker is null ? null : $"{reranker.Name} @{r.Rerank!.Depth}",
        }.OfType<string>());
        return new RetrievalPipeline(name, candidates, router, reranker, r.Rerank?.Depth ?? 0, timeProvider, query, languages);
    }
}
