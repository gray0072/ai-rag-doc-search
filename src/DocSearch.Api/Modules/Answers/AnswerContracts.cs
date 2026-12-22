namespace DocSearch.Api.Modules.Answers;

// The JSON of POST /api/ask and the data of its Server-Sent Events (spec 09 §4), camelCase.

/// <summary>A question to answer.</summary>
/// <param name="Question">1–1000 characters after trim; en, ru or sv.</param>
/// <param name="Method"><c>agent</c> or <c>rag</c>; default the <c>answer.method</c> of the service configuration.</param>
/// <param name="Books">Book ids (<c>oz</c>, <c>alice</c>, <c>jungle-book</c>) to answer from; omitted or empty: all.</param>
/// <param name="Language"><c>en</c>, <c>ru</c> or <c>sv</c>: the language of the question; default detected from the text.</param>
/// <param name="ConversationId">A follow-up in this conversation: rewritten into a standalone question first; unknown: 404. Omitted: a new conversation.</param>
public sealed record AskRequest(
    string? Question, string? Method = null, IReadOnlyList<string>? Books = null, string? Language = null, string? ConversationId = null);

/// <summary>The configuration that answered: the main file for the agent, the RAG file for <c>rag</c>.</summary>
public sealed record AskConfiguration(string Name, string File, string Chunking, string Embedding, string AnswerProfile, string Prompt);

/// <summary>The answer (also the data of the <c>answer</c> event).</summary>
/// <param name="Answerable">False: a refusal (the passages do not answer, or the model failed).</param>
/// <param name="Text">The answer; each sentence ends with the ids of its paragraphs in square brackets.</param>
/// <param name="Language">The language of the answer as the model states it.</param>
/// <param name="Failed">The model gave no usable answer after the retry: the text is the fallback refusal.</param>
public sealed record AskAnswer(bool Answerable, string Text, string Language, bool Failed);

/// <summary>The chapter of a citation: <c>oz/en/c03</c>, its number and title.</summary>
public sealed record AskChapter(string Id, int Number, string Title);

/// <summary>
/// A valid citation, resolved to its paragraph: the id (<c>oz/en/c03/p040</c>), book, edition, book title, chapter, the
/// paragraph's offsets in the edition's normalized text (<c>end</c> exclusive) and its text.
/// </summary>
public sealed record AskCitation(string Id, string Book, string Edition, string BookTitle, AskChapter Chapter, int Start, int End, string Text);

/// <summary>
/// A passage of the answer's context, numbered as the model saw it. <c>chunkId</c> is the chunk of a search passage, or
/// <c>read:&lt;first&gt;..&lt;last&gt;</c> for a passage of the agent's <c>read</c> tool; <c>paragraphIds</c> are the
/// paragraphs it shows (the ids an answer may cite); <c>start</c> / <c>end</c> the chunk's offsets; <c>tokens</c> the
/// rendered passage (o200k); <c>text</c> the passage as the model saw it, header and paragraph ids included.
/// </summary>
public sealed record AskPassage(int Number, string ChunkId, string Edition, IReadOnlyList<string> ParagraphIds, int Start, int End, int Tokens, string Text);

/// <summary>
/// A tool call of the agent (RAG: its one retrieval as a <c>search</c>): the round, the tool, the arguments as the model
/// sent them (JSON), the chunk ids of the new passages it showed, their tokens, its time, and why it was refused (null
/// when it ran).
/// </summary>
public sealed record AskStep(int Step, string Tool, string Arguments, IReadOnlyList<string> Passages, int Tokens, double Ms, string? Error);

/// <summary>
/// The answer-model calls of the request and the rewrite of a follow-up, priced with <c>AI:Pricing</c> (rerank calls
/// inside the searches are not counted, I19).
/// </summary>
public sealed record AskUsage(int ModelCalls, long InputTokens, long OutputTokens, long CachedInputTokens, decimal? CostUsd);

/// <summary>
/// What the request paid to the providers (I19, spec 13 §4): every AI call of the request that was not a cache hit (the
/// rewrite, the query embeddings, the rerank calls inside the searches, the answer model), priced with
/// <c>AI:Pricing</c>; <c>providerCalls</c> such calls, <c>cacheHits</c> chat responses and embeddings read from the AI
/// cache. A fully cached answer pays 0. The daily budgets count this.
/// </summary>
public sealed record AskPaid(decimal Usd, int ProviderCalls, int CacheHits);

/// <summary>Time of a stage: <c>retrieve</c>, <c>answer</c> (RAG); <c>model</c>, <c>tools</c> (agent); in milliseconds.</summary>
public sealed record AskTiming(string Stage, double Ms);

/// <summary>
/// The answer response. <c>question</c> is the question as asked; <c>standaloneQuestion</c> the rewrite of a follow-up
/// that was answered instead (null when the question was not rewritten); <c>conversationId</c> the conversation of the
/// turn (a new one when the request named none) and <c>turnId</c> the stored turn. <c>invalidCitations</c> are cited ids that were not in the context (hallucinated);
/// <c>uncited</c>: answerable, but no valid citation; <c>misquotes</c>: quotes of 4+ words not found in the cited
/// paragraphs (English questions). <c>passages</c> are what the model read; <c>steps</c> the agent's tool calls (RAG: one
/// <c>search</c>); <c>usage</c> the answer-model calls and the rewrite; <c>totalMs</c> the whole request in the API;
/// <c>problems</c> failures the answer survived (<c>rerank: unavailable (...)</c>, <c>agent: token budget reached</c>,
/// <c>rewrite: …</c>), null: none. I19: <c>paid</c> what the request paid to the providers; <c>traceId</c> the W3C
/// trace id of the request (the trace in the Aspire dashboard; stored with the turn), null without tracing.
/// </summary>
public sealed record AskResponse(
    string Question,
    string Language,
    string Method,
    string? StandaloneQuestion,
    string ConversationId,
    string TurnId,
    AskConfiguration Configuration,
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
    IReadOnlyList<string>? Problems,
    AskPaid? Paid = null,
    string? TraceId = null);

// Event data of the stream (Accept: text/event-stream), in the order they come.

/// <summary>
/// <c>started</c>: first, after validation. <c>conversationId</c> and <c>turnId</c> are those the turn is stored under when
/// its answer is complete; <c>traceId</c> the trace of the request (I19), so a failed stream can be found too.
/// </summary>
public sealed record AskStartedEvent(string Question, string Language, string Method, string ConversationId, string TurnId, string? TraceId = null);

/// <summary>
/// <c>rewrite</c>: a follow-up only, after its rewrite: the standalone question that is answered, null when the
/// question is answered as asked (the model kept it, or the rewrite failed: see <c>problems</c> of <c>usage</c>).
/// </summary>
public sealed record AskRewriteEvent(string? StandaloneQuestion);

/// <summary>
/// <c>model</c>: after each model call of the agent. <c>kind</c> is <c>tools</c> (the reply could call tools) or
/// <c>answer</c> (the answer asked for without tools); <c>text</c> what the model wrote besides tool calls, null when nothing.
/// </summary>
public sealed record AskModelEvent(int Step, string Kind, double Ms, long InputTokens, long OutputTokens, string? Text);

/// <summary>
/// <c>search</c>: after each search of the agent; RAG: once, after its retrieval. <c>book</c> is the book the search was
/// limited to (RAG: the books of the filter, comma-separated), null: all; <c>passages</c> the chunk ids of the new passages.
/// </summary>
public sealed record AskSearchEvent(int Step, string? Query, string? Book, IReadOnlyList<string> Passages, int Tokens, double Ms, string? Error);

/// <summary>
/// <c>read</c>: after each <c>read</c> of the agent: the paragraph id it asked for and <c>n</c>, the paragraphs after it
/// (negative: before; null when the model sent no valid number).
/// </summary>
public sealed record AskReadEvent(int Step, string? Id, int? N, IReadOnlyList<string> Passages, int Tokens, double Ms, string? Error);

/// <summary><c>citations</c>: after <c>answer</c>; the same objects as in the JSON response.</summary>
public sealed record AskCitationsEvent(IReadOnlyList<AskCitation> Citations, IReadOnlyList<string> InvalidCitations, bool Uncited, IReadOnlyList<string> Misquotes);

/// <summary><c>usage</c>: after <c>citations</c>; <c>paid</c> as in the JSON response (I19).</summary>
public sealed record AskUsageEvent(
    int ModelCalls, long InputTokens, long OutputTokens, long CachedInputTokens, decimal? CostUsd, IReadOnlyList<AskTiming> Timings, double TotalMs,
    IReadOnlyList<string>? Problems, AskPaid? Paid = null);

/// <summary>
/// <c>error</c>: instead of the rest when something fails after the stream started; the stream then ends. <c>code</c> is
/// <c>timeout</c>, <c>answerFailed</c>, <c>embeddingUnavailable</c> or <c>internal</c>.
/// </summary>
public sealed record AskErrorEvent(string Code, string Message);

/// <summary><c>done</c>: always the last event of a good stream.</summary>
public sealed record AskDoneEvent;
