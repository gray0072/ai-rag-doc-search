# 09 — Service

> [Docs](../README.md) › [Spec](00-overview.md) › 09

The recommended pipeline ([ADR-0007](../adr/0007-recommended-pipeline.md)) behind an HTTP API, with PostgreSQL +
pgvector, built like FilmSearch. Milestone M5, from [I14](../plan/iterations/I14-service-skeleton-search-api.md). The
shape (projects, modules, the shared pipeline library) is [ADR-0008](../adr/0008-service-architecture.md); the
requirements are FR-S1..S5 in [01](01-requirements.md#service). This page describes what I14 builds: storage,
ingestion and search. Answers (I15), documents and versions (I17) and users (I18) add their sections when they come.

## 1. Shape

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

- `dotnet run --project src/DocSearch.AppHost` starts the container `docsearch-postgres`
  (`pgvector/pgvector:0.8.7-pg17`: the tag pins the pgvector release as well as PostgreSQL 17; the integration tests use
  the same image), volume `docsearch-postgres-data`, database `docsearch`, persistent lifetime, and the API, which waits
  for the database (`WaitFor`) and is checked on `/health`. The Aspire dashboard shows both, with logs, traces and
  health.
- The API is a modular monolith: each module registers itself with `services.AddXxxModule(configuration)` and
  `app.MapXxxEndpoints()`. I14 has the modules `Search` and `Ingestion`.
- The retrieval is the same code as in the lab: the `DocSearch.Pipeline` factory builds the `RetrievalPipeline` of the
  configuration file (router, query transformations, reranker, depth) around a candidate retriever. In the lab the
  candidates come from the in-memory `DenseIndex`; in the service from `PgVectorRetriever` (one SQL query, §4).

## 2. Data model

EF Core with Npgsql, schema `docs`, snake_case names (EF Core naming convention), `Guid` v7 keys for own rows
(`Guid.CreateVersion7` with the `TimeProvider` time, set by the import), the corpus ids kept as text next to them. Times are `timestamptz`
from `TimeProvider`. Character offsets into the edition's normalized text are `start_offset` and `end_offset` (`end` is
a reserved word in SQL). The entity classes are `DocumentRecord`, `ChapterRecord`, `ParagraphRecord`, `ChunkRecord` and
`ChunkEmbeddingRecord` in `DocSearch.Infrastructure.Persistence` (`*Record`, so they do not clash with the Core types);
the context is `DocSearchDbContext`, the migrations history table `docs.__ef_migrations_history`.

```mermaid
erDiagram
    DOCUMENT ||--o{ CHAPTER : has
    DOCUMENT ||--o{ PARAGRAPH : has
    CHAPTER ||--o{ PARAGRAPH : has
    DOCUMENT ||--o{ CHUNK : has
    CHUNK ||--o{ CHUNK_EMBEDDING : has
```

| Table | Columns | Keys and indexes |
|---|---|---|
| `documents` | `id`, `book` (`oz`), `edition` (`oz/en`), `language`, `title`, `author`, `translator`, `source`, `license` (from the file header), `version` (1 in I14; versions come in I17), `content_hash` (SHA-256 of the edition's header (title, then the metadata sorted by key) and normalized text), `imported_at` | unique (`edition`, `version`) |
| `chapters` | `id`, `document_id`, `corpus_id` (`oz/en/c02`), `number`, `title`, `start_offset`, `end_offset` (character offsets into the normalized text) | unique (`document_id`, `number`) |
| `paragraphs` | `id`, `document_id`, `chapter_id`, `corpus_id` (`oz/en/c02/p001`, [03](03-corpus.md)), `ordinal` (0-based in the edition), `kind` (`Prose` / `Verse`), `text`, `start_offset`, `end_offset` | unique (`document_id`, `corpus_id`) |
| `chunks` | `id`, `document_id`, `chunking` (the name of the chunking configuration, `paragraph-pack-256-o1`; an enrichment adds its label), `corpus_id` (`oz/en/c03#12`), `chapter` (number), `ordinal`, `text` (the chunk's text, `edition.Text[start..end]`: what the reranker and the answer model read; the embedded text can add an enrichment prefix, see `chunk_embeddings.content_hash`), `tokens`, `paragraph_ids` (`text[]`), `start_offset`, `end_offset`, `content_hash` (SHA-256 of `text`) | unique (`document_id`, `chunking`, `corpus_id`) |
| `chunk_embeddings` | `id`, `chunk_id`, `model` (the provider's model id, `google/gemini-embedding-001`), `dimensions`, `content_hash` (SHA-256 of the exact embedded text: the chunk's index text, enrichment and the profile's document prefix included), `vector` (pgvector `vector` without a fixed dimension), `created_at` | unique (`chunk_id`, `model`) |

- Several chunkings and embedding models can live side by side: a search filters by the `chunking` and `model` of its
  configuration, as in FilmSearch [ADR-0008](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0008-vector-storage-per-dimension.md).
- Deleting a document deletes its chapters, paragraphs, chunks and embeddings (cascade).
- The first migration (`I14_Initial`) creates the extension `vector` and these tables. Migrations run on startup when
  `Database:MigrateOnStartup` is true (Development, integration tests), under a PostgreSQL advisory lock; a design-time
  factory and `dotnet-ef` as a local tool serve `dotnet ef migrations add`.
- **Vector storage** ([ADR-0009](../adr/0009-vector-storage-pgvector.md), decided by the I14 measurements): the full
  Gemini vectors (3072 dimensions) in an untyped `vector` column (models of several lengths side by side, as in
  FilmSearch), searched by **exact scan** by default: pgvector limits the dimensions of an index, not of a column, so
  3072 fits. The migration `I14_AddHnswIndex` adds a partial expression HNSW index for the 3072-dimension vectors,
  `ix_chunk_embeddings_hnsw_3072` on `(vector::halfvec(3072)) halfvec_cosine_ops WHERE dimensions = 3072` (`m` 16,
  `ef_construction` 64; 7.4 MB), which the search uses only with `Search:VectorIndex = Hnsw` (§4, §5). AI note: an HNSW
  index on `vector` allows at most 2000 dimensions, on `halfvec` (16-bit floats) at most 4000; Matryoshka truncation to
  768 (EXP-04: no loss) would be another configuration and was not adopted. At 930 chunks the exact scan takes ~20 ms
  and the index is not faster; it is there for a larger corpus. The index is raw SQL in the migration, not in the EF
  Core model snapshot.

## 3. Ingestion

The import turns the corpus into rows, with the code the lab uses: the corpus loader (`DocSearch.Core/Corpus`), the
chunker and the enrichment of the configuration (`PipelineFactory.CreateChunkerAsync`, `EnrichAsync`) and its embedder
(`IndexEmbedder` over each chunk's `IndexText`), so the embedding cache keys are the lab's. The code is `BookImporter`
in `DocSearch.Infrastructure.Ingestion`.

1. Load the editions of the configuration (`editions`: `oz/en`, `alice/en`, `jungle-book/en`) from the books folder
   (`Corpus:BooksPath`, default `data/books` of the repository). Translated editions are not imported: ru and sv
   questions search the English originals (EXP-11). Chunk and enrich them in memory, as the lab's index build does.
2. Plan per edition, reading the database only. New edition: insert the document, its chapters, paragraphs, chunks and
   embeddings. Changed content hash: I14 replaces the document (delete with cascade, insert); incremental re-indexing by
   chunk hash and document versions are I17. Same hash: the chunks of the (document, chunking) pair are kept when the
   chunker gives the same chunk ids and chunk hashes (otherwise the chunks of that chunking are replaced), and a vector
   is kept when it is of the configuration's model, has its dimensions and its `content_hash` equals the hash of the
   text that would be embedded now (otherwise it is embedded again).
3. Embed every chunk without a current vector in one call of the cached embedder (batches of the profile's
   `BatchSize`): the AI cache (`AI:CachePath`, default `.cache/ai-cache.db` of the repository, the lab's file) returns
   the vectors the lab already paid for (930 cache hits, $0, for a fresh database in I14).
4. Write each document in its own transaction (inside the execution strategy, which retries transient failures). A
   failure before or during the writes leaves every document either as it was or fully written: the index is never
   half-built.
5. Return a report: per document the outcome (`added`, `replaced`, `unchanged`) and the rows written and kept; totals
   (`documentsAdded`, `chaptersWritten`, `paragraphsWritten`, `chunksWritten`, `chunksKept`, `embeddingsWritten`,
   `embeddingsKept`, `changed`); the embedding calls (`texts`, `fromCache`, `providerRequests`, `inputTokens`,
   `costUsd`, from the usage ledger); the configuration, chunking, model, dimensions and the time.

**Idempotent**: a second import with the same corpus and configuration finds every hash, embeds nothing and writes
nothing: no new rows, no new timestamps; the report says `changed: false`. One import runs at a time in the process (a
semaphore; one API instance in I14, the Worker of I17 takes over); a second request while one runs gets 409 with
`code: "importRunning"`.

**Index identity and status.** The rows of a configuration are stored under its `IndexIdentity`: the chunking name
(the chunker's name, `paragraph-pack-256-o1`, plus ` + <enrichment>` when the configuration enriches) and the embedding
model id and dimensions. The search filters by the same values. `IndexStatus` (singleton) keeps the state of the last
import in the process (`NotStarted`, `Running`, `Succeeded`, `Failed`, with the report or the error) and answers
`IsReadyAsync`: true when the database holds chunks of the identity and every one has its vector. The search answers
503 `indexNotReady` while it is false.

**Started by**:
- `POST /api/admin/import` (no body; response: the report). Mapped only in Development and in `Testing` (the
  integration tests): there is no authentication until I18. It runs with the application's stopping token, not the
  request's, so a client that gives up does not cut an import. In I17 the import becomes a Worker job.
- On startup in Development (`Ingestion:ImportOnStartup`, true in `appsettings.Development.json`), after the
  migrations and before the endpoints serve requests (about 5 s with a warm cache). A failed startup import (no key,
  provider down) is logged and kept in `IndexStatus`; the API still starts, and search answers 503 until an index is
  there (an import succeeds, or the database already holds one).

## 4. Search API

Base path `/api`. JSON with camelCase. Errors are RFC 9457 Problem Details (an unknown route too). The OpenAPI document
is served at `/openapi/v1.json` in Development (and in `Testing`, the environment of the integration tests). No
authentication yet (I18).

### `POST /api/search`

Request:

| Field | Type | Rule |
|---|---|---|
| `question` | string | Required, 1–1000 characters after trim (the trimmed text is searched). Any of en, ru, sv; the language is detected from the text (`LanguageDetector`), as `lab search` does. |
| `k` | integer | Optional, 1 to the configuration's `retrieval.depth` (100 in `recommended.json`); default `retrieval.k` (10). The pipeline always runs over the full depth, as the lab's evaluation does (so the reranker sees the measured top 20 whatever `k` is), and the response keeps the first `k` hits. The parity run asks for the full depth, so the evaluator sees the same list as in memory. |
| `books` | string[] | Optional book ids (`oz`, `alice`, `jungle-book`: the books of the configuration's editions); the search is limited to them before the top `depth` is taken. Omitted or empty: all books. A configuration with a book router replaces the request's filter by the router's choice (the shared `RetrievalPipeline`; `recommended.json` has no router). An unknown book is a 400. |

Response 200:

```jsonc
{
  "question": "What did the Scarecrow want to ask Oz for?",
  "language": "en",
  "configuration": { "name": "recommended", "file": "evals/configs/recommended.json", "chunking": "paragraph-pack-256-o1", "embedding": "gemini-embedding" },
  "books": null,                       // books the search was limited to (request filter or router), null: all
  "hits": [
    {
      "rank": 1,                       // final order (after the reranker), from 1
      "candidateRank": 3,              // order of the vector search, before the reranker
      "similarity": 0.71,              // cosine similarity of the vector search
      "score": 1.0,                    // score of the last stage that ordered the hit
      "reranked": true,                // candidateRank within the rerank depth, and the reranker answered
      "chunkId": "oz/en/c03#12",
      "book": "oz",
      "edition": "oz/en",
      "chapter": { "number": 3, "title": "How Dorothy Saved the Scarecrow" },
      "paragraphIds": ["oz/en/c03/p040", "oz/en/c03/p041"],
      "start": 18234,                  // character offsets into the edition's normalized text
      "end": 19301,
      "tokens": 241,
      "text": "…"
    }
  ],
  "timings": [ { "stage": "embed", "ms": 310.2 }, { "stage": "search", "ms": 24.1 }, { "stage": "rerank", "ms": 752.6 } ],
  "totalMs": 1090.4,                   // the whole request in the API; ms are rounded to 0.1
  "problems": null                     // pipeline problems, e.g. "rerank: incomplete ranking" (a fallback, not an error)
}
```

Stage names are the pipeline's (spec [05 §1](05-retrieval.md#1-pipeline)): `route` and `transform` appear when the
configuration has them. `candidateRank` and `similarity` come from the pipeline result's candidate list before the
reranker (`RetrievalResult.Candidates`, kept by `RetrievalPipeline` since I14); with a query transformation that fuses
several lists, `similarity` is the fused RRF score. `score` is the reranker's `1 / position` inside the rerank depth
and the similarity below it. `chapter.title` comes from the editions of the books folder, loaded once at the first
search. The field list may grow; a change is written here first. The contract types are `SearchRequest` and
`SearchResponse` in `DocSearch.Api.Modules.Search`; the OpenAPI document describes them.

Errors:

| Status | When |
|---|---|
| 400 | Validation Problem Details (`errors` per field) with the `code` of the first broken rule: `questionRequired` (missing, empty or blank question), `questionTooLong`, `kOutOfRange`, `unknownBook`. A body that is not JSON is a 400 of the framework. |
| 503 | The index holds no complete index of the configuration (no import yet; `IndexStatus.IsReadyAsync`, checked before any model call): `code: "indexNotReady"`. The query cannot be embedded (provider down, no key): `code: "embeddingUnavailable"`; `detail` names the profile and the error. |
| 500 | Anything else, as Problem Details without internals. |

A reranker failure is not an error. An invalid answer is handled as in the lab: one retry with the errors, then the
usable part of the ranking and the rest in candidate order, listed under `problems` (`rerank: numbers missing: ...`).
A reranker whose model cannot be reached at all (an HTTP error or a timeout after the provider's retries) keeps the
candidate order: the service wraps it in `FallbackReranker` (`PipelineFactory.WrapCandidates(..., rerankFallback:
true)`), the problem is `rerank: unavailable (<error>); candidate order kept` and every hit has `reranked: false`. The
lab does not use the fallback: a run that cannot reach its model stops.

### Vector query

`PgVectorRetriever : IRetriever` (`DocSearch.Infrastructure.Search`) embeds the question with the configuration's
query embedder (`IndexEmbedder` as `IQueryEncoder`, the same profile and cache keys as the lab) and runs one SQL query,
`VectorQuery` (the only SQL that searches vectors):

```sql
SELECT c.corpus_id, d.edition, c.chapter, c.start_offset, c.end_offset, c.text, c.tokens, c.paragraph_ids,
       e.vector <=> @query AS distance
FROM docs.chunk_embeddings e
JOIN docs.chunks c ON c.id = e.chunk_id
JOIN docs.documents d ON d.id = c.document_id
WHERE e.model = @model AND e.dimensions = @dimensions AND c.chunking = @chunking AND d.edition = ANY(@editions)
  [AND d.book = ANY(@books)] [AND d.language = ANY(@languages)]   -- only with a books / edition-language filter
ORDER BY distance, array_position(@editions, d.edition), c.ordinal
LIMIT @depth
```

This is the `Exact` form (default). With `Search:VectorIndex = Hnsw` ([ADR-0009](../adr/0009-vector-storage-pgvector.md))
the same filters run in an inner query that orders by the `halfvec` distance, so the HNSW index can return the top
`depth` (pgvector filters while it walks the graph), and an outer query orders those candidates by the exact distance
of the full vectors, with the same ties:

```sql
WITH candidates AS MATERIALIZED (
    SELECT c.corpus_id, ..., c.ordinal, e.vector
    FROM docs.chunk_embeddings e JOIN docs.chunks c ... JOIN docs.documents d ...
    WHERE e.dimensions = 3072 AND <the filters above>          -- the index predicate, inlined
    ORDER BY e.vector::halfvec(3072) <=> @query::halfvec(3072)  -- the index expression
    LIMIT @depth)
SELECT ..., vector <=> @query AS distance FROM candidates
ORDER BY distance, array_position(@editions, edition), ordinal
```

It runs in a transaction with `SET LOCAL hnsw.ef_search = max(Search:HnswEfSearch, depth)` and
`hnsw.iterative_scan = relaxed_order` (the walk goes on when filters remove candidates; the outer sort repairs the
relaxed order), and with `enable_seqscan`, `enable_sort` and `jit` off for that transaction: left to itself, the
planner estimates a scan as cheaper at 930 chunks and would scan and sort the halfvec expression (the slowest form), so
`Hnsw` makes it take the index (JIT would otherwise compile the plan whose unavoidable outer sort carries the penalty,
~0.8 s). Where no index matches (another dimension) the scan remains the only plan and runs. Measured on dev with the
index: top-100 overlap with the exact scan 0.9981 (min 0.97), every top 20 equal, the parity run identical on all 183
queries.

`similarity = 1 − distance`, the same cosine as the in-memory index. Equal distances are ordered as `DenseIndex`
orders equal scores: by the position of the edition in the configuration's `editions`, then by the chunk's position in
the edition. The chunks are rebuilt from their rows (`Chunk` with text, offsets, tokens, paragraph ids; no index
prefix, which only the embedding needs). It reports the stages `embed` and `search` like `DenseRetriever` (`search`
includes the database round trip: ~25 ms for 100 rows with their texts), so the timings of the lab and the service
line up. A failure of the query embedder becomes `EmbeddingUnavailableException` (503). AI note: pgvector accumulates
the cosine in single precision, the in-memory index takes a single-precision dot product of normalized vectors; the
two agree to about 1e-7, so only candidates closer than that can change places (the parity run shows whether any do).

`SearchService` (singleton) builds the pipeline at the first search, not at startup: it needs the editions of the
books folder (the router, the transformations and the chapter titles) and the AI clients, which need the provider key;
a build that fails for a missing key answers 503 `embeddingUnavailable` and is tried again at the next search.

### Service endpoints

| Method | Path | Description |
|---|---|---|
| GET | `/health` | Readiness: all health checks, including the database. |
| GET | `/alive` | Liveness: the process is up. |
| POST | `/api/admin/import` | Development and `Testing` only (§3): the import report; 409 while an import runs. |

## 5. Configuration

| Key | Default | Meaning |
|---|---|---|
| `ConnectionStrings:docsearch` | injected by Aspire | The PostgreSQL database. |
| `Pipeline:ConfigFile` | `evals/configs/recommended.json` | The pipeline configuration file, same format and loader as the lab ([02 §4](02-architecture.md#4-configuration), [evals/README](../../evals/README.md)). A relative path is resolved against the repository root (the folder with `DocSearch.slnx`, found as the lab finds it); I21 copies the file into the image. I14 uses `editions`, `index` and `retrieval`; `answer` is for I15. |
| `Corpus:BooksPath` | `data/books` | The books folder, relative to the repository root. |
| `Ingestion:ImportOnStartup` | false (true in Development) | Import the corpus on startup (§3). |
| `Database:MigrateOnStartup` | false (true in Development) | Apply pending EF Core migrations on startup (§2). |
| `Search:VectorIndex` | `Exact` | `Exact` (exact scan) or `Hnsw` (the HNSW index on `halfvec`, §4); [ADR-0009](../adr/0009-vector-storage-pgvector.md). `Hnsw` is refused at startup when the index has more than 4000 dimensions. |
| `Search:HnswEfSearch` | 200 | `hnsw.ef_search` in `Hnsw` mode (1–1000; at least `retrieval.depth` is used). |
| `AI:*` | | Providers, profiles and prices, the same shape as the lab's `AI` section. The API's `appsettings.json` holds only the profiles its configuration names (`gemini-embedding`, `deepseek-flash`), with the same options as the lab. |
| `AI:CachePath` | `.cache/ai-cache.db` | The embedding and chat response cache; relative to the repository root, so the service shares the lab's file. `:memory:` is a cache in memory (integration tests). |
| `AI:Providers:openrouter:ApiKey` | user secrets of `DocSearch.Api` | Never in files: `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api`. |

- The configuration file is validated at startup (`ValidateOnStart`, `ServicePipeline` in
  `DocSearch.Infrastructure.Hosting`): an unknown key is an error, as in the lab. Options that need an in-memory index
  (`retrieval.mode` `bm25`, `hybrid`, `random`, `oracle`) are refused with a clear message: the service would answer
  differently from the measured file. A profile the file names (embedding, reranker, router, query transformation,
  chunk contexts) must be in the service's `AI` section. Query-side stages (book router, query transformations,
  reranker) work, because they are the shared code. The `AI` section is validated at startup too.
- Relative paths are resolved by `RepositoryPaths` (`DocSearch.Pipeline`, moved from the lab in I14); outside the
  repository (a container image, I21) give absolute paths.
- The unit test `ServiceSettingsTests` checks that every provider, profile and price of the API equals the lab's.
- AI note: the cache key of an embedding or a chat response includes the endpoint, the model id, the dimensions, the
  prefix and every output-changing option ([02 §6](02-architecture.md#6-caching)). A profile in the API that differs
  from the lab's in any of these misses the cache: the import pays for the corpus again and the parity run reranks
  again. Keep the profiles equal.

## 6. Parity with the lab

`lab eval retrieval --api <url>` sends every golden question of a split to `POST /api/search` (with `k` = depth) and
scores the hits with the same evaluator as an in-memory run; the report names the API and its configuration. The
acceptance check of I14: on dev, API versus in-memory over the same configuration, the paired differences of
recall@B2000 and MRR are 0.00 with the exact scan, or each differing query is explained. The same run measured the
approximate index (HNSW) for [ADR-0009](../adr/0009-vector-storage-pgvector.md).

How the lab does it (`ApiRetriever` in `DocSearch.Lab.Eval`, I14):
- Each `-c` configuration runs twice in one report: in memory (run `<name>`, the baseline) and through the service
  (run `<name>@api`). The lab still chunks the corpus with the configuration (the embeddings come from the cache), so
  the service's hits are mapped back to the lab's `Chunk`s by `chunkId` and scored by the same evaluator.
- The request is `{ question, k: retrieval.depth }`, the books of the query only when it has a filter (the evaluator
  sets none; a router of the configuration runs inside the service, as inside the in-memory pipeline). The service
  detects the language from the text, as `lab search` does.
- The lab refuses (exit code 2) a service whose reported `configuration` differs in name, chunking or embedding profile
  (a `--set` override changes the name, so it is refused too), and a hit whose chunk id the lab's chunking does not have
  or whose edition and offsets differ. `--cold` is refused (the lab does not control the service's cache). An HTTP error
  of the service stops the run (exit code 3).
- The report gets an `API` header line, the run's `api` field (URL and configuration) in the JSON, and a section
  *API parity* that counts the queries with the same top 10 and the same metrics and lists the ones that differ. The
  service's stage timings are kept, plus `http` (round trip minus the service's `totalMs`). The service's AI calls do
  not appear in the report's Cost table: read the cache entry counts (`lab cache stats`) before and after.
- Result of I14 (exact scan): all 183 dev queries identical, [report](../../evals/reports/2026-12-21_EXP-M5_i14-parity.md).
  With the HNSW index (`Search:VectorIndex = Hnsw`; measured with `enable_seqscan` and `enable_sort` off through the
  connection string's `Options`, which the `Hnsw` query sets itself since the I14 review): all 183 identical too,
  [report](../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md).

---

**Previous:** [08 — Research plan](08-research-plan.md) ·
**See also:** [ADR-0008](../adr/0008-service-architecture.md) · [I14 plan](../plan/iterations/I14-service-skeleton-search-api.md) ·
[ADR-0009](../adr/0009-vector-storage-pgvector.md) · [02 — Architecture](02-architecture.md) · [05 — Retrieval](05-retrieval.md) ·
[Roadmap](../plan/roadmap.md)
