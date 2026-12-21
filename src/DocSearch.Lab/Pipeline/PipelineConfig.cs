using System.Text.Json;
using System.Text.Json.Serialization;

namespace DocSearch.Lab.Pipeline;

/// <summary>
/// A pipeline configuration (spec 02 §4): which editions are indexed, how they are chunked and embedded, and how the
/// question is searched. Files live in <c>evals/configs/</c>; the effective configuration (after <c>base</c> and
/// <c>--set</c>) is printed and stored with every report.
/// </summary>
public sealed record PipelineConfig
{
    public required string Name { get; init; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Description { get; init; }

    /// <summary>Edition ids to index: <c>oz/en</c>.</summary>
    public required IReadOnlyList<string> Editions { get; init; }

    public required IndexConfig Index { get; init; }

    public required RetrievalConfig Retrieval { get; init; }

    /// <summary>How an answer is written from the retrieved chunks (spec 06, I08); absent: retrieval only.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public AnswerConfig? Answer { get; init; }

    /// <summary>
    /// True when building or searching the index calls a model: dense or hybrid retrieval, <c>semantic</c> chunking, LLM
    /// chunk contexts, a query transformation, an LLM book router or a reranker.
    /// </summary>
    [JsonIgnore]
    public bool NeedsAi =>
        RetrievalModes.UsesEmbeddings(Retrieval.Mode)
        || ChunkingStrategies.NeedsEmbeddings(Index.Chunking)
        || Index.Context is not null
        || (Retrieval.Query is { } q && q.Method != QueryMethods.None)
        || Retrieval.Books?.Filter == BookFilters.Router
        || (Retrieval.Rerank is { } r && r.Method != RerankMethods.None);

    public static JsonSerializerOptions JsonOptions { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
        WriteIndented = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };
}

public sealed record IndexConfig
{
    public required ChunkingConfig Chunking { get; init; }

    /// <summary>Header line added before the indexed text (spec 04 §3): <c>none</c> or <c>book-chapter</c> (<see cref="Core.Chunking.ChunkHeaders"/>).</summary>
    public string Headers { get; init; } = "none";

    /// <summary>
    /// Contextual retrieval (spec 04 §3, <c>llm-context</c>): an LLM reads the chapter of each chunk and writes one or two
    /// sentences that place it there; they are indexed before the chunk (after the header). Absent: none.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ContextConfig? Context { get; init; }

    /// <summary>Embedding profile (<c>AI:EmbeddingProfiles</c>); needed by the dense mode.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Embedding { get; init; }

    /// <summary>
    /// Keep only the first n dimensions of every vector (Matryoshka truncation, spec 05 §2); the index renormalizes, so
    /// cosine stays cosine. Only for profiles marked <c>Matryoshka</c>. Null: the profile's full length.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Dimensions { get; init; }

    /// <summary>Add the profile's query and document prefixes (default). False embeds the bare texts: EXP-04 measures what the prefixes do.</summary>
    public bool Prefixes { get; init; } = true;
}

/// <summary>The writer of chunk contexts (EXP-08). Contexts are cached chat responses: a second build reads them.</summary>
public sealed record ContextConfig
{
    /// <summary>Chat profile of the writer.</summary>
    public required string Profile { get; init; }

    /// <summary>Prompt id; default <c>chunk-context.v1</c>.</summary>
    public string Prompt { get; init; } = "chunk-context.v1";

    /// <summary>Chapters written at a time; the chunks of one chapter go one after another, so the provider can reuse the chapter prefix.</summary>
    public int Parallel { get; init; } = 8;

    /// <summary>Output limit of one context.</summary>
    public int MaxTokens { get; init; } = 160;
}

/// <summary>
/// A chunking strategy and its parameters (spec 04 §2). Only the parameters of the strategy may be set; the loader fills
/// in the defaults of the strategy (<see cref="ChunkingStrategies.WithDefaults"/>), so the effective configuration shows
/// every value that shaped the chunks. Sizes are tokens of the neutral tokenizer.
/// </summary>
public sealed record ChunkingConfig
{
    /// <summary>One of <see cref="ChunkingStrategies.All"/>.</summary>
    public required string Strategy { get; init; }

    /// <summary>Window size (<c>fixed</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Size { get; init; }

    /// <summary>Tokens shared by neighboring windows (<c>fixed</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Overlap { get; init; }

    /// <summary>Size limit of a chunk (<c>sentence-pack</c>, <c>paragraph-pack</c>, <c>paragraph</c>, <c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MaxTokens { get; init; }

    /// <summary>Chunks below this are merged with the next (<c>paragraph</c>, <c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? MinTokens { get; init; }

    /// <summary>Sentences shared by neighboring chunks (<c>sentence-pack</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? OverlapSentences { get; init; }

    /// <summary>Paragraphs shared by neighboring chunks (<c>paragraph-pack</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? OverlapParagraphs { get; init; }

    /// <summary>Sentences added on each side of a matched sentence (<c>sentence-window</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Window { get; init; }

    /// <summary>Size of the indexed children (<c>parent-child</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ChildTokens { get; init; }

    /// <summary>Size of the returned parents, paragraph packs (<c>parent-child</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ParentTokens { get; init; }

    /// <summary>Percentile of neighbor-sentence distances where a chunk ends (<c>semantic</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? BreakpointPercentile { get; init; }
}

/// <summary>The chunking strategies (spec 04 §2), their parameters and defaults.</summary>
public static class ChunkingStrategies
{
    public const string Fixed = "fixed";
    public const string SentencePack = "sentence-pack";
    public const string ParagraphPack = "paragraph-pack";
    public const string Paragraph = "paragraph";
    public const string SentenceWindow = "sentence-window";
    public const string ParentChild = "parent-child";
    public const string Semantic = "semantic";

    public static IReadOnlyList<string> All { get; } = [Fixed, SentencePack, ParagraphPack, Paragraph, SentenceWindow, ParentChild, Semantic];

    /// <summary>The configuration with the defaults of its strategy for every parameter that is not set.</summary>
    public static ChunkingConfig WithDefaults(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Strategy switch
        {
            Fixed => c with { Size = c.Size ?? 512, Overlap = c.Overlap ?? 0 },
            SentencePack => c with { MaxTokens = c.MaxTokens ?? 256, OverlapSentences = c.OverlapSentences ?? 0 },
            ParagraphPack => c with { MaxTokens = c.MaxTokens ?? 512, OverlapParagraphs = c.OverlapParagraphs ?? 0 },
            Paragraph => c with { MinTokens = c.MinTokens ?? 64, MaxTokens = c.MaxTokens ?? 512 },
            SentenceWindow => c with { Window = c.Window ?? 2 },
            ParentChild => c with { ChildTokens = c.ChildTokens ?? 128, ParentTokens = c.ParentTokens ?? 1024 },
            Semantic => c with { BreakpointPercentile = c.BreakpointPercentile ?? 95, MinTokens = c.MinTokens ?? 64, MaxTokens = c.MaxTokens ?? 512 },
            _ => c,
        };
    }

    /// <summary>The parameters (JSON names) of a strategy.</summary>
    public static IReadOnlyList<string> Parameters(string strategy) => strategy switch
    {
        Fixed => ["size", "overlap"],
        SentencePack => ["maxTokens", "overlapSentences"],
        ParagraphPack => ["maxTokens", "overlapParagraphs"],
        Paragraph => ["minTokens", "maxTokens"],
        SentenceWindow => ["window"],
        ParentChild => ["childTokens", "parentTokens"],
        Semantic => ["breakpointPercentile", "minTokens", "maxTokens"],
        _ => [],
    };

    /// <summary>Errors of a configuration: unknown strategy, a parameter of another strategy, values out of range.</summary>
    public static IReadOnlyList<string> Validate(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Strategy))
        {
            return [$"Unknown chunking strategy '{c.Strategy}'; strategies: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        var allowed = Parameters(c.Strategy);
        var set = new (string Name, int? Value)[]
        {
            ("size", c.Size), ("overlap", c.Overlap), ("maxTokens", c.MaxTokens), ("minTokens", c.MinTokens),
            ("overlapSentences", c.OverlapSentences), ("overlapParagraphs", c.OverlapParagraphs), ("window", c.Window),
            ("childTokens", c.ChildTokens), ("parentTokens", c.ParentTokens), ("breakpointPercentile", c.BreakpointPercentile),
        };
        foreach (var (name, _) in set.Where(p => p.Value is not null && !allowed.Contains(p.Name)))
        {
            errors.Add($"'{name}' is not a parameter of '{c.Strategy}' chunking (it has {string.Join(", ", allowed)}).");
        }

        if (errors.Count > 0)
        {
            return errors;
        }

        var d = WithDefaults(c);
        var ok = d.Strategy switch
        {
            Fixed => d.Size >= 1 && d.Overlap >= 0 && d.Overlap < d.Size,
            SentencePack => d.MaxTokens >= 1 && d.OverlapSentences >= 0,
            ParagraphPack => d.MaxTokens >= 1 && d.OverlapParagraphs >= 0,
            Paragraph => d.MinTokens >= 0 && d.MaxTokens >= Math.Max(1, d.MinTokens!.Value),
            SentenceWindow => d.Window >= 0,
            ParentChild => d.ChildTokens >= 1 && d.ParentTokens >= d.ChildTokens,
            Semantic => d.BreakpointPercentile is >= 1 and <= 99 && d.MinTokens >= 0 && d.MaxTokens >= Math.Max(1, d.MinTokens!.Value),
            _ => false,
        };
        if (!ok)
        {
            errors.Add(d.Strategy switch
            {
                Fixed => "'fixed' chunking needs size ≥ 1 and 0 ≤ overlap < size.",
                SentencePack => "'sentence-pack' chunking needs maxTokens ≥ 1 and overlapSentences ≥ 0.",
                ParagraphPack => "'paragraph-pack' chunking needs maxTokens ≥ 1 and overlapParagraphs ≥ 0.",
                Paragraph => "'paragraph' chunking needs 0 ≤ minTokens ≤ maxTokens and maxTokens ≥ 1.",
                SentenceWindow => "'sentence-window' chunking needs window ≥ 0.",
                ParentChild => "'parent-child' chunking needs 1 ≤ childTokens ≤ parentTokens.",
                _ => "'semantic' chunking needs breakpointPercentile in 1..99 and 0 ≤ minTokens ≤ maxTokens.",
            });
        }

        return errors;
    }

    /// <summary>True when building the chunks needs embeddings (<c>semantic</c>).</summary>
    public static bool NeedsEmbeddings(ChunkingConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Strategy == Semantic;
    }
}

public sealed record RetrievalConfig
{
    /// <summary><c>dense</c>, <c>bm25</c>, <c>hybrid</c>, <c>random</c> or <c>oracle</c> (see <see cref="RetrievalModes"/>).</summary>
    public required string Mode { get; init; }

    /// <summary>Chunks passed on (to the answer model, later); the metrics are computed at every k and budget anyway.</summary>
    public int K { get; init; } = 10;

    /// <summary>How many chunks a search returns; recall@B4000 of small chunks needs more than 50.</summary>
    public int Depth { get; init; } = 100;

    public Bm25Config Bm25 { get; init; } = new();

    /// <summary>How the hybrid mode merges dense and BM25 (spec 05 §4); filled with defaults for <c>hybrid</c>, else absent.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public FusionConfig? Fusion { get; init; }

    /// <summary>Query transformation before the search (spec 05 §6); absent: the question as asked.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public QueryConfig? Query { get; init; }

    /// <summary>Book filter before the search (spec 05 §7); absent: all books.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public BooksConfig? Books { get; init; }

    /// <summary>
    /// Which editions a question searches when the index holds translations (EXP-11): <c>any</c>, <c>question</c> (the
    /// editions in the question's language) or <c>question+en</c> (and the English originals); see
    /// <see cref="Core.Retrieval.EditionLanguages"/>. Absent: any.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? EditionLanguages { get; init; }

    /// <summary>Reranker of the top candidates (spec 05 §5); absent: none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RerankConfig? Rerank { get; init; }

    /// <summary>Seed of the random mode.</summary>
    public int Seed { get; init; } = 1;
}

/// <summary>Fusion of the hybrid mode (EXP-05).</summary>
public sealed record FusionConfig
{
    /// <summary><c>rrf</c> (reciprocal rank fusion) or <c>weighted</c> (min-max normalized scores).</summary>
    public string Method { get; init; } = "rrf";

    /// <summary>The <c>k</c> of RRF: <c>Σ w / (k + rank)</c>; ignored by <c>weighted</c>.</summary>
    public double K { get; init; } = 60;

    /// <summary>Share of the dense list, 0..1; BM25 gets the rest. 0.5: plain RRF, or an even mix of the scores.</summary>
    public double DenseWeight { get; init; } = 0.5;

    /// <summary>Hits taken from each list before fusion (the N of spec 05 §1).</summary>
    public int Candidates { get; init; } = 50;
}

/// <summary>
/// A query transformation (EXP-09): an LLM turns the question into search texts; each is searched and the lists are fused
/// with RRF. The book router and the reranker still read the question as asked. <c>translate-to-en</c> (EXP-11)
/// translates a Russian or Swedish question and leaves an English one as it is, without a model call.
/// </summary>
public sealed record QueryConfig
{
    /// <summary>One of <see cref="QueryMethods.All"/>.</summary>
    public required string Method { get; init; }

    /// <summary>Chat profile of the transformation.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Profile { get; init; }

    /// <summary>Prompt id; default <c>query-rewrite.v1</c>, <c>query-multi.v1</c>, <c>query-hyde.v1</c>, <c>query-step-back.v1</c>, <c>query-translate-to-en.v1</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Prompt { get; init; }

    /// <summary>Queries written (<c>multi-query</c>, default 3).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Count { get; init; }

    /// <summary>Search the question as asked too and fuse it with the rest; default true for <c>multi-query</c> and <c>step-back</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public bool? Original { get; init; }

    /// <summary>The <c>k</c> of the RRF fusion of the searches.</summary>
    public double FusionK { get; init; } = 60;
}

public static class QueryMethods
{
    public const string None = "none";
    public const string Rewrite = "rewrite";
    public const string MultiQuery = "multi-query";
    public const string Hyde = "hyde";
    public const string StepBack = "step-back";
    public const string TranslateToEn = "translate-to-en";

    public static IReadOnlyList<string> All { get; } = [None, Rewrite, MultiQuery, Hyde, StepBack, TranslateToEn];

    public static QueryConfig WithDefaults(QueryConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c with
        {
            Prompt = c.Prompt ?? c.Method switch
            {
                MultiQuery => "query-multi.v1",
                _ => $"query-{c.Method}.v1",
            },
            Count = c.Method == MultiQuery ? c.Count ?? 3 : 1,
            Original = c.Original ?? c.Method is MultiQuery or StepBack,
        };
    }

    public static IReadOnlyList<string> Validate(QueryConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Method))
        {
            return [$"Unknown query method '{c.Method}'; methods: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        if (c.Method != None && string.IsNullOrWhiteSpace(c.Profile))
        {
            errors.Add($"The '{c.Method}' query transformation needs 'profile' (a chat profile).");
        }

        if (c.Method != MultiQuery && c.Count is not null)
        {
            errors.Add("'count' belongs to the 'multi-query' transformation.");
        }

        if (c.Count is < 1 or > 10)
        {
            errors.Add("'count' must be 1..10.");
        }

        if (c.FusionK < 0)
        {
            errors.Add("'fusionK' must be ≥ 0.");
        }

        return errors;
    }
}

/// <summary>Book filter (EXP-05). Parameters of another filter are errors; the loader fills the defaults of the filter.</summary>
public sealed record BooksConfig
{
    /// <summary>One of <see cref="BookFilters.All"/>.</summary>
    public required string Filter { get; init; }

    /// <summary>Top hits that vote (<c>vote</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Votes { get; init; }

    /// <summary>Share of the votes the leading book needs, else all books are searched (<c>vote</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? Share { get; init; }

    /// <summary>Chat profile of the classifier (<c>router</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Profile { get; init; }

    /// <summary>Prompt id of the classifier (<c>router</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Prompt { get; init; }
}

public static class BookFilters
{
    public const string None = "none";
    public const string Oracle = "oracle";
    public const string Vote = "vote";
    public const string Router = "router";

    public static IReadOnlyList<string> All { get; } = [None, Oracle, Vote, Router];

    public static BooksConfig WithDefaults(BooksConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Filter switch
        {
            Vote => c with { Votes = c.Votes ?? 5, Share = c.Share ?? 0.6 },
            Router => c with { Prompt = c.Prompt ?? "book-router.v1" },
            _ => c,
        };
    }

    public static IReadOnlyList<string> Validate(BooksConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Filter))
        {
            return [$"Unknown book filter '{c.Filter}'; filters: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        if (c.Filter != Vote && (c.Votes is not null || c.Share is not null))
        {
            errors.Add("'votes' and 'share' belong to the 'vote' book filter.");
        }

        if (c.Filter != Router && (c.Profile is not null || c.Prompt is not null))
        {
            errors.Add("'profile' and 'prompt' belong to the 'router' book filter.");
        }

        var d = WithDefaults(c);
        if (d.Filter == Vote && (d.Votes < 1 || d.Share is not (> 0 and <= 1)))
        {
            errors.Add("The 'vote' book filter needs votes ≥ 1 and 0 < share ≤ 1.");
        }

        if (d.Filter == Router && string.IsNullOrWhiteSpace(d.Profile))
        {
            errors.Add("The 'router' book filter needs 'profile' (a chat profile).");
        }

        return errors;
    }
}

/// <summary>Reranker (EXP-06).</summary>
public sealed record RerankConfig
{
    /// <summary>One of <see cref="RerankMethods.All"/>.</summary>
    public required string Method { get; init; }

    /// <summary>A rerank profile (<c>cross-encoder</c>, <c>AI:RerankProfiles</c>) or a chat profile (<c>llm</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Profile { get; init; }

    /// <summary>Candidates reranked; the rest keep their order after them.</summary>
    public int Depth { get; init; } = 20;

    /// <summary>Prompt id (<c>llm</c>).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Prompt { get; init; }
}

public static class RerankMethods
{
    public const string None = "none";
    public const string CrossEncoder = "cross-encoder";
    public const string Llm = "llm";

    public static IReadOnlyList<string> All { get; } = [None, CrossEncoder, Llm];

    public static RerankConfig WithDefaults(RerankConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Method == Llm ? c with { Prompt = c.Prompt ?? "rerank-listwise.v1" } : c;
    }

    public static IReadOnlyList<string> Validate(RerankConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Method))
        {
            return [$"Unknown rerank method '{c.Method}'; methods: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        if (c.Method != None && string.IsNullOrWhiteSpace(c.Profile))
        {
            errors.Add($"The '{c.Method}' reranker needs 'profile'.");
        }

        if (c.Method != Llm && c.Prompt is not null)
        {
            errors.Add("'prompt' belongs to the 'llm' reranker.");
        }

        if (c.Depth < 1)
        {
            errors.Add("The rerank depth must be ≥ 1.");
        }

        return errors;
    }
}

/// <summary>
/// The answer stage (spec 06, EXP-07): <c>rag</c> answers from the top <c>retrieval.k</c> chunks cut at
/// <see cref="ContextBudget"/> tokens; <c>closed-book</c> answers from the model's memory (the baseline of spec 06 §3);
/// <c>long-context</c> answers from whole chapters or books (<see cref="Scope"/>, spec 06 §5, EXP-10); <c>agent</c> lets
/// the model search and read with tools for up to <see cref="Steps"/> rounds, then answer (spec 06 §6, EXP-12).
/// </summary>
public sealed record AnswerConfig
{
    /// <summary><c>rag</c>, <c>closed-book</c>, <c>long-context</c> or <c>agent</c> (see <see cref="AnswerMethods"/>).</summary>
    public string Method { get; init; } = AnswerMethods.Rag;

    /// <summary>Chat profile of the answer model.</summary>
    public required string Profile { get; init; }

    /// <summary>Prompt id; default <c>answer.v1</c> (<c>rag</c>, <c>long-context</c>), <c>answer-closed-book.v1</c> or <c>agent.v1</c>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Prompt { get; init; }

    /// <summary>
    /// Tokens of the passage block, headers and ids included (<c>rag</c>; default 2000); for <c>agent</c> the new passages
    /// one search may show (default 2000: a first search with the question shows what RAG answers from).
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ContextBudget { get; init; }

    /// <summary>Passage order: <c>rank</c> or <c>book</c> (<c>rag</c>; default rank).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Order { get; init; }

    /// <summary>
    /// Paragraphs of the chapter added before and after each passage (spec 04 §3, <c>neighbors</c>; <c>rag</c>; default
    /// 0). They count against the budget.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Neighbors { get; init; }

    /// <summary>
    /// What a <c>long-context</c> answer reads: <c>oracle-chapter</c>, <c>retrieved-chapter</c>, <c>book</c>,
    /// <c>routed-book</c> (needs <c>retrieval.books</c> with filter <c>router</c>) or <c>all</c>
    /// (see <see cref="Core.Answering.LongContextScopes"/>); required for that method.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Scope { get; init; }

    /// <summary>The most rounds of tool calls of an <c>agent</c> answer (default 6, 1..12); then the model must answer.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? Steps { get; init; }
}

public static class AnswerMethods
{
    public const string Rag = "rag";
    public const string ClosedBook = "closed-book";
    public const string LongContext = "long-context";
    public const string Agent = "agent";

    public static IReadOnlyList<string> All { get; } = [Rag, ClosedBook, LongContext, Agent];

    public static AnswerConfig WithDefaults(AnswerConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        return c.Method switch
        {
            Rag => c with { Prompt = c.Prompt ?? "answer.v1", ContextBudget = c.ContextBudget ?? 2000, Order = c.Order ?? Core.Answering.PassageOrders.Rank, Neighbors = c.Neighbors ?? 0 },
            LongContext => c with { Prompt = c.Prompt ?? "answer.v1" },
            Agent => c with { Prompt = c.Prompt ?? "agent.v1", ContextBudget = c.ContextBudget ?? 2000, Steps = c.Steps ?? 6 },
            _ => c with { Prompt = c.Prompt ?? "answer-closed-book.v1" },
        };
    }

    public static IReadOnlyList<string> Validate(AnswerConfig c)
    {
        ArgumentNullException.ThrowIfNull(c);
        if (!All.Contains(c.Method))
        {
            return [$"Unknown answer method '{c.Method}'; methods: {string.Join(", ", All)}."];
        }

        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(c.Profile))
        {
            errors.Add("The answer needs 'profile' (a chat profile).");
        }

        if (c.Method != Rag && (c.Order is not null || c.Neighbors is not null))
        {
            errors.Add("'order' and 'neighbors' belong to the 'rag' answer method.");
        }

        if (c.Method is not (Rag or Agent) && c.ContextBudget is not null)
        {
            errors.Add("'contextBudget' belongs to the 'rag' and 'agent' answer methods.");
        }

        if (c.Steps is { } steps && (c.Method != Agent || steps is < 1 or > 12))
        {
            errors.Add(c.Method != Agent ? "'steps' belongs to the 'agent' answer method." : "'steps' must be 1..12.");
        }

        if (c.Method == LongContext && c.Scope is null)
        {
            errors.Add($"The 'long-context' answer method needs 'scope': {string.Join(", ", Core.Answering.LongContextScopes.Values)}.");
        }

        if (c.Scope is { } scope && (c.Method != LongContext || !Core.Answering.LongContextScopes.Values.Contains(scope)))
        {
            errors.Add(c.Method != LongContext
                ? "'scope' belongs to the 'long-context' answer method."
                : $"Unknown long-context scope '{scope}'; scopes: {string.Join(", ", Core.Answering.LongContextScopes.Values)}.");
        }

        if (c.Neighbors is < 0 or > 10)
        {
            errors.Add("'neighbors' must be 0..10.");
        }

        if (c.ContextBudget is < 100)
        {
            errors.Add("'contextBudget' must be ≥ 100 tokens.");
        }

        if (c.Order is { } order && !Core.Answering.PassageOrders.All.Contains(order))
        {
            errors.Add($"Unknown passage order '{order}'; orders: {string.Join(", ", Core.Answering.PassageOrders.All)}.");
        }

        return errors;
    }
}

/// <summary>BM25 parameters (Lucene defaults); tuned in I07.</summary>
public sealed record Bm25Config
{
    public double K1 { get; init; } = 1.2;

    public double B { get; init; } = 0.75;
}

public static class RetrievalModes
{
    public const string Dense = "dense";
    public const string Bm25 = "bm25";
    public const string Hybrid = "hybrid";
    public const string Random = "random";
    public const string Oracle = "oracle";

    public static IReadOnlyList<string> All { get; } = [Dense, Bm25, Hybrid, Random, Oracle];

    /// <summary>The mode embeds chunks and queries.</summary>
    public static bool UsesEmbeddings(string mode) => mode is Dense or Hybrid;

    /// <summary>Reference points, not candidates: never the best value of a report.</summary>
    public static bool IsReference(string mode) => mode is Random or Oracle;
}
