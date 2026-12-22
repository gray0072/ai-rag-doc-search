# I14 — Service skeleton: Aspire, PostgreSQL + pgvector, book ingestion, search API

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I14 · ← [I13](I13-final.md) · [I15](I15-answers-api.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I13 |
| **Parallel with** | — (blocks the other M5 iterations) |
| **Spec** | [09 Service](../../spec/09-service.md), [02 Architecture §7](../../spec/02-architecture.md#7-the-service-m5), [05 Retrieval](../../spec/05-retrieval.md); [ADR-0008](../../adr/0008-service-architecture.md) |
| **Requirements** | [FR-S1..S5](../../spec/01-requirements.md#service), NFR-1, NFR-5, NFR-7, NFR-8 |

## Goal
`dotnet run --project src/DocSearch.AppHost` starts PostgreSQL with pgvector and an API. The API imports the three
English books into the database (documents → chapters → paragraphs → chunks → embeddings) and answers
`POST /api/search` with the retrieval of the recommended pipeline (dense Gemini search in pgvector, DeepSeek listwise
rerank of the top 20). **The proof that the port is right**: the lab's retrieval evaluation, sent through the API, gives
the same recall@B2000 and MRR on dev as the in-memory index.

Answers (RAG and the agent) come in [I15](I15-answers-api.md); this iteration builds the storage and the search they
stand on, so that a difference in answers later cannot come from a broken index.

## You will learn
- Moving a research pipeline into a service without changing its numbers: one pipeline definition shared by the lab and
  the API, and a parity test against the research baseline.
- pgvector in practice: vector types and their limits (`vector` ≤ 2000 dimensions for an HNSW index, `halfvec` ≤ 4000),
  exact scan versus HNSW, how to check the recall of an approximate index on your own data.
- Ingestion as a data pipeline: stable ids, content hashes (the base for incremental re-indexing in I17), idempotent
  imports.
- Aspire, EF Core migrations, Testcontainers integration tests and CI for a service (as FilmSearch I01).

## Design (proposal, decided in this iteration)

```mermaid
flowchart LR
    LAB[DocSearch.Lab<br/>experiments] --> PIPE[DocSearch.Pipeline<br/>config + LLM stages]
    API[DocSearch.Api<br/>Minimal APIs] --> PIPE
    API --> INF[DocSearch.Infrastructure<br/>EF Core, pgvector, ingestion]
    PIPE --> CORE[DocSearch.Core<br/>corpus, chunking, retrieval, answering]
    PIPE --> AI[DocSearch.AI<br/>providers, caches, prompts]
    INF --> CORE
    HOST[DocSearch.AppHost<br/>Aspire] --> API
    HOST --> PG[(PostgreSQL 17<br/>+ pgvector)]
    API --> PG
    API --> OR[OpenRouter / LM Studio]
```

- **Projects** (as FilmSearch, spec 02 to be updated): `DocSearch.AppHost`, `DocSearch.ServiceDefaults`,
  `DocSearch.Api`, `DocSearch.Infrastructure`; `DocSearch.Core` and `DocSearch.AI` unchanged in role;
  `tests/DocSearch.IntegrationTests` (Testcontainers PostgreSQL, `WebApplicationFactory`). The lab stays the
  experiment tool.
- **One pipeline definition.** Today `PipelineConfig`, its loader and the LLM stages (listwise reranker, book router,
  query transformer) live in the lab. They move to a new library `DocSearch.Pipeline`, which both the lab and the API
  use. The API runs a configuration file of the same format (default: the retrieval part of
  `evals/configs/recommended.json`), so "what the service does" is a file that the harness has measured.
- **Storage** (EF Core, snake_case, schema `docs`): `documents` (book, edition, title, language, version, content hash),
  `chapters`, `paragraphs` (the corpus ids `oz/en/c02/p001`, text, offsets), `chunks` (chunking configuration id, text,
  tokens, paragraph ids, offsets, content hash), `chunk_embeddings` (chunk, model, dimensions, vector, content hash).
  Several chunkings and models can live side by side, as in FilmSearch [ADR-0008](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0008-vector-storage-per-dimension.md).
- **Vectors.** Gemini embeddings have 3072 dimensions: more than an HNSW index on `vector` allows (2000). Options:
  `halfvec(3072)` (16-bit floats, HNSW up to 4000 dimensions), Matryoshka truncation to 768 (`vector(768)`; EXP-04 saw no
  loss on test, −0.01 [−0.03, +0.01]), or an exact scan (930 chunks: milliseconds). The iteration measures exact versus
  HNSW on dev through the parity run and records the choice in an ADR. AI note: HNSW is approximate; at a few thousand
  vectors it usually finds the same top 100 as an exact scan, but "usually" has to be measured, because a missed
  candidate never reaches the reranker.
- **Ingestion**: the existing corpus loader and chunker read `data/books`; an import is idempotent (content hashes; a
  second import changes nothing). Embeddings go through the lab's embedding cache (`.cache/ai-cache.db` in Development,
  configurable), so the corpus is not paid for again. Started by `POST /api/admin/import` and, in Development, on
  startup.
- **Search API**: `POST /api/search` `{ question, k?, books? }` → hits with chunk text, book, chapter, paragraph ids,
  offsets, scores, the reranker's order and per-stage timings; Problem Details on errors; OpenAPI document. No
  authentication yet (I18); the admin endpoint is open only in Development.

## Tasks

### Session 1: skeleton and storage
- [x] Prompt log, roadmap status, this plan.
- [x] ADR-0008 *Service architecture*: projects, modular monolith with Minimal APIs, the lab stays, shared
  `DocSearch.Pipeline` (alternatives: the service calls the lab as a process; copy the pipeline code).
- [x] Spec 09 *Service* (data model, ingestion, search API, configuration) and requirements FR-S1..S5 in spec 01;
  spec 02 §7 replaced by a link; spec 00 "Later" updated.
- [x] Projects `DocSearch.AppHost`, `DocSearch.ServiceDefaults`, `DocSearch.Api`, `DocSearch.Infrastructure`,
  `DocSearch.Pipeline` (done in step 2), `tests/DocSearch.IntegrationTests`; packages in `Directory.Packages.props` with the FilmSearch
  versions (Aspire 13.6.5, EF Core 10.0.15, Npgsql EF 10.0.3, Pgvector.EntityFrameworkCore, Testcontainers.PostgreSql,
  OpenTelemetry 1.21.0); the reason for each in the Result.
- [x] Move `PipelineConfig`, its loader and validation, the LLM retrieval stages, the query embedder
  (`IndexEmbedder`) and the factory that builds a `RetrievalPipeline` from a configuration from the lab to
  `DocSearch.Pipeline` (no dependency on `LabAiSession`), with no behavior change: all unit tests and a cached lab run give the same numbers.
- [x] AppHost: container `docsearch-postgres` (`pgvector/pgvector:0.8.7-pg17`, pinned tag), volume `docsearch-postgres-data`,
  database `docsearch`, persistent lifetime; the API with `WaitFor` and a health check. The OpenRouter key comes from
  the API's user secrets.
- [x] Infrastructure: `DocSearchDbContext`, first migration (extension `vector`, the tables above), migrations on
  startup in Development, design-time factory, `dotnet-ef` as a local tool.
- [x] API: Problem Details, OpenAPI, `/health` and `/alive`, module pattern `AddXxxModule()` / `MapXxxEndpoints()`.

### Session 2: ingestion, search, parity
- [x] Ingestion service: corpus → documents, chapters, paragraphs, chunks (`paragraph-pack` 256 + 1 overlap) and
  embeddings; idempotent by content hash; `POST /api/admin/import` (Development only) and import on startup.
- [x] `PgVectorRetriever : IRetriever` (exact scan first), wrapped by the shared pipeline (reranker, k, depth); the
  vector query in one place.
- [x] `POST /api/search` with the response above; timings per stage (embed, vector search, rerank).
- [x] Parity: `lab eval retrieval --api <url>` sends the golden questions to the API and scores the hits like an
  in-memory run (the report names the API and its configuration). Run on dev: API versus in-memory, the same metrics
  (paired difference 0.00, or explained per query).
- [x] HNSW: an index on `halfvec` (or the truncated vector), the same parity run, recall of its top 100 against the
  exact scan; ADR-0009 *Vector storage in pgvector* with the numbers.
- [x] Integration tests (no network: the fake OpenAI provider of the unit tests, moved to a shared test helper):
  health, migrations, import twice (second changes nothing), search returns cited paragraphs, unknown book is a 400,
  the vector query uses the index (plan check, as FilmSearch).
- [x] CI: integration tests with Testcontainers in `ci.yml`; Dependabot (NuGet, GitHub Actions) as in FilmSearch.

### GitHub and documentation (both sessions)
The target is the FilmSearch level ([its README](https://github.com/gray0072/ai-rag-film-search#readme),
[docs hub](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/README.md),
[website](https://gray0072.github.io/ai-rag-film-search/)); the full showcase is [I22](I22-documentation-showcase.md),
when there is a UI to show. Now:
- [x] Repository info: description (research done, service in progress), topics (`rag`,
  `retrieval-augmented-generation`, `llm`, `embeddings`, `reranking`, `evaluation`, `long-context`, `ai-agents`,
  `multilingual`, `dotnet`, `microsoft-extensions-ai`, `dotnet-aspire`, `pgvector`, `postgresql`, `openrouter`,
  `lm-studio`, `pet-project`), wiki off (the docs live in the repository).
- [x] README: badges (CI, .NET 10, PostgreSQL + pgvector, license), a short "what it found" table from the
  [research summary](../../research/summary.md), quick start of the service next to the lab, links to the summary,
  findings and roadmap.
- [x] Every new page with a breadcrumb line at the top and "See also" links at the bottom (FilmSearch rule).
- [x] AGENTS.md: commands of the service (AppHost, `dotnet ef`, integration tests need Docker), pitfalls found.

## Out of scope
- Answers, streaming and the agent (I15); UI (I16); upload of new documents, versions, the Worker (I17); users and
  access rights (I18); OpenTelemetry dashboards beyond the Aspire defaults, cost tracking (I19); Docker images and
  deployment (I21).
- Translated editions in the service: the research showed that ru/sv questions search the English originals (EXP-11).

## Acceptance criteria
- [x] AppHost starts; the Aspire dashboard shows the API and PostgreSQL healthy; after the import the database holds
  3 documents, their paragraphs and 930 chunks with Gemini vectors; a second import changes nothing.
- [x] `POST /api/search` answers a question in en, ru and sv with reranked chunks and paragraph ids.
- [x] Parity report in `evals/reports/` (EXP-M5 or I14 label): API versus in-memory on dev, paired differences of
  recall@B2000 and MRR are 0.00 with the exact scan; HNSW measured, choice in ADR-0009.
- [x] Integration tests run locally and in CI without network or LM Studio; build, format and all tests pass before
  the push and in CI.
- [x] ADR-0008 and ADR-0009 written; spec 09 and requirements FR-S1..S5; README, AGENTS.md and the repository info
  updated.
- [x] Cloud spend under $0.10 (embeddings come from the cache; the parity run reranks from the cache where the
  candidate lists are the same). About $1.09 of OpenRouter credit is left after I13.

## Open questions
- Exact scan or HNSW, `halfvec(3072)` or 768 dimensions: decided by the parity run (see Design). Decided
  ([ADR-0009](../../adr/0009-vector-storage-pgvector.md)): exact scan by default; an HNSW index on `halfvec(3072)` (the
  migration `I14_AddHnswIndex`) behind `Search:VectorIndex = Hnsw`; 768 dimensions not adopted.
- Admin import: an endpoint now, a Worker job in I17 (FilmSearch I16 pattern)? Decided for I14: `POST
  /api/admin/import` (Development and `Testing` only) and the import on startup in Development; one import at a time
  (409 `importRunning`). A Worker job is left to I17, which brings uploads and re-indexing.
- Does the service read the configuration file from `evals/configs/`, or a copy in `src/DocSearch.Api`? Decided
  ([spec 09 §5](../../spec/09-service.md#5-configuration)): a path in `appsettings.json` (`Pipeline:ConfigFile`),
  default the repository file, copied into the image in I21.

## Result
Done in session [S16](../../prompts/sessions/2026-12-21_S16_service-skeleton.md) (2026-12-21): nine step commits
(`8181fbc`..), one agent per step, then a review. The service runs the recommended retrieval from PostgreSQL + pgvector
with the lab's numbers: 183 of 183 dev queries identical.

### What was done
1. **Docs first**: [ADR-0008](../../adr/0008-service-architecture.md) (modular monolith next to the lab, one shared
   pipeline library), [spec 09](../../spec/09-service.md) (data model, ingestion, search API, configuration, parity),
   FR-S1..S5 in spec 01, spec 02 §7 replaced by a link.
2. **`DocSearch.Pipeline`**: the configuration, its loader, the LLM retrieval stages, the query embedder and a
   `PipelineFactory` moved out of the lab with no behavior change (a cached `lab eval retrieval` gave identical
   per-query outcomes before and after).
3. **Skeleton and storage**: AppHost (`docsearch-postgres`, `pgvector/pgvector:0.8.7-pg17`, persistent volume), API
   (Problem Details, OpenAPI, `/health`, `/alive`, modules), Infrastructure (`DocSearchDbContext`, schema `docs`,
   migration `I14_Initial`, migrations on startup in Development), integration tests with Testcontainers.
4. **Ingestion**: `BookImporter`, idempotent by content hashes; `POST /api/admin/import` and the startup import.
5. **Search**: `VectorQuery` (the only vector SQL), `PgVectorRetriever`, `SearchService` over the shared pipeline;
   `POST /api/search` with per-stage timings; a failed rerank falls back to the candidate order.
6. **Parity**: `lab eval retrieval --api <url>`; [parity report](../../../evals/reports/2026-12-21_EXP-M5_i14-parity.md).
7. **HNSW**: migration `I14_AddHnswIndex`, `Search:VectorIndex` `Exact` | `Hnsw`, measurement,
   [ADR-0009](../../adr/0009-vector-storage-pgvector.md), [HNSW report](../../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md).
8. **CI**: unit and integration tests as two steps in `ci.yml` (the runner's Docker runs Testcontainers); Dependabot.
9. **GitHub and docs**: repository description, topics and wiki off; README (badges, research results, quick start of
   the service); docs hub; AGENTS.md (service commands, pitfalls grouped into lab and service lists); this Result.

### Acceptance criteria, checked
- AppHost: container and API healthy (`/health`, `/alive` 200; `WithHttpHealthCheck` feeds the dashboard); after the
  startup import psql showed 3 documents, 51 chapters, 2,845 paragraphs, 930 chunks with 930 Gemini vectors of 3072
  dimensions; `POST /api/admin/import` then reported all three `unchanged` (step 4; the integration test
  `IngestionTests` checks the same with fake vectors).
- `POST /api/search` answered en, ru and sv versions of one question with ten reranked hits and paragraph ids (step 5).
- Parity report: paired differences 0.00 [0.00, 0.00] for every metric with the exact scan; HNSW measured and decided in
  ADR-0009.
- Integration tests: 38, no network or LM Studio (every AI call faked, `:memory:` cache); local runs with the CI
  commands green (step 8). CI on GitHub is green after the push (run 50911780860, 1 min 54 s).
- ADR-0008, ADR-0009, spec 09, FR-S1..S5, README, AGENTS.md and the repository info: done.
- Cloud spend about **$0.001** (limit $0.10), see below.

### Deviations from the plan
- `lab eval retrieval --api` still builds the in-memory index (from the cache, ~2 s): it needs the chunks to score the
  service's hits, and the in-memory run is the reference of the paired comparison (spec 09 §6).
- The vector column is an untyped `vector`, not `vector(3072)` or `halfvec(3072)`: several models side by side, and
  the exact scan has no dimension limit; the HNSW index is a partial expression index on `halfvec(3072)`.
- Offsets are `start_offset` / `end_offset` (`end` is reserved in SQL); `chunks.text` is the chunk's text, not the
  embedded text (an enrichment prefix is covered by the embedding hash).
- The service keeps the candidate order when a rerank call fails (`FallbackReranker`, a `problems` entry); the lab still
  throws. The admin endpoint is open in `Testing` too (integration tests).
- No CI-only `dotnet ef migrations has-pending-model-changes` step: the migrations integration test asserts
  `HasPendingModelChanges()` is false, so `dotnet test` catches a missing migration locally too.
- Matryoshka 768 was not measured again: EXP-04 did, and it is another configuration that cannot pass the parity check
  against `recommended`.

### Decisions
- [ADR-0008](../../adr/0008-service-architecture.md): a modular monolith with Minimal APIs next to the lab; one
  pipeline library shared by both, so "what the service does" is a configuration file the harness measured. The API
  refuses in-memory retrieval modes (`bm25`, `hybrid`, `random`, `oracle`) and profiles missing from its `AI` section,
  which must equal the lab's (`ServiceSettingsTests`) so the cache keys match.
- [ADR-0009](../../adr/0009-vector-storage-pgvector.md): exact scan by default; the HNSW index on `halfvec(3072)` and
  `Search:VectorIndex = Hnsw` stay for a larger corpus (revisit at ~10k chunks of one identity or search p95 > 100 ms).
- Open questions answered above: the configuration path in `appsettings.json` (`Pipeline:ConfigFile`, default the
  repository file); the admin import as an endpoint now, a Worker job in I17.
- `k` of `POST /api/search` goes up to `retrieval.depth`; the pipeline always runs over the full depth, so the reranker
  sees the measured top 20 whatever `k` is.

### Numbers
- Corpus in the database: 3 documents, 51 chapters, 2,845 paragraphs (oz 1,109, alice 799, jungle-book 937), 930
  chunks `paragraph-pack-256-o1`, 930 vectors `google/gemini-embedding-001` of 3072 dimensions. Startup import of a
  fresh database 5.2 s (930 cache hits, $0); a second import 0.8 s, nothing written.
- Parity on dev (183 queries): in memory and through the API both recall@B2000 0.9429 [0.89, 0.98], MRR 0.9135
  [0.85, 0.96]; 183 of 183 queries with the same top 10 and the same metrics.
- HNSW (dev, `k` 100, against the exact scan): planner's own choice does not use the index at 930 rows (top-100
  overlap 0.9998); forced index: overlap 0.9981 mean, 0.97 min, every top 20 equal, final top 10 equal on all 183;
  parity through the forced index again 183 of 183. Search stage median / p95: exact 19 / 26 ms, forced HNSW 36 / 75
  ms (index size 7.4 MB, built in 1.3 s).
- Latency (warm cache): search stage 21 / 25 ms in the service vs 7.7 / 8.3 ms in memory; uncached question 2.1–3.6 s
  (embedding and rerank ~1–1.6 s each), cached repeat ~60 ms.
- Tests: 397 → 447 (409 unit, 38 integration), all green; build and format clean.

### New packages (all at the FilmSearch versions, `Directory.Packages.props`)
- `Aspire.Hosting.PostgreSQL` 13.6.5: the PostgreSQL resource of the AppHost.
- `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5: DbContext registration with retries, a health check and
  telemetry.
- `Microsoft.AspNetCore.OpenApi` 10.0.15: the OpenAPI document.
- `Microsoft.Extensions.Http.Resilience`, `Microsoft.Extensions.ServiceDiscovery` 10.11.0: ServiceDefaults (HTTP
  resilience, service discovery).
- `Microsoft.EntityFrameworkCore`, `.Relational`, `.Design` 10.0.15: storage with one pinned version; Design for
  migrations. `dotnet-ef` 10.0.15 as a local tool.
- `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3: the PostgreSQL provider. `EFCore.NamingConventions` 10.0.1:
  snake_case. `Pgvector.EntityFrameworkCore` 0.3.0: the `vector` type and its Npgsql mapping.
- OpenTelemetry 1.21.0 (OTLP exporter, hosting, ASP.NET Core, HTTP and runtime instrumentation): traces, metrics and
  logs in the Aspire dashboard.
- `Testcontainers.PostgreSql` 4.17.0: a throwaway database for integration tests. `Microsoft.AspNetCore.Mvc.Testing`
  10.0.15: the API in process.

### Follow-ups
- `AiUsageLedger` keeps every entry in memory: a long-running service needs a bounded ledger or per-request usage
  (I19).
- Re-measure the `Hnsw` mode on a larger corpus (I17; ADR-0009's revisit rule). Since the review it forces the index
  itself (see Review below).
- Dependabot does not see the Aspire AppHost SDK version (`DocSearch.AppHost.csproj`) or the pgvector image tag (C#
  strings in `AppHost.cs` and `PostgresFixture.cs`): update them by hand, the tag in both places.
- The admin import becomes a Worker job with uploads and incremental re-indexing (I17); authentication of the admin
  endpoint (I18).
- A fresh clone has no `.cache/ai-cache.db`: its first import pays for the Gemini embeddings of the corpus (about
  $0.03).

### Cost
Cloud spend of the iteration about **$0.001**: step 5 ~$0.0008 (4 uncached rerank calls and 4 query embeddings of the
manual en/ru/sv searches); every other step $0 (the import, the parity and HNSW runs read every embedding and rerank
answer from the cache: DeepSeek chat 22,988 and Gemini embedding 14,548 cache entries before and after).

### Review
A review of the whole change (`6a8d9a3..` the step 9 commit) against AGENTS.md, spec 09 and the ADRs, then fixes:
- **Fixed (medium): `Search:VectorIndex = Hnsw` did not use the index in a normal deployment.** The planner picked a
  scan and a sort of the halfvec expression at 930 vectors (the slowest form, 67 ms); the index was used only when the
  connection string forced the planner (as in the measurement) or in the test's own `SET LOCAL`. `VectorQuery.SetHnswAsync`
  now also sets `enable_seqscan`, `enable_sort` and `jit` off for the `Hnsw` transaction only (`set_config(..., true)`),
  which is the measured "index forced" setup. The integration test (renamed `The_hnsw_vector_query_uses_the_index`)
  EXPLAINs the query after the same call `RunAsync` makes and asserts the Index Scan and no Seq Scan. Checked on the
  AppHost database too: Index Scan using `ix_chunk_embeddings_hnsw_3072`, 27 ms with `EXPLAIN ANALYZE`. The default
  `Exact` path is unchanged. Spec 09 §4 and §6, ADR-0009 (decision, consequences, plus the `hnsw.max_scan_tuples` limit
  of filtered scans), AGENTS.md and the `SearchOptions` docs updated.
- Fixed (docs): spec 09 §2 and `Records.cs` said Npgsql generates the Guid v7 keys; the import sets them with
  `Guid.CreateVersion7` from the `TimeProvider`.
- Checked, no change needed: ingestion (per-document transactions inside the execution strategy, replacement by cascade
  delete, stale vectors deleted before the insert, 409 by the semaphore, a failed startup import logged and kept in
  `IndexStatus`); the exact vector SQL (all values parameterized, the dimension inlined only as an integer; tie-break
  as `DenseIndex`; book and language filters); search validation and Problem Details codes; the rerank fallback; the
  lazy pipeline build (double-checked lock, retried after a failure); cancellation tokens; `TimeProvider` everywhere;
  the container disposes `AiProviders`, `SqliteAiCache`, `SearchService` and `BookImporter`; no secret in files or
  logs. The lab move: Core has no new references; Lab → Pipeline → Core, AI. AGENTS.md lost nothing (only additions).
  Tests: no network, separate databases for writing tests, the class fixture's failure switches used only by tests of
  one class (run sequentially).
- Left: the in-memory `AiUsageLedger` grows with every search (already a follow-up, I19). `IndexIdentity` does not
  include `index.prefixes`, so two configurations that differ only in prefixes would share rows (the import re-embeds
  by content hash, the search does not check); no such configuration exists, I17 can add it with document versions.
  The Testcontainers Ryuk helper container has no project name (Testcontainers' own; FilmSearch the same).
- Checks after the fixes: build (warnings are errors) and format clean; 447 tests green (409 unit, 38 integration).
  Parity rerun through the AppHost (exact scan, dev, report in a scratch folder): 183 of 183 identical, recall@B2000
  0.9429 and MRR 0.9135 in both runs. Money spent: $0 (DeepSeek chat 22,988 and Gemini embedding 14,548 cache entries
  before and after).

### Step notes (S16)
- Step 1 (S16, docs): [ADR-0008](../../adr/0008-service-architecture.md) service architecture,
  [spec 09](../../spec/09-service.md) service design, FR-S1..S5 in spec 01, spec 02 §7 and layout, spec 00 "Next",
  spec 05 §2, docs hub. Decisions made in the spec: `k` of `POST /api/search` goes up to `retrieval.depth` (the parity
  run needs the full list for MRR); the service refuses configurations with in-memory modes (`bm25`, `hybrid`,
  `random`, `oracle`); `IndexEmbedder` and the `RetrievalPipeline` factory of `IndexBuilder` move to
  `DocSearch.Pipeline` too; the API's `AI` section holds only the profiles it uses, equal to the lab's (cache keys).
- Step 2 (S16, refactoring): new library `src/DocSearch.Pipeline` (namespace `DocSearch.Pipeline`; Lab → Pipeline →
  Core, AI). Moved with no behavior change: `PipelineConfig`, `PipelineConfigLoader` (base files, `--set`,
  validation), `LlmRetrievalStages` (query transformer, book router, cross-encoder and listwise rerankers),
  `IndexEmbedder`, `ChunkContextWriter`; new `PipelineFactory` with the code taken out of the lab's `IndexBuilder`
  (`CreateChunkerAsync` / `CreateChunker`, `EnrichAsync`, `Enrichment`, and `WrapCandidates`, which builds the
  `RetrievalPipeline` of a configuration around any candidate retriever). `IndexBuilder` keeps the in-memory build
  (chunks, embeddings, dense / BM25 / hybrid / random / oracle candidates, stats). The dependency on `LabAiSession` is
  replaced by `IPipelineAi` (`AiProviders` + `PromptLibrary`; `LabAiSession` implements it, a host without the lab
  creates `new PipelineAi(providers, prompts)`). `StructuredChat` moved from the lab to `DocSearch.AI.Chat` (the LLM
  stages need it; `TryParse` became public for the lab's agent). Core: `RetrievalResult.Candidates` (init property)
  keeps the list before the reranker, set by `RetrievalPipeline`, for the API's `candidateRank` and `similarity`
  (spec 09 §4). Tests: `PipelineConfigLoaderTests` moved to `tests/DocSearch.UnitTests/Pipeline`, new
  `PipelineFactoryTests` (factory over a plain `PipelineAi`) and a candidates test; 397 → 399 tests, all green.
  Proof: `lab eval retrieval -c evals/configs/recommended.json -s dev` before and after the move, all from the cache
  (0 provider requests, $0): recall@B2000 0.94 [0.89, 0.98] (0.9429) and MRR 0.91 [0.85, 0.96] (0.9135) in both; the
  183 per-query outcomes (hits, metrics, books, problems) are identical.
- Step 3 (S16, skeleton and storage): projects `DocSearch.AppHost`, `DocSearch.ServiceDefaults`, `DocSearch.Api`,
  `DocSearch.Infrastructure`, `tests/DocSearch.IntegrationTests` in the solution. **AppHost**: `docsearch-postgres`
  (`pgvector/pgvector:0.8.7-pg17`: pinned to the pgvector release, same digest as FilmSearch's `pg17` today; the owner's
  Docker rule asks for pinned tags), volume `docsearch-postgres-data`, database `docsearch`, persistent lifetime; the
  API with `WaitFor` and `WithHttpHealthCheck("/health")`; ports 15190/17190 (dashboard), API 5190/7190. **API**
  (`UserSecretsId` `docsearch-api-8d2f4b61` for the OpenRouter key): Problem Details, OpenAPI (`/openapi/v1.json` in
  Development and `Testing`), `/health` and `/alive`, empty `Ingestion` and `Search` modules
  (`AddXxxModule` / `MapXxxEndpoints`), migrations on startup when `Database:MigrateOnStartup` (Development). Its `AI`
  section holds the `openrouter` provider, `deepseek-flash`, `gemini-embedding` and their prices, copied from the lab;
  the new unit test `ServiceSettingsTests` fails if they drift. **Infrastructure**: `DocSearchDbContext` (schema `docs`,
  snake_case, history table `docs.__ef_migrations_history`), records `DocumentRecord` … `ChunkEmbeddingRecord`, migration
  `I14_Initial` (extension `vector` 0.8.7, five tables, unique keys and cascades of spec 09 §2), `DatabaseSetup`
  (`AddDatabase` with Aspire's `EnrichNpgsqlDbContext`: retries, DbContext health check, telemetry; migration under an
  advisory lock), `DesignTimeDbContextFactory`, `dotnet-ef` 10.0.15 as a local tool; `Hosting/AiSetup.cs`
  (`AddPipelineAi`: `AiOptions` validated on start, `SqliteAiCache` at `AI:CachePath` resolved against the repository
  root, `AiUsageLedger`, `AiProviders`, `PromptLibrary`, `IPipelineAi` = `PipelineAi`, optional `AiTransport` for tests)
  and `Hosting/PipelineSetup.cs` (`Pipeline:ConfigFile`, `Corpus:BooksPath`, `ServicePipeline` loaded and checked on
  start: modes other than `dense` and profiles missing from the API's `AI` section are refused). `RepositoryPaths` moved
  from the lab to `DocSearch.Pipeline` (error message generalized, new `Resolve`); the missing-key message names both
  hosts. Spec changes (spec 09 updated): offsets are `start_offset` / `end_offset` (`end` is reserved in SQL);
  `paragraphs.kind` is `Prose` / `Verse`; the vector column is an untyped `vector` (several models side by side, exact
  scan, no 2000-dimension limit without an index); `Database:MigrateOnStartup` and `AI:CachePath` `:memory:` added to
  §5. `dotnet ef` runs with Infrastructure as its own startup project (design-time factory), not with
  `--startup-project src/DocSearch.Api`, which would need the Design package in the API. **Tests**: integration tests
  (Testcontainers, one container per assembly, `DocSearchApiFactory` in environment `Testing` with an in-memory AI cache
  and an AI transport that refuses every call): health, alive, migrations (tables, extension, column type), a
  3072-dimension vector stored and compared, OpenAPI document, Problem Details for an unknown route, the default
  configuration, startup refusal of `bm25` / `hybrid` / `random` / `oracle`, of an unknown profile and of a missing
  file; 13 tests. The fake OpenAI provider stays in the unit tests until step 4 needs it. 399 → 418 tests, all green;
  build and format clean. AppHost run: container and API healthy (`/health`, `/alive` 200 on http and https), the
  migration applied in `docsearch` (6 tables in `docs`, `vector` 0.8.7); the AppHost was stopped, the persistent
  container stays. New packages (all FilmSearch versions): `Aspire.Hosting.PostgreSQL` 13.6.5 (the PostgreSQL resource
  of the AppHost), `Aspire.Npgsql.EntityFrameworkCore.PostgreSQL` 13.6.5 (DbContext with retries, health check,
  telemetry), `Microsoft.AspNetCore.OpenApi` 10.0.15 (OpenAPI document), `Microsoft.Extensions.Http.Resilience` and
  `Microsoft.Extensions.ServiceDiscovery` 10.11.0 (ServiceDefaults: HTTP resilience and service discovery),
  `Microsoft.EntityFrameworkCore`, `.Relational`, `.Design` 10.0.15 (storage, one pinned version; Design for
  migrations), `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 (PostgreSQL provider), `EFCore.NamingConventions` 10.0.1
  (snake_case), `Pgvector.EntityFrameworkCore` 0.3.0 (the `vector` type and its Npgsql mapping), OpenTelemetry 1.21.0
  (exporter, hosting, ASP.NET Core, HTTP and runtime instrumentation: traces, metrics and logs in the Aspire dashboard),
  `Testcontainers.PostgreSql` 4.17.0 (throwaway database for integration tests), `Microsoft.AspNetCore.Mvc.Testing`
  10.0.15 (the API in process). Follow-up: `AiUsageLedger` keeps every entry in memory; a long-running service needs a
  bounded ledger or per-request usage (I19).
- Step 4 (S16, ingestion): `src/DocSearch.Infrastructure/Ingestion`: `BookImporter` (load the configuration's editions,
  chunk and enrich with `PipelineFactory`, plan per document from the database, embed what has no current vector in
  one `IndexEmbedder.EmbedDocumentsAsync` call over `Chunk.IndexText`, then one transaction per document inside the
  execution strategy; a semaphore allows one import at a time), `IndexIdentity` (chunking name + model + dimensions of
  the configuration, the values the search filters by; no provider call), `IndexStatus` (state of the last import,
  `IsReadyAsync` = chunks of the identity all with vectors; step 5's 503 `indexNotReady`), `ImportReport`,
  `IngestionSetup` (`AddIngestion`, `ImportOnStartupAsync`: a failure is logged, the API starts). API: `POST
  /api/admin/import` in Development and `Testing` (report; 409 `importRunning` while one runs; runs with the
  application's stopping token), `Ingestion:ImportOnStartup` true in `appsettings.Development.json`, after the
  migrations; EF Core command logs set to Warning (one import logged ~9,500 SQL lines). Content hashes: document =
  SHA-256 of title, sorted metadata and normalized text; chunk = SHA-256 of `Chunk.Text`; embedding = SHA-256 of the
  embedded text (document prefix included). Spec 09 corrected: `chunks.text` is the chunk's text, not the embedded text
  (an enrichment prefix is only in the embedded text, covered by the embedding hash); §3 rewritten with the plan,
  the transactions, the report fields, the index identity and status; the admin endpoint is open in `Testing` too.
  `FakeOpenAIProvider` moved to the new helper project `tests/DocSearch.Testing` (public, namespace
  `DocSearch.Testing`, a global using in both test projects; in the solution). `DocSearchApiFactory` sets a dummy
  OpenRouter key and takes an environment. Integration tests (`IngestionTests`, own database each, the real
  `data/books`: a full import takes a few seconds, so no fixture corpus): import builds 3 documents, 51 chapters,
  2845 paragraphs, 930 chunks and 930 vectors of 3072 dimensions, and a second import writes nothing (counts, ids,
  timestamps, no embedding call); an edited copy of `oz/en` replaces that document only (unchanged chunk texts come
  from the cache); a second import while one runs gets 409; the endpoint is 404 in Production; the startup import fills
  the index; a failed startup import leaves `/health` 200 and the index not ready. 418 → 424 tests, all green; build
  and format clean. Real run (AppHost, persistent `docsearch-postgres`, the OpenRouter key copied from the lab's user
  secrets into the API's without printing it): startup import 5.2 s, `embed gemini-embedding: 930 texts, cache hits
  930, misses 0`, 0 provider requests, $0 (the cache still holds 14,544 Gemini entries before and after); psql: 3
  documents (oz/en 1109, alice/en 799, jungle-book/en 937 paragraphs), 51 chapters, 930 chunks `paragraph-pack-256-o1`
  with 930 vectors `google/gemini-embedding-001` of 3072 dimensions. `POST /api/admin/import` then: 0.8 s, all three
  `unchanged`, `changed: false`, no embedding call; counts and timestamps unchanged. Money spent in this step: $0.
- Step 5 (S16, search): `src/DocSearch.Infrastructure/Search`: `VectorQuery` (the only vector SQL: exact scan with
  `<=>` over `chunk_embeddings` of the index identity (chunking, model, dimensions) joined to `chunks` and `documents`,
  `d.edition = ANY(@editions)`, optional book and edition-language filters, `ORDER BY distance,
  array_position(@editions, d.edition), c.ordinal LIMIT @depth`: the ties of `DenseIndex`), `PgVectorRetriever`
  (stages `embed` and `search`; `IndexEmbedder` as the query encoder, so the cache keys are the lab's; similarity
  `1 − distance`; Core `Chunk`s rebuilt from the rows; an encoder failure becomes `EmbeddingUnavailableException`),
  `SearchService` (singleton; builds the pipeline at the first search: editions from the books folder once,
  `PipelineFactory.WrapCandidates(config, pgvector, editions, null, ai, timeProvider, rerankFallback: true)`; runs
  over `retrieval.depth` and keeps `k`; detects the language). Pipeline: new `FallbackReranker` and the
  `rerankFallback` parameter of `WrapCandidates` (the service only): a rerank call that fails at the provider keeps the
  candidate order with the problem `rerank: unavailable (...)`; before, such a failure threw (the lab keeps that).
  API: `POST /api/search` (`SearchModule`, contracts in `SearchContracts.cs`): the response of spec 09 §4, OpenAPI
  metadata; 400 Validation Problem Details with `code` `questionRequired` / `questionTooLong` / `kOutOfRange` /
  `unknownBook`; 503 `indexNotReady` (checked before any model call) and `embeddingUnavailable`. Spec 09 §4 updated
  (the SQL, k over the full depth, codes, `reranked` and `score`, ms with one decimal, the fallback, the router
  replacing the request's books, the lazy build). Integration tests `SearchTests` (one imported database per class,
  fake Gemini vectors, the fake listwise reranker reverses the top 20): hits with paragraph ids, offsets, chapter titles
  and the reranker's order; the candidate list equals the in-memory `DenseIndex` over the same chunks and vectors
  (order, cosine within 1e-5); `k`; books filter; six 400 cases and a too long question; 503 not ready; 503 embedding
  failure; rerank failure → problem and candidate order; the `EXPLAIN` of the vector query (Limit → Sort on
  `e.vector <=> ...` → Seq Scan on `chunk_embeddings`). 424 → 439 tests, all green; build and format clean. Real run
  (AppHost, the persistent database, startup import unchanged): "What did Dorothy wear on her feet to go home?" en →
  top hit `oz/en/c24#008` (Glinda's farewell, the heels clicked; candidate 1), then `c24#007` ("The Silver Shoes ... have
  wonderful powers", candidate 6); ru "Что Дороти надела на ноги, чтобы вернуться домой?" → `oz/en/c24#007` (candidate
  5), then `c24#008`; sv "Vad hade Dorothy på fötterna för att komma hem?" → `oz/en/c24#007` (candidate 5), then
  `c24#008`; all ten hits reranked, no problems. Uncached: embed 1.0–1.6 s, search 24 ms (240 ms on the first query of
  the process), rerank 1.0–1.6 s, total 2.1–3.6 s; cached repeat: 60 ms in all. `lab search` with the same English
  question and `-k 100` read the API's rerank answer from the cache (the same top 20 in the same order) and printed
  the same hits. Money spent in this step: ~$0.0008 (4 rerank calls ~$0.0002 each, 4 query embeddings). For step 6:
  ask with `k` = 100 (`retrieval.depth`); score `hits[].chunkId` (the corpus chunk id, equal to the in-memory `Chunk.Id`)
  in `rank` order; the language is detected from the text (it only matters with `retrieval.editionLanguages`).
- Step 6 (S16, parity): `lab eval retrieval --api <url>` (`src/DocSearch.Lab/Eval/ApiRetriever.cs`): each `-c`
  configuration runs in memory (`<name>`, the baseline) and through the service (`<name>@api`) in one report, so the
  report's paired comparison is the parity check. Deviation from the plan wording ("instead of building the in-memory
  index"): the lab still builds the in-memory index (from the cache, ~2 s), because it needs the chunks to score the
  service's hits and the in-memory run is the reference; spec 09 §6 now describes this. `ApiRetriever : IRetriever`
  posts `{ question, k: retrieval.depth }` (books only when the query has a filter: the evaluator sets none, as in
  memory; the service detects the language from the text), maps `hits[].chunkId` to the lab's `Chunk` (refused when
  unknown or when edition / offsets differ), keeps the service's stage timings plus `http` (round trip − `totalMs`).
  Refused with exit code 2: a service whose `configuration` differs in name, chunking (chunker name + enrichment label)
  or embedding profile (a `--set` override changes the name), `--cold`, a URL that is not http(s); an HTTP error of the
  service is exit code 3. Report: `API` header line, `api` field of the run in the JSON (URL, reported configuration),
  section *API parity* (queries with the same top 10 and the same value of every metric; a table of the ones that
  differ: first different rank, MRR, recall@B2000, recall@10, problems). `LabCli.Create(..., apiTransport)` takes a
  fake HTTP handler. Tests: `ApiParityTests` (4: scoring and report through a fake `POST /api/search` that returns the
  lab's chunks, request `k` = 100 and no books; refusal of another configuration; unknown chunk id and shifted offsets;
  503 → exit 3, `--cold` and a bad URL → exit 2); 439 → 443 tests. Run (AppHost, the persistent database):
  `lab eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190 -e EXP-M5 --label
  i14-parity` → [report](../../../evals/reports/2026-12-21_EXP-M5_i14-parity.md): `recommended` and `recommended@api`
  both recall@B2000 0.9429 [0.89, 0.98] and MRR 0.9135 [0.85, 0.96]; paired differences 0.00 [0.00, 0.00] for every
  metric; 183 of 183 queries identical (same top 10, same metrics), so nothing to explain per query. Latency (warm
  cache): service `search` 21 / 25 ms (median / p95) vs in-memory 7.7 / 8.3 ms, `http` 3.8 / 5.7 ms, query total 27 /
  33 ms vs 11 / 12 ms. Cost: $0 (cache entry counts unchanged: DeepSeek chat 22,988, Gemini embedding 14,548; every
  query embedding and rerank answer of both runs was a cache hit). Not a row in `docs/research/findings.md`: an
  engineering check of the port, not a research conclusion (the report's conclusion says so). For step 7: start the
  AppHost, run the same command with another `--label` (e.g. `i14-hnsw`); the *API parity* section names any query
  that the HNSW top 100 changes; an uncached rerank costs ~$0.0002 per differing top 20.
- Step 7 (S16, HNSW): [ADR-0009](../../adr/0009-vector-storage-pgvector.md) *Vector storage in pgvector*. Migration
  `I14_AddHnswIndex` (raw SQL, not in the model snapshot): `ix_chunk_embeddings_hnsw_3072` on
  `(vector::halfvec(3072)) halfvec_cosine_ops WHERE dimensions = 3072`, `m` 16, `ef_construction` 64 (7.4 MB, 1.3 s for
  930 vectors). New `Search` options (`SearchOptions`, validated at startup): `VectorIndex` `Exact` (default) | `Hnsw`,
  `HnswEfSearch` 200 (1–1000; `Hnsw` refused above 4000 dimensions); `appsettings.json` lists them. `VectorQuery` stays
  the only vector SQL: the `Hnsw` form is an inner query ordered by the halfvec distance (index expression and predicate
  inlined) with `LIMIT depth`, and an outer query ordered by the exact distance of the full vectors with the exact
  scan's ties; it runs in a transaction with `SET LOCAL hnsw.ef_search = max(HnswEfSearch, depth)` and
  `hnsw.iterative_scan = relaxed_order`. Measured on dev (183 queries, `k` 100, query vectors and rerank answers from
  the cache) against the same service in `Exact` mode: at 930 vectors the planner does not use the index (a scan on the
  halfvec expression: top-100 overlap 0.9998, search 67 ms); forced (connection string `Options=-c enable_seqscan=off -c
  enable_sort=off -c jit=off`, API started directly, not via the AppHost): top-100 overlap 0.9981 mean, 0.97 min, 29
  queries lose 1–3 candidates at exact ranks 31–100, every top 20 equal, final top 10 equal on all 183; ef_search 1000:
  0.9995; 200 candidates re-sorted exactly: 0.9986 for +10 ms (not kept). Search stage median / p95: exact 19 / 26 ms,
  HNSW forced 36 / 75 ms (the index scan is 2–3 ms; reading 100 TOASTed 12 KB vectors and the joins are the rest).
  Parity through the forced index: `lab eval retrieval -c evals/configs/recommended.json -s dev --api
  http://127.0.0.1:5190 -e EXP-M5 --label i14-hnsw` → [report](../../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md)
  (with the recall section): 183 of 183 identical, recall@B2000 0.9429, MRR 0.9135, paired differences 0.00. Matryoshka
  768 skipped: EXP-04 measured it, and it is another configuration (new embeddings, new index identity), so it cannot
  pass the parity check against `recommended`. **Decision: exact scan stays the default; the index and the `Hnsw` mode
  stay for a larger corpus** (revisit at ~10k chunks of one identity or search p95 > 100 ms). Tests: migration test
  checks the index definition; new `The_hnsw_vector_query_can_use_the_index` (EXPLAIN with `enable_seqscan` and
  `enable_sort` off: Index Scan using the index, Order By on the halfvec expression; books filter `oz` so the iterative
  scan must go past the 200 candidates of ef_search; exact distances), `Search_in_hnsw_mode_returns_reranked_hits` (API with
  `Search:VectorIndex = Hnsw`), `Startup_refuses_an_ef_search_out_of_range` (0, 1001); the exact-scan plan test also
  checks that the exact query never uses the index. 443 → 447 tests, all green; build and format clean. Spec 09 §2,
  §4, §5, §6, spec 05 §2, ADR-0008, AGENTS.md (pitfall) updated. Money spent in this step: $0 (DeepSeek chat 22,988 and
  Gemini embedding 14,548 cache entries before and after).
- Step 8 (S16, CI): `ci.yml` job renamed *.NET build, format, unit and integration tests*, timeout 15 → 20 min (as
  FilmSearch); the single test step is split into *Unit tests* and *Integration tests* (`dotnet test --no-build
  --configuration Release --project ...`), so a red run shows which suite failed; the integration tests start
  `pgvector/pgvector:0.8.7-pg17` with the runner's Docker. Checked that no test needs `.cache/ai-cache.db` (unit tests
  open temp caches, integration tests `:memory:` with every AI call faked). Instead of a CI-only `dotnet ef migrations
  has-pending-model-changes` step (FilmSearch has none), the migrations integration test asserts
  `HasPendingModelChanges()` is false, so `dotnet test` catches a missing migration locally too (the `dotnet ef`
  command also reports no changes). New `.github/dependabot.yml` as FilmSearch: weekly NuGet (central
  `Directory.Packages.props` and the `dotnet-ef` tool; groups aspire, opentelemetry, efcore with Pgvector and dotnet-ef,
  ai, testing; no majors of `Microsoft.*`, `Npgsql.*`, `EFCore.*`, `dotnet-ef`) and GitHub Actions; not covered: the
  AppHost SDK version and the pgvector image tag (C# strings, updated by hand; noted in the file and AGENTS.md). Local
  run with the CI commands (Release): build and format clean, 409 unit tests (35 s) and 38 integration tests (1 min 15 s)
  green; both YAML files parse. NuGet caching skipped as in FilmSearch (no lock files). Money spent: $0.

---

**Previous:** [I13](I13-final.md) · **Next:** [I15](I15-answers-api.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 09: service](../../spec/09-service.md) · [ADR-0008](../../adr/0008-service-architecture.md) · [ADR-0009](../../adr/0009-vector-storage-pgvector.md) · [Guide: from the lab to a service](../../guide/14-from-lab-to-service.md) · [Roadmap](../roadmap.md)
