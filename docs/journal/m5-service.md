# M5 — Service

> [Docs](../README.md) › [Journal](README.md) › M5 Service

**Plan:** the recommended pipeline ([ADR-0007](../adr/0007-recommended-pipeline.md)) as a service built like
FilmSearch: an HTTP API with Aspire and PostgreSQL + pgvector, streaming answers with citations, a chat UI, document
upload with incremental re-indexing, users and access rights per document, observability and cost, evaluation in CI,
and deployment (I14–I21). **Fact:** planned in S15 and built in three sessions on 2026-12-21 and 2026-12-22. S16 (I14)
and S17 (I15) gave each step to its own agent; S18 gave each of I16–I21 to its own agent in a parallel worktree, each
as one commit. The proof of each port of search and answers (I14, I15, I17, I18): the lab's evaluation, sent through
the API, gives the same results on all 183 dev queries.

| Iteration | Planned sessions | Fact | Commit | Key number |
|---|---|---|---|---|
| M5 plan | — | S15 | [`6a8d9a3`](https://github.com/gray0072/ai-rag-doc-search/commit/6a8d9a3) | Roadmap I14–I22, detailed plan of I14 |
| [I14 Service skeleton and search API](#i14--service-skeleton-and-search-api) | 2 | S16 | [`16aaf04`](https://github.com/gray0072/ai-rag-doc-search/commit/16aaf04) | Retrieval parity 183 of 183; spend ~$0.001 |
| [I15 Answers API](#i15--answers-api) | 2 | S17 | [`4e30667`](https://github.com/gray0072/ai-rag-doc-search/commit/4e30667) | Answer parity 183 of 183 (agent and RAG) |
| [I16 Chat UI](#i16--chat-ui) | 2 | S18 | [`3eb61f0`](https://github.com/gray0072/ai-rag-doc-search/commit/3eb61f0) | 34 Vitest and 3 Playwright tests on a recorded stub API |
| [I17 Documents and incremental re-indexing](#i17--documents-and-incremental-re-indexing) | 2 | S18 | [`1c3cb2b`](https://github.com/gray0072/ai-rag-doc-search/commit/1c3cb2b) | One changed paragraph: 1 text embedded instead of 279 |
| [I18 Users and access rights](#i18--users-and-access-rights) | 1–2 | S18 | [`42a21dc`](https://github.com/gray0072/ai-rag-doc-search/commit/42a21dc) | Leakage suite of 24 tests; parity still 183 of 183 |
| [I19 Observability, cost and feedback](#i19--observability-cost-and-feedback) | 1 | S18 | [`7402c17`](https://github.com/gray0072/ai-rag-doc-search/commit/7402c17) | One trace per answer; cost stored per turn |
| [I20 Evaluation in CI](#i20--evaluation-in-ci) | 1 | S18 | [`f8398bb`](https://github.com/gray0072/ai-rag-doc-search/commit/f8398bb) | 5,519 AI calls replayed from a 16.3 MB cache in 17.5 s, $0 |
| [I21 Containers and deployment](#i21--containers-and-deployment) | 1–2 | S18 | [`81e6473`](https://github.com/gray0072/ai-rag-doc-search/commit/81e6473) | Stack smoke test: 4 tests in 16.4 s, offline |

```mermaid
flowchart LR
    U[Browser] --> P[Caddy proxy]
    P --> W[docsearch-web<br/>React SPA, nginx]
    P --> A[docsearch-api<br/>search, ask, documents,<br/>job worker, auth]
    A --> DB[(PostgreSQL + pgvector<br/>documents, chunks, vectors,<br/>conversations, jobs, users)]
    A --> C[(AI cache<br/>SQLite volume)]
    A --> OR[OpenRouter<br/>Gemini embedding,<br/>DeepSeek rerank and answers]
    A -. OTLP .-> D[Aspire dashboard<br/>optional]
```

The deployed stack after I21 ([ADR-0016](../adr/0016-deployment-docker-compose.md)). The lab and the API share one
pipeline library, `DocSearch.Pipeline` ([ADR-0008](../adr/0008-service-architecture.md)).

---

## I14 — Service skeleton and search API

[Plan](../plan/iterations/I14-service-skeleton-search-api.md) · [Session S16](../prompts/sessions/2026-12-21_S16_service-skeleton.md) ·
Commit [`16aaf04`](https://github.com/gray0072/ai-rag-doc-search/commit/16aaf04) ·
[ADR-0008](../adr/0008-service-architecture.md) · [ADR-0009](../adr/0009-vector-storage-pgvector.md) ·
[Spec 09](../spec/09-service.md) · Reports: [parity](../../evals/reports/2026-12-21_EXP-M5_i14-parity.md),
[HNSW](../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md)

**Planned:** the AppHost starts PostgreSQL with pgvector and an API; the API imports the three English books and
answers `POST /api/search` with the recommended retrieval. The proof: the lab's retrieval evaluation through the API
gives the same recall@B2000 and MRR on dev as the in-memory index.

**Built** (nine steps, one agent each, then a review): ADR-0008 and spec 09 first; the configuration, LLM retrieval
stages and a `PipelineFactory` moved from the lab into `DocSearch.Pipeline` with no behavior change; AppHost, API
(Problem Details, OpenAPI, health) and EF Core storage in schema `docs`; `BookImporter`, idempotent by content hashes;
`VectorQuery` (the only vector SQL), `SearchService` and `POST /api/search` with per-stage timings; `lab eval
retrieval --api`; an HNSW index measured and kept off by default; CI with integration tests (Testcontainers) and
Dependabot; README and repository info.

**Deviations:**
- One session instead of two.
- `lab eval retrieval --api` still builds the in-memory index (from the cache, ~2 s): it needs the chunks to score the
  service's hits, and the in-memory run is the reference.
- The vector column is an untyped `vector`: several models side by side; the HNSW index is a partial expression index
  on `halfvec(3072)` (HNSW on `vector` stops at 2000 dimensions).
- The service keeps the candidate order when a rerank call fails (a `problems` entry); the lab still throws.
- No CI-only `dotnet ef` step: a migrations test asserts there are no pending model changes.

| Problem | Cause | Solution |
|---|---|---|
| The import would pay for embeddings if any cache key differed | The service must send the lab's exact requests | The API's AI profiles must equal the lab's (`ServiceSettingsTests`); a fresh import: 930 cache hits, $0 |
| `Search:VectorIndex = Hnsw` did not use the index (found in the review) | At 930 vectors the planner picked a scan and a sort of the halfvec expression (67 ms) | `enable_seqscan`, `enable_sort` and `jit` off with `SET LOCAL` in the `Hnsw` transaction; a test checks the plan |
| `end` is a reserved word in SQL | Column naming | `start_offset` / `end_offset` |
| `dotnet ef` migrations came out with CRLF | The tool's output on Windows | Converted to LF before committing (AGENTS.md pitfall) |
| The usage ledger keeps every entry in memory | It grows with every search in a long-running service | Follow-up for I19 |

**Numbers:** 3 documents, 51 chapters, 2,845 paragraphs, 930 chunks with 930 Gemini vectors of 3072 dimensions; startup
import of a fresh database 5.2 s (930 cache hits, $0), a second import 0.8 s. Parity on dev: recall@B2000 0.9429 and
MRR 0.9135 in both runs, 183 of 183 queries identical, also through the forced HNSW index. Search stage 21 / 25 ms
(median / p95) in the service vs 7.7 / 8.3 ms in memory; an uncached question 2.1–3.6 s. Spend about $0.001. Tests:
397 → 447 (409 unit, 38 integration).

**Follow-ups:** a bounded usage ledger (I19); HNSW on a larger corpus (revisit at ~10k chunks); the admin import as a
job (I17) and its authentication (I18).

## I15 — Answers API

[Plan](../plan/iterations/I15-answers-api.md) · [Session S17](../prompts/sessions/2026-12-22_S17_answers-api.md) ·
Commit [`4e30667`](https://github.com/gray0072/ai-rag-doc-search/commit/4e30667) ·
[ADR-0010](../adr/0010-answers-api-streaming-conversations.md) · Reports:
[agent parity](../../evals/reports/2026-12-22_EXP-M5_i15-parity.md), [RAG parity](../../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md),
[first run](../../evals/reports/2026-12-22_EXP-M5_i15-parity-first.md), [follow-ups](../../evals/reports/2026-12-22_EXP-M5_i15-followups.md)

**Planned:** `POST /api/ask` answers with the agent or single-shot RAG, as JSON or Server-Sent Events; citations
resolve to paragraph text; `GET /api/paragraphs/{id}` gives a paragraph with neighbors; follow-ups in a conversation
are rewritten into a standalone question. The proof: the lab's answer evaluation through the API gives the same
answers on dev.

**Built** (seven steps, agents in parallel where independent, then a review): `LlmAnswerer`, `AgentAnswerer` and an
`AnswerFactory` moved into `DocSearch.Pipeline`; the paragraphs API; `POST /api/ask` with SSE events and guardrails
(step cap, token budget, timeout, concurrency); conversations with `QuestionCondenser` (`query-condense.v1`); `lab eval
answers --api` and `lab eval followups`.

**Deviations:**
- One session instead of two.
- The SSE events are written by hand (`AskEventStream`), not with `TypedResults.ServerSentEvents`, which would end the
  stream on an exception instead of sending an `error` event.
- The parity request sends `method`, so `-c baseline.json` can ask for RAG.
- Step 6 was committed before step 5 (parallel worktrees; one merge conflict, both commands kept).

| Problem | Cause | Solution |
|---|---|---|
| The first agent parity run had 177 of 183 identical | The en/ru/sv variants of a question missed the cache at the same time in the lab run; the cache kept the last result | A lab-side race: the second run, all cached, was 183 of 183; single flight is a follow-up |
| HTTP clients were created from concurrent first requests without a lock (review) | `AiProviders` appended to a plain `List` | A lock in `AiProviders` and in `AnswerService`; a test with 64 clients |
| A stream could report `timeout` for a turn it had stored (review) | The last events used the time-limited token | They use the request's own token |
| A title cut at 80 characters could split a surrogate pair (review) | An emoji at the cut is not valid UTF-8 for Npgsql, so a paid answer failed to save | Cut one character earlier |
| 3 of 45 rewrites came back empty | One OpenRouter provider of DeepSeek | The raw follow-up is answered with a `rewrite: …` problem |

**Numbers** (dev, 183 queries, judge Claude Haiku, identical in memory and through the API): agent correctness 0.97
[0.94, 0.99], RAG 0.94 [0.90, 0.98]. Follow-ups (45 queries): recall@B2000 raw 0.84, rewrite 0.84, golden 0.87; the
hypothesis "raw follow-ups lose most of the recall" was false. Largest input before a round in the EXP-12/13 traces
40,107 tokens, so the 60,000 budget stays. Spend about $0.11. Tests: 447 → 538 (429 unit, 109 integration).

**Follow-ups:** single flight for concurrent identical cache misses; a corpus-aware agent prompt for uploads (I17);
rerank costs in the per-request usage (I19); owners of conversations (I18).

## I16 — Chat UI

[Plan](../plan/iterations/I16-chat-ui.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`3eb61f0`](https://github.com/gray0072/ai-rag-doc-search/commit/3eb61f0) ·
[ADR-0011](../adr/0011-web-app-stack.md) · [Spec 10](../spec/10-web-app.md)

**Planned:** a web app where a user asks in en, ru or sv, sees the agent's searches while it works, reads the answer
with numbered citations, and opens a citation in a reading pane; a library page; tested in CI without the service.

**Built:** a Vite + React SPA (`src/web`): chat with streamed steps, citation chips and sources, refusal note, Stop;
conversations; reading pane; library and reader. Library endpoints `GET /api/books` and `GET /api/chapters/{id}`. A
stub API with responses recorded from the real service, a Playwright smoke test and a CI job `web`. The web app runs in
the AppHost.

**Deviations:**
- API types written by hand, not generated from OpenAPI: I17, I19 and I20 changed the API at the same time, and the
  SSE event data is not in the OpenAPI document.
- The reading pane shows whole chapters (`GET /api/chapters/{id}`), not paragraph windows.
- Chapter titles without numbers: the corpus titles carry their own numbering.

| Problem | Cause | Solution |
|---|---|---|
| The AppHost's restore failed with NU1903 (warnings are errors) | `YamlDotNet` 18.1.0, a transitive package of Aspire, got a high-severity advisory during the session | `YamlDotNet` 18.1.2 pinned in `Directory.Packages.props` (I17, I19 and I20 hit it too) |
| A model call that answers has the answer JSON as its text | The agent's last call | The step list says "the model wrote the answer" and hides the JSON |

**Numbers:** 2,498 modules, 418 kB JS (134 kB gzip). .NET tests 538 → 568 (30 new library tests); web 34 Vitest and 3
Playwright tests. A real check through the AppHost answered four questions from the AI cache. Spend $0.0004.

**Follow-ups:** a sign-in page (I18); a web image and a stack smoke test (I21); screenshots in the README (I22).

## I17 — Documents and incremental re-indexing

[Plan](../plan/iterations/I17-documents-reindexing.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`1c3cb2b`](https://github.com/gray0072/ai-rag-doc-search/commit/1c3cb2b) ·
[ADR-0012](../adr/0012-documents-versions-job-queue.md) · [Spec 11](../spec/11-documents.md) · Reports:
[parity](../../evals/reports/2026-12-22_EXP-M5_i17-parity.md), [answer parity](../../evals/reports/2026-12-22_EXP-M5_i17-answer-parity.md)

**Planned:** an administrator adds or replaces a Markdown document; only the changed paragraphs and chunks are
re-embedded; old versions stay citable; the index never serves a half-written document; search and answers stay
identical to I15.

**Built:** document versions with a served version per edition; a job queue in PostgreSQL (`FOR UPDATE SKIP LOCKED`,
an advisory lock, leases and heartbeats) with handlers `import`, `upload`, `reindex`, `delete`; `DocumentIndexer`
(vectors reused by content hash, write and switch in one transaction); the admin documents API; the migration moves an
I14/I15 database in SQL.

**Deviations:**
- The worker is a hosted service of the API (`Jobs:RunWorker`), not a separate project (ADR-0012).
- `JobQueue` became `JobStore` (analyzer CA1711).
- Merge with I16: the library reader was switched to the served version, like `ParagraphReader`.

| Problem | Cause | Solution |
|---|---|---|
| A small change still took 5.9 s | Chunking and enrichment of the whole book, hash lookups and the write of a full version | Accepted: the embedding call is the cost that matters (1 text instead of 279) |
| Citations do not carry a version | Turns store the cited paragraph ids only | They resolve against the served version; storing the version is a follow-up |

**Numbers:** one changed paragraph of `oz/en`: 1 text embedded, 181 input tokens, $0.000027; a full rebuild: 279 texts,
58,557 tokens, $0.0088. Parity on dev: retrieval and answers 183 of 183 identical. Spend about $0.009. Tests: 538 → 547.

**Follow-ups:** store the cited version; drop the rows of an old identity; the access filter of I18 hangs on
`editions.id`.

## I18 — Users and access rights

[Plan](../plan/iterations/I18-users-access-rights.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`42a21dc`](https://github.com/gray0072/ai-rag-doc-search/commit/42a21dc) ·
[ADR-0015](../adr/0015-users-and-document-access.md) · [Spec 12](../spec/12-users-access.md)

**Planned:** users sign in; each document is public or has readers (users or groups); search, the agent's tools, RAG,
citations, paragraphs, the library and conversations never show a document the requester may not read; a leakage
suite proves it; admin endpoints need the admin role everywhere.

**Built:** ASP.NET Core Identity with cookies (as FilmSearch); access per edition (public flag, user and group
readers); the filter inside the vector SQL; pipelines and agents per readable set; owners for anonymous conversations
through a random HttpOnly cookie; a sign-in page and user menu in the web app; `AccessTests` (24).

**Deviations:**
- **No access scope in the cache keys**, against the draft: every key already holds the whole model input, so a key
  built from hidden passages is hit only by a request that sends them. A scope would have split the cache and broken
  the lab parity for nothing (ADR-0015, spec 12 §7).
- No admin pages in the web app: the admin API is enough for the demo.
- Search with nothing readable answers 200 with no hits; only ask answers 403.

| Problem | Cause | Solution |
|---|---|---|
| The restore failed with NU1902 | `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.15 has an advisory | 10.0.16, and every Microsoft 10.0.15 package moved with it to avoid NU1109 downgrades |
| A conversation id is in URLs and logs | Anonymous conversations had no owner | An owner cookie, so an id alone opens nothing |
| I19 and I21 landed on `main` first | Parallel worktrees | Rebased twice; the migration after I19's; the deployment got the admin seed and a keys volume |
| The stack smoke test's new sign-in step was not run | No compose stack in this session | Left for the first release run (an I22 task) |

**Numbers:** the leakage suite covers search, agent, RAG, follow-ups, conversations, feedback, paragraphs, chapters
and the library, for anonymous visitors and another user. Parity on dev as an anonymous client: retrieval and answers
183 of 183 identical, all cache hits. Spend $0. Tests: 622 → 646; web unit 34 → 51, smoke 3 → 5.

**Follow-ups:** `Secure` cookies need HTTPS in a deployment; data protection keys are not encrypted at rest; admin
pages; show sign-in in the showcase (I22).

## I19 — Observability, cost and feedback

[Plan](../plan/iterations/I19-observability-cost.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`7402c17`](https://github.com/gray0072/ai-rag-doc-search/commit/7402c17) ·
[ADR-0013](../adr/0013-observability-genai-traces.md) · [Spec 13](../spec/13-observability.md) ·
[Runbook](../runbooks/observability.md)

**Planned:** every answer is one trace (rounds, model calls with tokens and cost, search stages, SQL); cost per answer
and per day is visible and capped; users rate answers; a runbook leads from a complaint to the trace.

**Built:** OpenTelemetry GenAI spans inside the cache (a cache hit has no GenAI span); own spans `ask`, `invoke_agent`,
`agent.round`, `execute_tool`, `search.*`, `query.rewrite`; metrics for calls, cache hits, tokens and cost; the paid
cost of each turn stored with its trace id; daily budgets checked before the model call; feedback endpoints; content
capture refused outside Development.

**Deviations:**
- Budgets per client (`X-Client-Id` or `anonymous`), not per user: users came in I18.
- No Langfuse container: it is only an OTLP endpoint (ADR-0013).
- No real AppHost trace was taken: the AppHost and its port were used by the parallel I16 session; in-memory exporter
  tests cover the span tree.

| Problem | Cause | Solution |
|---|---|---|
| The migration conflicted with I17's | Both built in parallel | Generated again on top of I17's, the same `Up` and `Down` |
| A header client id could equal a user id | Both are strings | Client ids may not contain `:`; user ids are `user:<id>` |

**Numbers:** a fake-provider RAG answer makes 3 provider calls (query embedding, rerank, answer), ≈ $0.000013; the same
question again: 0 calls, 3 cache hits, $0. Spend $0 (fake provider only). Tests: 538 → 557.

**Follow-ups:** the signed-in user's client id and admin-only usage endpoints (done in I18); an OTLP store for
production (I21); stop keeping all ledger entries in memory.

## I20 — Evaluation in CI

[Plan](../plan/iterations/I20-evaluation-ci.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`f8398bb`](https://github.com/gray0072/ai-rag-doc-search/commit/f8398bb) ·
[ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md) · [Spec 14](../spec/14-evaluation-ci.md) ·
[Handbook: change a model or prompt](../handbook/change-a-model-or-prompt.md)

**Planned:** a change to a prompt, model or pipeline setting cannot reach `main` without its numbers: the golden set
replays on cached responses in CI, a paid dev run is one command, live answers are sampled and judged.

**Built:** an offline mode of the AI layer (a cache miss stops the run); `lab eval ci` with a suite, a reference and
paired-interval gates; a CI cache exported from the full cache; a CI job `eval`; `lab eval live`.

**Deviations:**
- The CI cache is a release asset, not a file in the repository: 16.3 MB would double the repository at each refresh.
  At the time of the Result the asset was not yet published.
- The export is `lab eval ci --export-cache`, not a separate `lab cache export`: the run records what it needs.
- `lab eval live` writes to `.cache/live/`: its reports hold users' questions.

| Problem | Cause | Solution |
|---|---|---|
| Would a gate catch a worse setting? | — | Checked: without the reranker all four retrieval gates are `worse` (MRR 0.914 → 0.710), exit 1 |
| Could another CPU change a ranking? | The dense dot products are summed with 512-bit vectors on the owner's CPU | Checked with AVX-512 and AVX2 off: all 16 gates `same` |
| A changed model input must not pass silently | Its responses are not in the cache | Offline mode stops with exit 4 and names the call |

**Numbers:** 3 runs × 183 dev queries, 5,519 AI calls from 3,189 cache entries (16.3 MB gzipped); the lab replays them
in 17.5 s. The reference values equal the I15 parity runs (agent correctness 0.967, RAG 0.942). Spend $0.00. Tests:
538 → 557.

**Follow-ups:** schedule `lab eval live` against the deployment (I21); let thumbs-down feedback pick live turns to
judge.

## I21 — Containers and deployment

[Plan](../plan/iterations/I21-deployment.md) · [Session S18](../prompts/sessions/2026-12-22_S18_service-to-showcase.md) ·
Commit [`81e6473`](https://github.com/gray0072/ai-rag-doc-search/commit/81e6473) ·
[ADR-0016](../adr/0016-deployment-docker-compose.md) · [Spec 15](../spec/15-deployment.md) ·
[Runbook](../runbooks/deployment.md)

**Planned:** Docker images and one compose file (PostgreSQL, the API with its worker, the web app, a proxy with TLS);
a release workflow that starts the stack in CI and runs a browser smoke test with no paid model call; scripts and a
runbook for deploy, rollback, backup and restore.

**Built:** images `docsearch-api` (chiseled ASP.NET, health check by the API itself) and `docsearch-web` (nginx); a
compose stack with Caddy and an optional Aspire dashboard; a smoke overlay that runs offline on the CI cache; a release
workflow (`v*` tags) that pushes to GHCR; a Playwright stack smoke test; deploy, backup and restore scripts.

**Deviations:**
- No worker image (the worker runs in the API) and no own proxy image (the official Caddy image with a mounted
  `Caddyfile`).
- No deploy job over SSH: there is no server yet; the runbook deploys by hand.

| Problem | Cause | Solution |
|---|---|---|
| In the container every rerank missed the cache; the agent failed on its first search | The rerank prompt used `AppendLine`: CRLF on Windows, where it was measured and cached, LF on Linux | A constant CRLF; a unit test pins the bytes. I20's `eval` job on Linux would have failed the same way |
| The import job stopped with no error | SQLite on a Docker Desktop bind mount hangs on its locks | A one-shot `seed-ai-cache` service copies the cache into a volume |
| Npgsql logged `libgssapi_krb5.so.2` errors | The chiseled image has no Kerberos library | `GSS Encryption Mode=Disable` |

**Numbers:** `docsearch-api` 325 MB, `docsearch-web` 90.8 MB; API start 36 s on a new database (import of 930 chunks
from the cache, $0); stack smoke test 4 tests in 16.4 s; memory at rest: api 159 MiB, postgres 74 MiB. Spend $0.
Tests: 622 on `main` (455 unit, 167 integration).

**Follow-ups:** a deploy job when a server exists, then a weekly `lab eval live`; off-site dump copies; a lasting trace
store.

---

**Previous:** [M4 Beyond the basics](m4-beyond-the-basics.md) · **Next:** M6, [I22 Documentation](../plan/iterations/I22-documentation-showcase.md) (in progress) ·
**See also:** [Guide ch. 14 From lab to service](../guide/14-from-lab-to-service.md) · [ch. 15 Cost](../guide/15-cost.md) ·
[Spec 09 Service](../spec/09-service.md) · [Handbook](../handbook/README.md) · [Journal](README.md)
