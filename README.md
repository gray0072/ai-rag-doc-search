# DocSearch — RAG research over long documents

[![CI](https://github.com/gray0072/ai-rag-doc-search/actions/workflows/ci.yml/badge.svg)](https://github.com/gray0072/ai-rag-doc-search/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![PostgreSQL + pgvector](https://img.shields.io/badge/PostgreSQL-pgvector-4169E1?logo=postgresql&logoColor=white)
![AI: LM Studio | OpenRouter](https://img.shields.io/badge/AI-LM%20Studio%20%7C%20OpenRouter-111)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

A learning project: question answering with citations over three public-domain books, built to **measure** the
decisions of a document RAG system rather than guess them: how to chunk, which embedding model, whether hybrid search,
rerankers and contextual retrieval pay off, and whether RAG is needed at all when a book fits into the context window.
The research is done; the recommended pipeline is now becoming a service (API, PostgreSQL + pgvector, a chat UI,
document upload, users and access rights per document).

The sibling of [ai-rag-film-search](https://github.com/gray0072/ai-rag-film-search), which searched a catalog of short
records; here the source is long continuous text.

[Quick start](#quick-start) · [Documentation](docs/README.md) · [Research summary](docs/research/summary.md) ·
[Findings](docs/research/findings.md) · [Roadmap](docs/plan/roadmap.md)

| | |
|---|---|
| **Corpus** | *The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland*, *The Jungle Book*: English originals, Russian and Swedish public-domain translations, as readable Markdown in [data/books](data/books/README.md) |
| **Questions** | English, Russian, Swedish; answers in the language of the question, with paragraph citations, or "the book does not say" |
| **Stack** | .NET 10, Microsoft.Extensions.AI, LM Studio (local) or OpenRouter (cloud); a console research lab with in-memory indexes; the service: ASP.NET Core Minimal APIs, .NET Aspire, EF Core, PostgreSQL 17 + pgvector |
| **Method** | Golden set of 150 questions with evidence spans, recall at a token budget, LLM judge calibrated against hand labels, dev/test split, bootstrap confidence intervals |

## What the research found

Thirteen experiments (EXP-01..13), decided on dev and confirmed on test (89 questions × en/ru/sv). Every number and its
report: [research summary](docs/research/summary.md) and [findings](docs/research/findings.md).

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

## The service (M5, in progress)

[I14](docs/plan/iterations/I14-service-skeleton-search-api.md) built the skeleton: an Aspire AppHost starts PostgreSQL
with pgvector and the API; the API imports the three English books (3 documents, 2,845 paragraphs, 930 chunks with
Gemini vectors, idempotent by content hashes) and answers `POST /api/search` with the recommended retrieval (dense
search in pgvector, LLM rerank of the top 20). The proof that the port is right: the lab's retrieval evaluation sent
through the API gives the same numbers as the in-memory index, 183 of 183 dev queries identical
([parity report](evals/reports/2026-12-21_EXP-M5_i14-parity.md)). Design: [spec 09](docs/spec/09-service.md),
[ADR-0008](docs/adr/0008-service-architecture.md) (a modular monolith next to the lab, one shared pipeline library),
[ADR-0009](docs/adr/0009-vector-storage-pgvector.md) (exact scan by default, an HNSW index on `halfvec` behind a
setting).

[I15](docs/plan/iterations/I15-answers-api.md) added the answers: `POST /api/ask` answers in English, Russian or
Swedish with the recommended agent (or single-shot RAG with `"method":"rag"`), as JSON or as Server-Sent Events that
show each search while the agent works. Every citation comes back with its paragraph text and offsets, and
`GET /api/paragraphs/{id}` gives a paragraph with its neighbors. Each question is a turn of a stored conversation; a
follow-up ("And what did Oz give him?") is first rewritten into a standalone question. Guardrails cap the agent's
rounds, its input tokens, the time and the concurrent answers. The proof again: the lab's answer evaluation sent
through the API gives the same answers, citations and context on 183 of 183 dev queries, for the agent and for RAG
([parity report](evals/reports/2026-12-22_EXP-M5_i15-parity.md)). Decisions:
[ADR-0010](docs/adr/0010-answers-api-streaming-conversations.md) (progress events per step and the answer as one
event, conversations by question rewriting). Next: the chat UI (I16) and document upload (I17)
([roadmap](docs/plan/roadmap.md)).

[I16](docs/plan/iterations/I16-chat-ui.md) added the web app (`src/web`, Vite + React, started by the AppHost): ask in
English, Russian or Swedish, watch the agent's searches while it works, read the answer with numbered citation chips,
open a citation in a reading pane that shows its chapter with the paragraph highlighted, continue a conversation with
follow-ups, and browse the books in a library. Design: [spec 10](docs/spec/10-web-app.md),
[ADR-0011](docs/adr/0011-web-app-stack.md) (the FilmSearch web stack without server rendering).

[I17](docs/plan/iterations/I17-documents-reindexing.md) added documents with versions: an administrator uploads the
Markdown of an edition, and only chunks whose text is new are embedded (one changed paragraph of *Oz*: 1 of 279 chunks,
$0.00003, against $0.009 for the whole book). A new version is written next to the old one and served in one
transaction; old versions stay citable until they are deleted. Imports, uploads, re-indexes and deletes are jobs of a
queue in PostgreSQL, run by a worker inside the API ([spec 11](docs/spec/11-documents.md),
[ADR-0012](docs/adr/0012-documents-versions-job-queue.md)). Search and answers through the API are still identical to
the lab on all 183 dev queries.

[I18](docs/plan/iterations/I18-users-access-rights.md) added users and access rights per document: sign-in with email
and password (ASP.NET Core Identity, an HttpOnly cookie), an `admin` role on every `/api/admin` endpoint, and an
access list per document (public, users, groups). The filter is inside the vector query, before the top 100 is taken,
and every other read path uses the same rule: the agent's tools and their book list, RAG, citations, paragraphs,
chapters, the library and conversations, which now belong to their owner. A document a user may not read answers
like one that does not exist. Uploads are private until an administrator shares them. A leakage suite of integration
tests checks every path, and the AI cache, which needs no access scope in its keys
([spec 12](docs/spec/12-users-access.md), [ADR-0015](docs/adr/0015-users-and-document-access.md)).

[I19](docs/plan/iterations/I19-observability-cost.md) made every answer one trace in the Aspire dashboard (each model
call with tokens and cost, each search stage, the SQL), stores what an answer paid with its trace id, caps the spend
per day and lets users rate answers ([spec 13](docs/spec/13-observability.md), [runbook](docs/runbooks/observability.md)).

[I21](docs/plan/iterations/I21-deployment.md) packed the service for a server: two images (`docsearch-api`, a chiseled
.NET image, and `docsearch-web`, the web app in nginx), one compose file with PostgreSQL and a Caddy reverse proxy
(TLS when a domain is set), a release workflow that starts the whole stack in CI and runs a browser smoke test against
it before it pushes the images to GHCR (free: the API answers offline from the evaluation's CI cache), and scripts for
deploy, rollback, backup and restore ([spec 15](docs/spec/15-deployment.md),
[ADR-0016](docs/adr/0016-deployment-docker-compose.md), [runbook](docs/runbooks/deployment.md)).

## Quick start

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download). The service and the integration tests also need
[Docker Desktop](https://www.docker.com/products/docker-desktop/) (running). The recommended configuration embeds with
Gemini and reranks with DeepSeek through [OpenRouter](https://openrouter.ai) (a key); local profiles run in
[LM Studio](https://lmstudio.ai).

### The service

```bash
git clone https://github.com/gray0072/ai-rag-doc-search.git && cd ai-rag-doc-search
dotnet dev-certs https --trust
dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api
dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api   # the admin account admin@docsearch.local
dotnet run --project src/DocSearch.AppHost
```

At startup the API creates the admin account `admin@docsearch.local` (Development) with that password; without it
there is no admin and every `/api/admin/...` call answers 401 or 403. Anyone can register an account in the web app
(**Sign in** → **Create an account**) or with `POST /api/auth/register`; an account reads the public books and what
an administrator shares with it.

The console prints the **Aspire dashboard** login URL (https://localhost:17190). The first start creates the container
`docsearch-postgres` (`pgvector/pgvector:0.8.7-pg17`, persistent, volume `docsearch-postgres-data`), applies the
migrations and imports the books. The embeddings go through the AI cache `.cache/ai-cache.db`, which is not in the
repository: on a fresh clone the first import embeds the 930 chunks with Gemini (about $0.03); later imports change
nothing. Then search (API on http://127.0.0.1:5190 and https://localhost:7190):

```bash
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" \
  -d '{"question":"What did Dorothy wear on her feet to go home?","k":5}'
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" \
  -d '{"question":"Who is Toto?","books":["oz"]}'          # limit to books: oz, alice, jungle-book
curl http://127.0.0.1:5190/health                         # also /alive and /openapi/v1.json
```

The response has the hits (chunk text, book, chapter, paragraph ids, offsets, similarity, the reranker's order) and the
time of each stage. Questions in Russian and Swedish work too (from Git Bash send them as a UTF-8 file:
`--data-binary @question.json`). An uncached question costs a Gemini query embedding and a DeepSeek rerank call
(about $0.0002, 2–4 s); a repeated one is read from the cache.

Ask for an answer:

```bash
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" \
  -d '{"question":"What did the Scarecrow want to ask Oz for?"}'                  # the agent: JSON answer
curl -N -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" \
  -H "Accept: text/event-stream" -d '{"question":"Who is Toto?","method":"rag"}'  # SSE events, single-shot RAG
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c02/p001?before=2&after=2"     # a cited paragraph with neighbors
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" \
  -d '{"question":"And what did Oz give him?","conversationId":"<id from the first answer>"}'  # a follow-up
curl -c me.jar -b me.jar http://127.0.0.1:5190/api/conversations               # your conversations (the ds_anon cookie of the first ask)
```

The conversations belong to whoever asked: a signed-in user, or an anonymous visitor's `ds_anon` cookie (keep it in a
curl cookie jar with `-c me.jar -b me.jar` on the asks too).

Manage documents and access (admin role; sign in first and keep the cookie; writes are jobs, `?wait=true` waits for
the result):

```bash
curl -c admin.jar -X POST http://127.0.0.1:5190/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"admin@docsearch.local","password":"<password>"}'                # the session cookie ds_auth
curl -b admin.jar -X POST http://127.0.0.1:5190/api/admin/import               # import again: the report, nothing changes
curl -b admin.jar -X PUT "http://127.0.0.1:5190/api/admin/documents/oz/en?wait=true" -H "Content-Type: text/markdown" \
  --data-binary @my-oz.md                                                       # a new version: only changed chunks are embedded
curl -b admin.jar http://127.0.0.1:5190/api/admin/documents/oz/en              # versions, the served one, rows per version
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c12/p020?version=1"            # a paragraph of an older version
curl -b admin.jar -X DELETE http://127.0.0.1:5190/api/admin/documents/oz/en/versions/1   # delete an old version
curl -b admin.jar http://127.0.0.1:5190/api/admin/jobs                         # the latest jobs; also /api/admin/jobs/<id>
curl -b admin.jar -X PUT "http://127.0.0.1:5190/api/admin/documents/manual/en?wait=true" -H "Content-Type: text/markdown" \
  --data-binary @manual.md                                                      # a new document: private until shared
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access/users/ann@example.com   # share it with a user
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access \
  -H "Content-Type: application/json" -d '{"public":true}'                      # or make it public; also groups: /api/admin/groups/<name>
```

The cookies are `Secure`; curl and browsers still send them to `127.0.0.1` and `localhost` over http.

The JSON answer has the answer text, the citations resolved to their paragraphs, the passages the model read, the
agent's steps, token usage with the price and timings. The stream sends `started`, then `model`, `search` and `read`
events as the agent works, then `answer`, `citations`, `usage` and `done` (an `error` event if something fails after
the start). An uncached agent answer takes 2–6 model calls and a few seconds (about $0.001 with the searches); a
repeated question is read from the cache.

### The web app

The AppHost also starts the web app (it needs [Node.js 24](https://nodejs.org); `npm install` runs on the first
start). Open the `web` URL from the Aspire dashboard, ask a question or pick an example, click a numbered source to
read it in its chapter, and open **Library** to browse the books. Without the AppHost, run the API and then:

```bash
cd src/web
npm install
npm run dev                       # http://localhost:5173, /api proxied to http://127.0.0.1:5190 (API_URL overrides)
npm run lint && npm run typecheck && npm test   # ESLint, TypeScript, Vitest
npm run build && npm run e2e      # Playwright smoke test against the stub API (npx playwright install chromium first)
```

The example questions are golden dev questions, so with the lab's AI cache they are answered for $0.

### Run with Docker

The production stack on your machine, built from source (only [Docker](https://www.docker.com/products/docker-desktop/)
is needed; [spec 15](docs/spec/15-deployment.md)):

```bash
cd deploy
cp .env.example .env    # set IMAGE_PREFIX=docsearch, DOCSEARCH_TAG=local, HTTP_PORT=8088, POSTGRES_PASSWORD, OPENROUTER_API_KEY
docker compose -f compose.yaml -f compose.build.yaml up -d --build --wait
```

Open http://127.0.0.1:8088. The first start imports the books; its AI cache is a new volume, so it embeds them with
Gemini (about $0.03, a minute). `docker compose down` stops it (`-v` also deletes the database and the cache). On a
server: `./deploy.sh <tag>` with the images of a release, backups with `./backup.sh`, and the rest in the
[deployment runbook](docs/runbooks/deployment.md).

### The lab and the tests

AI commands of the lab need LM Studio with the server on (`lms server start`) and the model loaded
(`lms load google/gemma-4-e4b`, `lms load text-embedding-embeddinggemma-300m`), or an OpenRouter key for the cloud
profiles (texts and questions not yet cached need it). The EXP-01..03 configurations use EmbeddingGemma locally; local
rerankers (EXP-06) run in llama.cpp's `llama-server` (see [AGENTS.md](AGENTS.md)). Profiles and models:
[docs/research/models.md](docs/research/models.md).

```bash
dotnet test                                                         # unit + integration tests (no LM Studio, no network; Docker)
dotnet test --project tests/DocSearch.UnitTests                     # unit tests only, without Docker
bash tools/eval/ci-cache.sh eval                                    # the CI's AI evaluation: golden set dev replayed offline from the CI cache, gates vs evals/ci/reference.json (I20)
dotnet run --project src/DocSearch.Lab -- corpus stats              # statistics of the seven editions
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes"
dotnet run --project src/DocSearch.Lab -- models list               # what LM Studio and OpenRouter offer
dotnet run --project src/DocSearch.Lab -- embed "Dorothy" "Дороти"  # vectors and their cosine (cached in .cache/)
dotnet run --project src/DocSearch.Lab -- chat "Who is Toto?"       # one answer of the default chat profile
dotnet run --project src/DocSearch.Lab -- search "Who gave the Lion courage?" -c evals/configs/baseline.json
dotnet run --project src/DocSearch.Lab -- ask "Who gave the Lion courage?"                  # answer with citations
dotnet run --project src/DocSearch.Lab -- ask "What did Alice eat or drink?" -c evals/configs/recommended.json  # the agent
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -c evals/configs/exp-01/dense.json
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/baseline.json -s dev     # judged answers (costs cents)
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190  # parity: in memory vs the service
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190    # answer parity (judge costs cents)

# OpenRouter profiles need a key (stored outside the repository):
dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Lab
```

## Read

- [Documentation hub](docs/README.md): every document in one place
- [Spec overview](docs/spec/00-overview.md): what and why, how it transfers to documents at work
- [Research plan](docs/spec/08-research-plan.md): 13 experiments with hypotheses
- [Research summary](docs/research/summary.md): the recommended pipeline, decisions with numbers, cost, what transfers to work
- [Findings](docs/research/findings.md): what the experiments showed
- [Evaluations](evals/README.md): golden set, configurations, metrics, reports
- [Service spec](docs/spec/09-service.md), [ADR-0008](docs/adr/0008-service-architecture.md), [ADR-0009](docs/adr/0009-vector-storage-pgvector.md), [ADR-0010](docs/adr/0010-answers-api-streaming-conversations.md): the service (M5)
- [Web app spec](docs/spec/10-web-app.md), [ADR-0011](docs/adr/0011-web-app-stack.md): the chat, reading pane and library (I16)
- [Documents spec](docs/spec/11-documents.md), [ADR-0012](docs/adr/0012-documents-versions-job-queue.md): document versions, re-indexing, the job queue (I17)
- [Users and access](docs/spec/12-users-access.md), [ADR-0015](docs/adr/0015-users-and-document-access.md): sign-in, the admin role, access lists per document on every read path (I18)
- [Observability](docs/spec/13-observability.md), [ADR-0013](docs/adr/0013-observability-genai-traces.md), [runbook](docs/runbooks/observability.md): traces, cost, budgets, feedback (I19)
- [Deployment](docs/spec/15-deployment.md), [ADR-0016](docs/adr/0016-deployment-docker-compose.md), [runbook](docs/runbooks/deployment.md): Docker images, the compose stack, releases, backups (I21)
- [Roadmap](docs/plan/roadmap.md): iterations and their status

## Status

Research (M1–M4, I00–I13) is done: corpus and lab, AI providers with caches, golden set v1 (150 questions in en/ru/sv;
the owner's final review of [I03](docs/plan/iterations/I03-golden-set.md) is still open), the evaluation runner, and
the studies of chunking, embeddings, hybrid search and rerankers, grounded answers, enrichment and query
transformations, RAG versus long context, cross-lingual retrieval, an agent, and the final combination
([summary](docs/research/summary.md)). The service (M5) is nearly complete: I14, the skeleton with ingestion and the
search API, I15, the answers API with streaming, citations and conversations, I16, the web app, I17, document versions
with incremental re-indexing, I18, users and access rights per document, I19, traces, cost and budgets, I20, the
evaluation in CI, and I21, the Docker deployment, are done; the [roadmap](docs/plan/roadmap.md) has the rest.

Every iteration has a [plan file](docs/plan/iterations/) with tasks and a written result. The project is built with AI
coding agents; the rules for them are in [AGENTS.md](AGENTS.md), and every prompt is in the
[prompt history](docs/prompts/README.md).

## License

Code and docs: [MIT](LICENSE). The books are in the public domain; sources and translators are listed in
[data/books](data/books/README.md).
