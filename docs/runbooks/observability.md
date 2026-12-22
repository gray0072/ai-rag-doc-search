# Runbook: from a complaint to the model calls

> [Docs](../README.md) › Runbooks › Observability

A user says "this answer is wrong" (or rates it down), or the day's spend looks high. This runbook goes from the
answer to the trace of the request: every model call with its tokens and cost, every search and every SQL statement.
Design: [spec 13](../spec/13-observability.md), [ADR-0013](../adr/0013-observability-genai-traces.md).

Commands assume the AppHost runs locally (`dotnet run --project src/DocSearch.AppHost`), the API on
`http://127.0.0.1:5190` and the dashboard URL in the AppHost console.

The admin endpoints need the role `admin` (I18, [spec 12](../spec/12-users-access.md)). Sign in once and keep the
cookie in a jar (curl sends the `Secure` cookie to `127.0.0.1` over http):

```bash
curl -c .cache/admin.jar -X POST http://127.0.0.1:5190/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"admin@docsearch.local","password":"<Auth:Admin:Password>"}'
```

## 1. Find the turn

The user has the conversation id (the chat UI keeps it) or rated the answer. Pick one way:

- **Down-rated answers** (latest first):

  ```bash
  curl -b .cache/admin.jar "http://127.0.0.1:5190/api/admin/feedback?rating=down&limit=20"
  ```

  Each item has `conversationId`, `turnId`, `seq`, the question, the answer, `reason`, `paidUsd` and `traceId`.
- **A conversation** the user names:

  ```bash
  curl -b .cache/admin.jar http://127.0.0.1:5190/api/admin/conversations/<conversationId>   # any owner's conversation
  ```

  Each turn has `paid`, `traceId` and `feedback`.
- **The expensive answers** of the last days:

  ```bash
  curl -b .cache/admin.jar "http://127.0.0.1:5190/api/admin/usage?days=7&top=20"
  ```
- **SQL**, when only the time or the client is known:

  ```bash
  docker exec docsearch-postgres sh -c 'PGPASSWORD=$POSTGRES_PASSWORD psql -U postgres -d docsearch -c "
    select t.created_at, t.client_id, t.question, t.paid_usd, t.provider_calls, t.cache_hits, t.trace_id, f.rating, f.reason
    from docs.turns t left join docs.feedback f on f.turn_id = t.id
    where t.created_at > now() - interval '\''1 day'\'' order by t.created_at desc limit 20;"'
  ```

## 2. Open the trace

1. Open the Aspire dashboard, *Traces*.
2. Paste the `traceId` into the filter (or open `.../traces/detail/<traceId>`).
3. The trace is `POST /api/ask` → `ask agent` (or `ask rag`). Its attributes repeat the turn: method, language,
   outcome, `docsearch.paid.usd`, provider calls, cache hits, tokens.

The dashboard keeps traces in memory: a trace from before the last AppHost start is gone. The turn still has the
question, answer, citations and cost; re-run the question (step 4).

## 3. Read the model calls and their cost

Inside `invoke_agent docsearch`, one `agent.round` per round:

- `cache chat` with `docsearch.ai.cache.hit`: `true` means the response came from the AI cache (free, no child span).
- Under a miss, the GenAI span `chat deepseek/deepseek-v4.1-flash-1017`: `gen_ai.usage.input_tokens`,
  `gen_ai.usage.output_tokens`, `gen_ai.response.finish_reasons`, `docsearch.ai.cost_usd`, and the HTTP call to
  OpenRouter under it (its status, its retries).
- `execute_tool search` / `execute_tool read`: how many passages and tokens the tool gave the model, and `error`.
  Under a search: `search.embed_query` (embedding cache, Gemini call), `search.vector` (the SQL, rows),
  `search.rerank` (`fallback = true` when the rerank call failed and candidate order was kept).

What to look for:

| Symptom | Where |
|---|---|
| Wrong or missing citation | The `search` spans: did a search find the right chapter (`hits`)? Did the agent read it? |
| A refusal | `docsearch.answer.outcome = refused`; the agent's rounds: did it stop early, `limit_hit`? |
| Slow | Span durations: a provider call (HTTP span), the rerank, or SQL |
| Expensive | Count GenAI spans; `docsearch.ai.cost_usd` per call; many rounds or long reads (`docsearch.tool.tokens`) |
| A follow-up answered the wrong thing | `query.rewrite` and the turn's `standaloneQuestion` |

## 4. See the prompts (Development only)

Traces carry no question, prompt or answer text by default. To see the messages, run the API in Development with
content capture and ask the same question again; the AI cache usually makes it free and returns the same answer:

```json
// src/DocSearch.Api/appsettings.Development.json (do not commit the change)
{ "Telemetry": { "CaptureContent": true } }
```

or set the environment variable `Telemetry__CaptureContent=true` for the API.

The GenAI spans then have `gen_ai.input.messages`, `gen_ai.output.messages` and the tool definitions; the agent's
tool spans `gen_ai.tool.call.arguments`. With a follow-up, ask the `standaloneQuestion` of the turn.
The service refuses to start with content capture outside Development.

## 5. Spend and budgets

- Today's spend and budgets: `GET /api/admin/usage?days=1` → `budgets` (`serviceSpentUsd`, `clientSpentUsd`,
  `resetsAt`) and `days`.
- A user gets 429 `budgetExceeded`: the Problem Details say which budget (`scope`), its limit and the spend. Raise
  `Budgets:ServiceDailyUsd` / `Budgets:ClientDailyUsd` in configuration, or wait for `resetsAt` (UTC midnight).
- Metrics in the dashboard: `docsearch.answer.cost`, `docsearch.ai.cost` (by model), `docsearch.ai.calls` versus
  `docsearch.ai.cache.hits`, `docsearch.budget.refusals`.

---

**See also:** [Spec 13: observability](../spec/13-observability.md) · [ADR-0013](../adr/0013-observability-genai-traces.md) ·
[I19 plan](../plan/iterations/I19-observability-cost.md) · [Runbook: deployment](deployment.md) · [Guide: cost](../guide/15-cost.md)
