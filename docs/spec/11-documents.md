# 11 — Documents, versions and jobs

> [Docs](../README.md) › [Spec](00-overview.md) › 11

How the service stores documents with versions, re-indexes only what changed, and runs imports in a job queue.
Milestone M5, iteration [I17](../plan/iterations/I17-documents-reindexing.md); decisions in
[ADR-0012](../adr/0012-documents-versions-job-queue.md); requirements FR-S15..S19 in [01](01-requirements.md#service).
It extends [09 — Service](09-service.md): the tables of 09 §2, the import of 09 §3 and the search of 09 §4.

## 1. Terms

| Term | Meaning |
|---|---|
| Document | An edition (`oz/en`) in the service: one row of `editions`. It has one or more versions. I18 hangs its access list on this row (`is_public` and the readers, [12 §3](12-users-access.md#3-document-access)): a new version keeps it. |
| Version | One content of a document: one row of `documents` (`edition`, `version` 1, 2, …) with its chapters, paragraphs, chunks and vectors. |
| Served version | The version that search, answers and citations use: `editions.served_document_id`. Every document has one. |
| Retired version | An older version. It is not searched, but its paragraphs stay readable (`?version=N`) until an administrator deletes it. |
| Origin | `corpus` (from the books folder, `data/books`) or `upload` (from `PUT /api/admin/documents/...`). |
| Job | A row of `jobs`: an import, upload, re-index or delete that a worker runs (§3). |

## 2. Data model

New and changed tables (schema `docs`, migration `I17_DocumentVersionsAndJobs`; the other tables are in 09 §2):

```mermaid
erDiagram
    EDITION ||--|{ DOCUMENT : "versions of"
    EDITION |o--|| DOCUMENT : serves
    DOCUMENT ||--o{ CHAPTER : has
    DOCUMENT ||--o{ PARAGRAPH : has
    DOCUMENT ||--o{ CHUNK : has
    CHUNK ||--o{ CHUNK_EMBEDDING : has
    JOB
```

| Table | Columns | Keys and indexes |
|---|---|---|
| `editions` (new) | `id`, `edition` (`oz/en`), `book`, `language`, `served_document_id` (the served version), `created_at`, `updated_at` | unique `edition`; FK `served_document_id` → `documents.id` (no action) |
| `documents` (changed) | as in 09 §2, plus `origin` (`corpus`, `upload`), `markdown` (the source text of the version; null only for rows of I14 until the next import fills it), `retired_at` (null for the served version) | unique (`edition`, `version`); FK `edition` → `editions.edition` (cascade) |
| `paragraphs` (changed) | plus `content_hash` (SHA-256 of the paragraph text) | |
| `chunk_embeddings` (changed) | no new column | new index (`model`, `dimensions`, `content_hash`) for the reuse of vectors (§4) |
| `jobs` (new) | `id`, `kind`, `target`, `state`, `trigger`, `parameters` (jsonb), `progress` (jsonb), `result` (jsonb), `error`, `attempts`, `worker_id`, `lease_id`, `queued_at`, `started_at`, `heartbeat_at`, `finished_at` | partial unique `ix_jobs_active_target` on `target` where `state IN ('queued', 'running')`; index (`state`, `queued_at`) |

- Chapters, paragraphs, chunks and vectors stay per version (as in I14), so an old version stays citable and the
  switch to a new version is one row update.
- Deleting a document (an `editions` row) deletes all its versions with everything below them (cascade).
- **Data migration**: the migration fills `paragraphs.content_hash` in SQL (`sha256` of the UTF-8 text), adds one
  `editions` row per edition that serves its latest version, and retires the other versions. A database of I14/I15
  keeps its rows and vectors; `markdown` is filled by the next import of the edition (§4, "ensure").

## 3. Jobs

Every write of documents is a job: `import` (the editions of the configuration from the books folder), `upload` (one
Markdown edition), `reindex` (the served documents with another configuration file, §5) and `delete` (a document, or
one retired version). The queue is the table `jobs`, after FilmSearch ADR-0009
([ADR-0012](../adr/0012-documents-versions-job-queue.md)):

- **Enqueue**: insert a `queued` row. The partial unique index allows **one active job per target** (`corpus` for
  imports, `reindex`, or the edition id for uploads and deletes). A second request for the same target gets the active
  job back and the API answers 409 (`importRunning` for the import, `jobActive` for the others) with its `jobId`.
- **Claim**: the worker takes the oldest job that is `queued`, or `running` with a heartbeat older than the lease
  (`Jobs:LeaseSeconds`, a lost worker), with `SELECT ... FOR UPDATE SKIP LOCKED`. The claim also takes a transaction
  advisory lock and skips when another job has a live lease: **one job runs at a time across all processes**, so two
  jobs never write rows of the same chunks at once. The job gets `running`, a new `lease_id`, `attempts + 1`.
- **Heartbeat**: while the job runs, the worker updates `heartbeat_at` every `Jobs:HeartbeatIntervalMs` (with its lease
  id). If the update finds another lease, the job was taken over: the worker cancels its run.
- **Finish**: `succeeded` with the result JSON (an import report, §4), or `failed` with the error text. A job claimed
  for the `Jobs:MaxAttempts`-th time and lost again is failed, not run again.
- **Shutdown**: a stopping worker puts its running job back to `queued` (the next start runs it again).
- **At least once**: a job can run twice (a lost lease). Every handler is idempotent: the indexer plans from the
  database (§4), so a repeated run writes nothing that is already there.

The worker (`JobWorker`) is a hosted service of the API process (`Jobs:RunWorker`, default true), not a separate
process: ADR-0012. A new job wakes it at once in the same process; other processes poll every `Jobs:PollIntervalMs`.

**The corpus import** keeps its I14 contract: on startup (`Ingestion:ImportOnStartup`) the API enqueues an `import`
job and runs it inline before it serves requests; `POST /api/admin/import` enqueues one, waits for it and returns its
report (409 `importRunning` while one is active, 500 `importFailed` with the error when it fails).

## 4. Versions and incremental indexing

The code is `DocumentIndexer` (`DocSearch.Infrastructure.Documents`), used by the import, upload and re-index jobs.

1. **Parse and hash**: the Markdown is parsed with the corpus parser (`EditionParser`, spec 03); the version hash is
   the I14 `content_hash` (header and normalized text).
2. **Plan** per edition:
   - No document: version 1, outcome `added`.
   - Same hash as the served version: no new version (`unchanged`); "ensure" its index of the configuration: chunks and
     vectors of the identity that are missing or stale are written (as in I14), and a missing `markdown` is filled.
   - Another hash: a new version `max(version) + 1`, outcome `updated`; the report lists the paragraph changes against
     the served version (`same`, `changed`, `added`, `removed`, by paragraph id and hash).
   - The import of the books folder **keeps an uploaded served version** (`keptUpload`): the books folder does not
     overwrite an administrator's version. It still ensures the index of that version.
3. **Chunk and enrich** the new version with the configuration (the lab's code, so chunk ids and texts are the lab's).
4. **Reuse vectors**: the key of a vector is (`model`, `dimensions`, `content_hash` of the exact embedded text). The
   indexer reads the stored vectors of these keys from `chunk_embeddings` (any version, any chunking) and copies them.
   Only texts without a stored vector go to the embedder (and the AI cache, then the provider). AI note: a vector
   depends only on the text and the model, so the chunk id, the version and the chunking are not in the key; this
   works also without the AI cache file (a container has none).
5. **Write** each version in its own transaction (inside the execution strategy): insert the `editions` row (new
   document), the version, its chapters, paragraphs, chunks and vectors, then retire the old served version and point
   `served_document_id` at the new one. **The switch is atomic**: readers see the old version or the new one, never a
   mix (PostgreSQL MVCC); a failure leaves the old version served.

The report (`ImportReport`, the result of the job) is the I14 report with the outcomes `added`, `updated`,
`unchanged`, `keptUpload`, the totals `documentsUpdated` and `embeddingsReused`, and per document `chunksKept`,
`embeddingsKept`, `embeddingsReused` and `changes`. The embedding usage (`texts`, `fromCache`, `providerRequests`,
`inputTokens`, `costUsd`) comes from the usage ledger as before.

Measured in I17 (`oz/en`, 1,109 paragraphs, 279 chunks, Gemini embeddings, AI cache off): one changed paragraph
re-embeds 1 chunk (181 tokens, $0.00003, job 5.9 s); a full rebuild embeds 279 chunks (58,557 tokens, $0.0088,
18.3 s). Details: [I17 Result](../plan/iterations/I17-documents-reindexing.md#result).

## 5. Served versions in search, answers and paragraphs

- **Search**: the vector query joins `editions` on `served_document_id`, so only served versions are searched; the index
  status counts only served versions (09 §3). The book filter accepts the books of the served documents (since I18:
  of the served documents the request may read, [12 §3](12-users-access.md#3-document-access)).
- **Editions in memory**: the agent's `read` tool, citations and chapter titles need the editions in memory.
  `ServedEditions` reads the served versions (a stamp of edition and version ids), parses their stored Markdown and
  keeps the parse while the stamp is the same; without Markdown (a row of I14) it reads the books folder. The search
  pipeline and the agents are rebuilt when the stamp changes, so a new version is answered from at once.
- **Paragraphs**: `GET /api/paragraphs/{id}` reads the served version; `?version=N` reads version N until it is
  deleted (400 `invalidVersion` below 1, 404 `paragraphNotFound` when it does not exist). The response has `version`
  and `served`.
- Conversation turns keep only the cited ids (09 §2): a stored turn resolves its citations against the served
  version. Storing the cited version is a follow-up.

### Another chunking or embedding model: side by side

`POST /api/admin/reindex` with another pipeline configuration file (the lab's format, checked like the service's
file) runs a `reindex` job: it ensures the index of that configuration's identity (chunking, model, dimensions) for
every served version. Its rows are written next to the served index; the search still filters by the service's own
identity, so nothing changes for users. The switch is the service's configuration: set `Pipeline:ConfigFile` to the
new file and restart. The rows of the old identity stay (they are a fast way back) and are dropped by SQL for now.
This is how FilmSearch changes its embedding model.

## 6. Admin API

Since I18 mapped in every environment and only for the role `admin`, like `POST /api/admin/import` and every other
`/api/admin` endpoint: 401 without a signed-in user, 403 for a user without the role
([12 §2](12-users-access.md#2-users-and-sign-in); I17 mapped them only in Development and `Testing`). Writes are jobs: the
endpoint validates, queues and answers **202** with the job and a `Location` to it, or with `?wait=true` **200** with
the finished job. Errors are Problem Details with a `code`.

| Method | Path | Description |
|---|---|---|
| GET | `/api/admin/documents` | The documents: edition, book, language, title, served version, origin, number of versions, `updatedAt`. |
| GET | `/api/admin/documents/{book}/{language}` | A document and its versions, newest first: version, `served`, origin, title, hash, `importedAt`, `retiredAt`, chapters, paragraphs, and the chunks and vectors of the service's identity. 404 `documentNotFound`. |
| PUT | `/api/admin/documents/{book}/{language}` | Upload the Markdown of the edition (body `text/markdown`, UTF-8, at most `Documents:MaxUploadBytes`, 5 MB): an `upload` job. 400 `invalidEdition` (book: lower-case letters, digits and `-`, at most 40 characters; language: two lower-case letters), `markdownRequired` (empty body), `invalidMarkdown` (not UTF-8, or breaks spec 03; with `line` and `reason`); 413 `documentTooLarge`; 409 `jobActive`. |
| DELETE | `/api/admin/documents/{book}/{language}` | Delete the document with all versions: a `delete` job. 404 `documentNotFound`. A corpus edition comes back with the next import. |
| DELETE | `/api/admin/documents/{book}/{language}/versions/{version}` | Delete one retired version. 404 `versionNotFound`; 409 `versionServed` for the served version. |
| POST | `/api/admin/reindex` | Body `{ "configFile": "evals/configs/x.json" }`: a `reindex` job (§5). 400 `invalidConfiguration` when the file cannot be loaded or checked. |
| GET | `/api/admin/jobs` | The latest 50 jobs. |
| GET | `/api/admin/jobs/{id}` | A job: `id`, `kind`, `target`, `state`, `trigger`, `attempts`, `queuedAt`, `startedAt`, `finishedAt`, `progress` (`{ stage, done, total }`), `result`, `error`. 404 `jobNotFound`. |

An upload of a new edition (a book that is not in the configuration) is searched and answered like the books, for
those who may read it (I18, below): the book filter accepts it, and the agent can read it. It is chunked and embedded with the service's configuration.

**Access (I18).** An upload that creates a document makes it **private**: only administrators read it until an
administrator makes it public or grants users or groups (`PUT /api/admin/documents/{book}/{language}/access`,
[12 §4](12-users-access.md#4-admin-api)). A document created by the corpus import is public. A new version of an
existing document keeps its access list. Until it is shared, the upload is in no other user's search, answers,
library or paragraphs.

## 7. Configuration

| Key | Default | Meaning |
|---|---|---|
| `Jobs:RunWorker` | `true` | Run the job worker in this process. |
| `Jobs:PollIntervalMs` | `1000` | How often an idle worker looks for jobs of other processes. |
| `Jobs:HeartbeatIntervalMs` | `2000` | How often a running job's heartbeat is written. |
| `Jobs:LeaseSeconds` | `60` | A running job without a heartbeat for this long is taken by another worker. |
| `Jobs:MaxAttempts` | `3` | Starts of a job before a lost job is failed. |
| `Documents:MaxUploadBytes` | `5242880` | The largest upload (5 MB; the largest book file, `jungle-book/ru`, is 0.47 MB). |

---

**Next:** [Roadmap](../plan/roadmap.md) ·
**See also:** [09 — Service](09-service.md) · [ADR-0012](../adr/0012-documents-versions-job-queue.md) · [Docs hub](../README.md)
