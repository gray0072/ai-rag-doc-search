# Documentation

> [README](../README.md) › Docs

| Section | What is there |
|---|---|
| [Spec](spec/00-overview.md) | What the project is and how it works: corpus, chunking, retrieval, answering, evaluation, research plan, the [service](spec/09-service.md) (M5) |
| [Roadmap](plan/roadmap.md) | Iterations, status, dependencies; one [plan file](plan/iterations/) per iteration |
| [ADRs](adr/README.md) | Decisions with context and alternatives |
| [Web app](spec/10-web-app.md) (M5) | The chat with streamed steps and numbered citations, the reading pane and the library ([I16](plan/iterations/I16-chat-ui.md), [ADR-0011](adr/0011-web-app-stack.md)) |
| [Research summary](research/summary.md) | The recommended pipeline, decisions with numbers, cost, what transfers to documents at work (I13) |
| [Research findings](research/findings.md) | What the experiments showed, one line per conclusion, with links to reports |
| [Service](spec/09-service.md) (M5) | Data model, ingestion, search API, configuration ([I14](plan/iterations/I14-service-skeleton-search-api.md)); answers API with SSE progress, paragraphs, conversations ([I15](plan/iterations/I15-answers-api.md)); decisions [ADR-0008](adr/0008-service-architecture.md) (architecture), [ADR-0009](adr/0009-vector-storage-pgvector.md) (vector storage) and [ADR-0010](adr/0010-answers-api-streaming-conversations.md) (answers: streaming, conversations); proof of the port: the [parity report](../evals/reports/2026-12-21_EXP-M5_i14-parity.md) and the [HNSW report](../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md) (search), the [answer parity report](../evals/reports/2026-12-22_EXP-M5_i15-parity.md) (agent; [RAG](../evals/reports/2026-12-22_EXP-M5_i15-parity-rag.md)) and the [follow-up measurement](../evals/reports/2026-12-22_EXP-M5_i15-followups.md) |
| [Evaluation in CI](spec/14-evaluation-ci.md) (I20) | The golden set replayed offline in CI from a CI cache, gates by paired confidence intervals, sampling of live answers ([ADR-0014](adr/0014-evaluation-in-ci-cache-replay.md)); handbook: [how to change a model or a prompt safely](handbook/change-a-model-or-prompt.md) |
| [Documents](spec/11-documents.md) (M5) | Document versions, upload, incremental re-indexing by content hash, the job queue and the admin API ([I17](plan/iterations/I17-documents-reindexing.md)); decision [ADR-0012](adr/0012-documents-versions-job-queue.md); [retrieval parity](../evals/reports/2026-12-22_EXP-M5_i17-parity.md) and [answer parity](../evals/reports/2026-12-22_EXP-M5_i17-answer-parity.md) after the change |
| [Users and access](spec/12-users-access.md) (I18) | Sign-in with ASP.NET Core Identity and a cookie, the admin role, access lists per document (public, users, groups) enforced on every read path, conversations per owner, why the AI cache needs no access scope ([ADR-0015](adr/0015-users-and-document-access.md)) |
| [Observability](spec/13-observability.md) (I19) | One trace per answer, metrics, cost per answer and per day, budgets, feedback ([ADR-0013](adr/0013-observability-genai-traces.md)); [runbook](runbooks/observability.md): from a complaint to the model calls |
| [Deployment](spec/15-deployment.md) (I21) | Docker images, the compose stack behind Caddy, configuration and secrets, the release workflow with the stack smoke test ([ADR-0016](adr/0016-deployment-docker-compose.md)); [runbook](runbooks/deployment.md): deploy, roll back, back up and restore |
| [Models](research/models.md) | Candidate models, their exact ids and status on the owner's machine |
| [Prompt history](prompts/README.md) | Every prompt of the owner, one file per session |
| [Corpus](../data/books/README.md) | The books, their editions and sources |
| [Evaluations](../evals/README.md) | Golden set, configuration files, how to run an evaluation, metrics, [reports](../evals/reports/) |

---

**See also:** [README](../README.md) · [AGENTS.md](../AGENTS.md) · [Research plan](spec/08-research-plan.md)
