# ADR-0008 — Service architecture: a modular monolith next to the lab, one shared pipeline library

> [Docs](../README.md) › [ADRs](README.md) › ADR-0008

- **Status:** Accepted
- **Date:** 2026-12-21
- **Iteration:** I14

## Context
The research is done (I13): the recommended pipeline is a configuration file the harness has measured
(`evals/configs/recommended.json`, [ADR-0007](0007-recommended-pipeline.md)). Milestone M5 puts it behind an HTTP API
with PostgreSQL + pgvector, a chat UI, document upload, users and observability, built like FilmSearch
([ADR-0002](0002-research-lab-first.md) planned this from the start).

Forces:
- **The numbers must not change.** A service that retrieves differently from the lab would make every research result
  useless for it. I14 proves the port with a parity run: the lab's retrieval evaluation through the API must give the
  same recall@B2000 and MRR on dev as the in-memory index.
- **The lab stays.** New experiments (a new embedding, a new reranker) still run in the lab, in memory and from the
  cache, in minutes. A pipeline change found there should reach the service as a new configuration file, not as new
  code.
- **Where the code is today.** `DocSearch.Core` (corpus, chunking, retrieval pipeline, answering contracts) and
  `DocSearch.AI` (providers, caches, prompts) are libraries. But `PipelineConfig`, its loader and validation
  (`src/DocSearch.Lab/Pipeline/PipelineConfig.cs`, `PipelineConfigLoader.cs`), the LLM retrieval stages (query
  transformer, book router, listwise and cross-encoder rerankers, `LlmRetrievalStages.cs`), the query embedder
  (`IndexEmbedder.cs`) and the code that assembles a `RetrievalPipeline` from a configuration (`IndexBuilder.cs`) live
  in the console app. An API cannot reference an executable cleanly, and these files depend on lab types
  (`LabAiSession`).
- **One developer, a learning project.** FilmSearch is the model: a modular monolith on ASP.NET Core Minimal APIs,
  Aspire for local orchestration ([FilmSearch ADR-0005](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0005-dotnet-aspire.md)),
  EF Core with pgvector, Testcontainers integration tests.

## Options
1. **The service calls the lab as a process** (`lab search ... --json`). No code moves. But every request starts a
   process (~1 s of .NET start-up plus the index build from the cache), there is no database, and errors are text on
   stderr. It does not scale to streaming answers (I15) or users (I18).
2. **Copy the pipeline code into the service.** Fast to start, the lab is untouched. But the two copies drift: the
   first fix made in one place and not the other breaks parity silently, and a configuration measured in the lab no
   longer means the same in the service.
3. **Move the pipeline definition into a shared library `DocSearch.Pipeline`** that both the lab and the API reference.
   One parser, one validation, one set of LLM stages; the service runs a configuration file of the same format. Costs
   one refactoring step with no behavior change (checked by all unit tests and a cached lab run).

## Decision
Option 3, inside a FilmSearch-style modular monolith.

**Projects** (references point down):

| Project | Role | References |
|---|---|---|
| `DocSearch.AppHost` | Aspire: the PostgreSQL container with pgvector (`docsearch-postgres`, volume `docsearch-postgres-data`, database `docsearch`) and the API with `WaitFor` | the API, as an Aspire project resource |
| `DocSearch.ServiceDefaults` | OpenTelemetry, health checks (`/health`, `/alive`), HTTP resilience defaults | — |
| `DocSearch.Api` | ASP.NET Core Minimal APIs: modules, Problem Details, OpenAPI | Pipeline, Infrastructure, Core, AI, ServiceDefaults |
| `DocSearch.Infrastructure` | EF Core `DocSearchDbContext`, migrations, the pgvector retriever, the ingestion of books | Core (and Pipeline where ingestion needs the chunker and the embedder of a configuration) |
| `DocSearch.Pipeline` (new) | `PipelineConfig`, its loader and validation; the LLM retrieval stages; the query embedder; the factory that builds a `RetrievalPipeline` (router, transformations, reranker, depth, k) around any candidate retriever | Core, AI |
| `DocSearch.Lab` | The experiment tool, unchanged in role: in-memory indexes, evaluations, reports | Pipeline, Core, AI |
| `DocSearch.Core`, `DocSearch.AI` | Unchanged in role; Core stays free of provider and EF Core types | — |
| `tests/DocSearch.IntegrationTests` | Testcontainers PostgreSQL + `WebApplicationFactory`; no network, the fake OpenAI provider of the unit tests | Api |

The in-memory index (`DenseIndex`, BM25) stays in Core and the lab. The service replaces only the candidate source:
`PgVectorRetriever : IRetriever` in Infrastructure, wrapped by the same pipeline factory as the in-memory retriever.
Everything after the candidates (rerank, cut to k) is the same code in both.

**Modules.** The API is a modular monolith with Minimal APIs. Each module registers itself with one pair of extension
methods, `services.AddXxxModule(configuration)` and `app.MapXxxEndpoints()` (FilmSearch pattern), so `Program.cs` stays
small. I14 has a `Search` module (`POST /api/search`) and an `Ingestion` module (`POST /api/admin/import`, Development
only); later iterations add `Answers` (I15), `Documents` (I17) and `Identity` (I18). The design of the service (data
model, ingestion, API, configuration) is [spec 09](../spec/09-service.md).

**Configuration is a measured file.** The API reads the path of a pipeline configuration file from `appsettings.json`
(default: `evals/configs/recommended.json`); I14 uses its `editions`, `index` and `retrieval` parts. Changing what the
service does means pointing it at another file the harness has measured.

AI note: why parity matters more than features here. A retrieval difference of a few points is invisible when one
tries a few questions by hand, but it changes which passages the answer model sees. Only a run over the golden set,
scored by the same evaluator, shows that the port is exact; and the shared library makes "exact" the default instead of
something to keep in sync.

## Consequences
- The lab and the API cannot drift in how a configuration is read or how a reranker orders passages: there is one copy.
- A refactoring step comes first (I14 session 1): the files above move to `DocSearch.Pipeline`, and the dependency on
  `LabAiSession` is replaced by something both hosts can create (the providers, the cache and the prompts). Unit tests
  and a cached lab run must give the same numbers before and after. Done in I14 step 2: the abstraction is
  `IPipelineAi` (the providers, which carry the cache and the usage ledger, and the prompts); the lab's session
  implements it, the service creates a `PipelineAi`. The structured-output helper `StructuredChat` moved to
  `DocSearch.AI` (`DocSearch.AI.Chat`), since the LLM stages and the lab's answerers both use it.
- Options that need an in-memory index (`retrieval.mode` `bm25`, `hybrid`, `random`, `oracle`) are not supported by
  the service until there is a database version of them; the API refuses such a configuration at startup with a clear
  message instead of answering differently.
- The service brings the FilmSearch stack into this repository: Aspire, EF Core, Npgsql, pgvector, Testcontainers,
  OpenTelemetry. Integration tests need Docker, locally and in CI.
- The vector storage (exact scan, or HNSW on `halfvec(3072)` or on vectors truncated to 768) is decided by the parity
  run and recorded in [ADR-0009](0009-vector-storage-pgvector.md): exact scan by default, HNSW behind a setting.
- Reversal: the lab does not depend on the service; deleting the service projects leaves the research tool working.
  Merging `DocSearch.Pipeline` back into the lab is a move of files.

---

**Previous:** [ADR-0007](0007-recommended-pipeline.md) · **Next:** [ADR-0009](0009-vector-storage-pgvector.md) · **See also:** [Spec 09 — Service](../spec/09-service.md) ·
[All ADRs](README.md) · [Docs hub](../README.md)
