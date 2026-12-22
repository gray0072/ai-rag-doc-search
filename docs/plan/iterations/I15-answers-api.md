# I15 — Answers API: RAG and the agent, streaming, citations

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I15 · ← [I14](I14-service-skeleton-search-api.md) · [I16](I16-chat-ui.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I14 |
| **Parallel with** | I16 |
| **Spec** | [09 Service](../../spec/09-service.md) (§2 data model, §4 API: [ask](../../spec/09-service.md#post-apiask), [paragraphs](../../spec/09-service.md#get-apiparagraphsid), [conversations](../../spec/09-service.md#conversations), §5 configuration, [§6 parity](../../spec/09-service.md#answers-i15)), [06 Answering](../../spec/06-answering.md) (§6 agentic mode); [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md), [ADR-0007](../../adr/0007-recommended-pipeline.md) |
| **Requirements** | [FR-S6..S10](../../spec/01-requirements.md#service), FR-A2, FR-A3, NFR-6, NFR-7, NFR-9 |

## Goal
`POST /api/ask` answers a question in en, ru or sv with the recommended pipeline (the agent over the I14 search,
[ADR-0007](../../adr/0007-recommended-pipeline.md)) or with single-shot RAG, as JSON or as a stream of Server-Sent
Events that shows each search while the agent works. Every citation resolves to its paragraph text and position, and
`GET /api/paragraphs/{id}` gives the paragraph with its neighbors for the citation view of I16. A follow-up question in
a stored conversation is rewritten into a standalone question first. **The proof that the port is right**: the lab's
answer evaluation, sent through the API, gives the same answers on dev as the in-memory run.

## You will learn
- **An agent loop inside a service**: the same loop as in the lab, but with limits a public endpoint needs (rounds, a
  token budget per request, a time limit, a cap on concurrent answers), and with each step reported as it happens.
- **Streaming progress with SSE**: one `POST` endpoint with content negotiation, named events, an `error` event
  instead of a broken connection, and why the answer itself is not streamed token by token when it is a JSON object
  with citations ([ADR-0010](../../adr/0010-answers-api-streaming-conversations.md)).
- **Grounded citations as a contract**: the API returns only cited ids that were in the model's context, each resolved
  to its paragraph text and offsets; hallucinated ids are listed apart. A client can show the source of every claim.
- **Conversation memory by question rewriting**: a follow-up ("And what did he give her?") retrieves nothing useful
  alone. Rewriting it into a standalone question keeps the measured single-question pipeline and its cache, and is
  measured on a small set of follow-ups.
- **Parity of LLM answers through a response cache**: an LLM answer is reproducible only if the service sends exactly
  the lab's messages and tools; then the lab's cached answers are cache hits and the parity run costs nothing.
- **Guardrails** for cost and latency: what to cap, where the caps sit, and how a capped run still answers.

## Design

```mermaid
flowchart LR
    C[Client<br/>JSON or SSE] -->|POST /api/ask| A[Answers module]
    A -->|follow-up| R[QuestionCondenser<br/>query-condense.v1]
    R --> CV[(conversations<br/>turns)]
    A --> S[AnswerService]
    S -->|method agent| AG[AgentAnswerer<br/>DocSearch.Pipeline]
    S -->|method rag| RAG[LlmAnswerer<br/>DocSearch.Pipeline]
    AG -->|search tool| SP[SearchService pipeline<br/>pgvector + rerank]
    AG -->|read tool| ED[Editions<br/>books folder]
    RAG --> SP
    AG -->|observer: model, search, read| A
    S --> CI[Citations resolved<br/>AnswerChecks + paragraphs]
    C -->|GET /api/paragraphs/id| P[Paragraphs module] --> DB[(PostgreSQL)]
    SP --> DB
```

- **Shared answering** (step 2): `LlmAnswerer` and `AgentAnswerer` move from the lab to `DocSearch.Pipeline`
  (namespace `DocSearch.Pipeline.Answering`), with a factory that builds them from a `PipelineConfig`, `IPipelineAi`,
  an `IRetriever` and the editions, so the lab and the service build them the same way. `AnswerJudge` and
  `AnswerPipeline` stay in the lab. The agent gets two optional extras whose defaults keep today's behavior exactly: an
  observer called after each model call and each tool call, in trace order, and a token budget (`maxInputTokens`).
- **Ask** (step 4): `AnswerService` in `DocSearch.Infrastructure/Answers` builds the agent and the RAG answerer
  lazily, like `SearchService`, over the `SearchService` pipeline: the agent's `search` tool is the service's retrieval
  (pgvector + rerank with fallback), `read` uses the service's editions. The method comes from the configuration file
  (`recommended.json`: agent); `method: rag` uses the `answer` section of a second measured file,
  `Pipeline:RagConfigFile` (`baseline.json`), checked at startup to have the same editions, index and retrieval.
  Response contract and SSE events: [spec 09 §4](../../spec/09-service.md#post-apiask).
- **Paragraphs** (step 3): `GET /api/paragraphs/{**id}?before=&after=` from the database, neighbors in the same
  chapter.
- **Conversations** (step 5): tables `conversations` and `turns`; a follow-up and the last `Answers:HistoryTurns` turns
  go to the prompt `query-condense.v1` (DeepSeek Flash, temperature 0, cached), which returns a standalone question in
  the follow-up's language. The standalone question is what the agent or RAG answers, so it hits the same cache as a
  question asked without a conversation. `QuestionCondenser` is in `DocSearch.Pipeline`, so the lab measures what the
  service runs.
- **Parity** (step 6): `lab eval answers --api <url>` runs each configuration in memory and through `POST /api/ask`,
  rebuilds the API run's context from `passages` and its trace from `steps`, and scores and judges both the same way.
- AI note: the service must send the model exactly the lab's messages and tools (same prompts, tool declarations and
  passage rendering; no query ids in any prompt or cache key). Then a question the lab answered is a cache hit, and a
  difference in answers can only come from a different context, which the parity section shows.

## Tasks

### Step 1: docs
- [x] Prompt log, roadmap status, this plan.
- [x] [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md) *Answers API: SSE progress events, the answer
  as one event, conversations by question rewriting, RAG from a second measured file*.
- [x] Spec 09: data model of conversations (§2), `POST /api/ask` with SSE events, errors and guardrails,
  `GET /api/paragraphs/{id}`, conversation endpoints and the follow-up rewrite (§4), `Answers:*` and
  `Pipeline:RagConfigFile` (§5), answer parity (§6); FR-S6..S10 and NFR-9 in spec 01; spec 00 "Next"; docs hub.

### Step 2: shared answering
- [x] Move `LlmAnswerer`, `AgentAnswerer` and `AgentResult` to `DocSearch.Pipeline/Answering`; `AnswerJudge` and
  `AnswerPipeline` stay in the lab and use them.
- [x] Factory methods (in `PipelineFactory` or a new `AnswerFactory`) that create the RAG answerer and the agent from a
  configuration, `IPipelineAi`, an `IRetriever` and the editions.
- [x] Agent observer (`IAgentObserver` or a callback): after each model call (step, kind, ms, tokens, text) and each
  tool call (the trace's `AgentToolCall`), in trace order; it only observes.
- [x] Token budget (`int? maxInputTokens`): when the summed input tokens reach it after a round, the agent asks for the
  answer as at the step limit (`LimitHit`, problem `agent: token budget reached`). Null in the lab.
- [x] Unit tests for the observer order and the budget; proof of no behavior change: a cached `lab eval answers` of
  `exp-12/agent-6.json` and `exp-12/rag.json` on dev (aggregation, multi-hop, fact) gives identical answers and metrics
  before and after, 0 new provider calls (`lab cache stats`).

### Step 3: paragraphs API
- [x] `ParagraphReader` in `Infrastructure/Reading`: the paragraph, `before` and `after` neighbors in its chapter
  (0–20, default 2), `hasBefore` / `hasAfter`, from the latest document version.
- [x] Module `Paragraphs` (`AddParagraphsModule` / `MapParagraphsEndpoints`), `GET /api/paragraphs/{**id}`; Problem
  Details `invalidParagraphId`, `neighborsOutOfRange`, `paragraphNotFound`.
- [x] Integration tests on an imported database (fake vectors): a paragraph in the middle, at the start and end of a
  chapter, the errors.

### Step 4: ask API
- [x] `AnswersOptions` (section `Answers`, validated at start), `Pipeline:RagConfigFile` loaded and checked at startup
  (same editions, index and retrieval as the main file; `answer.method: rag`).
- [x] `AnswerService`: lazy build of the agent and the RAG answerer over the `SearchService` pipeline and editions;
  books filter (RAG: the retrieval filter; agent: only these books in the tool and the editions); language given or
  detected; citations resolved; usage priced with `AI:Pricing`; guardrails (steps, token budget, timeout, concurrency).
- [x] Module `Answers` (`AddAnswersModule` / `MapAnswersEndpoints`): `POST /api/ask`, JSON response (`AskResponse`)
  and SSE (`Accept: text/event-stream`) with the events of spec 09; validation and `indexNotReady` before the stream;
  an `error` event for failures after it started.
- [x] Integration tests with the fake provider: scripted tool calls then a JSON answer; JSON and SSE responses (event
  order, `done` last); an `error` event on a model failure; validation codes; 429; timeout.

### Step 5: conversations
- [x] Migration `I15_AddConversations` (`conversations`, `turns`, cascade delete).
- [x] Prompt `query-condense.v1` and `QuestionCondenser` in `DocSearch.Pipeline`; follow-ups in `POST /api/ask`
  (`conversationId`, `rewrite` event, `standaloneQuestion`); a failed rewrite answers the raw follow-up with a problem.
- [x] `GET /api/conversations`, `GET /api/conversations/{id}`, `DELETE /api/conversations/{id}`; 404
  `conversationNotFound`.
- [x] Dataset `evals/datasets/followups.jsonl` (~15 dev follow-ups in en, ru, sv on dev golden questions) and
  `lab eval followups -c evals/configs/recommended.json`: recall@B2000 and MRR of the raw follow-up, the rewrite and
  the golden question, per language. Hypothesis (before the run): raw follow-ups lose most of the recall; rewrites are
  within 0.05 of the golden questions. Report `evals/reports/<date>_EXP-M5_i15-followups.md`.
- [x] Integration tests: a conversation of two turns, the rewrite sent and stored, list, get, delete, unknown id.

### Step 6: parity
- [x] `lab eval answers --api <url>`: a run `<name>@api` per configuration through `POST /api/ask` (JSON, the
  configuration's method, the golden language sent); context from `passages`, trace from `steps`; a section *API
  parity*; refuse a service with another configuration.
- [x] Cost estimate first, then the dev run of `recommended.json` (`-e EXP-M5 --label i15-parity`); report in
  `evals/reports/`.

### Step 7: docs and Result
- [x] README (answers API in the quick start), AGENTS.md (commands and pitfalls of I15), this Result, findings if a
  number is new.

### Step 8: review
- [x] A review of the whole change against AGENTS.md, spec 09 and the ADRs; fixes; all checks green locally (see
  Review). CI runs after the push: check `gh run list --branch main`.

## Out of scope
- Token streaming of the answer text (ADR-0010: the answer is one JSON object with citations; revisit with the UI).
- Users and owners of conversations (I18); the UI (I16).
- Rolling summaries of long conversations (the rewrite reads only the last `Answers:HistoryTurns` turns).
- Long-context and closed-book methods in the service (`method` is `agent` or `rag`).
- The cost of the rerank calls inside the searches in the per-request usage, a bounded usage ledger, dashboards (I19).

## Acceptance criteria
- [x] Parity on dev: `lab eval answers --api` over `recommended.json` gives the same answer text, citations and
  context on every dev query (all cached), paired differences 0.00 for every answer metric; the report is in
  `evals/reports/`.
- [x] SSE: a streamed agent answer sends `started`, then `model`, `search` / `read` events in trace order, then
  `answer`, `citations`, `usage` and `done` last; a model failure after the start gives an `error` event and the stream
  ends; validation errors and `indexNotReady` are Problem Details, also for `Accept: text/event-stream`.
- [x] Every entry of `citations` is a paragraph that was in the context and resolves to its text and offsets; ids
  outside the context are in `invalidCitations`. `GET /api/paragraphs/{id}` returns the cited paragraph with neighbors.
- [x] Follow-ups: the measurement report exists (raw, rewrite, golden per language) and the hypothesis is answered;
  a two-turn conversation works through the API.
- [x] Guardrails: the step cap, the token budget, the timeout (504 / `error` `timeout`) and 429 are covered by tests.
- [ ] Integration tests run locally and in CI without network or LM Studio (scripted tool calls); build, format and
  all tests pass before the push and in CI.
- [x] ADR-0010, spec 09, FR-S6..S10, README and AGENTS.md updated.
- [x] Cloud spend under **$0.30** (estimate before the parity run; the EXP-12 agent answers of dev are cached).

## Open questions
- Transport for progress: SSE, WebSocket / SignalR, NDJSON or polling? Decided
  ([ADR-0010](../../adr/0010-answers-api-streaming-conversations.md)): SSE over `POST /api/ask` with content
  negotiation (`Accept: text/event-stream`); the same endpoint gives JSON otherwise.
- Stream the answer tokens? Decided: not in I15. The answer is a JSON object with citations; partial JSON is not a
  useful text, and cached responses replay whole. Events per step, the answer as one event.
- Conversation memory: send the history to the agent, keep a rolling summary (FilmSearch), or rewrite the follow-up?
  Decided: rewrite to a standalone question (`query-condense.v1`), so the measured single-question pipeline and its
  cache stay; measured on ~15 follow-ups in step 5.
- How does a request choose RAG? Decided: `method: rag` takes the `answer` section of a second measured file
  (`Pipeline:RagConfigFile`, default `baseline.json`), not answer options in `appsettings.json`.
- Where do citations resolve from? Decided: from the service's editions (the books folder, as the search loads them)
  or the database; `start` / `end` are the paragraph's offsets.
- Can the token budget change dev answers? It must not: 60,000 input tokens per request is meant to stop runaway
  loops, not normal ones. Step 4 checks the largest summed input of the EXP-12 dev traces against it; the parity run
  (step 6) shows any query where it hit (`agent: token budget reached`).

## Result
Done in session [S17](../../prompts/sessions/2026-12-22_S17_answers-api.md) (2026-12-22): one commit per step
(`7433766`..), agents in parallel where the steps were independent (step 3 next to steps 1–2, step 5 next to step
6, each in its own worktree), then a review (step 8). The service answers with the recommended agent or with single-shot RAG,
as JSON or as SSE, with resolved citations and conversations, and gives the lab's answers on 183 of 183 dev queries.

### What was done
1. **Docs first** (`7433766`): [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md) (SSE progress over
   `POST` with content negotiation, the answer as one event, conversations by question rewriting, RAG from a second
   measured file); [spec 09](../../spec/09-service.md) §2 (`conversations`, `turns`), §4 (ask, paragraphs,
   conversations, guardrails), §5 (`Answers:*`, `Pipeline:RagConfigFile`), §6 (answer parity); FR-S6..S10 and NFR-9 in
   spec 01.
2. **Shared answering** (`dc806f1`): `LlmAnswerer`, `AgentAnswerer` and `AgentResult` moved to
   `DocSearch.Pipeline/Answering`; `AnswerFactory` builds both from a configuration; the agent's `AgentRunOptions`
   (an `IAgentObserver`, a token budget) default to the lab's run. A cached `lab eval answers` of `exp-12/agent-6` and
   `exp-12/rag` gave identical answers and metrics before and after, with 0 provider calls.
3. **Paragraphs API** (`b8c1e2e`): `GET /api/paragraphs/{**id}?before=&after=` from the database
   (`ParagraphReader`), neighbors in the same chapter, `hasBefore` / `hasAfter`, Problem Details codes.
4. **Ask API** (`8d83d58`): `AnswersOptions` and `Pipeline:RagConfigFile` checked at startup; `AnswerService` over the
   search's own pipeline and editions; `POST /api/ask` with the JSON response and the SSE events of spec 09
   (`AskEventStream`); guardrails (steps, token budget, timeout, concurrency).
5. **Conversations** (`7cc3e97`): migration `I15_AddConversations`, `ConversationStore`, prompt `query-condense.v1` and
   `QuestionCondenser`, follow-ups in `POST /api/ask` (`rewrite` event, `standaloneQuestion`), `GET` / `DELETE
   /api/conversations`; the dataset `evals/datasets/followups.jsonl` and `lab eval followups`
   ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-followups.md)).
6. **Parity** (`8db3fdd`): `lab eval answers --api <url>` with the *API parity* section; dev runs of the agent
   ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-parity.md)) and of RAG
   ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md)).
7. **Docs and Result**: README (answers API in the service section and the quick start), AGENTS.md (commands and
   pitfalls of I15), spec 00, 02 and 06, the docs hub, findings, this Result, the prompt log outcome.

### Acceptance criteria, checked
- Parity on dev: agent (`recommended.json`) and RAG (`baseline.json`) through `POST /api/ask` both 183 of 183 queries
  with the same answer text, citations, context, tool calls and metrics; paired differences 0.00 [0.00, 0.00]; the
  reports are in `evals/reports/` (step 6). The first agent run had 177 of 183 (a lab-side race, see Deviations).
- SSE: integration tests check `started`, then `model` / `search` / `read` in trace order, then `answer`, `citations`,
  `usage` and `done` last; a model failure after the start is one `error` event; validation, 404, 429 and
  `indexNotReady` are Problem Details also for `Accept: text/event-stream` (`AnswersTests`, `AskEventStreamTests`).
- Citations: the lab's `AnswerChecks` against the context; valid ids resolve to text and offsets, ids outside the
  context are in `invalidCitations`; `GET /api/paragraphs/{id}` returns the cited paragraph with neighbors
  (`ParagraphsTests`, 22 tests; each window compared with the Markdown corpus).
- Follow-ups: the measurement report exists (raw, rewrite and golden per language) and the hypothesis is answered (half
  false, half true, see Numbers); a two-turn conversation, the stored rewrite, list, get, delete and an unknown id work
  through the API (`ConversationsTests`).
- Guardrails: the step cap, the token budget, the timeout (504 and the `error` event `timeout`) and 429 have
  integration tests.
- Integration tests need no network or LM Studio (scripted tool calls of the fake provider); build, format and all
  tests pass locally. CI: after the push (step 8).
- ADR-0010, spec 09, FR-S6..S10, README and AGENTS.md: done.
- Cloud spend about **$0.11** (limit $0.30), see Cost.

### Deviations from the plan
- `CreateAgent` also takes a book subset and a step cap (the plan had only the observer and the budget): the request's
  `books` filter and `Answers:MaxSteps` need them. Both change the tool declarations or the system prompt, so such
  answers miss the lab's cache; the parity run sends neither.
- The token budget is checked at the top of each round (the same as "after a round"); the final answer call is not
  checked, so a whole run can sum more than the budget (69,143 at most in the EXP-12/13 traces).
- The SSE events are written by hand (`AskEventStream`, from the agent's observer) instead of
  `TypedResults.ServerSentEvents`, which needs an `IAsyncEnumerable` and would end the stream on an exception instead of
  an `error` event.
- A main configuration that answers with `rag` is its own RAG file (`Pipeline:RagConfigFile` is then not read).
- Paragraphs: `kind` is lower-case (`prose` / `verse`); the id comes back in its canonical form (`c002` finds `c02`);
  escaped slashes are accepted; any imported edition is served; a database with nothing imported gives 404
  `paragraphNotFound`, not `indexNotReady`.
- Parity request: `{ question, method, language }`. Spec 09 said no `method`; sending it lets `-c baseline.json` ask
  for `rag`. The API run's trace has model calls without per-call tokens (the JSON has only `usage.modelCalls`).
  `contextHash` per query is now in every answer report.
- The first agent parity run answered 75 dev queries for the first time and had 177 of 183 identical: the en/ru/sv
  variants of one question ran at the same time in the in-memory run, searched the same text, both missed the cache,
  and the cache kept the last result, so the service read the other one. A second run with everything cached was 183
  of 183 ([first run](../../../evals/reports/2026-12-22_EXP-M5_i15-parity-first.md)).
- Follow-ups: the rewrite event comes for every follow-up (`standaloneQuestion` null when kept or failed); a rewrite
  over 1000 characters counts as unusable; the turn is saved after the answer checks and before the `answer` event,
  without cancellation (a failed answer stores nothing).
- Step 6 was committed before step 5 (built in parallel worktrees; one merge conflict in `EvalCommands.cs`, both
  commands kept).

### Decisions
- [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md): SSE over `POST /api/ask` with content negotiation;
  events per step and the answer as one event (no token streaming: the answer is a JSON object with citations, and
  cached answers arrive whole); conversations stored in PostgreSQL with the follow-up rewritten into a standalone
  question (`query-condense.v1`), so the measured single-question pipeline and its cache stay; `method: rag` reads the
  `answer` section of a second measured file (`Pipeline:RagConfigFile`, `baseline.json`).
- The token budget stays at 60,000 input tokens per request: the largest sum before a round in the EXP-12 and EXP-13
  traces is 40,107, and the dev parity run never hit it.
- Spec 09 §4 became "API" with one subsection per endpoint, so the old anchors stay. A turn stores the cited ids, and the
  API resolves them when a conversation is read. `usage` and the turn's cost include the rewrite call. A `read` passage
  keeps the trace's id `read:<first>..<last>`.
- Query ids never reach a prompt or a cache key (the service's queries have the id `api`), so the lab's cached answers
  are cache hits in the service.
- The rewrite stays the default although raw follow-ups keep most of the recall: the answer model sees only the
  standalone question and needs the referent.

### Numbers
- Answer parity on dev (183 queries, judge `claude-haiku`), in memory and through the API identical:
  - agent: correctness 0.97 [0.94, 0.99], faithfulness 0.98, citation precision 0.97, citation recall 0.91, refused
    unanswerable 0.94, refused answerable 0.01; 12.9 passages and 7,336 / 251 answer tokens per query; answer model
    $0.039 per 100 queries ($0.031 with the provider cache); end to end without the judge, warm cache: 30 / 86 ms in
    memory vs 32 / 205 ms through the API (median / p95);
  - RAG: correctness 0.94 [0.90, 0.98], faithfulness 0.99, citation precision 0.99, refused unanswerable 1.00; $0.014
    per 100 queries; end to end 20 / 37 ms vs 45 / 67 ms.
  - Agent and RAG overlap on dev, as in EXP-12/13 (the test conclusion is EXP-13's).
- Follow-ups (15 dev follow-ups × en/ru/sv = 45 queries,
  [report](../../../evals/reports/2026-12-22_EXP-M5_i15-followups.md)): recall@B2000 raw 0.84 [0.67, 1.00], rewrite
  0.84 [0.67, 1.00], golden 0.87 [0.73, 1.00]; MRR 0.79 [0.61, 0.94], 0.84 [0.66, 0.99], 0.85 [0.70, 0.99]; rewrite −
  golden −0.033 [−0.122, +0.044] recall, −0.012 [−0.069, +0.046] MRR. Hypothesis: "raw follow-ups lose most of the
  recall" is false (they keep 96% of it and lose rank; Swedish MRR −0.12 [−0.26, −0.02], the only significant
  difference); "rewrites within 0.05 of golden" holds overall and in English, not in Russian (MRR −0.09) or Swedish
  (recall −0.056). 3 of 45 rewrites failed (an empty question from one OpenRouter provider of DeepSeek) and fell back
  to the raw follow-up. One rewrite: ~465 input and ~27 output tokens (~$0.000025).
- Token budget: the largest sum of input tokens before a round is 37,978 in the EXP-12 dev traces and 40,107 in the
  EXP-13 test traces (`oz-051/ru`); a whole run up to 69,143.
- Tests: 447 → 536, all green; build and format clean.

### New packages
None (`Directory.Packages.props` and the local tools are unchanged).

### Follow-ups
- Concurrent identical cache misses should share one provider call (single flight in the cached chat and embedding
  clients): then a first parity run that answers new questions is identical too.
- The agent's prompt and its `search` tool name the three books: uploads (I17) need a corpus-aware prompt version and
  tool declaration (a new cache key).
- Empty rewrites from one OpenRouter provider of DeepSeek (3 of 45): pin the provider for the rewrite or retry once on
  another before the fallback.
- The cost of the rerank calls inside the agent's searches is not in the per-request `usage`, and `costUsd` of a cached
  answer is the price of the original call; `AiUsageLedger` still keeps every entry in memory (I19).
- fu-05 (`oz-040`): the rewrite keeps the name from the history ("the Wicked Witch of the West") and finds half the
  evidence, the golden question all of it; check it with a larger follow-up set before a new prompt version.
- Conversations have no owner (I18) and no rolling summary of long histories; token streaming of the answer can be
  revisited with the UI (I16).

### Cost
Cloud spend of the iteration about **$0.11** (limit $0.30): step 2 $0.0011 (4 calls not in the cache: 2 DeepSeek agent
calls, 2 Haiku judge calls), step 5 $0.019 (the follow-up rewrites and their searches), step 6 $0.092 (the first agent
parity run: DeepSeek $0.049 for 75 new agent answers and their searches, Haiku judge $0.042; the second agent run and
the RAG run $0); steps 1, 3, 4 and 7 $0.

### Review
A review of the whole change (`dd0982d..94992ce`, the seven step commits) against AGENTS.md, spec 09, spec 06 and
ADR-0010, with a close look at the places where the parallel steps 3 and 5 met (`AnswerService`, `AnswersModule`,
`EvalCommands`, AGENTS.md, spec 09), then fixes:
- **Fixed (medium): HTTP clients were created from concurrent requests without a lock.** `AnswerService` builds the
  agent (per book filter), the RAG answerer and the rewrite lazily, with `_agents.GetOrAdd` and `??=`; concurrent first
  requests (the parity run starts with 4) could run the factories at the same time, and each one calls
  `AiProviders.CreateChatClient`, which appended its `HttpClient` to a plain `List` (a data race: a lost entry is never
  disposed, a corrupt list can throw). `AiProviders` now guards the list with a lock (also in `Dispose`), and
  `AnswerService` builds each answerer once under a lock (double-checked, `volatile` fields). Test:
  `Clients_created_from_many_threads_are_all_disposed_with_the_providers` (64 clients from `Parallel.For`, all fail
  after `Dispose`). Spec 09 §4 "How the service answers" says so.
- Fixed (low): a stream could report `timeout` for a turn it had stored. The turn is saved when the answer is complete,
  but the `answer`, `citations`, `usage` and `done` events were still written with the time-limited token. They now use
  the request's own token (only a client that leaves stops them). Spec 09 §4 guardrails (`Answers:TimeoutSeconds`).
- Fixed (low): a conversation title cut at 80 characters could split a surrogate pair (an emoji at the cut); the lone
  half is not valid UTF-8 and Npgsql refuses it, so the save of a paid answer would fail with 500. `ConversationStore.Title`
  cuts one character earlier then; asserted in `A_long_first_question_is_cut_to_an_80_character_title`. Spec 09 §4.
- Added test (spec claims that had none): `Concurrent_turns_of_a_conversation_get_the_next_seq_and_a_deleted_conversation_stores_none`
  saves three follow-ups of one conversation at once through `ConversationStore` (seqs 1–4, the unique-violation
  retry; three attempts are enough for three turns, since each failure means another turn committed) and a turn of a
  deleted conversation (`false`, nothing stored, 404).
- Checked, no change needed: the SSE order (`started`, `rewrite`, the observer's `model` / `search` / `read` in trace
  order, `answer`, `citations`, `usage`, `done` last), the flush after each event, one `error` event instead of a broken
  stream, nothing written after a disconnect; the observer is called one call at a time (the searches of a round run
  in parallel, their events after, in the model's order), so writes never overlap. Cancellation: the linked token
  (request + `TimeProvider` timeout); `IsModelFailure` separates a cancelled request from a provider timeout
  (`TransientRetryHandler` turns an attempt timeout into `TimeoutException`), `PgVectorRetriever` and
  `FallbackReranker` rethrow the request's cancellation; 504 only when the timeout fired and the client is still there.
  The concurrency slot is a `using` in the endpoint, released on every path before the JSON result is written (the 429
  test frees and reuses it). Validation order: the request rules, the conversation (404), 429, `indexNotReady`, all
  before any model call and before the stream. Conversation storage: saved once, after the checks, with no
  cancellation, before the `answer` event; nothing stored on a failure or a cancel; a deleted conversation (read or
  update finds no row, or the foreign key fails) logs and still answers; cascade delete; the change tracker cleared
  per attempt. The rewrite: history oldest first, citation brackets stripped, the turns and the follow-up inside tags
  with the rules in the system prompt, structured output with one retry and the fallback, a model failure answered as
  asked. Citations: only valid ids (in the context), resolved from the loaded editions; a stored conversation resolves
  them from the latest import. Usage: the rewrite's calls, tokens and cost added once; `modelCalls` as the spec says.
  The step cap (`min(MaxSteps, answer.steps)`) and the token budget (checked before each round); the RAG file check
  (same editions, index, retrieval as JSON). EF queries: no tracking for reads, two queries for a paragraph window and
  for a conversation, one for its citations, the list counts turns in SQL; the paragraph window is filtered by the
  chapter row, so it never crosses a chapter edge, and one extra ordinal on each side gives `hasBefore` / `hasAfter`.
  `DbContext` only in scoped services (`ConversationStore`, `ParagraphReader`); the singletons hold none. Parity: query
  and conversation ids reach no prompt; a first turn sends exactly the step 4 messages (step 5 only adds the rewrite
  for follow-ups), confirmed by the rerun below. AGENTS.md rules: `TimeProvider` for times, ids and the timeout,
  `CancellationToken` everywhere, `sealed`, no secret in files or logs, Core gained only `AgentContext.ReadPassage` (no
  provider types), the new prompt is versioned (`query-condense.v1`), migration files LF, commit subjects one line.
  Docs: README and AGENTS.md commands match the code (`eval answers --api`, `eval followups`, the endpoints).
- Left: the follow-up and the history are put inside `<history>` / `<follow-up>` tags without escaping, so a question
  that contains `</follow-up>` can break out of its tag. The only author of a conversation's history is the client that
  asks (no owners until I18), the rewrite is capped at 1000 characters and becomes only a question, and escaping would
  change the measured messages; revisit with users (I18). The time limit starts after the conversation lookup and the
  index check (two small queries), not at the first byte. `AnswerService.Dispose` disposes the semaphore of the slots;
  an answer still running at shutdown would get `ObjectDisposedException` when it ends (harmless). Every parity run
  stores one conversation per query in the AppHost database (each ask is a turn, by design): delete them with
  `DELETE /api/conversations/{id}` or reset the volume. The unbounded `AiUsageLedger` is the I19 follow-up.
- Checks after the fixes: build (warnings are errors) and format clean; **538 tests green** (429 unit, 109
  integration; the new concurrency test passed three more times alone). Answer parity rerun through the AppHost (new
  migration applied on startup, `recommended.json`, dev, judge `claude-haiku`, report in a scratch folder): **183 of 183
  identical** in answer text, citations, context, tool calls and metrics, correctness 0.97 [0.94, 0.99] in both runs,
  every chat and embedding call a cache hit, `lab cache stats` unchanged before and after. By hand through the API: a
  two-turn conversation (`Who is Toto?`, then `What happened to him in the cyclone?`, rewritten to `What happened to
  Toto in the cyclone?`, answered with four citations of `oz/en/c02`), `GET /api/conversations/{id}` with both turns,
  the standalone question and the resolved citations, an SSE RAG answer (`started`, `search`, `answer`, `citations`,
  `usage`, `done`) and an SSE agent answer (`started`, `model`, `search`, `model`, `answer`, …, `done`). Money spent:
  **$0.0011** (the hand-made questions: 9 DeepSeek calls, 3 Gemini query embeddings; the parity rerun $0). CI runs after
  the push.

### Step notes (S17)
- Step 1 (S17, docs): this plan (tasks by the eight steps of the session, acceptance criteria, open questions with the
  decided answers); [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md) (SSE over `POST` with content
  negotiation; events per step and the answer as one event; conversations by rewriting the follow-up into a standalone
  question; RAG as a per-request method read from a second measured file); [spec 09](../../spec/09-service.md):
  `conversations` and `turns` in §2, `POST /api/ask` (request, response, SSE events, errors, guardrails, how the service
  answers), `GET /api/paragraphs/{id}` and the conversation endpoints with the follow-up rewrite in §4, the keys
  `Answers:*` and `Pipeline:RagConfigFile` in §5, answer parity in §6; FR-S6..S10 and NFR-9 (bounded work per request)
  in spec 01; spec 00 "Next"; docs hub; roadmap status. Decisions made in the spec: §4 became "API" and holds the new
  endpoints as subsections, so the section numbers and the anchors other files link to (`#5-configuration`,
  `#6-parity-with-the-lab`, `#post-apisearch`, `#vector-query`) stay; the conversation endpoints are a module
  `Conversations`; a turn stores the cited ids and the API resolves them when a conversation is read; `usage` and the
  turn's cost include the rewrite call of a follow-up; a `read` passage keeps the trace's id `read:<first>..<last>`;
  the agent's `books` filter changes its tool declarations, so such answers miss the lab's cache; `Answers:MaxSteps`
  only lowers `answer.steps`, and a lower value changes the agent's system prompt (it names the step limit), so those
  answers miss the lab's cache. Numbers are marked "measured in I15 step N". Cost $0.
- Step 2 (S17, shared answering): `LlmAnswerer` and `AgentAnswerer` (with `AgentResult`) moved from the lab to
  `DocSearch.Pipeline/Answering` (namespace `DocSearch.Pipeline.Answering`). A new `AnswerFactory` builds the
  single-shot answerer (`CreateAnswerer`) and the agent (`CreateAgent`) from a `PipelineConfig`, an `IPipelineAi`, an
  `IRetriever` and the editions, with the lab's chat client options (cached responses, cache read unless cold); the
  lab's `AnswerPipeline.BuildAsync` uses it, `AnswerPipeline` and `AnswerJudge` stay in the lab. The agent got per-run
  extras in `AgentRunOptions`: an `IAgentObserver` (called after each model call and each tool call, in trace order,
  with the trace's own records) and a token budget `MaxInputTokens` (checked at the top of each round: at or above it
  the agent stops calling tools and asks for the answer as at the step limit, `LimitHit`, problem `agent: token budget
  reached`, its own note text). `CreateAgent` also takes an optional book subset (tool enum and `read` cover only those
  books; a search without a book is filtered to them) and a step cap (`min(cap, answer.steps)`; a lower cap changes
  the system prompt, so the cache key). The defaults keep the EXP-12 messages and tool declarations byte for byte (a
  unit test compares the request bodies of a plain and an observed run). Proof: a cached `lab eval answers` of
  `exp-12/agent-6` and `exp-12/rag` on dev (aggregation, multi-hop, fact; 108 queries each, judge claude-haiku) gave
  identical answers, citations, passages, traces, verdicts and metrics before and after; the after-run made 0 provider
  calls. The before-run found 4 calls not in the cache (2 DeepSeek agent calls, 2 Haiku judge calls): $0.0011. Tests
  447 → 451.
- Step 3 (S17, paragraphs API): `GET /api/paragraphs/{**id}` returns a corpus paragraph with up to `before` / `after`
  neighbors (0–20, default 2) in its chapter, from the database: the latest version of the edition's document, the book
  title from `documents.title`, the chapter from `chapters`. `ParagraphReader` (`Infrastructure/Reading`, scoped, no
  tracking) runs two queries: the paragraph with its chapter and document (a `Max(version)` subquery per edition), then
  the chapter's paragraphs with ordinals in `[o − before − 1, o + after + 1]`; the extra row on each side gives
  `hasBefore` / `hasAfter`, and the window never crosses a chapter boundary. Errors are Problem Details with `code`:
  400 `invalidParagraphId` (any id `ParagraphId.TryParse` refuses, and the empty id), 400 `neighborsOutOfRange`, 404
  `paragraphNotFound` (also for a database with nothing imported: paragraphs do not depend on the vector index, so no
  `indexNotReady`). Decisions: `kind` is lower-case (`prose` / `verse`), mapped explicitly (the API has no enum
  converter); the id is returned in its canonical form (`oz/en/c002/p001` finds `oz/en/c02/p001`); escaped slashes
  (`%2F`, `encodeURIComponent`) are accepted; any imported edition is served; a non-integer `before` is the framework's
  400 without a `code` (as a non-numeric `k` in search). Built in a separate worktree in parallel with steps 1 and 2.
  22 integration tests (one imported database per class, `SearchApiFixture`, each window compared with the Markdown
  corpus); 469 tests in the worktree. Cost $0.
- Step 4 (S17, ask API): `POST /api/ask` answers with the agent (default of `recommended.json`) or with single-shot
  RAG (`method: rag`: the `answer` section of `Pipeline:RagConfigFile`, `baseline.json`; at startup the service checks
  that this file has the main file's editions, index and retrieval, compared as JSON after the loader's defaults; a
  main file that answers with `rag` is its own RAG file). `AnswerService` (`Infrastructure/Answers`) runs over the
  search's own pipeline and editions (`SearchService.GetPipelineAsync`): the agent's `search` is the service's search,
  pgvector and the rerank with its fallback. RAG is the lab's `AnswerPipeline` path: full-depth retrieval,
  `ContextAssembler`, `AnswerFactory.CreateAnswerer`, `AnswerChecks`. The agent comes from `AnswerFactory.CreateAgent`,
  one per book filter, with the step cap and the token budget. Citations resolve from the editions of the books
  folder; usage is priced with `AI:Pricing` (a cached answer reports the tokens of the original call, so its `costUsd`
  is an estimate). JSON or SSE by `Accept`. The events are written by hand (`AskEventStream`, the agent's observer,
  flushed per event) instead of `TypedResults.ServerSentEvents`, which needs an `IAsyncEnumerable` and would end the
  stream on an exception instead of an `error` event. Validation, 429 (`Answers:MaxConcurrent`, no queue) and
  `indexNotReady` are Problem Details before the stream. A failure after the start is one `error` event (`timeout`,
  `answerFailed`, `embeddingUnavailable`, `internal`); a client disconnect cancels the work without one.
  `conversationId` is accepted but is always a 404 until step 5. Parity: a `SearchQuery.Id` is read only by the oracle
  and random stages the service refuses, so query ids reach no prompt or cache key. An integration test runs an agent
  built as the lab builds it, then the same question through the API, with 0 new model calls (RAG too). With real
  models, `oz-002` in en and ru (agent) and en (rag) gave the EXP-12 dev answers, passages, citations and tool calls,
  every call a cache hit, and `lab cache stats` was unchanged. Token budget: the largest sum of input tokens before a
  round is 40,107 in the EXP-12 and EXP-13 traces (EXP-13 test `oz-051/ru`; 37,978 in EXP-12 dev), so the 60,000
  default never hits; a whole run can reach 69,143 because the final answer call is not checked. The fake provider got
  `ChatResponder` and `PromptTokens`, so the answer tests can script tool calls per question while the reranker gets
  its own replies. 38 new tests (22 ask, 11 pure SSE and failure classification, 5 startup); 473 → 511 tests. Cost $0.
- Step 6 (S17, parity): `lab eval answers --api <url>` adds a run `<name>@api` per configuration (methods `agent` or
  `rag`; `-c baseline.json` for RAG, which the service answers with `Pipeline:RagConfigFile`). It runs after the
  in-memory run, so every answer is cached when the service asks. The request is `{ question, method, language }` with
  the golden language and no books (the spec said no `method`; sending it lets `-c baseline.json` ask `rag`).
  `ApiAnswerer` rebuilds the context from `passages`: the lab's chunk of the `chunkId` cut to `paragraphIds`, and
  `read:` passages from their paragraphs with the new `AgentContext.ReadPassage`, which `AddRead` now uses too. Every
  rebuilt passage must render to the service's `text`, or the run stops (exit code 2). The trace comes from `steps`;
  its model calls carry only round and kind (the JSON has no per-call tokens). The answer and tokens come from
  `usage`; the lab's `AnswerChecks` and the judge score it like an in-memory answer. Exit codes: 2 for another
  configuration (name, chunking, embedding, answer profile, prompt), `--cold` or another method; 3 for an HTTP error;
  a 429 is asked again. The report has an `API` line, the run's `api` field, `contextHash` per query (every answer
  report from now on) and a section *API parity* (same answer text, citations, context, tool calls, metrics; differing
  queries with the reason; queries stopped by the token budget). Result on dev (183 queries, judge claude-haiku):
  **agent** 183 of 183 identical, paired differences 0.00 [0.00, 0.00], correctness 0.97 [0.94, 0.99] in both runs, no
  provider call from the service, the token budget never hit ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-parity.md));
  **RAG** 183 of 183 identical, correctness 0.94 [0.90, 0.98], $0 ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md)).
  The first agent run answered 75 queries for the first time and had 177 of 183 identical
  ([report](../../../evals/reports/2026-12-22_EXP-M5_i15-parity-first.md)): in the 6 others the en/ru/sv variants of a
  question searched the same text at the same time in the in-memory run (`-p 4`), both missed the cache and called the
  provider, and the cache kept the last result, so the service read the other one (6 calls, $0.001). A lab-side race,
  not a service difference; with everything cached the second run was identical. Cost $0.092 (DeepSeek $0.049, Haiku
  judge $0.042, the rest under $0.002). Tests 511 → 515.
- Step 5 (S17, conversations): two tables (`conversations`, `turns`; migration `I15_AddConversations`), managed by
  `ConversationStore` (`Infrastructure/Conversations`). Every ask is a turn: a request without `conversationId` starts
  a conversation, and `conversationId` and `turnId` are always set in the response and the `started` event. A
  follow-up goes through `QuestionCondenser` (`DocSearch.Pipeline`, prompt `query-condense.v1`, the main
  configuration's answer profile DeepSeek Flash, temperature 0, cached) with the last `Answers:HistoryTurns` turns
  (refusals included, citation brackets removed), and the standalone question is answered, so a follow-up shares the
  cache of the same question asked alone. The `rewrite` event comes for every follow-up (`standaloneQuestion` null when
  kept or failed); usage, timings and problems include the rewrite; a failed rewrite answers the raw follow-up with a
  `rewrite: …` problem; a rewrite over 1000 characters counts as unusable. The turn is saved after the answer and its
  checks, before the `answer` event, without cancellation: a failed or cancelled answer stores nothing (a new
  conversation then gives 404), a disconnect after the answer still stores it, two follow-ups at once get the next
  `seq` (retried on a unique violation). Module `Conversations`: `GET /api/conversations` (latest 50), `GET
  /api/conversations/{id}` (citations resolved from the database, `ParagraphReader.ResolveAsync`), `DELETE`; a
  `conversationId` that is not a GUID is a 404 `conversationNotFound`. Measurement (EXP-M5,
  [report](../../../evals/reports/2026-12-22_EXP-M5_i15-followups.md)): `lab eval followups` over
  `evals/datasets/followups.jsonl` (15 dev follow-ups, Oz 6, Alice 4, The Jungle Book 5, one history turn each, en/ru/sv:
  45 queries). Recall@B2000 raw 0.84 [0.67, 1.00], rewrite 0.84 [0.67, 1.00], golden 0.87 [0.73, 1.00]; MRR 0.79
  [0.61, 0.94], 0.84 [0.66, 0.99], 0.85 [0.70, 0.99]; rewrite − golden −0.033 [−0.122, +0.044] recall, −0.012 [−0.069,
  +0.046] MRR. Hypothesis: "raw follow-ups lose most of the recall" is false (they keep 96% of it: the distinctive
  predicate stays and the reranked search over all books still finds the passage; they lose rank, Swedish MRR −0.12
  [−0.26, −0.02], the only significant difference); "rewrites within 0.05 of golden" holds overall and in English, not
  in Russian (MRR −0.09, two failed rewrites) or Swedish (recall −0.056, one query), all with wide intervals. 3 of 45
  rewrites came back as an empty question from one OpenRouter provider of DeepSeek and fell back as designed. The
  rewrite stays the default: the answer model sees only the standalone question, so it needs the referent even when
  retrieval would find the passage. Built in a separate worktree in parallel with step 6 (one conflict in
  `EvalCommands.cs`, both commands kept). Tests 515 → 536 after the merge. Cost $0.019.
- Step 7 (S17, docs): this Result; README (the answers API in the service section, ask / SSE / paragraphs /
  conversations in the quick start, the answer parity command, the status line); AGENTS.md (project paragraph, the
  service row of "Where things are", the I15 command block heading, `QuestionCondenser` in the shared answering
  pitfall, a paragraphs note); spec 00 "Next" (I15 done; I16 and I17 next), spec 02 (layout and §7), spec 06 (where
  the checks and the answerers live, the service since I15); docs hub; findings (an EXP-M5 row with the dev numbers
  and a "Follow-up questions" default); the prompt log outcome. No code change. Cost $0.

---

**Previous:** [I14](I14-service-skeleton-search-api.md) · **Next:** [I16](I16-chat-ui.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 09: service](../../spec/09-service.md) · [ADR-0010](../../adr/0010-answers-api-streaming-conversations.md) · [Guide: from the lab to a service](../../guide/14-from-lab-to-service.md) · [Roadmap](../roadmap.md)
