# Architecture Decision Records

> [Docs](../README.md) › ADRs

Short records of important decisions: context, decision, consequences. A new decision gets the next number. A changed
decision gets a new ADR that supersedes the old one (the old one is kept, with status `Superseded by ADR-XXXX`).

Template: [0000-template.md](0000-template.md).

| ADR | Title | Status |
|---|---|---|
| [0001](0001-dotnet-and-meai.md) | .NET 10 and Microsoft.Extensions.AI, the FilmSearch stack | Accepted |
| [0002](0002-research-lab-first.md) | A console research lab with in-memory indexes first, the service later | Accepted |
| [0003](0003-corpus-public-domain-editions.md) | Corpus: public-domain editions only, English originals as evidence | Accepted |
| [0004](0004-ai-cache-sqlite.md) | On-disk AI cache in one SQLite file | Accepted |
| [0005](0005-research-baseline-cloud-embedding.md) | Research baseline on a cloud embedding model, a local model as the offline default | Accepted |
| [0006](0006-llm-listwise-reranking.md) | LLM listwise reranking in the research baseline; no hybrid search, no book routing | Accepted |
| [0007](0007-recommended-pipeline.md) | Recommended pipeline: baseline retrieval with agent answers; single-shot RAG stays the research baseline | Accepted |
| [0008](0008-service-architecture.md) | Service architecture: a modular monolith next to the lab, one shared pipeline library | Accepted |
| [0009](0009-vector-storage-pgvector.md) | Vector storage in pgvector: exact scan by default, an HNSW index on halfvec behind a setting | Accepted |
| [0010](0010-answers-api-streaming-conversations.md) | Answers API: SSE progress events, the answer as one event, conversations by question rewriting, RAG from a second measured file | Accepted |
| [0011](0011-web-app-stack.md) | Web app: a Vite + React single-page app with the FilmSearch stack, hand-written API types, a stub API for tests | Accepted |
| [0012](0012-documents-versions-job-queue.md) | Documents with versions, incremental re-indexing by text hash, a job queue in PostgreSQL run inside the API | Accepted |
| [0013](0013-observability-genai-traces.md) | Observability: GenAI traces inside the cache, cost stored with the trace id, no Langfuse container | Accepted |
| [0014](0014-evaluation-in-ci-cache-replay.md) | Evaluation in CI: offline replay of the golden set from a CI cache in a release asset, gates by paired confidence intervals | Accepted |
| [0015](0015-users-and-document-access.md) | Users and access per document: Identity with cookies, access lists per edition, the filter inside the vector query, no access scope in the AI cache keys | Accepted |
| [0016](0016-deployment-docker-compose.md) | Deployment: Docker Compose on one host, Caddy at the edge, the AI cache in a volume, a smoke test on the offline CI cache | Accepted |

---

**See also:** [Spec](../spec/00-overview.md) · [Roadmap](../plan/roadmap.md) · [Guide](../guide/README.md) ·
[Research summary](../research/summary.md) · [Docs hub](../README.md)
