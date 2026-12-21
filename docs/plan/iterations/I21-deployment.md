# I21 — Containers and deployment

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I21 · ← [I20](I20-evaluation-ci.md) · [I22](I22-documentation-showcase.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I16, I19 |
| **Parallel with** | I22 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
The service runs from Docker images (API, Worker, web, PostgreSQL) with one compose file, behind a reverse proxy, with health checks, backups of the database, and a release workflow with a smoke test.

## Draft tasks
- [ ] Dockerfiles with `LABEL project=docsearch`, images `docsearch-api`, `docsearch-worker`, `docsearch-web`; compose `name: docsearch`; pinned third-party tags.
- [ ] Configuration and secrets for production; the AI cache in production (or not).
- [ ] Release workflow: build images, smoke test (Playwright) against the compose stack.
- [ ] Runbook: deploy, roll back, back up and restore.

## Result
_Filled in at the end of the iteration._
