# I18 — Users and access rights per document

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I18 · ← [I17](I17-documents-reindexing.md) · [I19](I19-observability-cost.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I15, I17 |
| **Parallel with** | I19 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
Users sign in; each document has readers (users or groups); search, the agent's `search` and `read` tools and citations never show a document the user may not read. A leakage test suite proves it.

## Draft tasks
- [ ] Authentication (ASP.NET Core Identity with cookies, as FilmSearch ADR-0010) and groups.
- [ ] Document access lists; the filter inside the vector query (not after it, so the top k stays full).
- [ ] The agent's tools and the paragraph endpoint check access too; the answer cache key includes the access scope.
- [ ] Leakage suite: questions whose evidence is only in a hidden document must be refused, in every mode.
- [ ] Admin pages or endpoints to grant access.

## Result
_Filled in at the end of the iteration._
