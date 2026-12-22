# ADR-0012 — Documents with versions, incremental re-indexing by text hash, a job queue in PostgreSQL run inside the API

> [Docs](../README.md) › [ADRs](README.md) › ADR-0012

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I17

## Context
Until I17 the service had one way to change its index: the import of the books folder, run in the API process, which
replaced a changed document as a whole (delete with cascade, insert, embed every chunk again; I14, spec 09 §3). I17 adds
documents that an administrator uploads, and needs:

- a new version of a document must not re-embed what did not change (embedding calls cost money and time);
- search and answers must never see a half-written document, and old versions must stay citable (a stored answer cites
  `oz/en/c12/p020`; after an edit that paragraph may say something else);
- long work (an import, a re-index with another model) must not run inside an HTTP request, must survive a restart and
  must not run twice at the same time;
- a new chunking or embedding model is built next to the served index and switched to when it is complete;
- I18 hangs an access list on a document, so the document needs a row that stays when its content changes.

Constraints: one developer, PostgreSQL is the only database ([ADR-0008](0008-service-architecture.md),
[ADR-0009](0009-vector-storage-pgvector.md)), a small corpus (930 chunks, an import takes seconds), and FilmSearch has
solved the queue already ([FilmSearch ADR-0009](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0009-job-queue-in-postgresql.md)).

## Options

**Versions and the switch**
1. **Replace in place** (I14): no versions; a delete and insert in one transaction. Simple, but old citations break and
   everything is embedded again.
2. **A version per content, a pointer to the served one.** The I14 table `documents` already has `(edition, version)`;
   a new table `editions` is the document itself, with `served_document_id`. A new version is written next to the old
   one and the pointer moves in the same transaction. Old versions stay until deleted.
3. **A `served` flag on each version** (partial unique index): no new table, but nothing for an access list to hang on,
   and two rows change at a switch.

**What is re-embedded**
1. Every chunk of a changed document (I14), relying on the AI cache file for unchanged texts. The cache is a local file
   of the lab; a container in production has none, so it would pay again.
2. **Chunks whose embedded text is new**, found by `(model, dimensions, SHA-256 of the exact embedded text)` in
   `chunk_embeddings`; the vector is copied from the stored row.
3. A diff of paragraphs, re-chunking only changed chapters. More code; the chunker is cheap and deterministic, so
   re-chunking the whole document and comparing hashes finds the same chunks.

**Where jobs run**
1. **A job table in PostgreSQL, claimed with `FOR UPDATE SKIP LOCKED`** (FilmSearch ADR-0009): queue and status in one
   row, transactional with the data, no new container.
2. Hangfire / Quartz, or a broker (RabbitMQ): more infrastructure, hides what the project wants to learn.
3. **The worker as a separate process** (`DocSearch.Worker`, as FilmSearch I16) versus **a hosted service of the API**.

## Decision
- **Versions** (option 2). `editions` (one row per edition, `served_document_id`, I18's anchor for access lists) and
  `documents` (one row per version: `origin` `corpus` or `upload`, the source `markdown`, `retired_at`). A new version
  is written with its chapters, paragraphs (with `content_hash`), chunks and vectors, and `served_document_id` points at
  it, all in one transaction. The vector query joins `editions` on `served_document_id`, so search sees the old or the
  new version, never a mix (MVCC). Old versions keep all their rows and are read with `GET /api/paragraphs/{id}?version=N`
  until an administrator deletes them; the served version cannot be deleted alone (`ON DELETE NO ACTION`).
- **Re-embedding** (option 2). The key of a vector is the hash of the exact text that was embedded and the model: the
  same key as the AI cache, but stored in the database, so it works without the cache file. The chunking is not part of
  the key: a vector does not depend on how the text was cut, so a new chunking reuses every chunk whose text it keeps.
  The whole document is chunked again (milliseconds) and only texts with no stored vector go to the embedder.
- **Jobs** (option 1, as FilmSearch). Table `jobs` (kind, target, state, JSON parameters, progress and result, error,
  attempts, worker id, lease id, heartbeat). A partial unique index allows one active job per target (`corpus`,
  `reindex`, or an edition id): the endpoints answer 409. Unlike FilmSearch, jobs run **one at a time across all
  processes**: the claim takes a transaction advisory lock and skips while a job with a live lease runs. Versions of a
  document and side-by-side indexes are then never written by two jobs at once, which keeps version numbers and the
  vector reuse simple; at this corpus size a job takes seconds. The lease (60 s), heartbeats (2 s), at most 3 attempts
  and the release on shutdown are FilmSearch's rules. A handler that throws fails the job at once (the error is stored);
  only a job of a lost worker is run again, which is safe because every job is idempotent by content hash.
- **The worker is a hosted service of the API** (`JobWorker`, `Jobs:RunWorker`, default on), not a separate process.
  Reasons: an import of this corpus takes 5–20 s and an upload a few seconds, so it does not compete with requests in a
  way that matters; the API holds the in-memory state that must follow a switch (the parsed editions of the agent's
  `read` tool and the citations), and one process keeps I21's deployment to one image. The queue does not depend on it:
  the API finds a switch by reading the served versions (`ServedEditions`, one small query per search), not by an
  in-process signal, so a separate Worker process can take over later by turning `Jobs:RunWorker` off in the API.
- **Side-by-side re-index** (as FilmSearch spec 08 "Reindex for a new model"): a `reindex` job writes the chunks and
  vectors of another configuration file under its own `chunking` and `model` values for every served version; search
  keeps filtering by the service's configuration. The switch is a change of `Pipeline:ConfigFile` and a restart, when the
  new index is already complete. Dropping the old rows is left to SQL for now.
- **The books folder and uploads**: the corpus import (startup in Development, `POST /api/admin/import`) adds new
  editions and new versions of changed files, but keeps a served version that was uploaded: the folder does not overwrite
  an administrator's version.

## Consequences
- Easier: a one-paragraph change of *The Wonderful Wizard of Oz* embeds 1 text (181 tokens, $0.00003, 5.9 s) instead
  of 279 texts (58,557 tokens, $0.0088, 18.3 s) with the AI cache off (I17 measurement); old citations resolve; an
  upload or an import is a job with a status; I18 has a row for its access list.
- Harder: the database keeps every version's chunks and vectors until they are deleted (about 3.4 MB of vectors per
  version of *Oz*); paragraph ids are positional (spec 03), so an inserted paragraph renumbers the rest of its chapter
  and old citations of those ids point at other text in the served version (they still resolve with `?version=`); a
  stored conversation turn does not record the version it cited.
- Watch: the per-search read of the served versions (one query of a few rows); a job longer than the lease must keep
  its heartbeats (they run on a timer, so only a blocked process loses the lease); the job table grows by a few rows a
  day.
- Reversal: the store (`JobStore`) and the worker (`JobWorker`) are small; a broker or a separate Worker replaces them
  without changing the handlers. Turning versions off is an upload policy that deletes the retired version after the
  switch.

---

**Previous:** [ADR-0010](0010-answers-api-streaming-conversations.md) · **See also:** [Spec 11](../spec/11-documents.md) ·
[I17 plan](../plan/iterations/I17-documents-reindexing.md) · [All ADRs](README.md) · [Docs hub](../README.md)
