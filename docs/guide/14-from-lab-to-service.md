# 14. From the lab to a service

> [Docs](../README.md) › [Guide](README.md) › 14. From the lab to a service

The research ran in a console lab with in-memory indexes. Users need a service: an HTTP API, a database that keeps the
index, streaming progress, conversations. The risk of a port is silent drift: a different query, a different prompt, a
different order, and the measured numbers no longer describe what users get. This chapter shows how the service was
built so that it gives the lab's numbers, and how that was proved (milestone M5, iterations
[I14](../plan/iterations/I14-service-skeleton-search-api.md) and [I15](../plan/iterations/I15-answers-api.md)).

## The question

How do you move a measured pipeline into a service without changing what it does? How do you prove it?

## The design: one pipeline, two hosts

[ADR-0008](../adr/0008-service-architecture.md): a modular monolith next to the lab, and **one pipeline library shared
by both**. The configuration, its loader, the LLM retrieval stages, the query embedder, the pipeline factory, the RAG
answerer and the agent live in `DocSearch.Pipeline`. The lab and the service differ only in where the candidates come
from: the in-memory index in the lab, one SQL query over pgvector in the service.

```mermaid
flowchart LR
    LAB[DocSearch.Lab<br/>experiments] --> PIPE[DocSearch.Pipeline<br/>config, LLM stages, answerers]
    API[DocSearch.Api<br/>Minimal APIs] --> PIPE
    API --> INF[DocSearch.Infrastructure<br/>EF Core, pgvector, ingestion]
    PIPE --> CORE[DocSearch.Core]
    PIPE --> AI[DocSearch.AI<br/>providers, caches, prompts]
    HOST[DocSearch.AppHost<br/>Aspire] --> API
    HOST --> PG[(PostgreSQL 17<br/>+ pgvector)]
    API --> PG
```

([spec 09 §1](../spec/09-service.md#1-shape))

**The configuration is a measured file.** The API reads the path of a pipeline file (`Pipeline:ConfigFile`, default
`evals/configs/recommended.json`). Changing what the service does means pointing it at another file the harness has
measured. The API refuses retrieval modes that exist only in memory (BM25, hybrid) and AI profiles that differ from the
lab's, because a different profile means different cache keys and different behavior.

## Storage: PostgreSQL with pgvector

[ADR-0009](../adr/0009-vector-storage-pgvector.md), [spec 09 §2–3](../spec/09-service.md#2-data-model):

- **Documents, chapters, paragraphs, chunks and embeddings** in schema `docs`; paragraph ids and character offsets are
  kept, so citations resolve to text.
- **Untyped `vector` column**, so vectors of several models can live side by side; the model and dimensions are stored
  with each vector.
- **Ingestion** chunks and embeds with the lab's code, idempotent by content hashes. A fresh database was imported in
  5.2 s with 930 cache hits and $0; a second import took 0.8 s and wrote nothing
  ([I14 Result](../plan/iterations/I14-service-skeleton-search-api.md#numbers)). If an import starts to pay for
  embeddings, a cache key differs: that is a parity bug.
- **Exact scan by default, HNSW ready.** HNSW on `vector` stops at 2000 dimensions, so the index is a partial
  expression index on `halfvec(3072)`. At 930 vectors the planner does not use it; forced, it returned the same top 20
  for every dev query (top-100 overlap 0.9981 mean, 0.97 min), but the search stage was slower: exact 19 / 26 ms,
  forced HNSW 36 / 75 ms (median / p95). The decision is revisited at about 10k chunks of one index or a search p95 over 100 ms
  ([HNSW report](../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md)).

## Search and answers over HTTP

- **`POST /api/search`**: the reranked hits with paragraph ids and per-stage timings. The pipeline always runs over the
  full depth, so the reranker sees the measured top 20 whatever `k` the client asks for. A failed rerank call falls
  back to the candidate order with a `problems` entry; a failed query embedding is a 503.
- **`POST /api/ask`**: the agent (default) or single-shot RAG (`method: rag`, from a second measured file,
  `baseline.json`), as JSON or as **Server-Sent Events** with content negotiation
  ([ADR-0010](../adr/0010-answers-api-streaming-conversations.md), [spec 09 §4](../spec/09-service.md#post-apiask)).
  The events follow the agent's trace: `started`, then `model` / `search` / `read` in order, then `answer`,
  `citations`, `usage`, `done`. Validation errors, 429 and "index not ready" are Problem Details before the stream;
  after the first event a failure is one `error` event.
- **No token streaming.** The answer is a JSON object with citations, and cached answers arrive whole; the stream shows
  progress, and the answer comes as one event.
- **`GET /api/paragraphs/{id}`**: a cited paragraph with its neighbors, for a reading pane.
- **Guardrails**: a step cap, a token budget of 60,000 input tokens per request (the largest sum before a round in the
  EXP-12/13 traces was 40,107), a timeout, a concurrency limit.

## Conversations: rewrite, then answer a single question

A follow-up ("How long was he?") cannot be searched as it is. The service stores conversations and turns in
PostgreSQL, and rewrites a follow-up with the last 3 turns into a standalone question (`query-condense.v1`, DeepSeek).
The standalone question then runs through the same measured pipeline, so it shares the cache of the same question
asked alone ([ADR-0010](../adr/0010-answers-api-streaming-conversations.md)).

The rewrite was measured on 15 dev follow-ups × en/ru/sv
([follow-ups report](../../evals/reports/2026-12-22_EXP-M5_i15-followups.md), [findings, EXP-M5](../research/findings.md)):

| Query | recall@B2000 | MRR |
|---|---|---|
| raw follow-up | 0.84 [0.67, 1.00] | 0.79 [0.61, 0.94] |
| rewritten | 0.84 [0.67, 1.00] | 0.84 [0.66, 0.99] |
| golden (the original question) | 0.87 [0.73, 1.00] | 0.85 [0.70, 0.99] |

Hypothesis "raw follow-ups lose most of the recall": false. They keep 96% of the golden recall (the distinctive
predicate stays and the reranked search still finds the passage) but lose rank; Swedish MRR −0.12 [−0.26, −0.02].
Hypothesis "rewrites are within 0.05 of golden": holds overall (−0.033 [−0.122, +0.044] recall) and in English, not in
Russian (MRR) or Swedish (recall), with wide intervals. 3 of 45 rewrites failed (one OpenRouter provider returned an
empty question) and fell back to the raw follow-up. The rewrite stays: the answer model sees only the standalone
question and needs the referent.

## Proof: parity runs

The lab can score the service. `lab eval retrieval --api <url>` and `lab eval answers --api <url>` add a run
`<name>@api` that asks the API and scores its response with the same evaluator, next to the in-memory run; the report
has an *API parity* section that lists every query whose results differ ([spec 09 §6](../spec/09-service.md#6-parity-with-the-lab)).

| Check (dev, 183 queries) | Result | Report |
|---|---|---|
| Retrieval, exact scan | 183 of 183 identical; recall@B2000 0.94 [0.89, 0.98], MRR 0.91 [0.85, 0.96] both | [I14 parity](../../evals/reports/2026-12-21_EXP-M5_i14-parity.md) |
| Retrieval, forced HNSW | 183 of 183 identical | [HNSW](../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md) |
| Answers, agent | 183 of 183 identical (answer text, citations, context, tool calls, metrics); correctness 0.97 [0.94, 0.99] | [I15 parity](../../evals/reports/2026-12-22_EXP-M5_i15-parity.md) |
| Answers, RAG | 183 of 183 identical; correctness 0.94 [0.90, 0.98] | [RAG parity](../../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md) |

The first agent parity run had 177 of 183
([first run](../../evals/reports/2026-12-22_EXP-M5_i15-parity-first.md)). The cause was in the lab, not the service:
the en/ru/sv variants of one question ran at the same time, the agent searched the same text in two of them, both
missed the cache, and the cache kept the last result, so the service then read the other one. A second run with
everything cached was 183 of 183. On dev, the agent and RAG are inside each other's intervals, as in EXP-12/13; the
test conclusion is EXP-13's.

**Latency** with a warm cache: the search stage 21 / 25 ms in the service against 7.7 / 8.3 ms in memory; an uncached
question 2.1–3.6 s (the embedding and the rerank about 1–1.6 s each); a cached repeat about 60 ms. **Cloud spend** of the
two iterations: about $0.001 (I14) and $0.11 (I15).

## What failed and why

- **The race in the first parity run** (above): parallel evaluation runs can write different cached results for the
  same call. Parity needs a fully cached second run.
- **Settings outside the measured file change the answer.** A `books` filter or a lower step cap changes the agent's
  tools or system prompt, so such answers miss the lab's cache and are not covered by the parity run.
- **HNSW and the planner.** At 930 rows PostgreSQL prefers a scan and a sort of the `halfvec` expression; using the
  index needs `SET LOCAL` of several planner settings inside a transaction, and an integration test checks the plan
  ([AGENTS.md, service pitfalls](../../AGENTS.md#commands)).

## Takeaways

- Share the pipeline code between the evaluation tool and the service. Then "the same" is the default, not something
  to keep in sync.
- Make the service's behavior a configuration file that the harness measured, and refuse settings that were not.
- Prove a port with a parity run over the golden set, query by query, not with a few manual questions.
- Keep a conversation out of the prompt: rewrite the follow-up into a single question, and the measured pipeline and its
  cache stay valid.
- Stream progress (steps, searches), not tokens, when the answer is structured JSON with citations.

## Later iterations: the rest of the service (I16–I21)

I14 and I15 made the measured pipeline answer over HTTP. Six more iterations made it a product: a web app, documents
that change, users who may not read everything, traces and money per answer, a quality gate in CI and a deployment.
Each one kept the rule of this chapter: the measured pipeline and its cache keys do not change, and a parity or replay
run proves it.

```mermaid
flowchart LR
    U[Browser<br/>React app, I16] --> PX[Caddy proxy<br/>I21]
    PX --> WEB[docsearch-web<br/>nginx, I16/I21]
    PX --> API[docsearch-api<br/>search, ask, library]
    API --> AUTH[Users and access<br/>I18]
    API --> JOBS[Job worker<br/>versions, re-index, I17]
    API --> PIPE[DocSearch.Pipeline<br/>the measured pipeline]
    PIPE --> CACHE[(AI cache<br/>SQLite volume)]
    CACHE --> OR[OpenRouter<br/>Gemini, DeepSeek]
    API --> PG[(PostgreSQL + pgvector)]
    JOBS --> PG
    API -. OTLP traces, cost .-> DASH[Aspire dashboard<br/>I19]
    CI[CI: eval job<br/>offline replay, I20] --> PIPE
```

([spec 15 §1](../spec/15-deployment.md#1-shape), [spec 10 §1](../spec/10-web-app.md#1-shape))

### Web app with citations and a reading pane (I16)

A Vite + React single-page app ([ADR-0011](../adr/0011-web-app-stack.md), [spec 10](../spec/10-web-app.md)): a chat
that shows the agent's steps from the SSE stream, the answer with numbered citation chips and a sources list, and a
reading pane that opens the **whole chapter** of a cited paragraph with the paragraph highlighted. A citation is checked
by reading it in context, not as a lone snippet. A citation the API did not accept is a struck-out chip: the claim has
no checked source. A refusal is a note, not a red error, because refusing is a result of grounded answering.

Tests run without the service: a stub API replays responses recorded from the real service (232 kB) for 34 Vitest
tests and 3 Playwright tests. The real check through the AppHost answered the four example questions from the AI cache;
the iteration cost $0.0004 ([I16 Result](../plan/iterations/I16-chat-ui.md#result)).

### Documents, versions and incremental re-indexing (I17)

Documents get versions, and a job queue in PostgreSQL runs import, upload, re-index and delete inside the API
([ADR-0012](../adr/0012-documents-versions-job-queue.md), [spec 11](../spec/11-documents.md)). The key of a stored
vector is the model, its dimensions and the hash of the exact embedded text, not the chunk id or the version. A vector
depends only on the text and the model, so a new version reuses every vector whose text did not change. A new version
is written in one transaction and then switched on, so readers see the old version or the new one, never a mix.

Measured on `oz/en` with the AI cache off, so every text that is not reused goes to the provider
([I17 Result](../plan/iterations/I17-documents-reindexing.md#result)):

| | Texts embedded | Input tokens | USD | Job time |
|---|---:|---:|---:|---:|
| One changed paragraph (version 2) | 1 | 181 | $0.000027 | 5.9 s |
| Full rebuild of the book | 279 | 58,557 | $0.0088 | 18.3 s |

The change report said 1,108 paragraphs the same and 1 changed; 278 of 279 chunk vectors were reused. Most of the
5.9 s is chunking the whole book and writing a full version, not the embedding call. Retrieval and answer parity after
the change were 183 of 183 identical ([retrieval](../../evals/reports/2026-12-22_EXP-M5_i17-parity.md),
[answers](../../evals/reports/2026-12-22_EXP-M5_i17-answer-parity.md)).

### Users and access per document (I18)

Identity with cookies, a public flag and readers (users and groups) per document
([ADR-0015](../adr/0015-users-and-document-access.md), [spec 12](../spec/12-users-access.md)). The filter is inside
the vector SQL, before ranking, and every read path (search, the agent's `search` and `read`, paragraphs, chapters,
the library, conversations) filters by the visitor's readable set. A hidden document is the same as a missing one.

The **leakage suite** (24 integration tests, `AccessTests`) uploads a private document with a unique fact and asks for
it as an anonymous visitor and as a user without a grant, through every path; then grants, revokes and checks again
([spec 12 §8](../spec/12-users-access.md#8-leakage-suite)).

**Why the AI cache needs no access scope.** The plan said "the answer cache key includes the access scope". It does
not need to: every cache key already holds the whole model input (the passages, tool results, tool declarations), so an
entry built from hidden passages is hit only by a request that sends the same hidden passages. A scope in the key would
split the cache between users and break the lab parity for nothing. The danger would be a cache keyed by the question
alone ([spec 12 §7](../spec/12-users-access.md#7-access-and-the-ai-cache)). Parity as an anonymous client stayed 183 of
183 for retrieval and answers, $0 ([I18 Result](../plan/iterations/I18-users-access-rights.md#result)).

### Observability: traces and cost per answer (I19)

One trace per answer with OpenTelemetry GenAI spans **inside** the cache: a cache hit has a `cache chat` span and no
model span, so the trace shows what was paid ([ADR-0013](../adr/0013-observability-genai-traces.md),
[spec 13](../spec/13-observability.md)). Each answer stores what it **paid** (provider calls, cache hits, USD of the
calls that missed the cache, embeddings and rerank included) next to its trace id; daily budgets stop new answers
before any model call; users rate answers, and a rating leads to its trace. Prompts and answers are not in the spans by
default, and the service refuses to capture them outside Development. Chapter 15 has the numbers
([cost per answer and budgets](15-cost.md#cost-per-answer-in-the-service-and-budgets)); the
[observability runbook](../runbooks/observability.md) goes from a complaint to the model calls.

### Evaluation in CI by cache replay (I20)

A golden-set run with real calls would cost money on every push and would not be deterministic. CI **replays** it from
a CI cache that holds exactly the responses the suite needs, offline
([ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md), [spec 14](../spec/14-evaluation-ci.md)):

- the suite is 3 runs × 183 dev queries (retrieval, agent, RAG, judged by Claude Haiku): 5,519 AI calls, all from a
  cache of 3,189 entries (16.3 MB gzipped, a release asset); the CI step takes 21.6 s after the build, $0;
- **16 gates**: each metric's paired 95% interval against the reference must not be wholly on the worse side. Tried
  with the reranker removed: exit 1, MRR 0.914 → 0.710 (−0.203 [−0.282, −0.127]);
- a change of any model input (a prompt, a model, a rerank depth) needs a response the cache does not have: the run
  stops with exit 4 and names the call, so no unmeasured change reaches `main`.

([I20 Result](../plan/iterations/I20-evaluation-ci.md#result))

### Deployment and the stack smoke test (I21)

Docker Compose on one host: PostgreSQL, the API image, the web image, Caddy at the edge, an optional Aspire dashboard
for traces ([ADR-0016](../adr/0016-deployment-docker-compose.md), [spec 15](../spec/15-deployment.md),
[deployment runbook](../runbooks/deployment.md)). The release workflow builds the images, starts the stack **offline on
the CI cache**, and runs a Playwright smoke test through the proxy: health, a search, a question in the chat with its
sources and reading pane, the library. Locally: 4 tests in 16.4 s, all containers healthy in 122 s, $0
([I21 Result](../plan/iterations/I21-deployment.md#result)).

The smoke test found a real bug. The rerank prompt was built with `AppendLine`: CRLF on Windows, where the research
measured and cached it, LF on Linux. The message text is part of the cache key, so in the container every rerank missed
the cache, and I20's replay would have failed on the Linux CI runner too. The fix pins CRLF, the measured text, so every
cached rerank stays valid. Another lesson of the same run: SQLite on a Docker Desktop bind mount hung on its locks, so
the smoke stack copies the cache into a volume.

### What transfers to documents at work

- **Filter access before ranking, inside the vector query.** A filter after retrieval shrinks the top k for users
  with little access, gives the reranker a list that was never measured, and must be repeated in every new read path
  ([ADR-0015](../adr/0015-users-and-document-access.md#options)).
- **Cache by the whole model input, never by the question alone.** Then one shared cache is safe for all users.
- **Re-index by the hash of the embedded text.** A one-paragraph edit of a manual costs one embedding, not a rebuild.
- **Replay the golden set in CI from recorded responses.** It is free and exact, and a changed prompt or model cannot
  pass without a measured run.
- **Store the money and the trace id with every answer**, and cap the spend per day before the model call.
- **Test the deployed stack, not only the code.** A line break in a prompt changed the cache key between operating
  systems; only a run on Linux found it.

## Try it

```bash
dotnet run --project src/DocSearch.AppHost      # PostgreSQL + pgvector, the API and the web app (I16); URLs in the dashboard
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" -d '{"question":"Who is Toto?","k":5,"books":["oz"]}'
curl -N -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -H "Accept: text/event-stream" -d '{"question":"Who is Toto?","method":"rag"}'
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c02/p001?before=2&after=2"
curl -X POST http://127.0.0.1:5190/api/ask -H "X-Client-Id: reader-1" -H "Content-Type: application/json" -d '{"question":"Who is Toto?"}'  # I19: paid and traceId in the response
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190 -e EXP-M5 --label x
dotnet run --project src/DocSearch.Lab -- eval followups -c evals/configs/recommended.json -e EXP-M5 --label x
bash tools/eval/ci-cache.sh eval                # I20: the CI step, an offline replay of the golden dev set from the CI cache
```

The documents, access and admin endpoints (I17, I18) need the admin's cookie: the curl lines are in
[AGENTS.md](../../AGENTS.md#commands). The compose stack (I21), also offline on the CI cache with its smoke test, is in
the [deployment runbook §8](../runbooks/deployment.md#8-run-the-stack-locally). Docker is needed for the AppHost, the
stack and the integration tests.

---

**Previous:** [13. The final combination](13-final-combination.md) · **Next:** [15. Cost](15-cost.md) ·
**See also:** [Spec 09: service](../spec/09-service.md) · specs [10](../spec/10-web-app.md),
[11](../spec/11-documents.md), [12](../spec/12-users-access.md), [13](../spec/13-observability.md),
[14](../spec/14-evaluation-ci.md), [15](../spec/15-deployment.md) · ADRs [0008](../adr/0008-service-architecture.md),
[0009](../adr/0009-vector-storage-pgvector.md), [0010](../adr/0010-answers-api-streaming-conversations.md),
[0011](../adr/0011-web-app-stack.md), [0012](../adr/0012-documents-versions-job-queue.md),
[0013](../adr/0013-observability-genai-traces.md), [0014](../adr/0014-evaluation-in-ci-cache-replay.md),
[0015](../adr/0015-users-and-document-access.md), [0016](../adr/0016-deployment-docker-compose.md) · Runbooks:
[deployment](../runbooks/deployment.md), [observability](../runbooks/observability.md) ·
[Journal: M5](../journal/m5-service.md) · [Handbook](../handbook/README.md)
