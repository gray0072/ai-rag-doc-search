# I14 — Service skeleton: Aspire, PostgreSQL + pgvector, book ingestion, search API

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I14 · ← [I13](I13-final.md) · [I15](I15-answers-api.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I13 |
| **Parallel with** | — (blocks the other M5 iterations) |
| **Spec** | [02 Architecture §7](../../spec/02-architecture.md#7-later-the-service-m5) (to be replaced by the service design), new spec 09 (service), [05 Retrieval](../../spec/05-retrieval.md) |
| **Requirements** | new FR-S1..S5 (this iteration), NFR-1, NFR-5, NFR-7, NFR-8 |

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
- [ ] Prompt log, roadmap status, this plan.
- [ ] ADR-0008 *Service architecture*: projects, modular monolith with Minimal APIs, the lab stays, shared
  `DocSearch.Pipeline` (alternatives: the service calls the lab as a process; copy the pipeline code).
- [ ] Spec 09 *Service* (data model, ingestion, search API, configuration) and requirements FR-S1..S5 in spec 01;
  spec 02 §7 replaced by a link; spec 00 "Later" updated.
- [ ] Projects `DocSearch.AppHost`, `DocSearch.ServiceDefaults`, `DocSearch.Api`, `DocSearch.Infrastructure`,
  `DocSearch.Pipeline`, `tests/DocSearch.IntegrationTests`; packages in `Directory.Packages.props` with the FilmSearch
  versions (Aspire 13.6.5, EF Core 10.0.15, Npgsql EF 10.0.3, Pgvector.EntityFrameworkCore, Testcontainers.PostgreSql,
  OpenTelemetry 1.21.0); the reason for each in the Result.
- [ ] Move `PipelineConfig`, its loader and validation and the LLM retrieval stages from the lab to
  `DocSearch.Pipeline`, with no behavior change: all unit tests and a cached lab run give the same numbers.
- [ ] AppHost: container `docsearch-postgres` (`pgvector/pgvector:pg17`, pinned tag), volume `docsearch-postgres-data`,
  database `docsearch`, persistent lifetime; the API with `WaitFor` and a health check. The OpenRouter key comes from
  the API's user secrets.
- [ ] Infrastructure: `DocSearchDbContext`, first migration (extension `vector`, the tables above), migrations on
  startup in Development, design-time factory, `dotnet-ef` as a local tool.
- [ ] API: Problem Details, OpenAPI, `/health` and `/alive`, module pattern `AddXxxModule()` / `MapXxxEndpoints()`.

### Session 2: ingestion, search, parity
- [ ] Ingestion service: corpus → documents, chapters, paragraphs, chunks (`paragraph-pack` 256 + 1 overlap) and
  embeddings; idempotent by content hash; `POST /api/admin/import` (Development only) and import on startup.
- [ ] `PgVectorRetriever : IRetriever` (exact scan first), wrapped by the shared pipeline (reranker, k, depth); the
  vector query in one place.
- [ ] `POST /api/search` with the response above; timings per stage (embed, vector search, rerank).
- [ ] Parity: `lab eval retrieval --api <url>` sends the golden questions to the API and scores the hits like an
  in-memory run (the report names the API and its configuration). Run on dev: API versus in-memory, the same metrics
  (paired difference 0.00, or explained per query).
- [ ] HNSW: an index on `halfvec` (or the truncated vector), the same parity run, recall of its top 100 against the
  exact scan; ADR-0009 *Vector storage in pgvector* with the numbers.
- [ ] Integration tests (no network: the fake OpenAI provider of the unit tests, moved to a shared test helper):
  health, migrations, import twice (second changes nothing), search returns cited paragraphs, unknown book is a 400,
  the vector query uses the index (plan check, as FilmSearch).
- [ ] CI: integration tests with Testcontainers in `ci.yml`; Dependabot (NuGet, GitHub Actions) as in FilmSearch.

### GitHub and documentation (both sessions)
The target is the FilmSearch level ([its README](https://github.com/gray0072/ai-rag-film-search#readme),
[docs hub](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/README.md),
[website](https://gray0072.github.io/ai-rag-film-search/)); the full showcase is [I22](I22-documentation-showcase.md),
when there is a UI to show. Now:
- [ ] Repository info: description (research done, service in progress), topics (`rag`,
  `retrieval-augmented-generation`, `llm`, `embeddings`, `reranking`, `evaluation`, `long-context`, `ai-agents`,
  `multilingual`, `dotnet`, `microsoft-extensions-ai`, `dotnet-aspire`, `pgvector`, `postgresql`, `openrouter`,
  `lm-studio`, `pet-project`), wiki off (the docs live in the repository).
- [ ] README: badges (CI, .NET 10, PostgreSQL + pgvector, license), a short "what it found" table from the
  [research summary](../../research/summary.md), quick start of the service next to the lab, links to the summary,
  findings and roadmap.
- [ ] Every new page with a breadcrumb line at the top and "See also" links at the bottom (FilmSearch rule).
- [ ] AGENTS.md: commands of the service (AppHost, `dotnet ef`, integration tests need Docker), pitfalls found.

## Out of scope
- Answers, streaming and the agent (I15); UI (I16); upload of new documents, versions, the Worker (I17); users and
  access rights (I18); OpenTelemetry dashboards beyond the Aspire defaults, cost tracking (I19); Docker images and
  deployment (I21).
- Translated editions in the service: the research showed that ru/sv questions search the English originals (EXP-11).

## Acceptance criteria
- [ ] AppHost starts; the Aspire dashboard shows the API and PostgreSQL healthy; after the import the database holds
  3 documents, their paragraphs and 930 chunks with Gemini vectors; a second import changes nothing.
- [ ] `POST /api/search` answers a question in en, ru and sv with reranked chunks and paragraph ids.
- [ ] Parity report in `evals/reports/` (EXP-M5 or I14 label): API versus in-memory on dev, paired differences of
  recall@B2000 and MRR are 0.00 with the exact scan; HNSW measured, choice in ADR-0009.
- [ ] Integration tests run locally and in CI without network or LM Studio; build, format and all tests pass before
  the push and in CI.
- [ ] ADR-0008 and ADR-0009 written; spec 09 and requirements FR-S1..S5; README, AGENTS.md and the repository info
  updated.
- [ ] Cloud spend under $0.10 (embeddings come from the cache; the parity run reranks from the cache where the
  candidate lists are the same). About $1.09 of OpenRouter credit is left after I13.

## Open questions
- Exact scan or HNSW, `halfvec(3072)` or 768 dimensions: decided by the parity run (see Design).
- Admin import: an endpoint now, a Worker job in I17 (FilmSearch I16 pattern)?
- Does the service read the configuration file from `evals/configs/`, or a copy in `src/DocSearch.Api`? Proposal: a
  path in `appsettings.json`, default the repository file, copied into the image in I21.

## Result
_Filled in at the end of the iteration: what was done, deviations from the plan, decisions, numbers, follow-ups,
links to reports, sessions (S..)._
