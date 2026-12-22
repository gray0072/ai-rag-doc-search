# DocSearch — RAG research over long documents

**Live: [gray0072.github.io/ai-rag-doc-search](https://gray0072.github.io/ai-rag-doc-search/)** (the documentation website)

[![CI](https://github.com/gray0072/ai-rag-doc-search/actions/workflows/ci.yml/badge.svg)](https://github.com/gray0072/ai-rag-doc-search/actions/workflows/ci.yml)
[![Docs](https://github.com/gray0072/ai-rag-doc-search/actions/workflows/docs.yml/badge.svg)](https://gray0072.github.io/ai-rag-doc-search/)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL + pgvector](https://img.shields.io/badge/PostgreSQL-pgvector-4169E1?logo=postgresql&logoColor=white)
![AI: LM Studio | OpenRouter](https://img.shields.io/badge/AI-LM%20Studio%20%7C%20OpenRouter-111)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A **learning project, research first**: question answering with citations over three public-domain books, built to
**measure** the decisions of a document RAG system rather than guess them. How to chunk? Which embedding model? Do
hybrid search, rerankers and contextual retrieval pay off? Is RAG needed at all when a book fits into the context
window? Thirteen experiments answered these questions in a console lab. Then the recommended pipeline became a
service with the same numbers: an API on PostgreSQL + pgvector, a chat with citations, document versions, users and
access rights, traces and cost, evaluation in CI, and a Docker deployment.

The sibling of [ai-rag-film-search](https://github.com/gray0072/ai-rag-film-search), which searched a catalog of short
records; here the source is long continuous text.

**[Documentation website](https://gray0072.github.io/ai-rag-doc-search/)** · [Guide](docs/guide/README.md) ·
[Research summary](docs/research/summary.md) · [Quick start](#quick-start) · [Documentation hub](docs/README.md) ·
[Roadmap](docs/plan/roadmap.md)

![The answer with numbered sources, and the first source open in the reading pane](docs/images/screenshots/chat-reading-pane.png)

| | |
|---|---|
| **Corpus** | *The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland*, *The Jungle Book*: English originals, Russian and Swedish public-domain translations, as readable Markdown in [data/books](data/books/README.md) |
| **Questions** | English, Russian, Swedish; answers in the language of the question, with paragraph citations, or "the book does not say" |
| **Method** | Golden set of 150 questions with evidence spans, recall at a token budget, an LLM judge calibrated against hand labels, a dev/test split, bootstrap confidence intervals |
| **Stack** | .NET 10, Microsoft.Extensions.AI, LM Studio (local) or OpenRouter (cloud); a console research lab with in-memory indexes; the service: ASP.NET Core Minimal APIs, .NET Aspire, EF Core, PostgreSQL 17 + pgvector, a React web app, Docker Compose behind Caddy |

## What it looks like

| | |
|---|---|
| ![Ask the books: example questions in three languages](docs/images/screenshots/chat-empty.png) | ![A multi-hop answer with four numbered sources](docs/images/screenshots/chat-answer.png) |
| **Ask** in English, Russian or Swedish; the examples are golden questions. | **The answer** cites numbered paragraphs; the steps show the agent's searches. |
| ![A question in Russian answered in Russian from the English book](docs/images/screenshots/chat-russian.png) | ![A question the books do not answer: a refusal, not a guess](docs/images/screenshots/chat-refusal.png) |
| **Cross-lingual**: a Russian question, the English book, a Russian answer. | **No guessing**: the books do not give Dorothy's surname, so it says so. |
| ![The library of the imported books](docs/images/screenshots/library.png) | ![A chapter in the reader with the cited paragraph highlighted](docs/images/screenshots/reader.png) |
| **Library**: the books as the service imported them. | **Reader**: a cited paragraph in its chapter. |

Screenshots of the real stack (AppHost, recommended pipeline, answers read from the AI cache), taken with
`src/web/scripts/screenshots.mjs`; more in the [reader guide](docs/handbook/reader.md) (also the
[sign-in page](docs/images/screenshots/sign-in.png)).

## What the research found

Thirteen experiments (EXP-01..13), decided on dev and confirmed on test (89 questions × en/ru/sv). Every number and its
report: [research summary](docs/research/summary.md) and [findings](docs/research/findings.md); the reasoning behind
each one: the [guide](docs/guide/README.md).

| Question | Answer (test split) |
|---|---|
| How to chunk? | Whole paragraphs packed up to 256 tokens: recall@B2000 0.71 vs 0.59 for fixed 512-token chunks |
| Which embedding? | Gemini embedding (cloud) 0.82 vs 0.71 for EmbeddingGemma; local Qwen3-Embedding-8B equal to Gemini |
| Hybrid search, book routing? | No gain over dense search with a strong embedding |
| Reranker? | An LLM listwise rerank of the top 20 (DeepSeek V4.1 Flash): recall@B2000 0.82 → 0.91, MRR 0.71 → 0.86; cross-encoders do not help |
| Contextual retrieval, HyDE, multi-query? | No change inside the confidence interval |
| RAG or the whole book in context? | The whole book +0.04 correctness at ~2× the cost with a warm provider cache, 6× without: RAG stays |
| Russian and Swedish questions? | Search the English original with the multilingual embedding; indexing free translations costs −0.09 correctness |
| An agent with search and read tools? | +0.04 correctness on list and multi-hop questions at 1.9× the cost |
| **Recommended pipeline** | Baseline retrieval + agent answers: correctness **0.95**, faithfulness 0.98, citation precision 0.97, about **$0.09 per 100 questions** ([ADR-0007](docs/adr/0007-recommended-pipeline.md)) |

The service gives the lab's numbers: the lab's evaluation sent through the API returned the same retrieval and the
same answers on 183 of 183 dev queries ([search parity](evals/reports/2026-12-21_EXP-M5_i14-parity.md),
[answer parity](evals/reports/2026-12-22_EXP-M5_i15-parity.md)).

## How it works

1. **Import.** The books (Markdown, one file per edition) are cut into chunks of whole paragraphs up to 256 tokens;
   each chunk gets a Gemini embedding, stored in PostgreSQL with pgvector.
2. **Search.** A question is embedded and compared with every chunk (dense search, top 100 under the reader's access
   rights); an LLM reranks the top 20 (DeepSeek V4.1 Flash, listwise).
3. **Answer.** An agent with `search` and `read` tools looks up what it needs (2.1 searches per question on average)
   and answers in the question's language with numbered paragraph citations, or says that the books do not answer.
4. **Read and check.** The web app streams the agent's steps, shows the answer with its sources and opens a cited
   paragraph in its chapter. Every answer is a trace with its tokens and cost; the CI replays the golden set on
   every change.

## Architecture

```mermaid
flowchart LR
    U[Browser] --> P[Caddy or the Vite dev server]
    P -->|static files| W[Web app<br/>React, src/web]
    P -->|/api| A[DocSearch.Api<br/>search, ask, paragraphs,<br/>documents, auth, jobs worker]
    A --> PL[DocSearch.Pipeline<br/>retrieval stages, agent, RAG]
    A --> DB[(PostgreSQL + pgvector<br/>documents, chunks, vectors,<br/>conversations, users, jobs, costs)]
    PL --> C[(AI cache<br/>SQLite)]
    C --> OR[OpenRouter<br/>Gemini embedding,<br/>DeepSeek rerank and answers]
    C --> LM[LM Studio<br/>local models]
    L[DocSearch.Lab<br/>console, in-memory indexes,<br/>evaluation harness] --> PL
    L --> G[(Golden set<br/>evals/datasets)]
    A -. traces, metrics .-> D[Aspire dashboard]
```

One pipeline library is shared by the lab and the service, so the service runs the code that was measured
([ADR-0008](docs/adr/0008-service-architecture.md)). Every model call goes through the AI cache, keyed by everything
that changes the output: a question the lab answered is free in the service, and the CI replays the golden set offline
from a cache file ([ADR-0014](docs/adr/0014-evaluation-in-ci-cache-replay.md)). More: [spec 02](docs/spec/02-architecture.md),
[spec 09](docs/spec/09-service.md), [guide chapter 14](docs/guide/14-from-lab-to-service.md).

## What the service does

| Feature | Iteration | Design |
|---|---|---|
| Import of the books (chunks and vectors, idempotent by content hashes); `POST /api/search` with the recommended retrieval | [I14](docs/plan/iterations/I14-service-skeleton-search-api.md) | [spec 09](docs/spec/09-service.md), [ADR-0009](docs/adr/0009-vector-storage-pgvector.md) |
| `POST /api/ask`: the agent or single-shot RAG, JSON or Server-Sent Events, resolved citations, conversations with follow-up rewriting | [I15](docs/plan/iterations/I15-answers-api.md) | [ADR-0010](docs/adr/0010-answers-api-streaming-conversations.md) |
| Web app: chat with streamed steps and numbered citations, reading pane, library | [I16](docs/plan/iterations/I16-chat-ui.md) | [spec 10](docs/spec/10-web-app.md), [ADR-0011](docs/adr/0011-web-app-stack.md) |
| Document versions, upload, incremental re-indexing (one changed paragraph of *Oz*: 1 of 279 chunks embedded), a job queue in PostgreSQL | [I17](docs/plan/iterations/I17-documents-reindexing.md) | [spec 11](docs/spec/11-documents.md), [ADR-0012](docs/adr/0012-documents-versions-job-queue.md) |
| Sign-in, the admin role, access lists per document on every read path, a leakage suite | [I18](docs/plan/iterations/I18-users-access-rights.md) | [spec 12](docs/spec/12-users-access.md), [ADR-0015](docs/adr/0015-users-and-document-access.md) |
| One trace per answer, cost per answer and per day, daily budgets, feedback | [I19](docs/plan/iterations/I19-observability-cost.md) | [spec 13](docs/spec/13-observability.md), [ADR-0013](docs/adr/0013-observability-genai-traces.md) |
| The golden set replayed offline in CI with gates; sampling of live answers | [I20](docs/plan/iterations/I20-evaluation-ci.md) | [spec 14](docs/spec/14-evaluation-ci.md), [ADR-0014](docs/adr/0014-evaluation-in-ci-cache-replay.md) |
| Docker images, a compose stack behind Caddy, a release workflow with a stack smoke test, backup and rollback scripts | [I21](docs/plan/iterations/I21-deployment.md) | [spec 15](docs/spec/15-deployment.md), [ADR-0016](docs/adr/0016-deployment-docker-compose.md) |

## Tech stack

- [.NET 10](https://dotnet.microsoft.com/) and [ASP.NET Core](https://learn.microsoft.com/aspnet/core/) Minimal APIs;
  [.NET Aspire](https://learn.microsoft.com/dotnet/aspire/) 13.6 (AppHost, service defaults, dashboard)
- [Microsoft.Extensions.AI](https://learn.microsoft.com/dotnet/ai/microsoft-extensions-ai) 10.11 with
  OpenAI-compatible providers: [OpenRouter](https://openrouter.ai) (Gemini embedding, DeepSeek V4.1 Flash, Claude
  Haiku as the judge) and [LM Studio](https://lmstudio.ai) or llama.cpp locally
- [PostgreSQL 17](https://www.postgresql.org/) with [pgvector](https://github.com/pgvector/pgvector) 0.8.7,
  [EF Core](https://learn.microsoft.com/ef/core/) 10 with Npgsql, ASP.NET Core Identity
- SQLite ([Microsoft.Data.Sqlite](https://learn.microsoft.com/dotnet/standard/data/sqlite/)) for the AI cache;
  [Microsoft.ML.Tokenizers](https://www.nuget.org/packages/Microsoft.ML.Tokenizers) for token counts
- [OpenTelemetry](https://opentelemetry.io/) traces and metrics
- Web app: [React](https://react.dev/) 19, [Vite](https://vite.dev/) 8, TypeScript, [TanStack Query](https://tanstack.com/query),
  [React Router](https://reactrouter.com/), [Tailwind CSS](https://tailwindcss.com/) 4, Radix UI
- Tests: [xUnit v3](https://xunit.net/), Shouldly, [Testcontainers](https://testcontainers.com/), Vitest,
  [Playwright](https://playwright.dev/)
- Deployment: Docker (chiseled .NET image, nginx), Docker Compose, [Caddy](https://caddyserver.com/), GitHub Actions,
  GHCR
- Documentation: [VitePress](https://vitepress.dev/) with Mermaid, on GitHub Pages
- Research tools: a console lab (System.CommandLine), Python scripts for the corpus and the factorial analysis

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download), [Docker Desktop](https://www.docker.com/products/docker-desktop/)
(running) and [Node.js 24](https://nodejs.org) for the web app. The recommended configuration embeds with Gemini and
reranks and answers with DeepSeek through [OpenRouter](https://openrouter.ai) (a key); local profiles run in
[LM Studio](https://lmstudio.ai). Step by step, with troubleshooting: [local setup](docs/handbook/local-setup.md).

### With the Aspire AppHost (development)

```bash
git clone https://github.com/gray0072/ai-rag-doc-search.git && cd ai-rag-doc-search
dotnet dev-certs https --trust
dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api
dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api   # the admin account admin@docsearch.local
dotnet run --project src/DocSearch.AppHost
```

The console prints the **Aspire dashboard** login URL (https://localhost:17190); the dashboard links the `web` app.
The first start creates the container `docsearch-postgres` (`pgvector/pgvector:0.8.7-pg17`, persistent), applies the
migrations and imports the books. The AI cache `.cache/ai-cache.db` is not in the repository: on a fresh clone the
first import embeds the 930 chunks with Gemini (about $0.03); later imports change nothing. An uncached agent answer
costs about $0.001; a repeated question is read from the cache.

```bash
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" -d '{"question":"Who is Toto?","k":5}'
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -d '{"question":"What did the Scarecrow want to ask Oz for?"}'
curl -N -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -H "Accept: text/event-stream" -d '{"question":"Who is Toto?","method":"rag"}'
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c02/p001?before=2&after=2"
```

Every endpoint, the admin API (documents, versions, access lists, jobs) and the curl recipes:
[spec 09](docs/spec/09-service.md), [administrator guide](docs/handbook/administrator.md).

### With Docker Compose (the production stack)

```bash
cd deploy
cp .env.example .env    # set IMAGE_PREFIX=docsearch, DOCSEARCH_TAG=local, HTTP_PORT=8088, POSTGRES_PASSWORD, OPENROUTER_API_KEY
docker compose -f compose.yaml -f compose.build.yaml up -d --build --wait
```

Open http://127.0.0.1:8088. `docker compose down` stops it (`-v` also deletes the database and the cache). On a
server, with the images of a release: the [deployment runbook](docs/runbooks/deployment.md).

### The lab and the tests

```bash
dotnet test                                                         # unit + integration tests (no LM Studio, no network; Docker)
bash tools/eval/ci-cache.sh eval                                    # the CI's AI evaluation, offline from the CI cache (I20)
dotnet run --project src/DocSearch.Lab -- corpus stats              # statistics of the seven editions
dotnet run --project src/DocSearch.Lab -- ask "What did Alice eat or drink?" -c evals/configs/recommended.json   # the agent
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -c evals/configs/exp-01/dense.json
cd src/web && npm install && npm run lint && npm run typecheck && npm test   # the web app
```

All lab commands: [AGENTS.md](AGENTS.md#commands) and the [AI engineer guide](docs/handbook/ai-engineer.md); profiles
and models: [models](docs/research/models.md).

### Build and deploy

| What | How |
|---|---|
| .NET build and checks | `dotnet build` (warnings are errors), `dotnet format --verify-no-changes`, `dotnet test`; the same in [CI](.github/workflows/ci.yml) |
| Web app | `cd src/web && npm run build` (the `docsearch-web` image serves it with nginx) |
| Docker images and release | a `v*` tag runs the [release workflow](.github/workflows/release.yml): build, stack smoke test, push to GHCR; then `deploy/deploy.sh <tag>` on the server ([runbook](docs/runbooks/deployment.md)) |
| Documentation website | `cd tools/docs-site && npm install && npm run check-links && npm run build`; the [Docs workflow](.github/workflows/docs.yml) publishes it to GitHub Pages from `main` ([how](tools/docs-site/README.md)) |

## Project structure

```text
src/
  DocSearch.Core/            corpus model, chunkers, BM25, retrieval interfaces (no provider types)
  DocSearch.AI/              providers, profiles, the AI cache, prompts (Prompts/<name>.vN.md), structured output
  DocSearch.Pipeline/        the pipeline shared by the lab and the service: configuration, LLM stages, agent, RAG
  DocSearch.Lab/             the console research lab: indexes in memory, evaluation harness, reports
  DocSearch.Infrastructure/  EF Core storage, ingestion, pgvector search, answers, documents, access, costs
  DocSearch.Api/             ASP.NET Core Minimal APIs (modules), the jobs worker
  DocSearch.AppHost/         Aspire: PostgreSQL + pgvector, the API, the web app
  DocSearch.ServiceDefaults/ OpenTelemetry, health checks, resilience
  web/                       React web app: chat, reading pane, library, sign-in
tests/                       unit tests, integration tests (Testcontainers), shared fakes
data/books/                  the books as Markdown, one file per edition
evals/                       golden set, pipeline configurations, CI reference, reports
deploy/                      compose stack, Dockerfiles, Caddyfile, deploy / backup / restore scripts
tools/                       corpus build, evaluation helpers, the documentation site
docs/                        hub, guide, journal, handbook, spec, ADRs, plans, research, runbooks, prompts
```

The developer's map of the code: [handbook: developer](docs/handbook/developer.md); the compact working spec:
[SPEC.md](SPEC.md).

## Documentation

The same Markdown is the [website](https://gray0072.github.io/ai-rag-doc-search/) (search, navigation, dark mode).

| Your question | Read |
|---|---|
| What is this, and where do I start? | [Documentation hub](docs/README.md), by role and by question |
| Which RAG decisions pay off on long documents, and why? | [Guide: RAG over long documents](docs/guide/README.md) (15 chapters on the 13 experiments) |
| What are the final numbers? | [Research summary](docs/research/summary.md), [findings](docs/research/findings.md), [reports](evals/reports/) |
| How was it built, what went wrong? | [Build journal](docs/journal/README.md): plan versus fact for every iteration |
| I want to learn AI engineering with this repository | [Learning path](docs/learning-path.md) |
| How do I use it, run it, administer it, change it? | [Handbook](docs/handbook/README.md): a page per role, [configuration reference](docs/handbook/configuration.md) |
| How does it behave, exactly? | [Spec](docs/spec/00-overview.md) (00–15), [ADRs](docs/adr/README.md) |
| How do I deploy, back up, find a slow or expensive answer? | [Deployment runbook](docs/runbooks/deployment.md), [observability runbook](docs/runbooks/observability.md) |
| How do I change a model or a prompt safely? | [Change a model or a prompt](docs/handbook/change-a-model-or-prompt.md) |

## Status

- [x] M1 Foundation: corpus, AI providers with caches, golden set (I00–I03; the owner's final review of the golden set,
  [I03](docs/plan/iterations/I03-golden-set.md), is open)
- [x] M2 Retrieval research: evaluation runner, chunking, embeddings, hybrid, rerankers (I04–I07)
- [x] M3 Answer research: grounded answers, enrichment, query transformations, RAG vs long context (I08–I10)
- [x] M4 Beyond the basics: cross-lingual, agent, final combination (I11–I13)
- [x] M5 Service: API, answers, web app, documents, users, observability, evaluation in CI, deployment (I14–I21)
- [x] M6 Showcase: this README, the documentation hub, guide, journal, handbook and website (I22)
- [ ] A public demo server (the release images and the runbook are ready; no server yet)
- [ ] The owner's final review of the golden set (I03)

Every iteration has a [plan file](docs/plan/iterations/) with tasks and a written result
([roadmap](docs/plan/roadmap.md)). The project is built with AI coding agents; the rules for them are in
[AGENTS.md](AGENTS.md), and every prompt is in the [prompt history](docs/prompts/README.md).

## License

Code and docs: [MIT](LICENSE). The books are in the public domain; sources and translators are listed in
[data/books](data/books/README.md).
