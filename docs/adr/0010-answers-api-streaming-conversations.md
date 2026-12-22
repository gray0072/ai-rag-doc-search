# ADR-0010 — Answers API: SSE progress events, the answer as one event, conversations by question rewriting, RAG from a second measured file

> [Docs](../README.md) › [ADRs](README.md) › ADR-0010

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I15

## Context
I14 put the recommended retrieval behind `POST /api/search` with the lab's numbers. I15 adds the answers. The
recommended pipeline ([ADR-0007](0007-recommended-pipeline.md)) answers with the agent of EXP-12: it searches 1–5
times (2.1 on average) before it answers, so one question makes **2–6 chat calls** (agent rounds and one rerank per
search) and takes **3.7 s median, 7.4 s p95** cold (EXP-12). ADR-0007 already concluded that a service must show
progress and cap the rounds. Single-shot RAG (`baseline.json`) stays the cheaper, faster option (2.5–2.8 s median).

Forces:
- **Waiting without feedback.** Four seconds of a blank screen feel broken; a list of the searches the agent makes
  ("search: Scarecrow brains", "read oz/en/c16/p012") explains the wait and shows how the answer was found.
- **The answer is a structured object.** The model returns JSON (`answerable`, `answer`, `citations`, `language`;
  spec [06 §1](../spec/06-answering.md#1-contract)), and the service checks the citations against the context before
  it can say which ones are valid. A refusal is a field, not a phrase.
- **Parity through the cache.** The answers must equal the lab's (FR-S10). That holds only if the service sends the
  model exactly the lab's messages and tools; then every answer the lab paid for is a cache hit, and the parity run
  costs nothing.
- **Follow-up questions.** A chat UI (I16) invites "And what did he give her?". Alone, such a question retrieves
  nothing useful: the pronouns point into the conversation, not into the books.
- **One measured file is what the service runs** ([ADR-0008](0008-service-architecture.md)). A request that wants RAG
  must still run something the harness measured.
- FilmSearch is the model for the shape: an assistant that streams events and keeps conversations with a rolling
  summary ([FilmSearch spec 06](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/spec/06-ai-assistant.md)).

## Options

### (a) Transport of progress
1. **SSE over `POST`, with content negotiation**: `POST /api/ask` with `Accept: text/event-stream` gets
   `text/event-stream`, any other request JSON. Plain HTTP, one endpoint for both, works through proxies and the Aspire
   dashboard's traces; one direction is all an answer needs. The browser's `EventSource` supports only `GET`, so the UI
   reads the stream with `fetch` and a stream reader (a few lines; FilmSearch does the same). ASP.NET Core 10 writes
   SSE with `TypedResults.ServerSentEvents` (FilmSearch I11).
2. **WebSocket / SignalR**: two-way, reconnects, groups. More moving parts (a hub, a client library, sticky sessions
   behind a load balancer) for a one-way stream of a few events per question.
3. **NDJSON over `POST`** (one JSON object per line): as simple as SSE, but no standard event names or framing, and no
   tooling in browsers or HTTP clients that knows it.
4. **Polling**: `POST` starts a job, `GET` reads its state. Needs stored job state and adds latency; reasonable for
   long jobs (the I17 import), not for a 4-second answer.

### (b) What is streamed
1. **Events per step, the answer as one event**: `started`, then `model`, `search`, `read` as the agent works, then
   `answer`, `citations`, `usage`, `done`; an `error` event replaces the rest when something fails after the start.
2. **Token streaming of the answer text** (as FilmSearch streams its free-text assistant answers): the first words
   appear sooner. But here the answer is a JSON object: its prefix
   is not valid JSON and needs a partial parser; the citations can only be checked when it is complete, so a client
   would show text whose sources are not yet known valid; the structured-output retry may replace a streamed answer;
   and a cached response (every parity question, every repeated question) arrives whole, so the stream would behave
   differently for cached and fresh answers. The answer call is the last and shortest part of the wait (the searches
   take most of it).

### (c) Conversations
1. **Stored conversations, the follow-up rewritten into a standalone question** (`query-condense.v1`): one small chat
   call (DeepSeek Flash, temperature 0, cached) turns the last turns and the follow-up into a question that stands
   alone, in the follow-up's language. The agent or RAG then answers that question with the measured single-question
   pipeline. A follow-up that rewrites to a known question hits the same cache. Measurable: a follow-up set can compare
   the raw follow-up, its rewrite and the golden question it stands for.
2. **Send the history to the agent** (previous turns as messages): no extra call, the model sees everything. But every
   follow-up becomes a new, unmeasured prompt shape; no cached answer can be reused (the history is in the key); the
   context grows with each turn; and the agent's searches still start from whatever query it writes.
3. **Rolling summary** (FilmSearch): older turns are folded into a summary kept on the conversation, the recent turns
   are sent as messages. Built for long assistant sessions with tools that change state (a cart). For questions over
   books, the follow-up needs one or two previous turns, not a summary; and it has the cons of option 2.

### (d) How a request chooses RAG
1. **A second measured configuration file**: `method: rag` takes the `answer` section of `Pipeline:RagConfigFile`
   (default `evals/configs/baseline.json`, the research baseline). At startup the service checks that the file has
   `answer.method: rag` and the same `editions`, `index` and `retrieval` as the main file, so both methods share the
   index and the search. What RAG does is again a file the harness measured.
2. **Answer options in `appsettings.json`** (profile, prompt, context budget): no second file, but the options are a
   second, unmeasured definition of the pipeline next to the file format, and they drift from what the lab ran.

## Decision
- **(a) Option 1**: SSE over `POST /api/ask` with content negotiation; JSON for any other `Accept`. Validation errors,
  an unknown conversation, 429 and `indexNotReady` are checked before the stream starts and return normal Problem
  Details; after the first event a failure is an `error` event `{ code, message }` and the end of the stream, never a
  broken connection.
- **(b) Option 1**: events per step from an observer of the agent (it only observes, in trace order); the answer as one
  `answer` event, then `citations`, `usage` and `done`. No token streaming in I15.
- **(c) Option 1**: conversations and turns stored in PostgreSQL; a follow-up and the last `Answers:HistoryTurns` (3)
  turns go to `query-condense.v1`; the standalone question is answered and returned (`standaloneQuestion`, the
  `rewrite` event). The rewrite code (`QuestionCondenser`) is in `DocSearch.Pipeline`, so the lab measures what the
  service runs (I15 step 5: about 15 dev follow-ups in en, ru and sv).
- **(d) Option 1**: `Pipeline:RagConfigFile`, default `baseline.json`.

The contract (request, response, events, errors, guardrails) is [spec 09 §4](../spec/09-service.md#post-apiask).

AI note: the choices share one idea. The service keeps answering **single, measured questions**: the transport only
reports what the measured pipeline does, the rewrite turns a conversation back into a single question, and RAG comes
from a measured file. Everything that makes the answer different from the lab's (a history in the prompt, a streamed
partial answer, settings outside the file) is kept out, so the parity run can prove the answers equal.

## Consequences
- The UI (I16) shows each search and read while the agent works and the full answer with checked citations at once; it
  reads the stream with `fetch`, not `EventSource`.
- The first words of an answer appear only when the answer is complete (about the time of one answer call after the
  last search). If that matters in the UI, a later iteration can stream the `answer` field's text with a partial JSON
  parser and send the checked citations after it; the event names leave room for an `answer.delta` event.
- A follow-up costs one more small chat call (~$0.0001) and ~0.5–1 s; a question that stands alone is returned
  unchanged. A wrong rewrite answers the wrong question: the response shows `standaloneQuestion`, so a user (and the
  logs) can see it. The quality is measured in I15 step 5.
- Long conversations lose turns older than `Answers:HistoryTurns`; a rolling summary can be added later if users ask
  follow-ups that reach further back.
- Every ask is stored as a turn (no owner until I18): the parity run adds one conversation per question.
- Reversal: the JSON form does not depend on SSE; the conversation tables can be dropped without touching the
  answers; `method: rag` can be removed by deleting one setting.

---

**Previous:** [ADR-0009](0009-vector-storage-pgvector.md) · **See also:** [Spec 09 — Service](../spec/09-service.md) ·
[I15 plan](../plan/iterations/I15-answers-api.md) · [ADR-0007](0007-recommended-pipeline.md) ·
[06 — Answering](../spec/06-answering.md) · [All ADRs](README.md) · [Docs hub](../README.md)
