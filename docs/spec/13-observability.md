# 13 — Observability, cost and feedback

> [Docs](../README.md) › [Spec](00-overview.md) › 13 Observability

From I19 ([plan](../plan/iterations/I19-observability-cost.md), [ADR-0013](../adr/0013-observability-genai-traces.md)).
Requirements: [FR-S25..S29](01-requirements.md#service). The service itself: [09 — Service](09-service.md).

One answer of the agent is 2–6 chat calls, 1–5 searches (each a query embedding, a vector query and a rerank call) and
a few SQL statements. When a user says "this answer is wrong", or the bill grows, we must see that one request from the
inside. The service therefore writes **one trace per answer**, **metrics** for the trends, stores **what each answer
paid** with its **trace id**, caps the spend with **daily budgets**, and lets users **rate** an answer.

## 1. Where the telemetry goes

Aspire's ServiceDefaults set up OpenTelemetry (traces, metrics, logs) and export by OTLP when
`OTEL_EXPORTER_OTLP_ENDPOINT` is set: the AppHost sets it to its dashboard. Nothing else is needed locally: run the
AppHost, open the dashboard, *Traces*. Sources and meters:

| Name | Kind | What |
|---|---|---|
| `Microsoft.AspNetCore`, `System.Net.Http` | spans, metrics | The request (root of the trace) and outgoing HTTP calls (the providers) |
| `Npgsql` | spans | Every SQL statement (Aspire `EnrichNpgsqlDbContext`) |
| `DocSearch` | spans, metrics | The pipeline: ask, rewrite, agent, tools, search stages; answer, budget and feedback metrics |
| `DocSearch.AI` | spans, metrics | The AI calls: cache lookups, the GenAI spans and metrics of Microsoft.Extensions.AI, the `docsearch.ai.*` metrics |

## 2. Spans

### Span tree of one answer

```text
POST /api/ask                                   (ASP.NET Core)
└─ ask agent | ask rag                          method, language, conversation, turn, client, outcome, paid, tokens
   ├─ query.rewrite                             only for a follow-up: history turns, rewritten, failed
   │  └─ cache chat → chat deepseek/…           the rewrite call
   ├─ invoke_agent docsearch                    agent: rounds, model calls, tool calls, limit hit, tokens
   │  ├─ agent.round                            round n, tool calls asked
   │  │  ├─ cache chat                          hit true/false
   │  │  │  └─ chat deepseek/deepseek-v4.1-…    GenAI span: tokens, finish reason, cost; only on a miss
   │  │  ├─ execute_tool search                 tool name, call id, passages, tokens, error
   │  │  │  └─ search                           depth, language, books, hits, problems
   │  │  │     ├─ search.embed_query
   │  │  │     │  └─ cache embeddings           hits, misses
   │  │  │     │     └─ embeddings google/gemini-embedding-001
   │  │  │     ├─ search.vector                 index, chunking, dimensions, rows
   │  │  │     │  └─ postgresql                 the vector SQL (Npgsql)
   │  │  │     └─ search.rerank                 reranker, candidates, fallback
   │  │  │        └─ cache chat → chat …        the listwise rerank call
   │  │  └─ execute_tool read                   passages, tokens, error
   │  └─ agent.round                            the last round: the answer
   │     └─ cache chat → chat …
   └─ postgresql …                              the stored turn
```

RAG has no `invoke_agent`: `ask rag` holds one `search` and the answer call. A streamed answer
(`Accept: text/event-stream`) has the same tree; the `started` event carries the trace id.

### Rules

- **GenAI semantic conventions.** The `chat {model}` and `embeddings {model}` spans and their attributes
  (`gen_ai.operation.name`, `gen_ai.request.model`, `gen_ai.usage.input_tokens`, `gen_ai.usage.output_tokens`,
  `gen_ai.response.finish_reasons`, …) come from the OpenTelemetry middleware of Microsoft.Extensions.AI
  (`UseOpenTelemetry`, conventions v1.41). The agent's own spans follow the same conventions: `invoke_agent docsearch`
  and `execute_tool {name}` with `gen_ai.tool.name`, `gen_ai.tool.call.id`. Tools that know the conventions (the
  Aspire dashboard, Langfuse) show model calls as steps with tokens, without custom mapping.
- **The GenAI middleware sits inside the cache.** The chat pipeline is: defaults → response cache (span
  `cache chat`) → GenAI span → usage tracking → provider; embeddings: cache (`cache embeddings`) → GenAI span → usage
  → provider. So a GenAI span is a call that reached the provider and was paid; a cache hit is only a `cache chat` span
  with `docsearch.ai.cache.hit = true`. Counting GenAI spans counts provider calls.
- **Cost on the span.** A GenAI span gets `docsearch.ai.profile` and `docsearch.ai.cost_usd` (priced with
  `AI:Pricing`, like the usage log line).
- **Cache keys and messages do not change.** Telemetry only observes. The lab has no GenAI middleware
  (`AiTelemetryOptions.Off`), and the service sends the same messages and tools, so both still hit the same cache
  entries (parity, [09 §6](09-service.md#6-parity-with-the-lab)).
- **No content by default.** Spans carry ids, counts, tokens, timings and cost, never the question, a prompt, a
  passage or the answer. See §5.

### Attributes of own spans

| Span | Attributes |
|---|---|
| `ask {method}` | `docsearch.ask.method`, `.language`, `.follow_up`, `.books`; `docsearch.conversation.id`, `docsearch.turn.id`, `docsearch.client.id`; `docsearch.answer.outcome`, `.answerable`, `.citations`, `.invalid_citations`, `.model_calls`, `.cost_usd`, `.problems`; `gen_ai.usage.input_tokens`, `.output_tokens`; `docsearch.paid.usd`, `.provider_calls`, `.cache_hits`. With content: `docsearch.ask.question`, `.standalone_question`, `docsearch.answer.text` |
| `query.rewrite` | `docsearch.rewrite.history_turns`, `.rewritten`, `.failed`. With content: `docsearch.rewrite.question` |
| `invoke_agent docsearch` | `gen_ai.operation.name`, `gen_ai.agent.name`, `docsearch.agent.profile`, `.prompt`, `.max_rounds`, `.rounds`, `.model_calls`, `.tool_calls`, `.limit_hit`, `gen_ai.usage.*`, `docsearch.answer.answerable`, `.failed` |
| `agent.round` | `docsearch.agent.round`, `docsearch.agent.tool_calls` |
| `execute_tool {name}` | `gen_ai.operation.name`, `gen_ai.tool.name`, `.type`, `.call.id`, `docsearch.agent.round`, `docsearch.tool.passages`, `.tokens`, `.error`, `.problem`. With content: `gen_ai.tool.call.arguments` |
| `search` | `docsearch.search.depth`, `.language`, `.books`, `.hits`, `.problems` |
| `search.embed_query` | — (its child is the embedding call) |
| `search.vector` | `docsearch.vector.index` (exact, hnsw), `.chunking`, `.dimensions`, `.rows` |
| `search.rerank` | `docsearch.rerank.name`, `.candidates`, `.fallback` |
| `cache chat` | `docsearch.ai.profile`, `gen_ai.request.model`, `docsearch.ai.cache.hit` |
| `cache embeddings` | `docsearch.ai.profile`, `gen_ai.request.model`, `docsearch.ai.cache.hits`, `.misses` |

A failed stage sets the span status to error and `error.type` (the exception type).

## 3. Metrics

Meter `DocSearch` (own) and `DocSearch.AI` (Microsoft.Extensions.AI).

| Metric | Unit | Tags | Read it as |
|---|---|---|---|
| `docsearch.answers` | answer | `method`, `outcome` (answered, refused, failed, cancelled, or the error code: timeout, embeddingUnavailable, answerModelUnavailable, internal) | Refusal rate, error rate per method |
| `docsearch.answer.duration` | s | `method`, `outcome` | Latency (p50, p95) |
| `docsearch.answer.model_calls` | call | `method` | Agent rounds per answer |
| `docsearch.answer.cost` | USD | `method` | What an answer paid (cache hits are free) |
| `docsearch.agent.tool_calls` | call | `tool`, `ok` | Tools that fail or get bad arguments |
| `docsearch.budget.refusals` | request | `scope` (service, client) | Budgets that bite |
| `docsearch.feedback` | rating | `rating` (up, down) | User satisfaction |
| `docsearch.ai.calls` | call | `profile`, `model`, `operation` (chat, embedding, rerank) | Provider calls |
| `docsearch.ai.cache.hits` | item | `profile`, `model`, `operation` | Cache hit rate (with `docsearch.ai.calls`) |
| `docsearch.ai.tokens` | token | `profile`, `model`, `operation`, `direction` | Token spend |
| `docsearch.ai.cost` | USD | `profile`, `model`, `operation` | Money spend per model |
| `gen_ai.client.operation.duration`, `gen_ai.client.token.usage` | s, token | GenAI conventions | Provider latency and tokens (provider calls only) |

## 4. Cost, budgets and feedback

### Cost per answer

Every AI call of a request is recorded in an `AiUsageScope` (an `AsyncLocal` scope opened around the answer, also
for the searches inside the agent and the follow-up rewrite). Its summary is **what the request paid**: provider calls,
cache hits, tokens and USD of the calls that were not cache hits, embeddings and rerank calls included. This is
different from `usage.costUsd` of the ask response (spec 09 §4), which prices the **answer model's** tokens even when
they came from the cache (the parity view).

- The ask response has `paid: { usd, providerCalls, cacheHits }` and `traceId`; the SSE `started` event has
  `traceId`, the `usage` event `paid`.
- The turn stores `paid_usd` (numeric 14,8), `provider_calls`, `cache_hits`, `trace_id` (32 hex) and `client_id`.
  `GET /api/conversations/{id}` returns them per turn, with the turn's `feedback`.
- `GET /api/admin/usage?days=7&top=10` (admin role since I18, in every environment; Development and tests only
  before): today's budgets and
  spend, one row per UTC day (answers, clients, provider calls, cache hits, tokens, `costUsd`, `paidUsd`), and the
  `top` answers that paid the most, with their trace ids. `days` 1–90, `top` 0–100.

### Budgets

`Budgets:ServiceDailyUsd` (default 1.00) caps the paid USD of all answers per UTC day, `Budgets:ClientDailyUsd`
(default 0.25) the answers of one client; 0 turns a budget off. Before any model call, `POST /api/ask` sums
`paid_usd` of today's rows of the table `spend` (the service first, then the client) and answers **429** Problem Details with code
`budgetExceeded`, `scope`, `limitUsd`, `spentUsd`, `resetsAt` and a `Retry-After` header (seconds to the next UTC
day). The check comes after validation and the conversation lookup and before the concurrency slot.

- **Who is a client.** A signed-in user (I18) is the client `user:<id>` (the user id, 32 hex digits;
  `UserClientIdResolver`, registered before the modules): the `X-Client-Id` header is then ignored, so a user cannot
  spend another client's budget or escape their own. An anonymous visitor is named by the optional header
  `X-Client-Id` (1–64 letters, digits, `.`, `_`, `@`, `-`); without it the request is `anonymous` (all anonymous
  requests share one client budget). An invalid header is a 400 `invalidClientId`. No header can claim `user:…`,
  because `:` is not allowed. The header is not authentication, so for anonymous visitors the service budget is the
  real cap. Budgets, turns and ratings use this client id (`IClientIdResolver`); before I18 there were no users and
  only the header counted.
- **Spend outlives the turn.** Every stored turn that paid something also writes a `spend` row (turn id, client id,
  time, `paid_usd`; no foreign key), in the same transaction. Deleting a conversation deletes its turns but not their
  spend, so it cannot reset a budget (review S18; the migration `I19_AddSpend` copied the spend of the existing turns).
  The usage report still reads the turns.
- **A soft cap.** Requests that run at the same time all pass the check, so a budget can be overshot by up to
  `Answers:MaxConcurrent` answers. Failed or cancelled answers store no turn, so what they paid is not counted.
- Search (`POST /api/search`) is not budgeted: it is one embedding and one rerank call (~$0.0002).

### Feedback

`POST /api/conversations/{id}/turns/{turn}/feedback` `{ rating: "up" | "down", reason? }` rates a turn; `turn` is its
`seq` (1, 2, …) or its turn id. One rating per turn: a second request replaces it (`created: false`). The reason is
at most 1000 characters. The response has the turn, the rating and the trace id of the rated answer. Errors: 400
`invalidRating`, `reasonTooLong`, `invalidClientId`; 404 `conversationNotFound` (not a GUID, an unknown conversation,
or since I18 a conversation of another owner: only the owner rates its turns), `turnNotFound` (the conversation has no
such turn). Table `feedback` (`turn_id` unique, cascade with the turn), metric
`docsearch.feedback`.

`GET /api/admin/feedback?rating=down&limit=50` (admin role since I18; Development and tests only before) lists the latest ratings with the question,
answer, method, client, cost, paid and trace id: the owner's start point of the [runbook](../runbooks/observability.md).

## 5. Content capture

`Telemetry:CaptureContent` (default `false`) adds the content to the spans: the messages, tool declarations and
responses of the GenAI spans (`EnableSensitiveData` of Microsoft.Extensions.AI), the agent's tool arguments, and the
question and answer of the `ask` span.

It is off because a question is user data and a prompt holds thousands of tokens of book text (later: users' own
documents, I17/I18): a trace store is not a place for them, and large attributes make traces slow and expensive. The
service refuses to start with it on outside Development (`OptionsValidationException`; the integration tests'
environment `Testing` is allowed). The setting is explicit and overrides the
`OTEL_INSTRUMENTATION_GENAI_CAPTURE_MESSAGE_CONTENT` environment variable. To see the prompts of an answer in
production, re-run the question in Development, where the AI cache usually makes it free.

## 6. Configuration

| Key | Default | Meaning |
|---|---|---|
| `Telemetry:CaptureContent` | `false` | §5; Development only |
| `Budgets:ServiceDailyUsd` | `1.00` | USD per UTC day for all answers; 0: no limit |
| `Budgets:ClientDailyUsd` | `0.25` | USD per UTC day per client; 0: no limit |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | set by the AppHost | Where traces, metrics and logs go (ServiceDefaults) |

## 7. Requirements

[FR-S25..S29](01-requirements.md#service) in spec 01.

---

**Previous:** [12 — Users and access](12-users-access.md) · **Next:** [14 — Evaluation in CI](14-evaluation-ci.md) ·
**See also:** [ADR-0013](../adr/0013-observability-genai-traces.md) · [Runbook: observability](../runbooks/observability.md) ·
[I19 plan](../plan/iterations/I19-observability-cost.md) · [Guide: cost](../guide/15-cost.md)
