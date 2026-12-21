namespace DocSearch.Api.Modules.Search;

// The JSON of POST /api/search (spec 09 §4), camelCase.

/// <summary>A search request.</summary>
/// <param name="Question">1–1000 characters after trim; en, ru or sv.</param>
/// <param name="K">Hits to return, 1 to <c>retrieval.depth</c>; default <c>retrieval.k</c>.</param>
/// <param name="Books">Book ids (<c>oz</c>, <c>alice</c>, <c>jungle-book</c>) to limit the search to; omitted or empty: all.</param>
public sealed record SearchRequest(string? Question, int? K = null, IReadOnlyList<string>? Books = null);

/// <summary>The configuration the service ran.</summary>
public sealed record SearchConfiguration(string Name, string File, string Chunking, string Embedding);

public sealed record SearchChapter(int Number, string? Title);

/// <summary>One hit, best first.</summary>
/// <param name="Rank">Final order (after the reranker), from 1.</param>
/// <param name="CandidateRank">Order of the vector search, before the reranker, from 1.</param>
/// <param name="Similarity">Cosine similarity of the vector search (the fused RRF score with a query transformation).</param>
/// <param name="Score">Score of the last stage that ordered the hit (the reranker's <c>1 / position</c> inside the rerank depth).</param>
/// <param name="Reranked">The reranker ordered this hit (inside its depth, and it answered).</param>
/// <param name="ChunkId">The corpus id of the chunk: <c>oz/en/c03#12</c>.</param>
/// <param name="Book">Book id: <c>oz</c>.</param>
/// <param name="Edition">Edition id: <c>oz/en</c>.</param>
/// <param name="Chapter">Number and title of the chapter.</param>
/// <param name="ParagraphIds">The paragraphs the chunk overlaps, in order: the ids an answer cites (<c>oz/en/c03/p040</c>).</param>
/// <param name="Start">Character offset into the edition's normalized text.</param>
/// <param name="End">Exclusive end offset.</param>
/// <param name="Tokens">Tokens of the text (o200k): what the chunk costs in a prompt.</param>
/// <param name="Text">The chunk's text, what the reranker and an answer model read.</param>
public sealed record SearchHitResponse(
    int Rank,
    int CandidateRank,
    double Similarity,
    double Score,
    bool Reranked,
    string ChunkId,
    string Book,
    string Edition,
    SearchChapter Chapter,
    IReadOnlyList<string> ParagraphIds,
    int Start,
    int End,
    int Tokens,
    string Text);

/// <summary>Time of one pipeline stage (<c>route</c>, <c>transform</c>, <c>embed</c>, <c>search</c>, <c>rerank</c>), in milliseconds.</summary>
public sealed record SearchTiming(string Stage, double Ms);

/// <summary>The search response.</summary>
/// <param name="Question">The question as searched (trimmed).</param>
/// <param name="Language">Detected language of the question: <c>en</c>, <c>ru</c> or <c>sv</c>.</param>
/// <param name="Configuration">The configuration the service ran.</param>
/// <param name="Books">The books the search was limited to (the request's filter or the router); null: all.</param>
/// <param name="Hits">The first <c>k</c> hits, best first.</param>
/// <param name="Timings">Time of each pipeline stage.</param>
/// <param name="TotalMs">Time of the whole request in the API, in milliseconds.</param>
/// <param name="Problems">Failures the pipeline survived with a fallback (<c>rerank: unavailable (...)</c>); null: none.</param>
public sealed record SearchResponse(
    string Question,
    string Language,
    SearchConfiguration Configuration,
    IReadOnlyList<string>? Books,
    IReadOnlyList<SearchHitResponse> Hits,
    IReadOnlyList<SearchTiming> Timings,
    double TotalMs,
    IReadOnlyList<string>? Problems);
