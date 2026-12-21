# I17 — Documents: upload, versions, incremental re-indexing

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I17 · ← [I16](I16-chat-ui.md) · [I18](I18-users-access-rights.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I14 |
| **Parallel with** | I16, I18 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
An administrator adds or replaces a Markdown document; only the paragraphs and chunks that changed are re-chunked and re-embedded, old versions stay citable until they are removed, and the index never serves a half-written document.

## Draft tasks
- [ ] Worker with a PostgreSQL job queue (FilmSearch ADR-0009 pattern): import, re-index, delete.
- [ ] Document versions; content hashes per paragraph and chunk; re-embed only new hashes; switch versions atomically.
- [ ] Admin endpoints: upload, list, status of jobs; validation of the Markdown format of spec 03.
- [ ] A changed embedding model or chunking: re-index side by side, then switch (as FilmSearch).
- [ ] Measure: time and cost of a one-paragraph change versus a full rebuild.

## Result
_Filled in at the end of the iteration._
