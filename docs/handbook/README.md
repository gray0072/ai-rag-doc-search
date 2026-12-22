# Handbook: what DocSearch can do and who controls it

> [Docs](../README.md) › Handbook

The handbook describes the running system: its capabilities, and where each one is used or controlled. It has one page
per role, from non-technical to technical. The [guide](../guide/README.md) explains *why* the system works this way (the
13 experiments behind each choice); the [journal](../journal/README.md) tells *how* it got there, iteration by
iteration. The [spec](../spec/00-overview.md) is the source of truth for behavior; the handbook points into it.

## Roles

| Role | Technical level | Page | Covers |
|---|---|---|---|
| Reader | none | [Reader guide](reader.md) | Asking in the web app, citations and the reading pane, the library, sign-in, follow-ups, languages, what "the books do not answer this question" means |
| Product owner / manager | low | [Product owner guide](product-owner.md) | Capabilities and limits, quality and cost numbers, levers that need no code, what to watch |
| Administrator | medium | [Administrator guide](administrator.md) | Documents and versions, uploads, re-indexing, jobs, users, groups, access lists, usage and feedback, the admin API |
| Operator / DevOps | high | [Operator guide](operator.md); runbooks: [deployment](../runbooks/deployment.md), [observability](../runbooks/observability.md) | AppHost or compose, deploy and roll back, backup, secrets, traces, budgets, incidents |
| Developer | high | [Developer guide](developer.md); [local setup](local-setup.md) | Setup, code map, conventions, tests, adding a feature, pitfalls |
| AI engineer | high | [AI engineer guide](ai-engineer.md); [change a model or a prompt](change-a-model-or-prompt.md); [evaluations](../../evals/README.md) | Profiles and models, prompts and their versions, the AI cache, the lab and the harness, evaluation in CI, the safe change process |
| — | reference | [Configuration reference](configuration.md); [local setup](local-setup.md) | Every setting, its default, where to set it, who changes it |

## Capabilities at a glance

Where each capability lives and who controls it. "Config" means the API's `appsettings.json` /
`appsettings.Development.json`, user secrets locally, or environment variables (`Section__Key`) in the compose stack.
"Pipeline file" means a configuration file in `evals/configs/` (the lab's format; the service runs
`recommended.json`).

| Capability | Reader | Product owner | Administrator | Operator | Developer | AI engineer | Where |
|---|---|---|---|---|---|---|---|
| Ask a question, get an answer with numbered citations (en, ru, sv) | uses | decides scope | — | — | builds | tunes | Web: Ask; `POST /api/ask` ([spec 09 §4](../spec/09-service.md#4-api)) |
| Agent or single-shot RAG answers | chooses per question | decides default | — | — | — | measures | Web: method option; pipeline files `Pipeline:ConfigFile`, `Pipeline:RagConfigFile` |
| Steps while the agent works (searches, reads) | sees | — | — | — | builds | reads | Web: steps list; SSE events of `POST /api/ask` |
| Reading pane and reader: a citation in its chapter | uses | — | — | — | builds | — | Web: chips, Sources, `/read/...`; `GET /api/chapters/{id}` ([spec 10 §5](../spec/10-web-app.md#5-reading-pane)) |
| Library of the books | uses | — | sees what is served | — | builds | — | Web: Library; `GET /api/books` |
| Conversations and follow-ups | uses | — | reads all owners' | — | builds | measures rewrites | Web: conversation list; `/api/conversations`; config `Answers:HistoryTurns` |
| Accounts and sign-in | uses | decides who may register | — | sets `ALLOW_REGISTRATION` | builds | — | Web: Sign in; `/api/auth/*`; config `Auth:AllowRegistration` ([spec 12](../spec/12-users-access.md)) |
| Rating an answer (up / down) | through the API | reads ratings | reads ratings | — | — | turns patterns into tests | `POST /api/conversations/{id}/turns/{turn}/feedback`; `GET /api/admin/feedback` ([spec 13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback)) |
| Documents, versions, uploads, deletes | — | — | manages | — | — | — | `/api/admin/documents/...` ([spec 11 §6](../spec/11-documents.md#6-admin-api)); config `Documents:MaxUploadBytes` |
| Re-import of the corpus, re-index with another pipeline file | — | — | runs | — | — | prepares the file | `POST /api/admin/import`, `POST /api/admin/reindex` |
| Background jobs (import, upload, re-index, delete) | — | — | follows | tunes | — | — | `/api/admin/jobs`; config `Jobs:*` |
| Users, groups, access list per document | — | decides policy | manages | — | — | — | `/api/admin/users`, `/api/admin/groups`, `/api/admin/documents/{book}/{language}/access` ([spec 12 §4](../spec/12-users-access.md#4-admin-api)) |
| Admin account | — | — | uses | sets the secret | — | — | `Auth:Admin:Email`, `Auth:Admin:Password` (secret) |
| Daily budgets in USD (service, client) | may hit 429 | decides | reads usage | sets | — | — | Config `Budgets:*`; `GET /api/admin/usage` |
| Guardrails of one answer (rounds, tokens, time, concurrency) | may hit 429 / 504 | — | — | sets | — | sets | Config `Answers:*` |
| Cost per answer, traces, metrics | — | reads | reads | watches | — | reads | Aspire dashboard; turn columns `paid_usd`, `trace_id` ([runbook](../runbooks/observability.md)) |
| AI provider, models, prices | — | — | — | sets keys | — | chooses | Config `AI:*` in the API **and** the lab ([AI engineer guide](ai-engineer.md#profiles-and-models)) |
| Prompts and their versions | — | — | — | — | — | changes | `src/DocSearch.AI/Prompts/<name>.vN.md`, named in pipeline files |
| Vector search: exact or HNSW | — | — | — | sets | — | measures | Config `Search:VectorIndex`, `Search:HnswEfSearch` ([ADR-0009](../adr/0009-vector-storage-pgvector.md)) |
| Quality measurement: harness, CI replay, live sampling | — | reads | — | — | keeps CI green | runs | `lab eval ...`, CI job `eval` ([spec 14](../spec/14-evaluation-ci.md)) |
| Deploy, roll back, backup, restore | — | — | — | runs | — | — | `deploy/` scripts, release workflow ([runbook](../runbooks/deployment.md)) |

Each role page explains its rows in detail. Every setting named here, with its default and who changes it, is in the
[configuration reference](configuration.md); every command to run the system locally is on the
[local setup page](local-setup.md).

## Pages

- [Reader guide](reader.md)
- [Product owner guide](product-owner.md)
- [Administrator guide](administrator.md)
- [Operator guide](operator.md)
- [Developer guide](developer.md)
- [AI engineer guide](ai-engineer.md)
- [Local setup](local-setup.md)
- [Configuration reference](configuration.md)
- [How to change a model or a prompt safely](change-a-model-or-prompt.md)

---

**See also:** [Guide](../guide/README.md) · [Journal](../journal/README.md) · [Spec](../spec/00-overview.md) ·
[Learning path](../learning-path.md) · [Docs hub](../README.md)
