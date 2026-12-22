# SPEC — DocSearch (working spec in one page)

> [README](README.md) › SPEC

A compact developer and AI-agent spec of the whole project. It is a summary: the source of truth for behavior is the
[spec folder](docs/spec/00-overview.md) (00–15), decisions are in the [ADRs](docs/adr/README.md), status is in the
[roadmap](docs/plan/roadmap.md), and the rules for agents are in [AGENTS.md](AGENTS.md). When a feature changes,
update the spec page that owns it, then this summary and the [README](README.md).

## Stack

| Layer | Tool, version (from `Directory.Packages.props`, `src/web/package.json`, `deploy/`) | Role |
|---|---|---|
| Runtime | .NET 10, C# (nullable, warnings as errors) | lab, API, libraries |
| AI abstractions | Microsoft.Extensions.AI 10.11, Microsoft.Extensions.AI.OpenAI 10.11 | `IChatClient`, `IEmbeddingGenerator` over OpenAI-compatible providers |
| AI providers | OpenRouter (Gemini embedding 001, DeepSeek V4.1 Flash, Claude Haiku 5.5 as the judge), LM Studio, llama.cpp `llama-server` | embeddings, rerank, answers; local models ([models](docs/research/models.md)) |
| AI cache | SQLite (Microsoft.Data.Sqlite 10.0) | every model call keyed by everything that changes its output ([ADR-0004](docs/adr/0004-ai-cache-sqlite.md)) |
| Tokens | Microsoft.ML.Tokenizers 3.0 (o200k) | token budgets and chunk sizes |
| Lab CLI | System.CommandLine 3.0 | the research lab `DocSearch.Lab` |
| Orchestration | .NET Aspire 13.6 (AppHost SDK, PostgreSQL and JavaScript hosting) | local run: database, API, web app, dashboard |
| API | ASP.NET Core 10 Minimal APIs, OpenAPI, ASP.NET Core Identity | HTTP API, cookie sign-in |
| Storage | PostgreSQL 17 + pgvector 0.8.7 (`pgvector/pgvector:0.8.7-pg17`), EF Core 10, Npgsql 10, Pgvector.EntityFrameworkCore 0.3, EFCore.NamingConventions 10 | documents, vectors, conversations, users, jobs |
| Telemetry | OpenTelemetry 1.21 (OTLP exporter, ASP.NET Core, HTTP, runtime) | one trace per answer, metrics ([ADR-0013](docs/adr/0013-observability-genai-traces.md)) |
| Resilience | Microsoft.Extensions.Http.Resilience 10.11 | retries and timeouts of HTTP calls |
| Web app | React 19, React Router 8, TanStack Query 5, Vite 8, TypeScript 5.9, Tailwind CSS 4, Radix UI, lucide-react | chat, reading pane, library, sign-in ([ADR-0011](docs/adr/0011-web-app-stack.md)) |
| Tests | xUnit v3 4.0 on Microsoft.Testing.Platform, Shouldly 4.3, Testcontainers 4.17, ASP.NET Core Mvc.Testing; Vitest 5, Testing Library, Playwright 1.65 | unit, integration, component and smoke tests |
| Deployment | Docker (`aspnet:10.0.16-noble-chiseled-extra`, `nginx-unprivileged:1.30-alpine`), Docker Compose, Caddy 2.11.9, Aspire dashboard 13.6, GitHub Actions, GHCR | images, stack, release ([ADR-0016](docs/adr/0016-deployment-docker-compose.md)) |
| Documentation | VitePress 1.6.4, Mermaid 12.2 | the website on GitHub Pages ([tools/docs-site](tools/docs-site/README.md)) |
| Corpus and analysis | Python 3.10+ | `tools/corpus/build.py`, `tools/eval/factorial.py` |

## Overview

Question answering with citations over three public-domain books (*Oz*, *Alice*, *The Jungle Book*; English originals,
Russian and Swedish translations), research first. The lab measured the decisions of a RAG pipeline in thirteen
experiments against a golden set of 150 questions in en/ru/sv ([summary](docs/research/summary.md)). The recommended
pipeline (paragraph-pack chunks of 256 tokens, Gemini embeddings, an LLM rerank of the top 20, an agent with search and
read tools; [ADR-0007](docs/adr/0007-recommended-pipeline.md)) runs as a service with the lab's numbers.

## Features

| Feature | Input | Output | Spec |
|---|---|---|---|
| Lab: corpus, embeddings, chat, search, ask | CLI commands, pipeline files `evals/configs/*.json` | text, citations, traces | [spec 02](docs/spec/02-architecture.md), [AGENTS.md](AGENTS.md#commands) |
| Lab: evaluations | pipeline files, golden set, split, judge | reports in `evals/reports/` (metrics with 95% CIs, worst questions, cost) | [spec 07](docs/spec/07-evaluation.md) |
| Import and re-index | the books, uploads (Markdown) | documents, versions, chunks, vectors (only new texts embedded) | [spec 09 §3](docs/spec/09-service.md), [spec 11](docs/spec/11-documents.md) |
| Search | `POST /api/search` `{question, k, books}` | hits with text, ids, offsets, scores, timings | [spec 09 §4](docs/spec/09-service.md) |
| Ask | `POST /api/ask` `{question, method, language, conversationId}` | JSON or SSE: steps, answer, citations, usage | [spec 09 §4](docs/spec/09-service.md), [ADR-0010](docs/adr/0010-answers-api-streaming-conversations.md) |
| Read | `GET /api/paragraphs/{id}`, `/api/chapters/{id}`, `/api/books` | paragraphs with neighbors, chapters, the library | [spec 10 §3](docs/spec/10-web-app.md) |
| Conversations and feedback | `/api/conversations`, feedback per turn | stored turns per owner, ratings | [spec 09](docs/spec/09-service.md), [spec 13 §4](docs/spec/13-observability.md) |
| Users and access | `/api/auth/*`, `/api/admin/...` | accounts, the admin role, access lists per document on every read path | [spec 12](docs/spec/12-users-access.md) |
| Cost and budgets | every answer | cost per answer, per day; daily budgets | [spec 13](docs/spec/13-observability.md) |
| Evaluation in CI | the CI cache file, `evals/ci/` | gates by paired confidence intervals | [spec 14](docs/spec/14-evaluation-ci.md) |

## UX and layout

The web app ([spec 10](docs/spec/10-web-app.md)): a header (Ask, Library, the account part), a conversation list on the
left, the chat in the middle (example questions, the question box with method and language options, turns with
streamed steps, the answer with numbered citation chips and a Sources list, a usage line), and a reading pane on the
right that opens a cited paragraph highlighted in its chapter. Pages: `/`, `/c/{conversationId}`, `/library`,
`/read/{chapterId}?p={paragraphId}`, `/sign-in`. The UI is in English; questions and answers in en, ru or sv.

## State

- **Web app.** Server state in TanStack Query (the current user, books, chapters, conversations); the open chat in
  `useChat` (`{ conversationId, turns }`), each turn folded from the SSE events by a pure reducer (`turn.ts`). No global
  client store.
- **Service.** PostgreSQL, schema `docs`: documents, editions, chapters, paragraphs, chunks, chunk embeddings (untyped
  `vector`), conversations and turns (with cost and trace id), feedback, jobs, edition readers, groups and group
  members, and the Identity tables ([spec 09 §2](docs/spec/09-service.md), [spec 12](docs/spec/12-users-access.md)).
- **AI cache.** `.cache/ai-cache.db` (SQLite), not in the repository.

## Project structure

See [README: project structure](README.md#project-structure) and the code map in the
[developer handbook](docs/handbook/developer.md).

## Deployment

- Local: `dotnet run --project src/DocSearch.AppHost` ([local setup](docs/handbook/local-setup.md)).
- Server: the compose stack in `deploy/` (API, web, PostgreSQL, Caddy), images from the release workflow on a `v*`
  tag ([spec 15](docs/spec/15-deployment.md), [deployment runbook](docs/runbooks/deployment.md)).
- GitHub Pages hosts only the documentation website, built by [`.github/workflows/docs.yml`](.github/workflows/docs.yml)
  with the base path `/ai-rag-doc-search/`; the web app needs the API and is not a static Pages site.

## Backlog

- A public demo server; the owner's final review of the golden set ([I03](docs/plan/iterations/I03-golden-set.md)).
- Later ideas per area: the "Later" sections of the spec pages (for example [spec 10 §9](docs/spec/10-web-app.md#9-later)).

---

**See also:** [Spec overview](docs/spec/00-overview.md) · [Documentation hub](docs/README.md) · [Roadmap](docs/plan/roadmap.md)
