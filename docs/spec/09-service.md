# 09 — Service

> [Docs](../README.md) › [Spec](00-overview.md) › 09

The recommended pipeline ([ADR-0007](../adr/0007-recommended-pipeline.md)) behind an HTTP API, with PostgreSQL +
pgvector, built like FilmSearch. Milestone M5, from [I14](../plan/iterations/I14-service-skeleton-search-api.md). The
shape (projects, modules, the shared pipeline library) is [ADR-0008](../adr/0008-service-architecture.md); the
requirements are FR-S1..S10 in [01](01-requirements.md#service). This page describes what I14 builds (storage,
ingestion and search) and what [I15](../plan/iterations/I15-answers-api.md) adds (answers with the agent or RAG,
streamed progress, paragraphs, conversations; decisions in [ADR-0010](../adr/0010-answers-api-streaming-conversations.md)).
Documents and versions (I17) are in [11 — Documents](11-documents.md): the tables `editions` and `jobs`, versions of a
document, the import as a job and the admin API. Users and access rights (I18) are in
[12 — Users and access](12-users-access.md): sign-in, the admin role on every `/api/admin` endpoint, access lists per
document that every read path below enforces, and conversations per owner.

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
- The web app over this API (chat, reading pane, library; I16) is [10 — Web app](10-web-app.md).
- The API is a modular monolith: each module registers itself with `services.AddXxxModule(configuration)` and
  `app.MapXxxEndpoints()`. I14 has the modules `Search` and `Ingestion`; I15 adds `Answers`, `Paragraphs` and
  `Conversations`.
- The retrieval is the same code as in the lab: the `DocSearch.Pipeline` factory builds the `RetrievalPipeline` of the
  configuration file (router, query transformations, reranker, depth) around a candidate retriever. In the lab the
  candidates come from the in-memory `DenseIndex`; in the service from `PgVectorRetriever` (one SQL query, §4).
- The answers are the same code as in the lab too (from I15): `LlmAnswerer` (single-shot RAG) and `AgentAnswerer`
  live in `DocSearch.Pipeline` (namespace `DocSearch.Pipeline.Answering`) and are built by the same factory from a
  configuration; the service gives the agent's `search` tool its pgvector pipeline instead of the in-memory one.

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
    CONVERSATION ||--o{ TURN : has
```

| Table | Columns | Keys and indexes |
|---|---|---|
| `documents` | `id`, `book` (`oz`), `edition` (`oz/en`), `language`, `title`, `author`, `translator`, `source`, `license` (from the file header), `version` (1 in I14; versions come in I17), `content_hash` (SHA-256 of the edition's header (title, then the metadata sorted by key) and normalized text), `imported_at` | unique (`edition`, `version`) |
| `chapters` | `id`, `document_id`, `corpus_id` (`oz/en/c02`), `number`, `title`, `start_offset`, `end_offset` (character offsets into the normalized text) | unique (`document_id`, `number`) |
| `paragraphs` | `id`, `document_id`, `chapter_id`, `corpus_id` (`oz/en/c02/p001`, [03](03-corpus.md)), `ordinal` (0-based in the edition), `kind` (`Prose` / `Verse`), `text`, `start_offset`, `end_offset` | unique (`document_id`, `corpus_id`) |
| `chunks` | `id`, `document_id`, `chunking` (the name of the chunking configuration, `paragraph-pack-256-o1`; an enrichment adds its label), `corpus_id` (`oz/en/c03#12`), `chapter` (number), `ordinal`, `text` (the chunk's text, `edition.Text[start..end]`: what the reranker and the answer model read; the embedded text can add an enrichment prefix, see `chunk_embeddings.content_hash`), `tokens`, `paragraph_ids` (`text[]`), `start_offset`, `end_offset`, `content_hash` (SHA-256 of `text`) | unique (`document_id`, `chunking`, `corpus_id`) |
| `chunk_embeddings` | `id`, `chunk_id`, `model` (the provider's model id, `google/gemini-embedding-001`), `dimensions`, `content_hash` (SHA-256 of the exact embedded text: the chunk's index text, enrichment and the profile's document prefix included), `vector` (pgvector `vector` without a fixed dimension), `created_at` | unique (`chunk_id`, `model`) |
| `conversations` (I15) | `id`, `title` (the first question, at most 80 characters), `created_at`, `updated_at` (the time of the last turn); I18: `owner_id` (the user id or the anonymous `ds_anon` id; `Guid.Empty` for conversations from before I18, [12 §5](12-users-access.md#5-anonymous-visitors-and-conversations)). | index on `updated_at` (the list shows the latest); I18: (`owner_id`, `updated_at`) |
| `turns` (I15) | `id`, `conversation_id`, `seq` (1, 2, … in the conversation), `question` (as asked), `standalone_question` (the rewrite of a follow-up; null when not rewritten), `language`, `method` (`agent`, `rag`), `answer` (the answer text with its citation brackets), `answerable`, `citations` (`text[]`, the valid cited paragraph ids in order of first mention), `input_tokens`, `output_tokens`, `cost_usd` (answer-model and rewrite calls of the turn), `created_at` | unique (`conversation_id`, `seq`) |
| `feedback` (I19) | `id`, `turn_id`, `rating` (`up`, `down`), `reason` (at most 1000 characters), `client_id`, `created_at`, `updated_at` ([13 §4](13-observability.md#feedback)) | unique (`turn_id`), index on `updated_at`; cascade with the turn |
| `spend` (I19, review S18) | `id`, `turn_id` (no foreign key), `client_id`, `created_at`, `paid_usd` of each turn that paid: what the daily budgets sum ([13 §4](13-observability.md#budgets)) | indexes on `created_at` and (`client_id`, `created_at`); kept when the conversation is deleted |

- I18 (migration `I18_UsersAndAccess`): the Identity tables in schema `identity`, `groups`, `group_members`,
  `edition_readers`, `editions.is_public` (existing documents made public) and `conversations.owner_id`
  ([12 §3](12-users-access.md#3-document-access)).

- I19 (migration `I19_AddTurnCostAndFeedback`): `turns` gains `paid_usd`, `provider_calls`, `cache_hits` (what the request paid), `trace_id` and `client_id` (default `anonymous`), indexes on `created_at`, (`client_id`, `created_at`) and `trace_id` ([13 §4](13-observability.md#4-cost-budgets-and-feedback)). The migration `I19_AddSpend` (review S18) adds `spend` and copies the spend of the existing turns.

- Several chunkings and embedding models can live side by side: a search filters by the `chunking` and `model` of its
  configuration, as in FilmSearch [ADR-0008](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0008-vector-storage-per-dimension.md).
- Deleting a document deletes its chapters, paragraphs, chunks and embeddings (cascade). Deleting a conversation
  deletes its turns (cascade). A turn keeps only the cited ids, not the paragraph texts: the API resolves them from the
  corpus when a conversation is read (§4), so a stored conversation stays small. The migration `I15_AddConversations`
  creates the two tables (I15 step 5); the record classes are `ConversationRecord` and `TurnRecord`.
- The first migration (`I14_Initial`) creates the extension `vector` and the five corpus tables. Migrations run on
  startup when `Database:MigrateOnStartup` is true (Development, integration tests), under a PostgreSQL advisory lock;
  a design-time factory and `dotnet-ef` as a local tool serve `dotnet ef migrations add`.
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
   embeddings. Changed content hash: I14 replaced the document (delete with cascade, insert); since I17 it adds a new version
   and reuses stored vectors by hash ([11 §4](11-documents.md#4-versions-and-incremental-indexing)). Same hash: the chunks of the (document, chunking) pair are kept when the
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
- `POST /api/admin/import` (no body; response: the report). Until I18 it was mapped only in Development and in
  `Testing` (the integration tests); since I18 it is mapped in every environment and needs the admin role (401 / 403,
  [12 §2](12-users-access.md#2-users-and-sign-in)). It runs with the application's stopping token, not the
  request's, so a client that gives up does not cut an import. In I17 the import becomes a Worker job.
- On startup in Development (`Ingestion:ImportOnStartup`, true in `appsettings.Development.json`), after the
  migrations and before the endpoints serve requests (about 5 s with a warm cache). A failed startup import (no key,
  provider down) is logged and kept in `IndexStatus`; the API still starts, and search answers 503 until an index is
  there (an import succeeds, or the database already holds one).

## 4. API

Base path `/api`. JSON with camelCase. Errors are RFC 9457 Problem Details (an unknown route too) with a `code` for
each known case. The OpenAPI document is served at `/openapi/v1.json` in Development (and in `Testing`, the environment
of the integration tests). Since I18 a request is a signed-in user (the cookie `ds_auth`) or an anonymous visitor, and
search, answers, paragraphs, the library and conversations see only the documents it may read; a hidden document
answers like a missing one ([12 §3](12-users-access.md#3-document-access)). I14 built the search; I15 adds the answers
([`POST /api/ask`](#post-apiask)), the paragraphs of a citation ([`GET /api/paragraphs/{id}`](#get-apiparagraphsid)) and
[conversations](#conversations). All endpoints: [Service endpoints](#service-endpoints).

### `POST /api/search`

Request:

| Field | Type | Rule |
|---|---|---|
| `question` | string | Required, 1–1000 characters after trim (the trimmed text is searched). Any of en, ru, sv; the language is detected from the text (`LanguageDetector`), as `lab search` does. |
| `k` | integer | Optional, 1 to the configuration's `retrieval.depth` (100 in `recommended.json`); default `retrieval.k` (10). The pipeline always runs over the full depth, as the lab's evaluation does (so the reranker sees the measured top 20 whatever `k` is), and the response keeps the first `k` hits. The parity run asks for the full depth, so the evaluator sees the same list as in memory. |
| `books` | string[] | Optional book ids (`oz`, `alice`, `jungle-book`: the books of the configuration's editions); the search is limited to them before the top `depth` is taken. Omitted or empty: all books. A configuration with a book router replaces the request's filter by the router's choice (the shared `RetrievalPipeline`; `recommended.json` has no router). An unknown book is a 400. Since I18 only the books the request may read count: a hidden book is "unknown" too, and the message lists only readable books. |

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

Since I18 `@editions` holds only the served editions the request may read ([12 §3](12-users-access.md#3-document-access)),
so the access filter is inside the query, before the `LIMIT`: the top `depth` stays full of readable chunks.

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
a build that fails for a missing key answers 503 `embeddingUnavailable` and is tried again at the next search. Since
I18 it keeps one pipeline per readable set (key: the served stamp and the readable edition ids); an anonymous visitor
reads the public corpus and gets the pipeline of I14–I17.

### `POST /api/ask`

From I15 (FR-S6, FR-S7; decisions in [ADR-0010](../adr/0010-answers-api-streaming-conversations.md)). One endpoint, two
response forms: a request with `Accept: text/event-stream` gets a stream of Server-Sent Events (progress, then the
answer), any other request the JSON response. Both run the same code and carry the same data.

Request:

| Field | Type | Rule |
|---|---|---|
| `question` | string | Required, 1–1000 characters after trim; the same rules and codes as `POST /api/search` (`questionRequired`, `questionTooLong`). |
| `method` | string | Optional, `agent` or `rag`. Default: the `answer.method` of the service configuration (`recommended.json`: `agent`). `rag` uses the `answer` section of `Pipeline:RagConfigFile` (default `evals/configs/baseline.json`, single-shot RAG with `answer.v1`), over the same retrieval. Other methods (long context, closed book) are not served. Anything else: 400 `unknownMethod`. |
| `books` | string[] | Optional book filter, as in search (an unknown book: 400 `unknownBook`). RAG: the retrieval filter. Agent: the agent gets only these books (the `book` values of its `search` tool and the editions `read` may open). The tool declarations then differ from the lab's, so such answers do not share the lab's cache; the parity run sends no filter. |
| `language` | string | Optional `en`, `ru` or `sv`: the language of the question, used by the answer checks and stored with a turn. Default: detected from the text (`LanguageDetector`, as search does). The parity run sends the golden language. Anything else: 400 `unknownLanguage`. |
| `conversationId` | string | Optional: the question is a follow-up in that conversation ([Conversations](#conversations)). Unknown, not a GUID, or (I18) another owner's conversation: 404 `conversationNotFound`. Without it the service starts a new conversation, owned by the signed-in user or the anonymous visitor (the `ds_anon` cookie is issued with this response when the visitor has none). |

Response 200 (`AskResponse`):

```jsonc
{
  "question": "What did the Scarecrow want to ask Oz for?",
  "language": "en",
  "method": "agent",
  "standaloneQuestion": null,          // the rewritten follow-up; null when the question was not rewritten
  "conversationId": "0193…",           // the conversation this turn belongs to (a new one when the request had none)
  "turnId": "0193…",
  "configuration": { "name": "recommended", "file": "evals/configs/recommended.json", "chunking": "paragraph-pack-256-o1", "embedding": "gemini-embedding", "answerProfile": "deepseek-flash", "prompt": "agent.v2" },
  "answer": { "answerable": true, "text": "He wanted brains [oz/en/c03/p040].", "language": "en", "failed": false },
  "citations": [                       // valid cited ids, resolved, in order of first mention
    {
      "id": "oz/en/c03/p040",
      "book": "oz", "edition": "oz/en", "bookTitle": "The Wonderful Wizard of Oz",
      "chapter": { "id": "oz/en/c03", "number": 3, "title": "How Dorothy Saved the Scarecrow" },
      "start": 18234, "end": 18511,    // the paragraph's offsets in the edition's normalized text
      "text": "the paragraph text"
    }
  ],
  "invalidCitations": [],              // cited ids that were not in the context (hallucinated)
  "uncited": false,                    // answerable, but no valid citation
  "misquotes": [],                     // quotes of 4+ words not found in the cited paragraphs (English answers)
  "passages": [                        // the answer's context: what the model read (agent: everything its tools showed)
    { "number": 1, "chunkId": "oz/en/c03#12", "edition": "oz/en", "paragraphIds": ["oz/en/c03/p040", "oz/en/c03/p041"], "start": 18234, "end": 19301, "tokens": 241, "text": "the passage as the model saw it" }
  ],
  "steps": [                           // agent: its tool calls (the trace); rag: one "search" entry for its retrieval
    { "step": 1, "tool": "search", "arguments": "{\"query\":\"Scarecrow wish Oz\"}", "passages": ["oz/en/c03#12"], "tokens": 900, "ms": 812.3, "error": null }
  ],
  "usage": { "modelCalls": 3, "inputTokens": 9000, "outputTokens": 400, "cachedInputTokens": 0, "costUsd": 0.0012 },
  "timings": [ { "stage": "rewrite", "ms": 0.0 }, { "stage": "model", "ms": 2100.4 }, { "stage": "tools", "ms": 1290.7 } ],
  "totalMs": 3456.7,
  "problems": null                     // e.g. "agent: token budget reached", "rerank: unavailable (...)", "rewrite: ..."
}
```

- `answer.failed` is true when the model gave no usable answer after the retry and the fallback refusal was used
  (spec [06 §1](06-answering.md#1-contract)); `answerable` is then false.
- `citations`, `invalidCitations`, `uncited` and `misquotes` are the lab's checks (`AnswerChecks`, spec 06 §1) against
  the context, with the request's language. A citation resolves from the service's editions (the books folder, loaded
  as the search loads them) or the database: `text` is the paragraph's text, `start` / `end` its offsets. A client
  shows the source of every claim without another call; `GET /api/paragraphs/{id}` gives the neighbors.
- `passages` are numbered as the model saw them. `chunkId` is the chunk id of a search passage; a passage the agent's
  `read` tool showed has the id the trace gives it, `read:<first paragraph id>..<last paragraph id>`
  (`AgentContext.AddRead`). `paragraphIds` are the paragraphs the passage shows (the ids an answer may cite): a chunk
  that overlaps a passage shown before leaves out the paragraph pieces already shown, as the model saw it. `start` /
  `end` are the chunk's offsets, `tokens` those of the rendered passage (o200k).
- `configuration` names the file whose `answer` section ran: the main file for the agent, the RAG file for `rag`
  (`baseline`, `answer.v1`); chunking and embedding are the index's, the same for both.
- `usage` counts the answer-model calls and the rewrite calls of a follow-up (its attempts are in `modelCalls`, its
  tokens and cost in the sums), priced with `AI:Pricing` of the profile's model. The rerank calls inside the searches are not counted yet (I19). `modelCalls` is the agent's model calls of the
  trace (a retry of the final answer call counts once) or the attempts of the RAG answer. A response read from the AI
  cache carries the tokens of the call that was cached, so `costUsd` is what the answer costs, not what this request
  paid: a cached answer is $0 (the API log shows `cache hit` per call).
- I19: the response also has `paid` (`usd`, `providerCalls`, `cacheHits`: what this request paid, embedding and rerank
  calls included) and `traceId`; the `started` event has `traceId`, the `usage` event `paid` ([13 §4](13-observability.md#4-cost-budgets-and-feedback)).
- `timings`: `rewrite` (follow-ups only), then for RAG `retrieve` and `answer`, for the agent `model` (the summed time
  of its model calls) and `tools` (of its tool calls). `ms` are rounded to 0.1.
- The contract types are `AskRequest`, `AskResponse` and the event records in `DocSearch.Api.Modules.Answers`; the
  OpenAPI document describes them. A change is written here first.

**Event stream (SSE).** `Content-Type: text/event-stream`. Each event is `event: <name>`, one line `data: <JSON>`
(camelCase, one line) and a blank line; the server flushes after each event. Events in order:

| Event | Data | When |
|---|---|---|
| `started` | `{ question, language, method, conversationId, turnId }` | First, after validation. |
| `rewrite` | `{ standaloneQuestion }` | Follow-ups only, after the rewrite; `standaloneQuestion` is null when the follow-up was kept as asked or the rewrite failed. |
| `model` | `{ step, kind, ms, inputTokens, outputTokens, text }` | Agent: after each model call. `kind` is `tools` (the reply called tools) or `answer`; `text` is the model's text if it wrote any. |
| `search` | `{ step, query, book, passages, tokens, ms, error }` | Agent: after each `search` tool call; RAG: once, after its retrieval. `passages` are the ids of the new passages. |
| `read` | `{ step, id, n, passages, tokens, ms, error }` | Agent: after each `read` tool call. |
| `answer` | `{ answerable, text, language, failed }` | Once, when the answer is ready. The text is not streamed token by token (ADR-0010). |
| `citations` | `{ citations, invalidCitations, uncited, misquotes }` | After `answer`; the same objects as in the JSON response. |
| `usage` | `{ modelCalls, inputTokens, outputTokens, cachedInputTokens, costUsd, timings, totalMs, problems }` | After `citations`. |
| `done` | `{}` | Always the last event of a good stream. |
| `error` | `{ code, message }` | Instead of the rest, when something fails after the stream started: `timeout`, `answerFailed`, `embeddingUnavailable`, `internal`. The stream then ends. |

The `model`, `search` and `read` events come from the agent's observer, in the order of its trace (the tool calls of
one round in the model's order). A call of a tool that does not exist has no event (the JSON `steps` list it); the
`n` of a `read` event is the tool's default 3 when the model sent none, null when it sent no valid number. The API
writes the events itself (`AskEventStream`, the agent's observer: `event:` line, one `data:` line, blank line, flush),
not with `TypedResults.ServerSentEvents`, which takes an `IAsyncEnumerable` and would need a channel between the
observer and the response, and would end the stream on an exception instead of an `error` event. A client never sees a connection that just breaks: a failure after the first event is
an `error` event, then the end of the stream. Validation errors, an unknown conversation, 429 and `indexNotReady` are
checked before the stream starts and are returned as normal Problem Details (400, 404, 429, 503), even for
`Accept: text/event-stream`. The passages are not repeated in the stream (the `search` and `read` events name them, the
JSON response has them); a client that needs their text asks for JSON or reads the paragraphs.

AI note: why events per step and not tokens. The agent needs 2–6 chat calls and ~3.7 s (median, EXP-12) before it
answers; most of that time is searching, so showing each search is what makes the wait readable. The answer itself is
one JSON object (`answerable`, `answer`, `citations`, `language`) checked against the context: its partial text is not
valid JSON, its citations can only be checked when it is complete, and a cached answer arrives whole anyway.

Errors (Problem Details with `code`):

| Status | Code | When |
|---|---|---|
| 400 | `questionRequired`, `questionTooLong`, `unknownMethod`, `unknownBook`, `unknownLanguage` | Validation; the first broken rule. |
| 403 | `noReadableDocuments` | I18: the request may read no document; checked before any model call. |
| 404 | `conversationNotFound` | `conversationId` is not a stored conversation of the request's owner. |
| 429 | `tooManyRequests` | `Answers:MaxConcurrent` answers are already running; the request is not queued. |
| 503 | `indexNotReady` | No complete index (as search), checked before any model call. |
| 503 | `embeddingUnavailable` | The question (RAG) or a query of the agent's `search` tool cannot be embedded. |
| 503 | `answerModelUnavailable` | The answer model cannot be reached after the provider's retries. |
| 504 | `answerTimeout` | The request took longer than `Answers:TimeoutSeconds`. |
| 500 | | Anything else, without internals. |

An answer the model formats badly is not an error: the retry and the fallback refusal of spec 06 give `failed: true`
and a `problems` entry. A failed rerank call keeps the candidate order (`FallbackReranker`, as in search) and is a
problem, not an error. In the stream, the 503 and 504 cases after the start become `error` events (`embeddingUnavailable`,
`answerFailed`, `timeout`).

**Guardrails** (FR-S6, NFR-9; section `Answers`, `AnswersOptions`, validated at startup):

| Key | Default | Meaning |
|---|---|---|
| `Answers:MaxSteps` | 6 | Cap of agent rounds: the agent gets `min(MaxSteps, answer.steps)`; the setting never raises the configuration's limit. |
| `Answers:MaxInputTokens` | 60000 | Token budget of the agent's model calls per request: when the summed input tokens reach it after a round, the agent stops calling tools and answers from what it has (as at the step limit; problem `agent: token budget reached`). |
| `Answers:TimeoutSeconds` | 90 | The whole request until the answer is complete and stored; then 504 `answerTimeout`, or the `error` event `timeout` in a stream. The events after a stored answer (`answer` … `done`) are sent without the time limit, so a stream never reports `timeout` for a turn it stored. |
| `Answers:MaxConcurrent` | 4 | Answers in progress at once in the process; one more gets 429 `tooManyRequests` at once. |
| `Answers:HistoryTurns` | 3 | Previous turns given to the rewrite of a follow-up ([Conversations](#conversations)). |

- The book text and the model's output stay untrusted data in every prompt (NFR-6): the passages go into tool
  messages or the `<passages>` block, the rules into the system prompt; the same prompts as the lab.
- A client that disconnects cancels the request (its `CancellationToken`): no more model or tool calls are made. Calls
  already made are in the AI cache, so asking again does not pay for them twice.
- AI note: `Answers:MaxSteps` below the configuration's `answer.steps` also changes the agent's system prompt, which
  names the step limit, so those answers miss the lab's cache and are no longer the measured pipeline. The token budget
  is meant to stop runaway loops only: on the dev questions it must never hit (the parity run lists any query where it
  did; in I15 step 6 none of the 183 dev queries). Measured in I15 step 4: the budget is checked before each round, and
  the largest sum of input tokens before a round of the recommended agent is 37,978 in the EXP-12 dev traces (agent-6, `jungle-book-034/sv`), 16,380 in the
  EXP-12 test traces and 40,107 in the EXP-13 test traces (267 queries, `oz-051/ru`), so 60,000 never hits. The whole
  run can sum more (at most 69,143 in these traces): the final answer call is not checked, and the budget stops tool
  rounds, not the answer.

**How the service answers.** `AnswerService` (`DocSearch.Infrastructure.Answers`, singleton) builds the agent (one per
book filter), the RAG answerer and the rewrite at their first question, once each under a lock (concurrent first
requests share them; `AiProviders` tracks the HTTP clients they create thread-safely), like `SearchService`, with the
shared factory of `DocSearch.Pipeline`:

- the retriever is the `SearchService` pipeline (pgvector candidates, the rerank of the configuration with the
  fallback), so the agent's `search` tool and the RAG retrieval are exactly `POST /api/search` over the full depth;
- the editions are those the search loaded from the books folder (`read` and the citations use them); since I18 only
  the editions of the request's readable set, so the agent's tool declarations list only readable books;
- the answer profile, prompt, context budget, steps and order come from the `answer` section of the configuration file
  (agent) or of `Pipeline:RagConfigFile` (RAG).

Parity requirement (FR-S10): for the same question text, language and configuration the service sends the model
exactly the messages and tools the lab sends: the same prompt files, tool declarations and passage rendering. Query ids
and conversation ids never enter a prompt or a cache key (checked in I15 step 4: a `SearchQuery.Id`, the lab's
`<question>/<lang>` or the agent's `<id>#<step>.<n>`, is read only by the oracle retriever, the oracle book router and
the random retriever, which the service refuses; the service's queries have the id `api`). Then every answer the lab
has cached is a cache hit in the service (§6). Checked in I15 step 4: `oz-002` in en and ru (agent) and en (`rag`)
through the API gave the answers, passages, citations and tool calls of the EXP-12 dev report, every chat and
embedding call a cache hit; an integration test runs an agent built as the lab builds it, then the same question
through the API, and the API makes no new model call.

At startup (`ValidateOnStart`) the service checks: the main configuration has an `answer` section whose `method` is
`agent` or `rag`; the file of `Pipeline:RagConfigFile` loads, has `answer.method: rag` and the same `editions`, `index`
and `retrieval` as the main file (compared as JSON after the loader's defaults, so RAG answers over the same index and
search); every profile both files name is in the API's `AI` section. A main file that answers with `rag` is its own RAG
file: `Pipeline:RagConfigFile` is then not read, and `method: agent` is a 400 `unknownMethod`.

### `GET /api/paragraphs/{id}`

From I15 (FR-S8): a paragraph and its neighbors in the same chapter, for the citation view of I16. The id has slashes
and is taken by a catch-all route: `GET /api/paragraphs/oz/en/c02/p001?before=2&after=2`. Read from the database
(`paragraphs`, `chapters`, `documents` of the latest version); module `Paragraphs`
(`AddParagraphsModule` / `MapParagraphsEndpoints`), query code `ParagraphReader` in `DocSearch.Infrastructure.Reading`.

| Parameter | Rule |
|---|---|
| `id` (path) | A corpus paragraph id `<book>/<lang>/c<NN>/p<NNN>` ([03](03-corpus.md)). |
| `before`, `after` (query) | Paragraphs before and after it in the same chapter, 0–20 each, default 2. |

Response 200:

```jsonc
{
  "id": "oz/en/c02/p001",
  "book": "oz", "edition": "oz/en", "language": "en",
  "bookTitle": "The Wonderful Wizard of Oz",
  "chapter": { "id": "oz/en/c02", "number": 2, "title": "The Council with the Munchkins" },
  "paragraphs": [                      // before + the paragraph + after, in order
    { "id": "oz/en/c02/p001", "kind": "prose", "start": 1234, "end": 1456, "text": "…", "target": true }
  ],
  "hasBefore": false,                  // more paragraphs of the chapter before the window
  "hasAfter": true                     // more paragraphs of the chapter after it
}
```

Errors: 400 `invalidParagraphId` (not a corpus paragraph id), 400 `neighborsOutOfRange`, 404 `paragraphNotFound` (a
well-formed id that is not in the database, for example a translated edition, which the corpus import skips until an
administrator uploads it (I17); since I18 also a paragraph of a document the request may not read, with `?version=N`
too).

### Conversations

From I15 (FR-S9; decision in [ADR-0010](../adr/0010-answers-api-streaming-conversations.md)): every `POST /api/ask`
is a turn of a stored conversation (tables in §2). Without `conversationId` it starts a new conversation (its title is
the question, at most 80 characters); with one it is a follow-up.

**Follow-up rewrite.** A follow-up such as "And what did he give her?" retrieves nothing useful alone. Before
answering, the service sends the last `Answers:HistoryTurns` turns of the conversation (each question and its answer
text without the citation brackets) and the new question to the prompt `query-condense.v1` (DeepSeek Flash, the
configuration's answer profile, temperature 0, cached). It returns a standalone question **in the language of the
follow-up**, or the question unchanged when it already stands alone. The standalone question is what the agent or RAG
answers, so a follow-up that rewrites to a question asked before hits the same cache as that question asked without a
conversation. The code is `QuestionCondenser` in `DocSearch.Pipeline`, so the lab measures what the service runs. A
failed rewrite answers the raw follow-up with a problem, first in `problems`: `rewrite: "question" is empty; the
follow-up is answered as asked` when the model's answer stays unusable after one retry, `rewrite: unavailable (...)`
when the model cannot be reached. The response and the `rewrite` event carry `standaloneQuestion` (null when the
question was not rewritten). The history is untrusted data in the prompt (NFR-6), like the book text; it holds every
earlier turn, refusals included, oldest first, and a rewrite of more than 1000 characters counts as unusable. The
conversation id itself never enters a prompt or a cache key.

**What is stored, and when.** The turn (and, for a first question, the conversation) is written when the answer is
complete: after the citations are checked and before the `answer` event is sent, without the request's cancellation.
So:

- An answer that fails (504, 503, an `error` event) or a request cancelled before the answer is complete stores
  nothing. For a first question the `started` event already named a `conversationId`; it then gives 404, and a client
  that retries without it starts a new conversation.
- A client that disconnects after the answer is complete still gets its turn stored; it can read it with
  `GET /api/conversations/{id}`.
- A conversation deleted while a follow-up is being answered stays deleted: the turn is not stored (the API logs it)
  and the response is still sent.
- Two follow-ups of one conversation at the same time both get stored with the next free `seq` (a unique violation is
  retried, up to three attempts: enough for three turns that finish together); each was rewritten with the history it
  saw.
- A title cut at 80 characters never splits a surrogate pair (an emoji): PostgreSQL would refuse the lone half.

The code: `ConversationStore` (`DocSearch.Infrastructure.Conversations`, history, save, list, read, delete) and
`AnswerService.RewriteAsync`, called by the Answers module.

Endpoints (module `Conversations`, `AddConversationsModule` / `MapConversationsEndpoints`):

| Method | Path | Response |
|---|---|---|
| GET | `/api/conversations` | The latest 50 of the request's owner by `updated_at`: `[{ id, title, turns, updatedAt }]`. |
| GET | `/api/conversations/{id}` | `{ id, title, createdAt, updatedAt, turns: [{ id, seq, question, standaloneQuestion, language, method, answer: { answerable, text }, citations, usage: { inputTokens, outputTokens, costUsd }, createdAt }] }`; `citations` resolved from the stored paragraphs (`ParagraphReader.ResolveAsync`, the latest import of each edition; an id the database no longer has, or since I18 one of a document the reader may not read, is left out). 404 `conversationNotFound`. |
| DELETE | `/api/conversations/{id}` | 204; the turns go with it. 404 `conversationNotFound`. |
| GET | `/api/admin/conversations`, `/api/admin/conversations/{id}` | I18, admin role: the conversations of every owner (for `lab eval live`). |

Since I18 every conversation has an owner: the signed-in user, or the anonymous visitor's `ds_anon` cookie. Only the
owner lists, reads, continues, rates and deletes it; another owner's conversation is 404 `conversationNotFound`, the
same as one that does not exist. Sign-in moves the anonymous visitor's conversations to the account
([12 §5](12-users-access.md#5-anonymous-visitors-and-conversations)). Before I18 anyone who could call the API saw every
conversation.

**Measurement** (I15 step 5): `evals/datasets/followups.jsonl`, about 15 dev follow-ups built on dev golden questions:
one previous turn (a question and a short answer) and a follow-up in en, ru and sv whose standalone form is the golden
question (`golden` id). `lab eval followups -c evals/configs/recommended.json [-p deepseek-flash]` measures
recall@B2000 and MRR of the raw follow-up, of its rewrite and of the golden question (the upper bound), per language.
Hypothesis, written before the run: raw follow-ups lose most of the recall; rewrites are within 0.05 of the golden
questions. Result (15 follow-ups × 3 languages, report
[`2026-12-22_EXP-M5_i15-followups.md`](../../evals/reports/2026-12-22_EXP-M5_i15-followups.md), $0.019):

| | raw | rewrite | golden | rewrite − golden |
|---|---|---|---|---|
| recall@B2000 | 0.84 [0.67, 1.00] | 0.84 [0.67, 1.00] | 0.87 [0.73, 1.00] | −0.033 [−0.122, +0.044] |
| MRR | 0.79 [0.61, 0.94] | 0.84 [0.66, 0.99] | 0.85 [0.70, 0.99] | −0.012 [−0.069, +0.046] |

The first part is false: raw follow-ups keep 96% of the golden recall in every language, because they keep the
distinctive predicate ("How long was he?") and the reranked search over all books still finds the passage; they lose
rank (MRR −0.06; Swedish −0.12 [−0.26, −0.02], the only significant difference). The second part holds overall and in
English; Russian MRR (−0.09, two failed rewrites) and Swedish recall (−0.056, one query) miss the 0.05 bound, inside
wide intervals. 42 of 45 rewrites changed the question; 3 failed because one OpenRouter provider of DeepSeek answered
`{"question":""}` twice, and the fallback answered them as asked. The rewrite stays the default: the answer model sees
only the standalone question, so it needs the referent even when retrieval would find the passage. One rewrite costs
~465 input and ~27 output tokens (~$0.000025).

### Service endpoints

| Method | Path | Description |
|---|---|---|
| GET | `/health` | Readiness: all health checks, including the database. |
| GET | `/alive` | Liveness: the process is up. |
| POST | `/api/search` | Ranked chunks of the configured retrieval (I14, [above](#post-apisearch)). |
| POST | `/api/ask` | An answer with citations, JSON or SSE (I15, [above](#post-apiask)). |
| GET | `/api/paragraphs/{id}` | A paragraph and its neighbors in its chapter (I15, [above](#get-apiparagraphsid)). |
| GET | `/api/books` | The imported books with their chapters (I16, [10 §3](10-web-app.md#library-endpoints-module-library-i16)). |
| GET | `/api/chapters/{id}` | A whole chapter with the previous and next chapter (I16, [10 §3](10-web-app.md#library-endpoints-module-library-i16)). |
| GET | `/api/conversations` | The latest conversations of the visitor (I15, [above](#conversations)). |
| GET | `/api/conversations/{id}` | A conversation of the visitor with its turns. |
| DELETE | `/api/conversations/{id}` | Delete a conversation of the visitor and its turns. |
| POST | `/api/conversations/{id}/turns/{turn}/feedback` | I19: rate a turn up or down ([13 §4](13-observability.md#feedback)); I18: the conversation's owner only. |
| POST | `/api/auth/register`, `/api/auth/login`, `/api/auth/logout` | I18: accounts and the session cookie ([12 §2](12-users-access.md#2-users-and-sign-in)). |
| GET | `/api/auth/me` | I18: the signed-in user with roles and groups, or `authenticated: false`. |
| POST | `/api/admin/import` | Admin role (I18; Development and `Testing` only before I18), §3: the import report; 409 while an import runs. |
| GET, PUT, DELETE, POST | `/api/admin/documents/...`, `/api/admin/reindex`, `/api/admin/jobs/...` | Admin role: documents, versions, re-index and jobs (I17, [11 §6](11-documents.md#6-admin-api)). |
| GET | `/api/admin/feedback` | Admin role: the latest ratings with their turns and trace ids (I19). |
| GET | `/api/admin/usage` | Admin role: budgets, cost per day and the most expensive answers (I19). |
| GET | `/api/admin/conversations`, `/api/admin/conversations/{id}` | Admin role: the conversations of every owner (I18). |
| GET, PUT, DELETE | `/api/admin/users`, `/api/admin/groups/...`, `/api/admin/documents/{book}/{language}/access/...` | Admin role: users, groups and the access lists of documents (I18, [12 §4](12-users-access.md#4-admin-api)). |

Every `/api/admin/...` endpoint answers 401 without a signed-in user and 403 for a user without the role `admin`.

## 5. Configuration

| Key | Default | Meaning |
|---|---|---|
| `ConnectionStrings:docsearch` | injected by Aspire | The PostgreSQL database. |
| `Pipeline:ConfigFile` | `evals/configs/recommended.json` | The pipeline configuration file, same format and loader as the lab ([02 §4](02-architecture.md#4-configuration), [evals/README](../../evals/README.md)). A relative path is resolved against the repository root (the folder with `DocSearch.slnx`, found as the lab finds it); The image of I21 has `evals/configs` in the repository layout ([15 §2](15-deployment.md#2-images)). I14 uses `editions`, `index` and `retrieval`; I15 uses `answer` too (the default method of `POST /api/ask`, `agent` or `rag`). |
| `Pipeline:RagConfigFile` | `evals/configs/baseline.json` | I15: the file whose `answer` section serves `method: rag` (§4). It must have `answer.method: rag` and the same `editions`, `index` and `retrieval` as `Pipeline:ConfigFile` (checked at startup). Resolved like `Pipeline:ConfigFile`. Not read when `Pipeline:ConfigFile` answers with `rag` itself. |
| `Corpus:BooksPath` | `data/books` | The books folder, relative to the repository root. |
| `Ingestion:ImportOnStartup` | false (true in Development) | Import the corpus on startup (§3). |
| `Database:MigrateOnStartup` | false (true in Development) | Apply pending EF Core migrations on startup (§2). |
| `Search:VectorIndex` | `Exact` | `Exact` (exact scan) or `Hnsw` (the HNSW index on `halfvec`, §4); [ADR-0009](../adr/0009-vector-storage-pgvector.md). `Hnsw` is refused at startup when the index has more than 4000 dimensions. |
| `Search:HnswEfSearch` | 200 | `hnsw.ef_search` in `Hnsw` mode (1–1000; at least `retrieval.depth` is used). |
| `Answers:MaxSteps` | 6 | I15: cap of agent rounds, `min(MaxSteps, answer.steps)` (§4, guardrails). |
| `Answers:MaxInputTokens` | 60000 | I15: token budget of the agent's model calls per request (the largest sum before a round in the EXP-12 and EXP-13 traces is 40,107, §4). |
| `Answers:TimeoutSeconds` | 90 | I15: time limit of one ask request (504 `answerTimeout` or the `error` event `timeout`). |
| `Answers:MaxConcurrent` | 4 | I15: answers in progress at once; more get 429 `tooManyRequests`. |
| `Answers:HistoryTurns` | 3 | I15: previous turns of a conversation given to the follow-up rewrite. |
| `Jobs:RunWorker`, `Jobs:PollIntervalMs`, `Jobs:HeartbeatIntervalMs`, `Jobs:LeaseSeconds`, `Jobs:MaxAttempts` | true, 1000, 2000, 60, 3 | I17: the job worker of the API process ([11 §7](11-documents.md#7-configuration)); validated at startup. |
| `Documents:MaxUploadBytes` | 5242880 | I17: the largest Markdown upload, 5 MB ([11 §7](11-documents.md#7-configuration)). |
| `Budgets:ServiceDailyUsd`, `Budgets:ClientDailyUsd` | 1.00, 0.25 | I19: daily budgets in USD; 0: no limit ([13 §4](13-observability.md#budgets)). |
| `Telemetry:CaptureContent` | false | I19: content in spans, Development only ([13 §5](13-observability.md#5-content-capture)). |
| `Auth:AllowRegistration` | true | I18: anyone may create an account ([12 §6](12-users-access.md#6-configuration)). |
| `Auth:Admin:Email`, `Auth:Admin:Password` | email `admin@docsearch.local` in Development; password in user secrets | I18: the admin account seeded at startup. The password never in files: `dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api`. |
| `DataProtection:KeysPath` | empty (ASP.NET Core's default key folder) | I18: the folder of the data protection keys that sign the auth cookies. The image sets `/var/lib/docsearch/keys`, a volume in compose, so a restart does not sign everyone out ([15 §2](15-deployment.md#2-images)). |
| `AI:*` | | Providers, profiles and prices, the same shape as the lab's `AI` section. The API's `appsettings.json` holds only the profiles its configuration files name (`gemini-embedding`, `deepseek-flash`: embedding, rerank, the agent, RAG and the follow-up rewrite), with the same options as the lab. |
| `AI:CachePath` | `.cache/ai-cache.db` | The embedding and chat response cache; relative to the repository root, so the service shares the lab's file. `:memory:` is a cache in memory (integration tests). |
| `AI:Providers:openrouter:ApiKey` | user secrets of `DocSearch.Api` | Never in files: `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api`. |

- The configuration file is validated at startup (`ValidateOnStart`, `ServicePipeline` in
  `DocSearch.Infrastructure.Hosting`): an unknown key is an error, as in the lab. Options that need an in-memory index
  (`retrieval.mode` `bm25`, `hybrid`, `random`, `oracle`) are refused with a clear message: the service would answer
  differently from the measured file. A profile the file names (embedding, reranker, router, query transformation,
  chunk contexts) must be in the service's `AI` section. Query-side stages (book router, query transformations,
  reranker) work, because they are the shared code. The `AI` section is validated at startup too. From I15 the same
  checks cover `answer` (method `agent` or `rag`, its profile) and the file of `Pipeline:RagConfigFile` (§4); the
  `Answers` section is validated at startup (`AnswersOptions`: every value at least 1).
- Relative paths are resolved by `RepositoryPaths` (`DocSearch.Pipeline`, moved from the lab in I14). The container
  image (I21) keeps the repository layout under `/app` (`DocSearch.slnx`, `data/books`, `evals/configs`), so the same
  relative values work there; elsewhere give absolute paths. The deployment's settings are environment variables
  ([15 §4](15-deployment.md#4-configuration-and-secrets)).
- The full list of settings with their audience: [handbook: configuration](../handbook/configuration.md).
- The unit test `ServiceSettingsTests` checks that every provider, profile and price of the API equals the lab's.
- AI note: the cache key of an embedding or a chat response includes the endpoint, the model id, the dimensions, the
  prefix and every output-changing option ([02 §6](02-architecture.md#6-caching)). A profile in the API that differs
  from the lab's in any of these misses the cache: the import pays for the corpus again and the parity run reranks
  again. Keep the profiles equal.

## 6. Parity with the lab

The service must give the lab's numbers: first for retrieval (I14), then for answers (I15). Both checks run the lab's
evaluation twice in one report, in memory and through the API, and compare per query. Since I18 the lab asks as an
anonymous visitor: it reads the public corpus, whose pipeline, tool declarations and cache keys did not change
([12 §3](12-users-access.md#3-document-access)).

### Retrieval (I14)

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

### Answers (I15)

`lab eval answers -c evals/configs/recommended.json --api <url> -s dev [-t ...] -e EXP-M5 --label i15-parity` (FR-S10)
runs each configuration in memory (run `<name>`) and through `POST /api/ask` (run `<name>@api`), and scores and judges
both with the same code:

- The request is `{ question, method, language }`: the configuration's `answer.method` (`agent` or `rag`; other
  methods are refused, exit code 2), the golden language, the JSON form, no `books` and no `conversationId`. The service
  answers every parity question as the first turn of a new conversation, so no rewrite runs. For `method: rag` the
  service answers with `Pipeline:RagConfigFile` and reports its name (`baseline`), so the parity of RAG runs with
  `-c evals/configs/baseline.json`.
- The API run's context is rebuilt from the response's `passages`: a search passage is the lab's chunk of its
  `chunkId` (same edition and offsets) cut to the paragraphs of its `paragraphIds` (a piece shown before is left out, as
  the model saw it), a `read:<first>..<last>` passage is rebuilt from its paragraphs with `AgentContext.ReadPassage`,
  the function `read` itself uses. Every rebuilt passage is rendered and must equal the service's `text`, or the run
  stops (exit code 2: the API's index or editions differ). The trace comes from `steps` (rounds, the limit hit when the
  rounds reach `answer.steps` or the budget problem is there; the model calls by round and kind from
  `usage.modelCalls`, without per-call tokens, which the JSON does not have); the answer from `answer`, the valid and
  the invalid citations; tokens from `usage`; the times `model` / `answer`, `tools`, `retrieve` and `http` (round trip
  minus `totalMs`). The lab then checks the citations against the rebuilt context with its own `AnswerChecks` (a
  difference from the service's lists is a problem `api: the service's citation checks differ from the lab's`), and the
  metrics and the judge work as for an in-memory run.
- The in-memory run of a configuration runs first, the API run after it, so every answer the in-memory run made is in
  the cache when the service asks. A 429 of the service (`Answers:MaxConcurrent`) is asked again after 1, 2, … s; any
  other HTTP error stops the run (exit code 3). `--cold` is refused (exit code 2).
- The report gets an `API` header line, the run's `api` field (URL, method, the reported configuration) in the JSON,
  `contextHash` per query (SHA-256 of the passage block, every answer report since I15), and a section *API parity*:
  the queries with the same answer text, the same citations (valid and hallucinated, in order), the same context
  (passage ids and the hash), the same tool calls and the same metrics, then every query that differs with what
  differs. The lab refuses a service whose `configuration` (name, chunking, embedding, answer profile, prompt) differs
  from the run's, as the retrieval parity does.
- Acceptance: on dev, identical answers on every query, paired differences 0.00 for every answer metric. Because the
  service sends the lab's messages and tools (§4), the agent answers of EXP-12 and the in-memory run are cache hits; the
  rest of dev costs about $0.001 per query plus the judge (estimate first; the I15 budget is $0.30).
- Result of I15 (agent, `recommended.json`, dev, 183 queries, judge `claude-haiku`): **183 of 183 identical** in
  answer text, citations, context, tool calls and every metric; paired differences 0.00 [0.00, 0.00] for correctness,
  faithfulness, citation recall and both refusal rates (correctness 0.97 [0.94, 0.99] in both runs); the service made
  no provider call; [report](../../evals/reports/2026-12-22_EXP-M5_i15-parity.md). RAG through the API
  (`baseline.json`, `method: rag`, dev, 183 queries): 183 of 183 identical, correctness 0.94 [0.90, 0.98] in both,
  $0 (all dev RAG answers were cached); [report](../../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md). The first
  agent run, which answered 75 dev queries for the first time ($0.09, mostly the judge), had 177 of 183 identical:
  the 6 others each had a search whose text another language variant of the same question searched at the same time
  (the in-memory run answers 4 queries at once). Both missed the cache, both called the provider, the cache kept the
  last result: the in-memory run had used a query embedding or rerank answer that the cache no longer holds, and the
  service, reading the cache, got the other one (6 provider calls). A lab-side race of concurrent identical cache
  misses, not a service difference: the second run, with every answer cached, was identical on all 183 queries;
  [first report](../../evals/reports/2026-12-22_EXP-M5_i15-parity-first.md).

---

**Previous:** [08 — Research plan](08-research-plan.md) ·
**See also:** [ADR-0008](../adr/0008-service-architecture.md) · [ADR-0009](../adr/0009-vector-storage-pgvector.md) ·
[ADR-0010](../adr/0010-answers-api-streaming-conversations.md) · [I14 plan](../plan/iterations/I14-service-skeleton-search-api.md) ·
[I15 plan](../plan/iterations/I15-answers-api.md) · [02 — Architecture](02-architecture.md) · [05 — Retrieval](05-retrieval.md) ·
[06 — Answering](06-answering.md) · [Roadmap](../plan/roadmap.md)
