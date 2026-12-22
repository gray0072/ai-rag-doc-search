# I17 — Documents: upload, versions, incremental re-indexing

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I17 · ← [I16](I16-chat-ui.md) · [I18](I18-users-access-rights.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I14 |
| **Parallel with** | I16, I19, I20 |
| **Spec** | [11 Documents](../../spec/11-documents.md) (new), [09 Service](../../spec/09-service.md) (§2 data model, §3 ingestion, §4 search); [ADR-0012](../../adr/0012-documents-versions-job-queue.md) |
| **Requirements** | [FR-S15..S19](../../spec/01-requirements.md#service) |

## Goal
An administrator adds or replaces a Markdown document; only the paragraphs and chunks that changed are re-chunked and
re-embedded, old versions stay citable until they are removed, and the index never serves a half-written document.
The import of `data/books` goes through the same path, and search and answers stay identical to I15 (retrieval
parity on dev).

## You will learn
- **Incremental indexing by content hash**: a vector depends only on the exact text that was embedded and on the model
  (and its dimensions). So the key of a vector is `(model, dimensions, SHA-256 of the embedded text)`, not the chunk id
  or the document version. A new version re-embeds only chunks whose embedded text is new; every other vector is copied
  from the database. This is the same idea as the AI cache key ([02 §6](../../spec/02-architecture.md#6-caching)), but
  it works without the cache file (a container in production has none).
- **Atomic switch of a served version**: the new version is written next to the old one, and one row update in the same
  transaction makes it the served one. Readers (search, `read`, citations) see the old or the new version, never a mix
  (PostgreSQL MVCC).
- **A job queue in PostgreSQL** (`FOR UPDATE SKIP LOCKED`, a lease and heartbeats), as FilmSearch ADR-0009: why a table
  is enough at this size, and what at-least-once execution asks of a job (idempotence).
- **Side-by-side re-indexing**: a new chunking or embedding model is built next to the served index (other
  `chunking` / `model` values), then the service is switched to it by its configuration file; nothing is served
  half-built and the old index can be dropped later.
- **What a one-paragraph change costs** compared with a full rebuild of a book (time, embedding texts and tokens, USD).

## Design

```mermaid
flowchart LR
    ADM[Admin client] -->|PUT /api/admin/documents/book/lang| DM[Documents module]
    ADM -->|POST /api/admin/import| IM[Ingestion module]
    DM -->|validate Markdown spec 03| P[EditionParser]
    DM -->|enqueue| Q[(docs.jobs)]
    IM -->|enqueue + wait| Q
    W[JobWorker<br/>hosted service] -->|claim SKIP LOCKED| Q
    W --> IX[DocumentIndexer]
    IX -->|chunk, enrich| PF[PipelineFactory]
    IX -->|copy vectors by hash| DB[(documents, chunks,<br/>chunk_embeddings)]
    IX -->|embed new texts| EMB[IndexEmbedder + AI cache]
    IX -->|one transaction:<br/>rows + switch| ED[(docs.editions<br/>served_document_id)]
    S[SearchService] -->|served editions| SE[ServedEditions]
    SE --> ED
    S -->|vector query, served only| DB
```

- **Model** (spec 11 §2): a *document* is an edition (`oz/en`) with its versions. A new table `editions` holds the
  document itself (book, language, the served version `served_document_id`); I18 hangs its access list on this row.
  The I14 table `documents` keeps one row per version (`edition`, `version`, unique together), now with `origin`
  (`corpus` or `upload`), the source `markdown` and `retired_at`. Paragraphs get a `content_hash`. Chapters,
  paragraphs, chunks and embeddings stay per version, so old versions stay citable.
- **Jobs** (spec 11 §3, ADR-0012): table `jobs` (kind, target, state, JSON parameters / progress / result, error,
  attempts, worker id, lease id, heartbeat). A partial unique index allows one active job per target (`corpus`,
  `reindex`, or an edition id). The worker claims the oldest queued job (or one whose lease expired) with
  `FOR UPDATE SKIP LOCKED`, one job at a time across all processes (an advisory lock in the claim). The worker is a
  hosted service of the API (`Jobs:RunWorker`), not a separate process: decided in ADR-0012.
- **Kinds**: `import` (the editions of the configuration from the books folder; startup and `POST /api/admin/import`,
  which enqueues and waits, so its contract stays), `upload` (one Markdown edition), `reindex` (another configuration
  file, side by side), `delete` (a document or one retired version).
- **New version** (spec 11 §4): parse, hash; same hash as the served version: nothing to do. Else chunk and enrich the
  edition with the configuration, look up the vectors of the new chunks by `(model, dimensions, content_hash)` in
  `chunk_embeddings`, embed only the missing texts, then in one transaction insert the version, its chapters,
  paragraphs, chunks, copied and new vectors, and point `editions.served_document_id` at it.
- **Search**: the vector query joins `editions` on `served_document_id`, so it sees only served versions. The service's
  in-memory editions (agent `read`, citations, chapter titles) come from the served versions' Markdown in the database
  (`ServedEditions`), reloaded when the served set changes; the search pipeline and the agents are rebuilt then.
- **Paragraphs**: `GET /api/paragraphs/{id}` reads the served version; `?version=N` reads an older version until it
  is deleted.

## Tasks

### Step 1: docs and plan
- [x] Detailed plan (this file).
- [x] ADR-0012 (job queue, worker in the API process, versions and the switch, vector reuse by hash).
- [x] Spec 11 (documents, versions, jobs, admin API, re-indexing); links from spec 00 and spec 09; FR-S15..S19.

### Step 2: schema
- [x] `EditionRecord`, new columns, `JobRecord`; migration `I17_DocumentVersionsAndJobs` with the data migration of
  existing rows (one `editions` row per edition, served = the latest version; paragraph hashes in SQL).

### Step 3: indexer and jobs
- [x] `DocumentIndexer`: new version with vector reuse, ensure the index of a configuration for a served version.
- [x] `JobStore` (enqueue, claim, heartbeat, finish), `JobWorker` (hosted service), job handlers.
- [x] The corpus import through the queue (startup and `POST /api/admin/import`).

### Step 4: served versions in search and answers
- [x] Vector query and index status over served versions only; `ServedEditions`; `SearchService` and `AnswerService`
  rebuild when the served set changes.
- [x] `GET /api/paragraphs/{id}?version=`.

### Step 5: admin API
- [x] Documents module: upload (Markdown validation as Problem Details), list, read with versions, delete a document or
  a version, re-index, jobs.

### Step 6: tests
- [x] Integration tests: versions and reuse (a one-paragraph change embeds only the changed chunks), atomic switch,
  old version citable, upload validation, delete, side-by-side re-index, jobs (409, lease), the existing tests green.

### Step 7: measurement and parity
- [x] Own PostgreSQL container `docsearch-i17-postgres`, the API on port 5290: retrieval parity on dev (183 queries).
- [x] With the AI cache off: a one-paragraph change of `oz/en` versus a full rebuild of `oz/en` (time, texts, tokens,
  USD).

### Step 8: Result
- [x] Result, README, AGENTS.md, findings, roadmap.

## Out of scope
- Users, access lists and an admin guard other than "Development and Testing only" (I18).
- A separate Worker process and its container image (ADR-0012: the queue allows it later without changes).
- Formats other than the Markdown of spec 03 (PDF, DOCX).
- Serving an older version again (rollback): delete the newer version's document or upload the old content again.
- Dropping the rows of an old chunking or model (follow-up; SQL for now).
- Storing the cited version in conversation turns (a stored turn resolves its citations against the served version).

## Acceptance criteria
- [x] A one-paragraph change of a book re-embeds only the chunks whose embedded text changed (test with the fake
  provider; measured with the real one), and the report says how many vectors were copied and how many embedded.
- [x] The switch is atomic: search never returns chunks of a version that is not served (test); the old version's
  paragraphs resolve with `?version=` until the version is deleted.
- [x] Upload validation: a file that breaks spec 03 gets 400 Problem Details with `code`, `line` and `reason`.
- [x] Jobs: one active job per target (409), a job of a lost worker is claimed again, startup and admin import go
  through the queue; `POST /api/admin/import` keeps its I14 contract.
- [x] Side-by-side: a re-index job with another configuration writes its rows without touching the served search.
- [x] Retrieval parity on dev through the API: 183 of 183 identical.
- [x] Measurement in the Result: one-paragraph change versus full rebuild of one book.
- [x] Build (warnings are errors), format and all tests green; cloud spend under **$0.20**.

## Open questions
- A Worker process or a hosted service? Decided in ADR-0012: a hosted service of the API; the queue does not depend on it.
- How are vectors reused? Decided: by `(model, dimensions, content_hash)` of the embedded text, read from any stored
  row and written again as rows of the new chunks; the chunking is not part of the key, because the vector does not
  depend on it.
- What does the corpus import do with an edition whose served version was uploaded? Decided: it keeps the upload (the
  books folder does not overwrite an administrator's version); it still makes sure its index is complete.

## Result

Done on 2026-12-22 (session S18).

**What was built**
- Schema (migration `20261222144129_I17_DocumentVersionsAndJobs`): table `editions` (the document; `served_document_id`),
  `documents` gets `origin`, `markdown`, `retired_at`; `paragraphs.content_hash`; index (`model`, `dimensions`,
  `content_hash`) on `chunk_embeddings`; table `jobs` with the partial unique index `ix_jobs_active_target`. The
  migration moves an I14/I15 database in SQL: paragraph hashes, one `editions` row per edition (latest version
  served), older versions retired (tested by migrating a database to I15, adding two versions, then migrating on).
- Jobs (`Infrastructure/Jobs`): `JobStore` (enqueue, claim with `FOR UPDATE SKIP LOCKED` and an advisory lock, one
  running job across processes, heartbeat, finish, release), `JobWorker` (hosted service, lease and heartbeat,
  cancels a run whose lease was taken), handlers for `import`, `upload`, `reindex`, `delete`.
- Indexing (`Infrastructure/Documents/DocumentIndexer`): versions, paragraph changes, vector reuse by hash, write and
  switch in one transaction, "ensure" for an unchanged version and for another identity (side by side).
  `BookImporter` is now the `import` job handler; startup and `POST /api/admin/import` go through the queue.
- Served versions: `VectorQuery` joins `editions`, `IndexStatus` counts served versions, `ServedEditions` parses the
  served Markdown; `SearchService` and `AnswerService` rebuild their pipeline and agents when the served set changes.
  `GET /api/paragraphs/{id}?version=N`, with `version` and `served` in the response.
- Admin API (`Api/Modules/Documents`): list, read with versions, upload (`PUT`, Markdown validation with `line` and
  `reason`), delete a document or a retired version, re-index, jobs (spec 11 §6).
- Docs: [spec 11](../../spec/11-documents.md), [ADR-0012](../../adr/0012-documents-versions-job-queue.md),
  FR-S15..S19, spec 00 and 09 links, README, AGENTS.md, findings.

**Numbers**
- One-paragraph change versus full rebuild of `oz/en` (own container `docsearch-i17-postgres`, API alone on port
  5290, `AI__CachePath=:memory:` so every text that is not reused goes to the provider; Gemini embedding through
  OpenRouter). The change: one sentence appended to `oz/en/c12/p020`.

  | | Texts embedded | Provider requests | Input tokens | USD | Job time |
  |---|---|---|---|---|---|
  | One changed paragraph (version 2) | 1 | 1 | 181 | $0.000027 | 5.9 s |
  | Full rebuild (document deleted, uploaded again) | 279 (1 from the in-memory cache) | 5 | 58,557 | $0.0088 | 18.3 s |

  The report of the change: paragraphs 1,108 same, 1 changed; 279 chunks, 278 vectors reused. The 5.9 s of the small
  change are chunking and enrichment of the whole book, the lookup of 279 hashes and the write of a full version (279
  chunks with copied vectors), not the embedding call. With the AI cache on, both are $0 for texts the cache
  has seen.
- Fresh database, startup import job with the shared AI cache: 3 documents added, 930 chunks, 930 cache hits, $0, 10 s.
- Parity on dev through the API on port 5290: retrieval 183 of 183 identical (recall@B2000 0.94, MRR 0.91;
  [report](../../../evals/reports/2026-12-22_EXP-M5_i17-parity.md)); answers (agent, no judge) 183 of 183 identical
  in text, citations, context, tool calls and metrics
  ([report](../../../evals/reports/2026-12-22_EXP-M5_i17-answer-parity.md)); all cache hits, $0.
- Tests: 538 before, 547 after (9 new integration tests in `DocumentsTests`; ingestion, smoke and paragraphs tests
  changed for versions, the new tables and `?version=`).
- Cloud spend: about $0.009 (the full rebuild of `oz/en` and the one-paragraph change, both without the cache).

**Deviations and decisions**
- The worker is a hosted service of the API (`Jobs:RunWorker`), not a separate project: ADR-0012. A Worker process
  can run the same `JobWorker` later; the queue does not change.
- `JobQueue` became `JobStore` (analyzer CA1711: a type name must not end in `Queue` unless it is a collection).
- Vectors are reused by reading the stored rows of the needed hashes and inserting them as rows of the new chunks (in
  the same write as the new vectors), not by `INSERT ... SELECT`: the write is one code path for new and reused vectors.
- The import report's outcome `replaced` is now `updated` (a new version); new outcome `keptUpload`, new totals
  `documentsUpdated` and `embeddingsReused`. A failed admin import answers 500 `importFailed` with the job's error (before, the exception went to the
  default error handler).
- `Directory.Packages.props` pins `YamlDotNet` 18.1.2: the restore failed with NU1903 (advisory GHSA-r5w3-c3gf-w53h)
  on 18.1.0, which the Aspire AppHost packages bring in transitively. No other new package.
- Citations of `POST /api/ask` and stored turns do not carry a version: they resolve against the served version.

- Merge with I16 (built in parallel): I16's `LibraryReader` (`GET /api/books`, `GET /api/chapters/{id}`) read the
  latest version of an edition; at the merge it was changed to read the served version (`editions.served_document_id`),
  like `ParagraphReader`.

**Follow-ups**
- Store the cited version in turns and in the ask response's citations (I16's reading pane could then show an old
  version's text).
- An endpoint or job to drop the rows of an old identity (chunking or model) after a side-by-side switch.
- I18: the access list hangs on `editions.id`; the filter goes into `VectorQuery` (next to the `editions` join),
  `ServedEditions` (the agent's `read`) and `ParagraphReader`.
- I21: no worker image is needed; a second API replica is safe (one job at a time across processes), or set
  `Jobs:RunWorker=false` on all but one.

### Review (S18)

The review after the merge of I16–I22 found that `DocumentIndexer` counted its embedding usage from a mark in the
service's shared `AiUsageLedger`: a search running at the same time with the same embedding profile was counted into
the index run, and the service's ledger kept every AI call of the process (it only grew). Fixed: the run counts its
calls in an I19 `AiUsageScope` (async flow only), and the service's ledger keeps no entries (`keepEntries: false`; the
metrics and the scopes still get every entry).

---

**Previous:** [I16](I16-chat-ui.md) · **Next:** [I18](I18-users-access-rights.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 11: documents](../../spec/11-documents.md) · [ADR-0012](../../adr/0012-documents-versions-job-queue.md) · [Roadmap](../roadmap.md)
