# I19 — Observability, cost and feedback

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I19 · ← [I18](I18-users-access-rights.md) · [I20](I20-evaluation-ci.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I16, I17, I20 |
| **Spec** | [13 Observability](../../spec/13-observability.md) (new), [09 Service](../../spec/09-service.md) (§2 turns and feedback, §4 endpoints, §5 configuration); [ADR-0013](../../adr/0013-observability-genai-traces.md) |
| **Requirements** | [FR-S25..S29](../../spec/01-requirements.md#service) |

## Goal
Every answer is one trace: the agent's rounds, each model call with tokens and cost, each search stage, each SQL query.
Cost per answer and per day is visible and capped; users rate answers; a runbook leads from a complaint to the trace.

## You will learn
- **OpenTelemetry GenAI semantic conventions**: `chat {model}`, `embeddings {model}`, `invoke_agent`, `execute_tool`
  spans and `gen_ai.*` attributes and metrics, written by the Microsoft.Extensions.AI middleware (`UseOpenTelemetry`).
  Tools that know the conventions show a model call as a step with tokens, without custom mapping.
- **Where a middleware sits matters.** Inside the response cache a GenAI span means a paid call; outside it every cache
  hit would look like one.
- **Why content capture is off**: prompts carry user data and thousands of tokens of documents; traces are not a store
  for them, and big attributes make tracing slow and costly. Development only.
- **Cost accounting per request** with an `AsyncLocal` scope, and why "what the answer costs" (cached tokens priced)
  differs from "what this request paid" (cache hits free).
- **Budgets before the model call**: a cheap check that turns a runaway bill into a 429.
- **The trace id with the answer** (FilmSearch I18): the one link from a user's complaint to the model calls.

## Design
- **Sources.** `DocSearch` (own pipeline spans, `PipelineTelemetry.Source` in `DocSearch.Pipeline`, and the service
  metrics) and `DocSearch.AI` (the GenAI middleware and the cache spans, `AiTelemetry`). ServiceDefaults adds both;
  Npgsql spans come from Aspire's `EnrichNpgsqlDbContext`; the OTLP exporter is the existing one.
- **AI pipeline.** `AiProviders.Telemetry` (`AiTelemetryOptions`, default `Off` for the lab): chat = defaults →
  response cache (`cache chat` span) → `UseOpenTelemetry` → usage tracking → provider; embeddings = cache
  (`cache embeddings`) → `UseOpenTelemetry` → usage → provider. Usage tracking adds `docsearch.ai.profile` and
  `docsearch.ai.cost_usd` to the GenAI span. Messages and cache keys unchanged.
- **Own spans.** `ask {method}` (API), `query.rewrite` (AnswerService), `invoke_agent docsearch`, `agent.round`,
  `execute_tool {name}` (AgentAnswerer), `search` (a retriever decorator), `search.embed_query`, `search.vector`
  (PgVectorRetriever), `search.rerank` (FallbackReranker).
- **Metrics.** `AiMetrics` (from the usage ledger: calls, cache hits, tokens, cost by profile, model, operation) and
  `ServiceMetrics` (answers by outcome, duration, model calls, paid cost, tool calls, budget refusals, feedback).
- **Cost per request.** `AiUsageScope` (`AsyncLocal`, nested scopes forward to the parent) is opened around an answer;
  the ledger records into it. The turn stores `paid_usd`, `provider_calls`, `cache_hits`, `trace_id`, `client_id`
  (migration `I19_AddTurnCostAndFeedback`).
- **Budgets.** `Budgets:ServiceDailyUsd`, `Budgets:ClientDailyUsd`; `UsageStore.CheckAsync` sums today's `paid_usd`
  before the concurrency slot and any model call; 429 `budgetExceeded` with `Retry-After`. Client: `IClientIdResolver`
  (`X-Client-Id` or `anonymous`), the seam for I18.
- **Feedback.** Table `feedback`, one rating per turn (upsert); `POST /api/conversations/{id}/turns/{turn}/feedback`;
  `GET /api/admin/feedback`, `GET /api/admin/usage` in Development and tests.
- **Content capture.** `Telemetry:CaptureContent`, validated at startup: Development and `Testing` only.
- **Langfuse.** Documented in ADR-0013, no container.

## Tasks
### Step 1: AI telemetry
- [x] `AiTelemetry`, `AiTelemetryOptions`, `AiMetrics`; GenAI middleware inside the caches; cache spans; cost tag.
- [x] `AiUsageScope`; the ledger forwards to the scope and to the metrics.
- [x] Unit tests: span nesting for hit and miss, content only when on, Off, embedding hits/misses, scope, metrics.
### Step 2: pipeline spans
- [x] Agent: `invoke_agent`, `agent.round`, `execute_tool`; arguments only with capture. Unit test.
- [x] Search: `search`, `search.embed_query`, `search.vector`, `search.rerank`; rewrite span.
### Step 3: cost, budgets, feedback
- [x] Turn columns, `feedback` table, migration `I19_AddTurnCostAndFeedback` (LF).
- [x] `paid` and `traceId` in the ask response, the SSE events and the conversation.
- [x] Budgets and the client id; 429 before any model call.
- [x] Feedback endpoint and the owner's list; usage endpoint.
### Step 4: service wiring and tests
- [x] `ServiceMetrics`, `TelemetryOptions` with validation, ServiceDefaults sources and meters, appsettings.
- [x] Integration tests with the in-memory exporter: RAG and agent traces, a stream, content capture, metrics.
- [x] Integration tests: cost stored, client and service budgets, invalid client id, feedback, usage.
### Step 5: docs
- [x] Spec 13, FR-S25..S29, spec 09 lines, ADR-0013, runbook, AGENTS.md, README, roadmap.

## Out of scope
- Langfuse in the AppHost (ADR-0013: an OTLP endpoint later, I21).
- Production trace storage, sampling, retention (I21).
- Users and the owner role for `/api/admin/*` (I18).
- Budgets for `POST /api/search`; a cost ledger for failed answers.

## Acceptance criteria
- An answer (JSON or SSE) is one trace: request → `ask` → rewrite/agent/rounds/tools → search stages → GenAI spans and
  SQL; a cache hit has no GenAI span. Checked by integration tests with the in-memory exporter.
- Spans have no question or book text by default; with `Telemetry:CaptureContent` in Development they do; the service
  refuses to start with it in Production.
- The turn stores paid USD, provider calls, cache hits and the trace id; the response, the conversation and the
  usage endpoint show them.
- A spent budget gives 429 `budgetExceeded` with no model call.
- A rating is stored, replaced by a second one, shown in the conversation and in the owner's list.
- `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test` green; the lab's cache keys unchanged.

## Result

### What was done
- **AI layer** (`DocSearch.AI`): `Telemetry/AiTelemetry.cs` (source `DocSearch.AI`, tag names, `AiTelemetryOptions`),
  `Telemetry/AiMetrics.cs` (`docsearch.ai.calls`, `.cache.hits`, `.tokens`, `.cost`), `Usage/AiUsageScope.cs`. The
  response cache writes `cache chat` spans, the embedding cache `cache embeddings` spans with hits and misses.
  `AiProviders` adds `UseOpenTelemetry` after the caches when `Telemetry.Enabled`; the usage trackers tag the GenAI span
  with profile and cost. The ledger takes an `onRecord` callback (metrics) and forwards to the current scope.
- **Pipeline** (`DocSearch.Pipeline`): `PipelineTelemetry` (source `DocSearch`); `AgentAnswerer` spans
  (`invoke_agent docsearch`, `agent.round`, `execute_tool search|read`, arguments only with
  `AgentRunOptions.CaptureContent`); `FallbackReranker` span `search.rerank`.
- **Infrastructure**: `Telemetry/TelemetryOptions.cs` (validation), `Telemetry/ServiceMetrics.cs`;
  `Search/TracedRetriever.cs` (`search`), `PgVectorRetriever` (`search.embed_query`, `search.vector`);
  `AnswerService` (`query.rewrite`); `Usage/BudgetOptions.cs`, `Usage/UsageStore.cs` (check, status, daily, top
  answers), `Usage/FeedbackStore.cs`; `FeedbackRecord` and its configuration; turn columns; migration
  `20261222153425_I19_AddTurnCostAndFeedback`.
- **API**: `Hosting/ClientIdentity.cs` (`IClientIdResolver`, `HeaderClientIdResolver`); the ask opens the usage scope
  and the `ask {method}` span, checks the budgets, stores paid, trace and client, and returns `paid` and `traceId`
  (also in the SSE `started` and `usage` events); `Modules/Feedback`, `Modules/Usage`; conversation turns show `paid`,
  `traceId`, `feedback`. ServiceDefaults registers source and meter `DocSearch.AI`.
- **Tests**: unit `AI/AiTelemetryTests` (6), `AgentAnswererTests` (+1); integration `TelemetryTests` (5: RAG trace
  and metrics, agent trace, stream, content capture, Production refusal) and `UsageAndFeedbackTests` (7);
  `SpanCollector` in `DocSearch.Testing`; `AnswersApiFixture.CreateFactory` takes `configureServices`.
- **Docs**: [spec 13](../../spec/13-observability.md), FR-S25..S29, spec 09 lines, [ADR-0013](../../adr/0013-observability-genai-traces.md),
  [runbook](../../runbooks/observability.md), AGENTS.md, README, docs index, roadmap.

### Acceptance criteria, checked
- One trace per answer, JSON and SSE, cache hit without GenAI span: `TelemetryTests` (RAG: request → `ask rag` →
  `search` → `search.embed_query` → `cache embeddings` → `embeddings google/gemini-embedding-001`; `search.vector` →
  Npgsql; rerank and answer `cache chat` → `chat deepseek/deepseek-v4.1-flash-1017`; the second ask has only cache
  spans and `paid` 0 with 3 hits). Agent: 2 rounds under `invoke_agent`, `execute_tool search` → `search`.
- No content by default (no tag holds the question); with capture, the `ask` span and a GenAI span hold it;
  `Production` + capture → `OptionsValidationException`.
- Cost and trace stored and shown (`UsageAndFeedbackTests`); budgets 429 with no new fake-provider request; rating
  upsert, conversation and list.
- Checks: `dotnet build` (0 warnings), `dotnet format --verify-no-changes`, `dotnet test` green: **557 tests** (unit
  436, integration 121), before I19 538 (429 + 109).

### Deviations from the plan
- The draft said "budgets per user"; users come in I18, so the client is the `X-Client-Id` header or `anonymous`
  behind `IClientIdResolver`.
- Langfuse is not added (ADR-0013): documented as an OTLP endpoint for I21.
- No real AppHost trace was taken (the AppHost and port 5190 were used by the parallel I16 session); the in-memory
  exporter tests cover the span tree and metrics of the API in process, with the same ServiceDefaults pipeline.

### Decisions
- [ADR-0013](../../adr/0013-observability-genai-traces.md): GenAI spans inside the cache, own spans, cost per request
  stored with the trace id, budgets before the model call, content off outside Development, no Langfuse container.
  FilmSearch I18 patterns reused (MEAI middleware, `invoke_agent`/`execute_tool`, cost tag, trace id per answer,
  feedback joined to it).
- "Paid" (`AiUsageScope`, cache hits free, embeddings and rerank included) is stored and budgeted, next to the
  existing `usage.costUsd` (answer model, cached tokens priced) that the parity runs compare.
- Client ids have no `:` so a header can never equal an I18 user id (`user:<id>`).

### Numbers
- Fake-provider RAG answer: 3 provider calls (query embedding, rerank, answer), ≈ $0.000013; the same question again:
  0 calls, 3 cache hits, $0.
- New span names: `ask {method}`, `query.rewrite`, `invoke_agent docsearch`, `agent.round`, `execute_tool {name}`,
  `search`, `search.embed_query`, `search.vector`, `search.rerank`, `cache chat`, `cache embeddings`, plus the MEAI
  `chat {model}`, `embeddings {model}`.
- New metrics: `docsearch.answers`, `docsearch.answer.duration`, `.model_calls`, `.cost`, `docsearch.agent.tool_calls`,
  `docsearch.budget.refusals`, `docsearch.feedback`, `docsearch.ai.calls`, `.cache.hits`, `.tokens`, `.cost`; MEAI
  `gen_ai.client.operation.duration`, `gen_ai.client.token.usage`.

### New packages
- `OpenTelemetry.Exporter.InMemory` 1.21.0 (integration tests only): reads the API's spans and metrics through its own
  OpenTelemetry pipeline, the same version as the other OpenTelemetry packages.
- `YamlDotNet` 18.1.2 pinned (transitive, not referenced): Aspire.Hosting brings 18.1.0, which has advisory
  GHSA-r5w3-c3gf-w53h and fails restore with NU1903.

### Follow-ups
- I18: register the signed-in user's `IClientIdResolver` before the modules (`TryAdd` keeps it); protect
  `/api/admin/feedback` and `/api/admin/usage` with the owner role; `client_id` is 128 characters.
- I21: OTLP endpoint and trace storage for production; `Telemetry:CaptureContent` stays false (startup refuses it);
  Langfuse, if wanted, is only an OTLP endpoint.
- Switch `BookImporter` from `Ledger.Entries` marks to an `AiUsageScope`, then stop keeping all ledger entries in memory.
- Budgets are a soft cap and do not count failed answers; daily grouping of `/api/admin/usage` is done in memory (fine
  for 90 days of a demo). The cross-encoder rerank client has no own span (only HTTP).

### Cost
- $0: all tests use the fake provider; no cloud calls.

### Session
- S18 (agent session in a worktree, in parallel with I16, I17, I20).

**Merge with I17** (built in parallel): the migration was generated again on top of I17's
(`20261222153425_I19_AddTurnCostAndFeedback`, the same `Up`/`Down` as before), so the model snapshot has both.

### Review (S18)

- **Budgets could be reset by deleting conversations.** The daily budgets summed `turns.paid_usd`, and
  `DELETE /api/conversations/{id}` deletes the turns (cascade), so a client (also an anonymous one, for the service
  budget) could ask, delete and ask again. Fixed: a new table `spend` (turn id, client id, time, `paid_usd`, no foreign
  key) is written with every turn that paid; the budgets sum it (migration `I19_AddSpend`, which also copies the spend
  of existing turns). The usage report still reads the turns. Test: the client budget test deletes the paid
  conversation before the refused question. Spec 13 §4 updated.
- The service's `AiUsageLedger` kept every entry for the life of the process; it now keeps none (the scopes and the
  metrics get every entry), and `DocumentIndexer` counts with a scope (see I17).

---

**Previous:** [I18](I18-users-access-rights.md) · **Next:** [I20](I20-evaluation-ci.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 13: observability](../../spec/13-observability.md) · [ADR-0013](../../adr/0013-observability-genai-traces.md) · [Runbook: observability](../../runbooks/observability.md) · [Roadmap](../roadmap.md)
