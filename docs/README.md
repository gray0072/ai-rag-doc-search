# DocSearch documentation

> [README](../README.md) › Docs

DocSearch is a learning project about RAG over long documents, research first: thirteen measured experiments over three
public-domain books, then the recommended pipeline as a service. Its documentation has three parts for three kinds of
questions, plus the reference material they all link to. The same Markdown is the
[website](https://gray0072.github.io/ai-rag-doc-search/).

```mermaid
flowchart LR
    R[README<br/>what it is, quick start] --> HUB{{Docs hub}}
    HUB --> G[Guide<br/><i>why</i><br/>13 experiments, one decision per chapter]
    HUB --> J[Journal<br/><i>what really happened</i><br/>plan vs fact, problems, fixes]
    HUB --> H[Handbook<br/><i>what it can do, who controls what</i><br/>a page per role]
    HUB --> REF[Reference<br/>spec, ADRs, research, plan,<br/>runbooks, reports, prompts]
    G <--> J
    G <--> H
    J <--> REF
    G --> REF
    H --> REF
```

| Part | Question it answers | Read it when |
|---|---|---|
| [Guide](guide/README.md) | *Which RAG decisions pay off on long documents, and why?* Each chapter: the question, the hypothesis, the measurement, what failed, the decision. | You build RAG, or want to know why the pipeline looks like it does. |
| [Journal](journal/README.md) | *What actually happened?* Every iteration's plan next to the fact: what was built, what went wrong, how it was fixed. | You want real problems and solutions, or the history of a decision. |
| [Handbook](handbook/README.md) | *What can the system do, and where is it controlled?* One page per role, from non-technical to technical. | You use, own, run, change or tune the system. |
| Reference | *What exactly is specified, decided and measured?* | You need the precise contract or a number's source. |

## Start by role

| You are… | What you get | Start with | Then |
|---|---|---|---|
| **Learner** (the main audience) | RAG and AI engineering on a complete, measured example | [Learning path](learning-path.md) | [Guide](guide/README.md), [Journal](journal/README.md) |
| **AI engineer** | Models, profiles, prompts, the AI cache, the evaluation harness, evaluation in CI | [Handbook: AI engineer](handbook/ai-engineer.md) | [Guide ch. 2: evaluation method](guide/02-evaluation-method.md), [Evaluations](../evals/README.md), [change a model or a prompt](handbook/change-a-model-or-prompt.md) |
| **Developer** | Setup, architecture, code map, conventions, tests | [Handbook: developer](handbook/developer.md) | [Local setup](handbook/local-setup.md), [Architecture](spec/02-architecture.md), [AGENTS.md](../AGENTS.md) |
| **Operator / DevOps** | AppHost or compose, deploy, roll back, back up, traces, budgets, incidents | [Handbook: operator](handbook/operator.md) | [Deployment runbook](runbooks/deployment.md), [observability runbook](runbooks/observability.md) |
| **Administrator** | Documents and versions, uploads, re-indexing, jobs, users, groups, access lists | [Handbook: administrator](handbook/administrator.md) | [Spec 11: documents](spec/11-documents.md), [spec 12: users and access](spec/12-users-access.md) |
| **Product owner** | What it can do, its limits, quality and cost numbers, the levers | [Handbook: product owner](handbook/product-owner.md) | [Research summary](research/summary.md), [Guide ch. 15: cost](guide/15-cost.md) |
| **Reader** (using the web app) | How to ask, read citations, browse the books, sign in | [Handbook: reader](handbook/reader.md) | — |

## Start by question

| Question | Answer |
|---|---|
| How do I run it on my machine? | [README quick start](../README.md#quick-start), then [local setup](handbook/local-setup.md) |
| What did the research find, in one page? | [Research summary](research/summary.md), [findings](research/findings.md) |
| How is quality measured, and why should I trust a number? | [Guide ch. 2: evaluation method](guide/02-evaluation-method.md), [spec 07](spec/07-evaluation.md), [evaluations](../evals/README.md) |
| How should I cut long documents into chunks? | [Guide ch. 3: chunking](guide/03-chunking.md) |
| Which embedding model, and is a local one good enough? | [Guide ch. 4: embeddings](guide/04-embeddings.md), [models](research/models.md) |
| Do hybrid search and rerankers help? | [Guide ch. 5](guide/05-hybrid-search-and-routing.md), [ch. 6](guide/06-rerankers.md), [ADR-0006](adr/0006-llm-listwise-reranking.md) |
| How do answers stay grounded, and how is "the book does not say" decided? | [Guide ch. 7: grounded answers](guide/07-grounded-answers.md), [spec 06](spec/06-answering.md) |
| Is RAG needed when a book fits into the context window? | [Guide ch. 10: RAG versus long context](guide/10-long-context.md) |
| How do Russian and Swedish questions work? | [Guide ch. 11: cross-lingual](guide/11-cross-lingual.md) |
| When is an agent worth its cost? | [Guide ch. 12: agents](guide/12-agents.md), [ch. 13: the final combination](guide/13-final-combination.md), [ADR-0007](adr/0007-recommended-pipeline.md) |
| How does the service prove it gives the lab's numbers? | [Guide ch. 14: from the lab to a service](guide/14-from-lab-to-service.md), [spec 09 §6](spec/09-service.md) |
| What does an answer cost, and how is spending capped? | [Guide ch. 15: cost](guide/15-cost.md), [spec 13](spec/13-observability.md), [handbook: product owner](handbook/product-owner.md#cost-and-speed) |
| Which setting controls what, and what is its default? | [Configuration reference](handbook/configuration.md) |
| Who may read which document, and can the cache leak it? | [Spec 12](spec/12-users-access.md), [ADR-0015](adr/0015-users-and-document-access.md) |
| A user complains about an answer. How do I see what happened? | [Observability runbook](runbooks/observability.md) |
| How do I change a model or a prompt without breaking quality? | [Change a model or a prompt](handbook/change-a-model-or-prompt.md), [spec 14](spec/14-evaluation-ci.md) |
| How do I deploy, roll back or restore a backup? | [Deployment runbook](runbooks/deployment.md), [handbook: operator](handbook/operator.md) |
| Which problems came up while building it? | [Journal: problems and solutions](journal/README.md#problems-and-solutions) |
| How was it built with AI coding agents? | [AGENTS.md](../AGENTS.md), [prompt history](prompts/README.md), [journal](journal/README.md) |

## Map of every section

| Section | What is there |
|---|---|
| [Guide](guide/README.md) | *RAG over long documents*: one chapter per decision of the pipeline, from the problem and the evaluation method to the service and cost, with the evidence of the 13 experiments |
| [Journal](journal/README.md) | Plan versus fact for every iteration, by milestone: [M1](journal/m1-foundation.md), [M2](journal/m2-retrieval-research.md), [M3](journal/m3-answer-research.md), [M4](journal/m4-beyond-the-basics.md), [M5](journal/m5-service.md); numbers, problems and solutions |
| [Handbook](handbook/README.md) | A page per role, [local setup](handbook/local-setup.md), the [configuration reference](handbook/configuration.md) |
| [Learning path](learning-path.md) | An order of reading and hands-on steps, from full-stack developer to AI engineer |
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
| [Documentation site](../tools/docs-site/README.md) | How this Markdown becomes the website, the link check |

---

**See also:** [README](../README.md) · [AGENTS.md](../AGENTS.md) · [Research plan](spec/08-research-plan.md) ·
[Website](https://gray0072.github.io/ai-rag-doc-search/)
