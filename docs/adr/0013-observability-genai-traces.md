# ADR-0013 — Observability: GenAI traces inside the cache, cost stored with the trace id, no Langfuse container

> [Docs](../README.md) › [ADRs](README.md) › ADR-0013

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I19

## Context
From I15 the service answers with the agent: 2–6 chat calls, 1–5 searches, a few SQL statements per question, and
most calls are cache hits of the AI cache ([ADR-0004](0004-ai-cache-sqlite.md)). I19 must make one answer visible
from the inside, show and cap what answers cost, and let users rate answers ([spec 13](../spec/13-observability.md)).

Forces:
- **Cache hits are not provider calls.** A trace or metric that counts a cache hit as a model call over-reports cost
  and latency. Most answers of the parity runs are all hits.
- **Parity.** The lab and the service must keep the same messages, tools and cache keys (FR-S4, FR-S10). Telemetry
  must not change what is sent.
- **Content is sensitive and large.** Prompts hold thousands of tokens of book text, later users' own documents
  (I17, I18); a question is user data.
- **A complaint must lead to the calls.** The cheapest useful link is the trace id stored with the answer
  (FilmSearch I18 found it the most useful observability change of that project).
- **No new infrastructure without need.** Aspire already gives a dashboard with traces and metrics over OTLP.

FilmSearch solved the same problem in its I18
([guide ch. 13](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/guide/13-observability-and-cost.md)):
the Microsoft.Extensions.AI OpenTelemetry middleware on every client, own `invoke_agent` / `execute_tool` / search
spans, a cost tag on the chat spans, the trace id stored with every answer, thumbs up/down joined to it, budgets
checked before a model call, content only in Development, and an optional self-hosted Langfuse in the AppHost.

## Decision
Reuse the FilmSearch patterns, with two differences.

1. **GenAI spans from Microsoft.Extensions.AI** (`UseOpenTelemetry`, GenAI semantic conventions), **inside the
   cache**: response cache → GenAI span → usage tracking → provider. A cache hit is a `cache chat` / `cache embeddings`
   span only; a GenAI span means a paid provider call. (FilmSearch has no response cache in front of the chat model.)
2. **Own spans** for the pipeline under source `DocSearch`: `ask {method}`, `query.rewrite`, `invoke_agent docsearch`,
   `agent.round`, `execute_tool {name}`, `search`, `search.embed_query`, `search.vector`, `search.rerank`; Npgsql spans
   for SQL. The lab adds no middleware, so its calls are those of the research.
3. **Cost per request** from an `AsyncLocal` usage scope (all calls of the request, cache hits free), stored with the
   turn together with the trace id and the client; a usage endpoint per day and per answer.
4. **Budgets** per UTC day for the service and per client, checked before any model call (429 Problem Details). The
   client is an `X-Client-Id` header or `anonymous` behind `IClientIdResolver`, which I18 replaces with the signed-in user.
5. **Feedback** per turn, one rating, listed for the owner with the trace id.
6. **Content capture off by default**, a setting allowed only in Development.
7. **Langfuse: documented, not added.** No Langfuse container in the AppHost (second difference from FilmSearch).

## Consequences
- A complaint → the turn → its trace id → the trace in the dashboard → each model call with tokens and cost
  ([runbook](../runbooks/observability.md)).
- Counting GenAI spans or `gen_ai.client.*` metrics counts paid calls; `docsearch.ai.cache.hits` shows what the cache
  saved.
- Budgets are a soft cap (concurrent answers can overshoot by up to `Answers:MaxConcurrent`), and failed answers store
  no turn, so what they paid is not counted. Good enough for a demo budget; a ledger table would fix both.
- Content is not in traces. Debugging a prompt means re-running the question in Development (usually a free cache hit).
- The Aspire dashboard keeps traces in memory only: they are gone when the AppHost stops. Production telemetry
  storage is I21's choice.

## Alternatives considered
- **GenAI middleware outside the cache.** Every lookup would be a `chat` span with tokens (from the cached response):
  dashboards would show cache hits as paid calls. Rejected.
- **Langfuse in the AppHost** (as FilmSearch). It shows LLM traces as conversations with scores and prompt versions,
  but it is a second stack (Postgres, ClickHouse, Redis, S3 in v3) for a learning service that already has the Aspire
  dashboard. Langfuse accepts OTLP and understands the GenAI conventions, so it can be added later with only an
  exporter endpoint (`OTEL_EXPORTER_OTLP_ENDPOINT` to its `/api/public/otel` with basic auth) and no code change.
  Deferred to I21, where the deployment decides on a trace store.
- **Cost from the GenAI metrics only.** Metrics have no per-request link and are lost with the dashboard; the stored
  cost per turn is what the budgets and the usage report need.
- **Budgets per conversation** (FilmSearch also has them). The agent's step cap and token budget (I15) already bound
  one answer; per conversation adds little here.

---

**Previous:** [ADR-0012](0012-documents-versions-job-queue.md) · **Next:** [ADR-0014](0014-evaluation-in-ci-cache-replay.md) ·
**See also:** [Spec 13: observability](../spec/13-observability.md) · [I19 plan](../plan/iterations/I19-observability-cost.md) ·
[Runbook: observability](../runbooks/observability.md) · [Guide: cost](../guide/15-cost.md) · [All ADRs](README.md)
