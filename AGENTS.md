# AGENTS.md

Instructions for AI coding agents (Claude Code, Codex, Cursor, …) working in this repository. Read this file fully at
the start of every session.

## Project in one paragraph

**DocSearch** is a learning project about RAG over long documents, research first. The corpus is three public-domain
books (*The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland*, *The Jungle Book*) in English, with Russian and
Swedish translations where free ones exist. A .NET 10 console lab (`DocSearch.Lab`) builds in-memory indexes from cached
embeddings, answers questions with citations, and runs experiments against a golden set: which chunking, which embedding
model, hybrid search, rerankers, contextual retrieval, RAG versus long context, cross-lingual retrieval, agents. AI goes
through Microsoft.Extensions.AI with OpenAI-compatible providers: LM Studio locally (default), OpenRouter in the cloud.
The research (I00–I13) is done ([summary](docs/research/summary.md)). The service is milestone M5 (I14–I21; I22, the
documentation showcase, added the hub, guide, journal, handbook and website): since I14 an Aspire AppHost runs
PostgreSQL + pgvector and an API that imports the books and answers `POST /api/search` with the recommended retrieval;
since I15 `POST /api/ask` answers with the agent (or single-shot RAG) as JSON or Server-Sent Events, with resolved
citations and conversations; both with the lab's numbers (parity runs). A web app (I16, `src/web`) chats with
citations and a reading pane; documents have versions, re-indexed through a job queue (I17); answers carry traces,
cost, budgets and feedback (I19); CI replays an offline evaluation (I20). Since I18 users sign in (ASP.NET Core
Identity, a cookie), `/api/admin` needs the role `admin`, and each document has an access list (public, users, groups)
that every read path enforces; anonymous visitors read the public corpus. Since I21 it also runs from Docker images
with one compose file behind Caddy (`deploy/`). Lab and service share one pipeline library (`DocSearch.Pipeline`,
[ADR-0008](docs/adr/0008-service-architecture.md)). It is the sibling of
[ai-rag-film-search](https://github.com/gray0072/ai-rag-film-search) (FilmSearch, at `../ai-rag-film-search`), whose
conventions and provider code it reuses. The owner's goal is to grow from full-stack developer to AI engineer, so
**explain AI-specific decisions** briefly when you make them.

## Where things are

| What | Where |
|---|---|
| Spec (source of truth for behavior) | [docs/spec/](docs/spec/00-overview.md) |
| Research plan: the experiments EXP-01..13 | [docs/spec/08-research-plan.md](docs/spec/08-research-plan.md) |
| Roadmap, iteration status | [docs/plan/roadmap.md](docs/plan/roadmap.md) |
| Plan of each iteration | [docs/plan/iterations/](docs/plan/iterations/) |
| Architecture decisions | [docs/adr/](docs/adr/README.md) |
| Research summary, recommended pipeline | [docs/research/summary.md](docs/research/summary.md), `evals/configs/recommended.json` |
| Research findings and current defaults | [docs/research/findings.md](docs/research/findings.md) |
| Candidate models, exact ids, status | [docs/research/models.md](docs/research/models.md) |
| Prompt history (one file per session) | [docs/prompts/](docs/prompts/README.md) |
| Documentation hub, guide, build journal, handbook (I22) | [docs/README.md](docs/README.md), [docs/guide/](docs/guide/README.md), [docs/journal/](docs/journal/README.md), [docs/handbook/](docs/handbook/README.md) (configuration reference: [configuration.md](docs/handbook/configuration.md)) |
| Documentation website (VitePress), link check, Docs workflow | [tools/docs-site/](tools/docs-site/README.md), `.github/workflows/docs.yml`; <https://gray0072.github.io/ai-rag-doc-search/> |
| Books (Markdown, one file per edition) | [data/books/](data/books/README.md) |
| Corpus download and build scripts | [tools/corpus/](tools/corpus/README.md) |
| Golden set, experiment configs, reports | `evals/datasets/`, `evals/configs/`, `evals/reports/` (from I03/I04) |
| Pipeline shared by the lab and the service: configuration, LLM stages, factory, answerer and agent | `src/DocSearch.Pipeline` |
| Service (M5): Aspire AppHost, API, EF Core storage, ingestion, search, answers, paragraphs, conversations | `src/DocSearch.AppHost`, `src/DocSearch.ServiceDefaults`, `src/DocSearch.Api`, `src/DocSearch.Infrastructure`; [spec 09](docs/spec/09-service.md), [ADR-0008](docs/adr/0008-service-architecture.md), [ADR-0009](docs/adr/0009-vector-storage-pgvector.md), [ADR-0010](docs/adr/0010-answers-api-streaming-conversations.md) |
| Web app (I16): chat, reading pane, library; Vite + React + TypeScript, Vitest, Playwright smoke test against a stub API | `src/web`; [spec 10](docs/spec/10-web-app.md), [ADR-0011](docs/adr/0011-web-app-stack.md) |
| Documents, versions, job queue and worker, admin API (I17) | `src/DocSearch.Infrastructure/Documents`, `src/DocSearch.Infrastructure/Jobs`, `src/DocSearch.Api/Modules/Documents`; [spec 11](docs/spec/11-documents.md), [ADR-0012](docs/adr/0012-documents-versions-job-queue.md) |
| Users and access (I18): sign-in, the admin role, groups, access lists per document, the visitor of a request, conversation owners | [spec 12](docs/spec/12-users-access.md), [ADR-0015](docs/adr/0015-users-and-document-access.md); `src/DocSearch.Infrastructure/Identity`, `src/DocSearch.Infrastructure/Access`, `src/DocSearch.Api/Modules/Auth`, `src/DocSearch.Api/Modules/Access`, `src/DocSearch.Api/Hosting/Visitor.cs` |
| Observability (I19): traces, metrics, cost per answer, budgets, feedback; the runbook | [spec 13](docs/spec/13-observability.md), [ADR-0013](docs/adr/0013-observability-genai-traces.md), [runbook](docs/runbooks/observability.md); `src/DocSearch.AI/Telemetry`, `src/DocSearch.Infrastructure/Telemetry`, `src/DocSearch.Infrastructure/Usage` |
| Tests: unit, integration (Testcontainers), shared fakes | `tests/DocSearch.UnitTests`, `tests/DocSearch.IntegrationTests`, `tests/DocSearch.Testing` |
| CI and Dependabot | `.github/workflows/ci.yml` (jobs `dotnet`, `web`, `eval`), `.github/workflows/release.yml` (I21), `.github/dependabot.yml` |
| Deployment (I21): Dockerfiles, compose stack, Caddyfile, deploy/backup/restore scripts, stack smoke test | `deploy/`, `deploy/docker/`, `src/web/e2e/stack`; [spec 15](docs/spec/15-deployment.md), [ADR-0016](docs/adr/0016-deployment-docker-compose.md), [runbook](docs/runbooks/deployment.md) |
| Evaluation in CI (I20): suite, reference, CI cache manifest; live answer sampling | `evals/ci/`, `tools/eval/ci-cache.sh`, [spec 14](docs/spec/14-evaluation-ci.md), [ADR-0014](docs/adr/0014-evaluation-in-ci-cache-replay.md), [handbook: change a model or a prompt](docs/handbook/change-a-model-or-prompt.md) |
| FilmSearch, for reuse of the provider layer and conventions | `../ai-rag-film-search` (its AGENTS.md has many pitfalls of the same tools) |

## Session workflow

1. **Log the prompt first** (see "Prompt logging" below).
2. Find the iteration: the owner names it (e.g. "do I05"), or take the next `todo` iteration from the roadmap whose
   dependencies are `done`. Read its plan file and the spec sections it links.
3. Set the iteration status to `in progress` in [roadmap.md](docs/plan/roadmap.md) and in the plan file.
4. Work directly on `main`. No branches, no pull requests.
5. Work in small steps. Build and run tests often. Tick tasks in the plan file as they are done.
6. If the plan or spec turns out wrong, **update the doc** in the same change and say so. Do not silently deviate. A
   real decision with alternatives gets an ADR.
7. At the end of the iteration: fill in the "Result" section of the plan (what was done, deviations, decisions, numbers,
   follow-ups, session ids), set status `done`, update findings and the README if setup changed.
8. Commit only when the owner asks. Commit message rules are below.
9. **Before every push, run all checks locally**: `dotnet build` (warnings are errors), `dotnet format
   --verify-no-changes`, `dotnet test`. Push only when everything is green, then check the CI run
   (`gh run list --branch main`) and fix a red run right away.

If a session ends before the iteration is finished, write the current state and next steps in the "Result" section
under a "Progress" heading so the next session can continue.

## Prompt logging (required)

Every prompt from the owner is saved to the prompt history, **in English first, then verbatim in the original language**:
- File: `docs/prompts/sessions/YYYY-MM-DD_SNN_<topic>.md`. `SNN` continues the numbering across the project (look at the
  existing files to find the next number). One file per session; parallel sessions each get their own file.
- Add each new prompt of the session as `## Prompt N` with two ```` ```text ```` blocks: `English:` (a faithful, complete
  translation) and `Original (ru):` / `Original (sv):` / … (verbatim: do not shorten or fix typos). A prompt written in
  English gets only the `English:` block. Messages sent mid-turn are separate prompts. Format: [docs/prompts/README.md](docs/prompts/README.md).
- Replace secrets with `<redacted>`.
- Add the session to the index table in [docs/prompts/README.md](docs/prompts/README.md) and fill in the "Outcome" line at the end.

## Languages

- **English** for code, comments, docs, commit messages, prompts in `Prompts/`, and the evidence of the golden set.
- Questions are supported in **English, Russian and Swedish**; answers come in the language of the question. Every
  golden question has en, ru and sv variants.
- The owner may write prompts in Russian. Answer the owner in the language of the prompt; write project files in English.

## Research rules

- **Measure before deciding.** A default (chunking, model, parameter) changes only on evidence from the harness:
  a report in `evals/reports/` and a row in [findings](docs/research/findings.md).
- **Write the hypothesis before the run** (it is in the research plan; refine it in the iteration plan if needed).
- **Tune on `dev`, conclude on `test`.** Do not pick parameters by looking at test results. Report 95% confidence
  intervals; a difference inside the interval is "no difference".
- **Report cost next to quality**: tokens sent to the answer model, build time, latency, USD.
- **Cloud budget rule (owner, 2026-12-21)**: use only cheap models at the level of DeepSeek V4.1 Flash
  (`deepseek-flash`, `gemini-embedding`, `claude-haiku` as the judge); no Sonnet, GPT-6 or other expensive models.
  The OpenRouter credit is small (about $7 left on 2026-12-21): estimate the cost of a run before it, prefer dev and
  cached runs, and write the money spent in the iteration Result.
- **Look at failures**, not only averages: every report lists the worst questions with what was retrieved.
- A negative result (a reranker that does not help) is a result: record it.
- Do not tune the golden set to the system. Fix a question only when it is wrong (bad quote, ambiguous wording), note
  the fix in the dataset README, and bump the dataset version.

## Engineering rules

### General
- Follow the spec. Requirement ids (`FR-…`, `NFR-…`) can be referenced in tests and plans.
- Do not add a new package or tool without a reason written in the iteration Result (or an ADR if it is a significant
  choice). Package versions live in `Directory.Packages.props`.
- Keep `Core` free of provider types: it depends on its own interfaces (`IChunker`, `IRetriever`, `IReranker`,
  `IAnswerer`) and on Microsoft.Extensions.AI abstractions.

### .NET
- .NET 10, nullable enabled, warnings as errors, file-scoped namespaces, `sealed` by default.
- Async all the way with `CancellationToken`. `TimeProvider` instead of `DateTime.UtcNow`.
- Tests: xUnit v3 on Microsoft.Testing.Platform, Shouldly. Unit tests must not need LM Studio or network: fake
  embedding generators and scripted chat clients (as in FilmSearch). Real-model checks belong to evaluations.

### AI code
- Business code depends only on `IChatClient` and `IEmbeddingGenerator`; provider details stay in `DocSearch.AI`.
- Prompts live in versioned files (`src/DocSearch.AI/Prompts/<name>.vN.md`). A meaningful change creates a new version;
  the version is part of the configuration and of every report.
- Structured output: JSON Schema from C# types, validate, retry once with the error, then fallback. Invalid LLM output
  never crashes a run; it is counted.
- Book text and model output are untrusted data when they go into a prompt.
- Every cache key includes everything that changes the output (model id, prefix, prompt version, input hash).
- Text sent to a model must not depend on the OS: no `AppendLine`, `Environment.NewLine` or `WriteLine` in prompt
  code (the cache key hashes the text; I21 found the rerank prompt in CRLF on Windows and LF on Linux, so every cached
  rerank missed in CI and in the containers). `LlmListwiseReranker.LineBreak` keeps the measured CRLF.

### Corpus
- `data/books/*.md` are generated by `tools/corpus/build.py`. Fix text problems there, then rebuild. Changing a book
  file can move paragraph ids: run the dataset validator afterwards.
- Never add copyrighted texts to the repository ([ADR-0003](docs/adr/0003-corpus-public-domain-editions.md)).
  `data/books/private/` is gitignored for the owner's own copies.

## Commands

Corpus (Git Bash, Python 3.10+):

```bash
bash tools/corpus/download.sh                                   # sources into tools/corpus/.cache
python -I tools/corpus/build.py tools/corpus/.cache data/books  # rebuild the Markdown books
```

.NET (from the repository root; the same checks run in CI, `.github/workflows/ci.yml`):

```bash
dotnet build                                   # warnings are errors
dotnet format --verify-no-changes              # format check (dotnet format fixes)
dotnet test                                    # unit and integration tests: no LM Studio, no network; integration tests need Docker
dotnet test -- --filter-method "*Splitter*"    # runner options after -- (Microsoft.Testing.Platform)
```

Lab (`--books <folder>` overrides the corpus folder; by default `data/books` of the repository):

```bash
dotnet run --project src/DocSearch.Lab -- corpus stats                        # per edition: chapters, paragraphs, words, tokens
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001 -c 2     # a paragraph with 2 neighbors on each side
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes" -e oz/en # paragraph ids that contain a quote
dotnet run --project src/DocSearch.Lab -- models list [-p lmstudio] [-f embed]  # what each provider offers, * profiles that use it
dotnet run --project src/DocSearch.Lab -- embed "text" ["text2" ...] [-p bge-m3] [--query]  # vectors, cosine to the first, usage
dotnet run --project src/DocSearch.Lab -- chat "question" [-p gemma-12b-qat] [--cache true]   # one answer with the lab-chat prompt
dotnet run --project src/DocSearch.Lab -- cache stats                         # entries of .cache/ai-cache.db per kind and model
dotnet run --project src/DocSearch.Lab -- dataset validate [-w] [--require-reviewed]  # golden set against the corpus (FR-E1)
dotnet run --project src/DocSearch.Lab -- dataset stats | review | split      # type mix; review sheet; dev/test split
dotnet run --project src/DocSearch.Lab -- dataset draft -b oz -c 2-6 -p gemma-26b-a4b-qat  # LLM drafts into evals/datasets/drafts
dotnet run --project src/DocSearch.Lab -- dataset translate -p gemma-26b-a4b-qat [--ids ...]  # fill ru/sv with the glossary
dotnet run --project src/DocSearch.Lab -- index build -c evals/configs/baseline.json [--set index.chunking.size=256]
dotnet run --project src/DocSearch.Lab -- index bench -c evals/configs/exp-04/base.json -p bge-m3 [-p ...] [-s dev] [-n 60]  # cold build, latency, USD
dotnet run --project src/DocSearch.Lab -- chunks inspect -c evals/configs/exp-02/paragraph-pack-512.json --chapter oz/en/c05
dotnet run --project src/DocSearch.Lab -- search "question" -c evals/configs/baseline.json [-k 5]
dotnet run --project src/DocSearch.Lab -- eval retrieval -c a.json -c b.json [-s dev|test|all] [-l en] [-e EXP-02 --label x] [-b a] [--cold]
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-11/native.json --match chapter --book alice jungle-book [-l ru sv]  # translated editions
dotnet run --project src/DocSearch.Lab -- eval diff <report.json>#<run> <report.json>#<run> [-m recall@B2000]
dotnet run --project src/DocSearch.Lab -- eval closed-book -p deepseek-flash -n 30         # answers without retrieval
dotnet run --project src/DocSearch.Lab -- ask "question" [-c evals/configs/baseline.json] [--set answer.profile=gemma-12b-qat] [--passages]  # cited answer
dotnet run --project src/DocSearch.Lab -- eval answers -c a.json [-c b.json] [-s dev] [-l en] [-t multi-hop] [-j deepseek-flash | --no-judge] [-p 4] [-e EXP-07 --label x]
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-10/rag.json -c evals/configs/exp-10/book.json [-s test] [--cold]  # RAG vs whole book in context
dotnet run --project src/DocSearch.Lab -- ask "question" -c evals/configs/exp-12/agent-3.json   # agent with search/read tools; prints its trace
dotnet run --project src/DocSearch.Lab -- eval labels -r <answers.json>#<run> [-r ...] -n 40   # answers to label by hand
dotnet run --project src/DocSearch.Lab -- eval judge-agreement -j claude-haiku [-j deepseek-flash] [-e EXP-07]  # judge vs hand labels
dotnet run --project src/DocSearch.Lab -- eval followups -c evals/configs/recommended.json [-p deepseek-flash] [-l ru] [-e EXP-M5 --label x]  # raw vs rewritten vs golden follow-ups (I15)
dotnet run --project src/DocSearch.Lab -- eval ci [--update-reference] [--export-cache .cache/ci]   # the CI suite (evals/ci/suite.json) vs evals/ci/reference.json; with the full cache: the paid dev run (I20)
bash tools/eval/ci-cache.sh eval [--summary f] | download | publish            # the CI step: offline replay from the CI cache | fetch and unpack it | upload a new one (I20)
dotnet run --project src/DocSearch.Lab -- eval live --api http://127.0.0.1:5190 --email admin@docsearch.local [--password-env DOCSEARCH_ADMIN_PASSWORD] [--days 7] [-n 40] [-j claude-haiku]  # sample and judge the service's stored answers (I20); signs in as the admin (I18), password from the environment variable
```

Service (I14, I15; Docker needed for the AppHost and the integration tests; design: [spec 09](docs/spec/09-service.md)):

```bash
dotnet run --project src/DocSearch.AppHost      # PostgreSQL + pgvector (docsearch-postgres) and the API; dashboard URL in the console
curl http://127.0.0.1:5190/health               # the API (launch profile ports: http 5190, https 7190; dashboard https 17190); also /alive, /openapi/v1.json
curl -c .cache/admin.jar -X POST http://127.0.0.1:5190/api/auth/login -H "Content-Type: application/json" -d '{"email":"admin@docsearch.local","password":"<password>"}'  # I18: the admin's cookie ds_auth into a jar; every /api/admin call below needs -b .cache/admin.jar
curl -b .cache/admin.jar -X POST http://127.0.0.1:5190/api/admin/import   # import the books again (admin role); returns the report, 409 while one runs
curl -b .cache/admin.jar http://127.0.0.1:5190/api/auth/me   # I18: { authenticated, email, roles, groups }; also POST /api/auth/register and /api/auth/logout
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" -d '{"question":"Who is Toto?","k":5,"books":["oz"]}'  # hits, timings
curl -X POST http://127.0.0.1:5190/api/search -H "Content-Type: application/json" --data-binary @question-ru.json  # ru/sv: a UTF-8 file
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -d '{"question":"Who is Toto?"}'  # agent answer, citations, passages, steps, usage
curl -N -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -H "Accept: text/event-stream" -d '{"question":"Who is Toto?","method":"rag"}'  # SSE events
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" --data-binary @ask-ru.json  # {"question":"…","language":"ru"} in a UTF-8 file
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c02/p001?before=2&after=2"   # a paragraph with its neighbors in the chapter (I15); 404 paragraphNotFound
curl -X POST http://127.0.0.1:5190/api/ask -H "Content-Type: application/json" -d '{"question":"How long was he?","conversationId":"<id>"}'  # a follow-up: rewritten with the history, then answered
curl -c me.jar -b me.jar http://127.0.0.1:5190/api/conversations   # the latest 50 of the owner (the ds_anon cookie of the first ask, or the user); also GET and DELETE /api/conversations/<id>
curl -b .cache/admin.jar http://127.0.0.1:5190/api/admin/conversations   # I18: every owner's conversations (admin); also /api/admin/conversations/<id>
curl -b .cache/admin.jar -X PUT "http://127.0.0.1:5190/api/admin/documents/oz/en?wait=true" -H "Content-Type: text/markdown" --data-binary @oz.md  # upload a version (I17); 202 + job without wait; a new document is private (I18)
curl -b .cache/admin.jar http://127.0.0.1:5190/api/admin/documents/oz/en    # versions; also GET /api/admin/documents, DELETE .../oz/en and .../oz/en/versions/1
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c02/p001?version=1"   # a paragraph of a retired version
curl -b .cache/admin.jar -X POST http://127.0.0.1:5190/api/admin/reindex -H "Content-Type: application/json" -d '{"configFile":"evals/configs/x.json"}'  # side-by-side index
curl -b .cache/admin.jar http://127.0.0.1:5190/api/admin/jobs               # the latest 50 jobs; also /api/admin/jobs/<id>
curl -b .cache/admin.jar http://127.0.0.1:5190/api/admin/documents/manual/en/access   # I18: { edition, public, users, groups }; PUT it with {"public":true} or {"users":[...],"groups":[...]}
curl -b .cache/admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access/users/ann@example.com   # grant a user (DELETE revokes); .../access/groups/<name> for a group
curl -b .cache/admin.jar -X PUT http://127.0.0.1:5190/api/admin/groups/support   # create a group; PUT|DELETE /api/admin/groups/<name>/members/<email>; GET /api/admin/users, /api/admin/groups
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190 -e EXP-M5 --label x  # parity: in memory vs the service
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/recommended.json --api http://127.0.0.1:5190 -s dev -j claude-haiku -e EXP-M5 --label x  # answer parity (agent); -c evals/configs/baseline.json: rag
curl -X POST http://127.0.0.1:5190/api/ask -H "X-Client-Id: reader-1" -H "Content-Type: application/json" -d '{"question":"Who is Toto?"}'  # I19: response has paid and traceId; the client's daily budget
curl -b me.jar -X POST http://127.0.0.1:5190/api/conversations/<id>/turns/1/feedback -H "Content-Type: application/json" -d '{"rating":"down","reason":"wrong chapter"}'  # I19: rate a turn; I18: only the conversation's owner (its cookie)
curl -b .cache/admin.jar "http://127.0.0.1:5190/api/admin/feedback?rating=down"   # I19 (admin role): ratings with trace ids; runbook docs/runbooks/observability.md
curl -b .cache/admin.jar "http://127.0.0.1:5190/api/admin/usage?days=7&top=10"   # I19 (admin role): budgets, cost per day, the most expensive answers
dotnet test --project tests/DocSearch.UnitTests          # unit tests only (no Docker)
dotnet test --project tests/DocSearch.IntegrationTests   # Testcontainers PostgreSQL + the API in process
dotnet tool restore                                       # dotnet-ef (local tool, .config/dotnet-tools.json)
dotnet ef migrations add I14_AddSomething --project src/DocSearch.Infrastructure --output-dir Persistence/Migrations
dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api   # the API's OpenRouter key
dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api        # I18: the admin account admin@docsearch.local (Development), seeded at startup
```

Web app (I16, `src/web`, Node 24; design: [spec 10](docs/spec/10-web-app.md)):

```bash
cd src/web && npm install                       # once; the AppHost runs it on start (AddViteApp, WithNpm)
npm run dev                                     # http://localhost:5173, /api proxied to API_URL or http://127.0.0.1:5190
npm run lint && npm run format:check && npm run typecheck && npm test   # the CI web job before the build
npm run build && npm run e2e                    # Playwright smoke test: vite preview + stub API (e2e/stub-api) on 4190
npm run stub-api:record -- http://127.0.0.1:5190   # re-record the stub's responses from a running API ($0: cached golden questions)
BASE_URL=<web url> npm run screenshots          # docs/images/screenshots (I22); deletes the conversations it made
```

Deployment (I21, `deploy/`; design: [spec 15](docs/spec/15-deployment.md), operations: [runbook](docs/runbooks/deployment.md)):

```bash
cd deploy && cp .env.example .env               # IMAGE_PREFIX=docsearch, DOCSEARCH_TAG=local, HTTP_PORT, POSTGRES_PASSWORD, the key
docker compose -f compose.yaml -f compose.build.yaml build              # docsearch-api:local, docsearch-web:local
docker compose -f compose.yaml -f compose.build.yaml up -d --wait       # postgres, api, web, proxy (http://127.0.0.1:$HTTP_PORT)
bash tools/eval/ci-cache.sh download            # (repository root) the CI cache for an offline stack, as the release workflow
docker compose -f compose.yaml -f compose.build.yaml -f compose.smoke.yaml up -d --wait   # API offline on the CI cache, $0
cd src/web && E2E_BASE_URL=http://127.0.0.1:8088 npm run e2e:stack   # Playwright smoke test of the stack
./deploy.sh <tag> | ./backup.sh | ./restore.sh <dump> [tag]          # on the server (deploy/)
docker compose down -v                          # stop and delete the stack's volumes (database, AI cache, certificates)
```

Documentation (I22; Node 24; every page has a breadcrumb at the top and a "See also" line at the bottom):

```bash
node tools/docs-site/check-links.mjs           # every relative link and anchor of the repository's Markdown (CI: Docs workflow)
cd tools/docs-site && npm install && npm run build   # the website in dist/ (fails on a dead page link); npm run dev to preview
```

Configuration files, metrics and report layout: [evals/README.md](evals/README.md).

AI configuration: `src/DocSearch.Lab/appsettings.json`, section `AI`: providers (`lmstudio`, `openrouter`, `llamacpp`)
and profiles (chat, embedding, rerank) that name a provider and a model. Candidates and their status:
[docs/research/models.md](docs/research/models.md). Log lines of AI calls (cache hits, tokens, cost, retries) go to
stderr. The OpenRouter key: `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Lab`.
The service's configuration is `src/DocSearch.Api/appsettings.json` (`Pipeline:ConfigFile`, `Corpus:BooksPath`,
`Search`, an `AI` section with only the profiles it uses; keys in [spec 09 §5](docs/spec/09-service.md#5-configuration)),
its key in the API's own user secrets.

Pitfalls:
- Test fixtures with verse need the Markdown hard break (two trailing spaces). Editors and `.editorconfig` trim
  trailing whitespace, so the tests write it as `{Br}` in an interpolated raw string.
- The console is switched to UTF-8 by the lab; in an old Windows console Cyrillic may still need `chcp 65001`.
- AI unit tests use `FakeOpenAIProvider` (`tests/DocSearch.Testing`, shared by the unit and integration tests): an OpenAI-compatible HTTP handler in memory
  (embeddings, chat completions, model lists, scripted failures), passed to `AiProviders` as `transport`. Lab commands
  are tested through `LabCli.Create(output, error, ai)` with a `LabAiFactory` over it and a temp cache file.
- The configuration binder appends to a list that already has items: list options default to empty and fall back in
  code (`ProviderOptions.ModelsPaths`).
- A running `lab` process (a long `dataset draft`) locks `src/DocSearch.Lab/bin`: build and test meanwhile with
  `dotnet test --artifacts-path .cache/artifacts`.
- Golden questions: `lab dataset validate -w` after every edit of `golden.jsonl` or of a book file; quotes are matched
  in the normalized text (no `_` of emphasis). Drafts and translations of a local model need a reader: see the I03
  result for how they fail.
- Python scripts that write files on Windows: open them with `newline=""` (or `"\n"`), else text mode writes CRLF.
- `lab eval retrieval -s test` (or `all`) appends a line to `evals/reports/test-runs.md`, also without `-e`: tune on
  dev. Tests pass `--reports <temp folder>` so that they never write into the repository.
- Configuration files are strict: an unknown key is an error. A new option (a chunking strategy, a reranker) is added
  to `PipelineConfig` and its validation by the iteration that implements it.
- Experiment configs inherit `evals/configs/baseline.json`: when the baseline changes (I05 made it `paragraph-pack`),
  configs of earlier experiments must pin what they were run with (`exp-01/*` pin `fixed-512` and depth 50). A
  `chunking` object with the same `strategy` as its base is merged key by key, so pin every parameter that matters.
- Report JSON is compact (≈ 0.6 MB for 4 runs × 267 queries): read the `.md`, diff with `lab eval diff`.
- Since I06 the baseline embeds with `gemini-embedding` through OpenRouter ([ADR-0005](docs/adr/0005-research-baseline-cloud-embedding.md)):
  texts that are not in `.cache/ai-cache.db` need the OpenRouter key and the network. Configs of EXP-01..03 pin
  `embeddinggemma`; a new experiment that must stay comparable with them pins it too.
- Since I07 the baseline also reranks the top 20 with an LLM (`deepseek-flash`, [ADR-0006](docs/adr/0006-llm-listwise-reranking.md)):
  a question that is not cached costs a chat call (~0.75 s). Configs of EXP-01..05 pin `"rerank": { "method": "none" }`;
  a new experiment that must stay comparable with them pins it too. Offline, set the rerank method to `none`.
- Qwen3-Embedding retrieves better without its query instruction (EXP-04): use `"prefixes": false` with the `qwen3-*`
  profiles. Matryoshka truncation (`index.dimensions`) is allowed only for profiles marked `Matryoshka`.
- Retrieval stages since I07: `retrieval.mode: hybrid` with `retrieval.fusion`, `retrieval.books` (book filter) and
  `retrieval.rerank` (cross-encoder profile or LLM). Reranker scores are cached per (query, chunk) pair, LLM router and
  listwise answers as chat responses: a second run is a cache read. For latency use `eval retrieval --cold` (query-time
  calls skip the cache read; Gemini query embeddings then take 0.3–1 s each, so a cold run of 183 queries takes minutes).
- `lms load` does not start LM Studio's HTTP server: a lab call then fails with "connection refused" on 127.0.0.1:1234
  after its retries. Run `lms server start` first.
- `lab eval answers` answers `-p` queries at a time. `StructuredChat` keeps its `JsonSerializerOptions` read-only with
  the resolver set up front: schema creation on first use mutated shared options and threw under parallel calls.
- The answer judge must be of another family than the answer model (spec 07 §5). The default judge is `claude-haiku`
  (calibrated in I08); judge `claude-haiku` answers with `-j deepseek-flash`. The lab warns only when the judge profile
  is the answer profile. Answers and verdicts are cached chat responses: a re-run (another judge, a metric fix) makes
  no new answer calls.
- Claude models on OpenRouter think adaptively by default, and the reasoning tokens count against `MaxOutputTokens`:
  JSON answers were cut off. Top-level `reasoning_effort: none` does not stop it; the profile sends OpenRouter's
  `"reasoning": {"effort": "none"}` through `ExtraBody` (JSON text per field, part of the cache key). Sonnet 5.5 refuses
  `none` ("Reasoning is mandatory"): its profile uses `low`. `claude-haiku-think` keeps the old behavior for EXP-06.
- Enrichment (I09) is an index prefix of a chunk (`Chunk.IndexPrefix`, `IndexText`): embedded and scored by BM25,
  never shown to the answer model or the reranker. Chunk contexts (`index.context`) are cached chat responses keyed by
  chapter and chunk: changing the chunking writes them all again (~$0.13 with DeepSeek for the English corpus).
- Query transformations (`retrieval.query`) write English texts: for ru/sv questions they also translate, so read
  their per-language rows. A run that reuses another run's cached transformations (`hyde` then `hyde+original`) shows
  cache-read latency; time them with `--cold`.
- Provider-side prompt caching is counted: `(n cached)` in the cost tables, priced with
  `AI:Pricing:<model>:CachedInputPerMTokUsd`. OpenRouter spreads DeepSeek calls over providers, so only part of a
  repeated prefix hits the cache; put the long shared text first in the prompt.
- Long-context answers (I10, `answer.method: long-context`, `answer.scope`) send up to 177k tokens per question. DeepSeek
  on OpenRouter caches the repeated book prefix (99–100% hits in EXP-10), but an uncached call goes to whichever
  provider OpenRouter picks and was billed 2–4× the configured price: estimate before a run. The scopes
  `oracle-chapter` and `book` need a golden question (`lab ask` refuses them); the faithfulness judge reads only the
  cited chapters.
- Translated editions (I11): an index over `alice/ru` etc. can only be scored with `eval retrieval --match chapter`
  (chunks never overlap the English evidence; chapters mapped by `evals/datasets/chapter-map.json`, which
  `lab` checks against the corpus: update it when `build.py` changes the chapters of a translation). Chapter level puts
  every variant near 1.00, so compare translated indexes by `eval answers`; their citation metrics are 0 by construction.
  `retrieval.editionLanguages: question` needs the question's language: `lab search` detects it from the text.
- BM25 analyzes each chunk with the analyzer of its edition's language (English Porter, Russian and Swedish Snowball,
  own code in `Core/Text`); a query is analyzed once per language of the index.
- Agent mode (I12, `answer.method: agent`, `AgentAnswerer`): each `search` runs the configuration's retrieval pipeline,
  so each costs a rerank call (~$0.0002, in the usage table, not in "answer USD"). Chat calls with tools are cached too
  (tool declarations in the key; keys of calls without tools did not change). Without a response format DeepSeek
  often writes a line before a fenced JSON answer: `AgentAnswerer.JsonPart` takes the JSON out. The agent translates a
  ru/sv question into its own English queries and can get it wrong ("белый котик" became "white kitten").
- Long-context scope `routed-book` (I13) asks the configuration's LLM book router (`retrieval.books` with filter
  `router`) and reads the whole named book; unlike `book` it works in `lab ask`. A wrong route loses the answer (3% of
  test queries in EXP-13).
- `tools/eval/factorial.py <report.json> --levels a,b,c,d --names ...` computes main effects and interactions of a 2^k
  factorial whose run names are the levels joined by `-` (EXP-13); `-o <report.md>` appends the section.
- `lab index bench` re-embeds the whole corpus (the cache is written, not read): with a cloud profile it costs money
  (≤ $0.03 per profile for the English books).

Service pitfalls (M5, from I14):
- The configuration, its loader, the chunker and enrichment factory, the query embedder, the LLM retrieval
  stages and `PipelineFactory.WrapCandidates` live in `src/DocSearch.Pipeline` (namespace `DocSearch.Pipeline`), shared
  by the lab and the service ([ADR-0008](docs/adr/0008-service-architecture.md)); the lab's `DocSearch.Lab.Pipeline`
  keeps the in-memory index build, `chunks inspect` and the embedding bench. Since I15 `LlmAnswerer`, `AgentAnswerer`,
  `AnswerFactory` (builds both from a configuration) and `QuestionCondenser` are in `DocSearch.Pipeline.Answering`;
  the lab keeps `AnswerPipeline` and `AnswerJudge`. `AgentRunOptions` (an `IAgentObserver`, a token budget) default
  to the lab's run: the same messages and tools, so the same cache keys. Shared code gets models through
  `IPipelineAi` (providers and prompts; `LabAiSession` implements it), never through lab types. `StructuredChat` is in
  `DocSearch.AI.Chat`.
- Service projects (I14, [ADR-0008](docs/adr/0008-service-architecture.md)): `DocSearch.AppHost` (Aspire),
  `DocSearch.ServiceDefaults`, `DocSearch.Api` (modules `AddXxxModule()` / `MapXxxEndpoints()` in `Modules/`),
  `DocSearch.Infrastructure` (`DocSearchDbContext`, schema `docs`, migrations in `Persistence/Migrations`;
  `Hosting/AiSetup.cs` registers the AI services, `Hosting/PipelineSetup.cs` loads and checks the pipeline file at
  startup). The API's `appsettings.json` holds only the AI profiles it uses, equal to the lab's (`ServiceSettingsTests`
  fails otherwise): change a profile in both files or the cache keys split.
  Offset columns are `start_offset` / `end_offset` (`end` is reserved in SQL, so raw SQL needs no quoting).
- `dotnet ef` uses `DesignTimeDbContextFactory`, so Infrastructure is its own startup project (no API build, no
  database; the API does not reference `Microsoft.EntityFrameworkCore.Design`). Migration files come out with CRLF:
  convert them to LF (`sed -i 's/\r$//'`) before committing. They are `generated_code` for `dotnet format`.
- The AppHost's `docsearch-postgres` container is persistent (volume `docsearch-postgres-data`, password in the AppHost
  user secrets): it keeps running after the AppHost stops. Reset: `docker rm -f docsearch-postgres` and
  `docker volume rm docsearch-postgres-data`. psql inside it: `docker exec docsearch-postgres sh -c 'PGPASSWORD=$POSTGRES_PASSWORD psql -U postgres -d docsearch'`.
- Integration tests: one `pgvector/pgvector:0.8.7-pg17` container per test assembly (`PostgresFixture`, named
  `docsearch-tests-postgres-…`), the API through `DocSearchApiFactory` (environment `Testing`, so the API's user secrets
  are not loaded; migrations on startup; `AI:CachePath` `:memory:`). Every AI HTTP call goes to `factory.Transport`,
  which throws by default: set it to a fake provider handler for tests that embed or chat. The database is shared:
  assert on properties, or create an own database (`PostgresFixture.CreateDatabaseAsync`). A bad pipeline file makes
  `factory.CreateClient()` throw `OptionsValidationException`. The factory sets a dummy OpenRouter key; with
  `factory.Transport = fake.CreateHandler` (`new FakeOpenAIProvider { Dimensions = 3072 }`, the Gemini profile's size)
  an import of the real `data/books` takes a few seconds.
- Ingestion (I14, spec 09 §3): `Infrastructure/Ingestion` (`BookImporter`, `IndexIdentity`, `IndexStatus`). It chunks
  and embeds with the lab's code (`PipelineFactory`, `IndexEmbedder` on `Chunk.IndexText`), so the vectors come from
  `.cache/ai-cache.db`: a fresh database is imported in ~5 s with 930 cache hits and $0. If an import starts paying
  for embeddings, a cache key differs (profile options of the API vs the lab, prefixes, index text): stop and compare.
  `ImportOnStartup` (Development) runs before the API serves requests. The API's console log of an AppHost run is in
  the dashboard, or in the DCP files `%TEMP%\aspire-dcp*\*_out` (grep `Import of`, `cache hits`).
- Search (I14, spec 09 §4): `Infrastructure/Search` (`VectorQuery`, the only vector SQL; `PgVectorRetriever`;
  `SearchService`, which builds the shared pipeline at the first search with `WrapCandidates(..., rerankFallback: true)`).
  The pipeline always runs over `retrieval.depth` and the response keeps `k`, so the reranker sees the measured top 20.
  A failed rerank call is a `rerank: unavailable (...)` problem (hits in candidate order, `reranked: false`), a failed
  query embedding a 503 `embeddingUnavailable`. Uncached questions cost a Gemini query embedding (~1 s) and a DeepSeek
  rerank call (~1 s, ~$0.0002); the API's log lines show `cache hit` or the cost. `lab search ... -k 100` with the
  same question reads the API's cached rerank answer when the candidate lists are equal (a quick parity check).
  Integration tests share one imported database per class (`SearchApiFixture`); the fake reranker answers with the
  20 passages reversed, and chat responses are cached in memory, so a test that must reach the fake uses a new question.
- Parity (I14, spec 09 §6): `lab eval retrieval --api <url>` adds a run `<name>@api` per configuration that asks the
  service (`k` = depth) and maps its hits to the lab's chunks by id; it refuses a service that reports another
  configuration name, chunking or embedding (so no `--set` overrides), unknown chunk ids or other offsets, and
  `--cold`. The report's *API parity* section lists every query whose top 10 or metrics differ. The service's AI calls
  are not in the report's cost: compare `lab cache stats` (DeepSeek chat, Gemini embedding entries) before and after.
  With a warm cache the dev run (183 queries, both runs) takes ~10 s and $0; a query whose top 20 candidates came out
  in another order costs one rerank call (~$0.0002). I14: 183 of 183 identical, with the exact scan and with the
  forced HNSW index.
- Answers (I15, spec 09 §4): `Infrastructure/Answers/AnswerService` runs the agent or RAG of `AnswerFactory` over the
  search's own pipeline and editions (`SearchService.GetPipelineAsync`); `rag` answers with the `answer` section of
  `Pipeline:RagConfigFile` (`baseline.json`, checked at startup to have the main file's editions, index and retrieval).
  The service sends the lab's messages and tools, so a question the lab answered is all cache hits (the API log shows
  `chat deepseek-flash: cache hit` per call and `Answer agent: ... $x`; `costUsd` prices the cached tokens, it is not
  money paid). Query ids reach no prompt or cache key. A `books` filter or `Answers:MaxSteps` below `answer.steps`
  changes the agent's tools or system prompt: such answers miss the lab's cache. The SSE is written by hand
  (`AskEventStream`, the agent's observer); validation, 429 and `indexNotReady` are Problem Details before the stream.
  Paragraphs (`GET /api/paragraphs/{**id}`, `Infrastructure/Reading/ParagraphReader`) come from the database (the
  served version, an older kept one with `?version=`, I17), so a translated edition, which the corpus import skips, is
  a 404 `paragraphNotFound` until an administrator uploads it; so is a document the visitor may not read (I18).
- Answer parity (I15, spec 09 §6): `lab eval answers --api <url>` adds a run `<name>@api` per configuration (method
  `agent` or `rag` only; `-c baseline.json` for RAG, whose service configuration is `Pipeline:RagConfigFile`) after the
  in-memory run. It rebuilds the context from the response's `passages` (lab chunks cut to `paragraphIds`, `read`
  passages with `AgentContext.ReadPassage`) and stops (exit code 2) when a rebuilt passage's text differs from the
  service's; the trace's model calls have no tokens (the JSON has only `usage.modelCalls`). The *API parity* section
  compares answer text, citations, context (`contextHash`), tool calls and metrics per query. A first run that answers
  new questions can differ on a few queries: the en/ru/sv variants of one question run at the same time and the agent
  often searches the same text in two of them; both miss the cache, both call the provider, the cache keeps the last
  result, so the in-memory run used an embedding or rerank answer the service then cannot read (I15: 6 of 183, $0.001
  of service calls). Run it again: with everything cached it was 183 of 183 identical, $0.
- Answer integration tests (`AnswersApiFixture`): the fake provider's `ChatResponder` answers rerank calls (response
  format `ranking`) with the reversed top 20 and answer calls by a per-question script (`fixture.Script(question,
  FakeOpenAIProvider.ToolCalls(...), AnswersApiFixture.Answer(...))`; no script: a refusal). Chat responses are cached
  in memory, so every test uses its own question; settings that change a guardrail get their own factory
  (`fixture.CreateFactory(settings)`, its own cache). The fake reports 40 input tokens per chat call (`PromptTokens`).
  Rewrite calls (response format `standalone_question`) keep the follow-up unless `fixture.ScriptRewrite(followUp,
  standalone)`; `fixture.FailRewrite = true` makes them fail with 500.
- Conversations (I15, spec 09 §4): every ask is a turn (`ConversationStore`, tables `conversations` and `turns`). A
  follow-up goes through `QuestionCondenser` (`query-condense.v1`, the main file's answer profile) and the standalone
  question is answered, so it shares the cache of the same question asked alone. The turn is saved after the answer is
  complete and before the `answer` event, with no cancellation: a failed or cancelled answer stores nothing (the
  `started` event's new `conversationId` then gives 404). One OpenRouter provider of DeepSeek answers the rewrite with
  `{"question":""}` (3 of 45 in EXP-M5): the follow-up is then answered as asked with a `rewrite: …` problem.
  `lab eval followups` scores a follow-up with its golden question's evidence (query ids `<golden>/<language>`);
  `evals/datasets/followups.jsonl` is checked by `FollowUpSet.Validate` (dev, answerable, one per golden question).
- Service vector search ([ADR-0009](docs/adr/0009-vector-storage-pgvector.md)): the vector column is an untyped
  `vector` (several models side by side); the exact scan is the default (`Search:VectorIndex = Exact`); `Hnsw` uses
  the partial index `ix_chunk_embeddings_hnsw_3072` on `halfvec(3072)` (HNSW on `vector` stops at 2000 dimensions, on
  `halfvec` at 4000). The index is used only when the query repeats its expression `vector::halfvec(3072)` and its
  predicate `dimensions = 3072` literally: keep all vector SQL in `VectorQuery`. `hnsw.ef_search` (default 40 in
  pgvector) caps the rows of one index scan: the query sets it to `max(Search:HnswEfSearch, depth)` with `SET LOCAL`,
  inside a transaction, plus `hnsw.iterative_scan` for filters. At 930 vectors the planner alone prefers a scan and a
  sort of the halfvec expression, so the same transaction also sets `enable_seqscan`, `enable_sort` and `jit` off
  (`VectorQuery.SetHnswAsync`; without `jit` off JIT compiles the penalized plan for ~0.8 s): `Hnsw` really uses the
  index, and the integration test checks that plan. The index is raw SQL in a migration, not in the EF Core model
  snapshot.
- Documents (I17, [spec 11](docs/spec/11-documents.md)): a document is an `editions` row; each `documents` row is a
  version, and `editions.served_document_id` is the served one. Every vector SQL and every reader of paragraphs must
  go through the served version (`VectorQuery` joins `editions s ON s.served_document_id = d.id`; `ServedEditions` for
  the in-memory editions, reloaded when its stamp changes); retired versions are only read with `?version=`. Vectors
  are reused by (`model`, `dimensions`, `content_hash` of the embedded text), so a test that checks "embedded only the
  changed chunk" counts the fake provider's embedding inputs. The corpus import keeps an uploaded served version
  (`keptUpload`). Writes are jobs (`docs.jobs`, `JobStore`, `JobWorker` in the API, `Jobs:RunWorker`): one job runs
  at a time across processes, one active job per target (409); the startup import runs its job inline. jsonb columns
  reorder keys: compare parsed fields, not JSON text. The lab reads environment overrides with the prefix
  `DOCSEARCH_` (`DOCSEARCH_AI__CachePath`), the API without a prefix (`AI__CachePath`).
- Observability (I19, [spec 13](docs/spec/13-observability.md)): the GenAI middleware (`UseOpenTelemetry`) is added by
  `AiProviders` only when `Telemetry.Enabled` (the service; the lab stays `Off`), **inside** the response cache: a
  `chat {model}` / `embeddings {model}` span is a paid provider call, a cache hit is only a `cache chat` /
  `cache embeddings` span. Do not move it outside the cache and do not change messages for telemetry (cache keys,
  parity). Own spans use `PipelineTelemetry.Source` (`DocSearch`); the GenAI and cache spans `DocSearch.AI`
  (registered in ServiceDefaults). Content (questions, prompts, tool arguments) only with `Telemetry:CaptureContent`,
  which fails startup outside Development and `Testing`.
- Cost per request (I19): `AiUsageScope.Begin()` (an `AsyncLocal`) collects every ledger entry of the request; the
  ask stores the summary (`paid_usd`, `provider_calls`, `cache_hits`) with `trace_id` and `client_id` on the turn.
  `AiUsageLedger` still keeps all entries in memory because `BookImporter` reads `Ledger.Entries` marks: switch the
  importer to a scope, then stop keeping entries. Budgets sum `paid_usd` of today's turns (UTC): a soft cap, and failed
  answers (no turn) are not counted. The client is `IClientIdResolver`: since I18 `UserClientIdResolver` (`user:<id>`
  for a signed-in user, else `X-Client-Id` or `anonymous`), registered by `AddAuthModule` before the modules, whose
  default is a `TryAdd`.
- Telemetry tests (I19): `TelemetryTests` add the in-memory exporter (`OpenTelemetry.Exporter.InMemory`) to a factory
  of `AnswersApiFixture.CreateFactory(settings, configureServices)` and send their own `traceparent`, then read the
  spans of that trace only. They run in a non-parallel collection: meters are listened to by name across the process.
  Postgres keeps microseconds, so a time returned before a reload is truncated to microseconds (`FeedbackStore`).
  Unit tests of spans use `SpanCollector` (`tests/DocSearch.Testing`); its listener matches the source **by name**: a
  static `ActivitySource` field first touched inside `ShouldListenTo` is still null there.
- NU1903 on restore (YamlDotNet 18.1.0 under Aspire.Hosting, advisory GHSA-r5w3-c3gf-w53h): `Directory.Packages.props`
  pins `YamlDotNet` 18.1.2 (transitive pinning).
- CI (`.github/workflows/ci.yml`, three jobs on `ubuntu-latest`): `dotnet` (20 min: restore, Release build, format
  check, then unit tests and integration tests as two steps (`dotnet test --project ...`); the runner's Docker runs the Testcontainers
  database), `web` (lint, format, typecheck, Vitest, build, the Playwright smoke test against the stub API) and `eval`
  (the offline replay of I20). Neither .NET test step needs `.cache/ai-cache.db` (not in the repository): unit tests
  write temp caches, integration tests use `:memory:` and the fake provider. The release workflow
  (`.github/workflows/release.yml`, I21) runs only on `v*` tags and by hand. The migrations test asserts `HasPendingModelChanges()` is false, so a model
  change without `dotnet ef migrations add` fails `dotnet test` locally and in CI (no separate `dotnet ef` step).
  Dependabot (`.github/dependabot.yml`, weekly): NuGet (`Directory.Packages.props`, `dotnet-ef` in
  `.config/dotnet-tools.json`; groups aspire, opentelemetry, efcore, ai, testing; no major updates of `Microsoft.*`,
  `Npgsql.*`, `EFCore.*`, `dotnet-ef`), GitHub Actions, npm (`src/web`, `tools/docs-site`), the base images of `deploy/docker` and the
  images of `deploy/compose.yaml` (I21). It does not see the Aspire AppHost SDK version in `DocSearch.AppHost.csproj`
  or the pgvector image tag in C# strings (`AppHost.cs`, `PostgresFixture.cs`): update them by hand, the tag in those
  two places and `deploy/compose.yaml` (`compose.smoke.yaml` uses it too).
- Evaluation in CI (I20, [spec 14](docs/spec/14-evaluation-ci.md), [ADR-0014](docs/adr/0014-evaluation-in-ci-cache-replay.md)):
  the job `eval` runs `bash tools/eval/ci-cache.sh eval`, which downloads the CI cache named in `evals/ci/cache.json`
  (an asset of the GitHub pre-release `ci-cache`, checked by SHA-256) and replays `evals/ci/suite.json` offline. Any
  change of a model input (prompt, model or profile option, chunking, retrieval setting, golden question, suite) fails
  it with exit code 4 (a cache miss, the call named): run `lab eval ci` with the full cache (the misses are paid), then
  `lab eval ci --update-reference --export-cache .cache/ci` (all hits), `bash tools/eval/ci-cache.sh publish`, and
  commit `evals/ci/reference.json` and `cache.json` with the change ([handbook](docs/handbook/change-a-model-or-prompt.md)).
  Publish before the push, or the job cannot download the file. Exit code 1: a gate is worse than the reference beyond
  its paired 95% interval over the questions. The export is reproducible (the same entries give the same bytes), so the
  file can be rebuilt from the full cache for $0.
- `AI:Offline` (`DOCSEARCH_AI__Offline=true`) makes any AI client cache-only (`OfflineHandler`, `AiCacheMissException`,
  `AiProviders.CacheMisses`; no API key needed). The lab's environment prefix is `DOCSEARCH_`: a worktree without
  `.cache/` reads the main cache with `DOCSEARCH_AI__CachePath=D:/Projects/my/ai-rag-doc-search/.cache/ai-cache.db`;
  together with `DOCSEARCH_AI__Offline=true` a run against it is a free check that everything is cached.
- `lab eval live` (I20) reads only `GET /api/admin/conversations` (the latest 50 of every owner, since I18) and
  `GET /api/admin/conversations/{id}`, signed in as the admin (`--email` or `DOCSEARCH_ADMIN_EMAIL`, the password in
  the environment variable of `--password-env`, default `DOCSEARCH_ADMIN_PASSWORD`); the faithfulness judge sees the
  cited paragraphs, not the turn's whole context (not stored), so it is a lower bound. Its reports go to
  `.cache/live/` and are not committed: they contain users' questions.
- Users and access (I18, [spec 12](docs/spec/12-users-access.md), [ADR-0015](docs/adr/0015-users-and-document-access.md)):
  - Every `/api/admin/...` endpoint is in the group `AuthModule.MapAdminGroup()` (policy `admin`) in every
    environment: 401 without the cookie, 403 for a user without the role. A new admin endpoint goes into that group.
    No admin account exists until `Auth:Admin:Password` is set (user secrets; the email is `admin@docsearch.local` in
    `appsettings.Development.json`); the seeder logs a warning without it, and gives the role to an existing account
    only when its password matches.
  - The cookies `ds_auth` and `ds_anon` are always `Secure`. curl (cookie jar `-c` / `-b`) and browsers keep and send
    them to `127.0.0.1` and `localhost` over plain http, so `http://127.0.0.1:5190` works; .NET's `CookieContainer`
    does not, so `lab eval live` and the integration tests read `Set-Cookie` and send a `Cookie` header themselves. Any
    other host needs https.
  - Access is per document (`editions`): `is_public` plus `docs.edition_readers` (a user or a group).
    `AccessQueries.ReadableEditions(db, scope)` is the only definition of the rule; a new read path takes the request's
    `Visitor.Scope` and filters with it in SQL, and answers for a document the scope may not read exactly as for a
    missing one (404 `paragraphNotFound` / `chapterNotFound`, 400 `unknownBook`), never with a status that shows it
    exists. Search and answers take the `ReadableSet` of `SearchService.ReadableAsync(scope)`: its edition ids are the
    vector query's `@editions` (the filter before `LIMIT`), its books the accepted `books`.
  - Uploads are private until an administrator shares them (`PUT /api/admin/documents/{book}/{language}/access`);
    corpus imports are public; the migration `I18_UsersAndAccess` made every existing document public and gave old
    conversations the owner `Guid.Empty` (only `/api/admin/conversations` shows them).
  - Pipelines and agents are cached per readable set (`SearchService`, key: served stamp + readable edition ids). The
    anonymous set is the public corpus, so the parity runs (`eval retrieval|answers --api`, anonymous) keep the lab's
    cache keys. A user whose readable set has other books gets other tool declarations: those answers miss the lab's
    cache (as a `books` filter does). No cache key contains the access scope: every key holds its call's full input
    (spec 12 §7); never add a cache keyed by the question alone without the readable set.
  - Conversations belong to an owner (`Visitor.OwnerId()`: the user id, or the `ds_anon` id, issued by the first ask
    without `conversationId`). `ConversationStore` methods take the owner; another owner's conversation is 404.
    Sign-in moves the anonymous conversations (`ConversationStore.MoveAsync`) before the cookie is issued.
  - Integration tests (`DocSearchApiFactory`): every client of `CreateClient()` is one anonymous visitor
    (`factory.Visitor`, its `ds_anon` cookie a default header), so its conversations stay its own across clients.
    `CreateAnonymousClient()` is another visitor; `CreateAdminClientAsync()` signs in as the seeded
    `admin@docsearch.test`; `CreateUserClientAsync(email)` registers (if needed) and signs in a user;
    `CreateBrowserClient()` keeps cookies like a browser, over https, starting with none. Admin endpoints need the
    admin client now. The leakage suite uploads a private document and checks every read path.
  - Data protection keys: persisted only when `DataProtection:KeysPath` is set (I21: the image and the compose volume);
    otherwise the host's default key ring, fine in development. HTTPS and forwarded headers come from the I21 stack
    (Caddy, `ASPNETCORE_FORWARDEDHEADERS_ENABLED`). Not done: login rate limits beyond the lockout.
  - Packages: `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.16 (10.0.15 has the advisory
    GHSA-47j5-f64q-w7xc, NU1902 fails the restore); every Microsoft 10.0.15 package and the `dotnet-ef` tool moved to
    10.0.16 with it (else NU1109 downgrade errors).

Web app pitfalls (I16):
- The API types of the web app are hand-written (`src/web/src/api/types.ts`, [ADR-0011](docs/adr/0011-web-app-stack.md)):
  a change of a C# contract record (`Modules/*/…Contracts.cs`) changes that file in the same commit, and the stub
  recordings (`npm run stub-api:record`) when the app reads the changed field.
- The browser calls only `/api` on its own origin; Vite proxies it (dev and `vite preview`). Aspire passes the API as
  `API_HTTP` / `services__api__http__0`; the plain-HTTP endpoint is used first (Node does not trust the ASP.NET Core
  dev certificate). The SSE stream goes through the proxy unbuffered; a proxy in production (I21) must not buffer it.
- Chapter titles carry the book's own numbering ("Chapter I. The Cyclone" is `oz/en/c02`; Oz has an Introduction as
  chapter 1): show the title, never "number. title".
- A model call that answers instead of calling tools has the answer JSON as its `model` event text: the step list
  hides text that looks like JSON.
- Running the AppHost from a worktree without `.cache/`: set `AI__CachePath=<repository>/.cache/ai-cache.db` in the
  environment of `dotnet run --project src/DocSearch.AppHost`; the API inherits it and reads the lab's cache.
- The screenshots script and `stub-api:record` ask the real service: each run stores conversations (the record script
  deletes its own). The existing conversations show in the sidebar of the screenshots.
- Playwright needs its browser once per machine: `npx playwright install chromium` (CI: `--with-deps`).
- `.editorconfig` gives `ts`, `tsx`, `js`, `mjs`, `css` and `html` 2-space indents; Prettier reads it (the web code
  would otherwise be formatted with the repository's 4 spaces).

Deployment pitfalls (I21, [spec 15](docs/spec/15-deployment.md)):
- The API image keeps the repository layout under `/app` (`DocSearch.slnx`, `data/books`, `evals/configs`): a new file
  the service reads at runtime must be copied in `deploy/docker/api.Dockerfile` (and allowed by `.dockerignore`,
  which excludes `evals/` except `evals/configs/`, and `data/books/private/`).
- The API image is chiseled (no shell, curl or wget): `docker exec` cannot run a shell in it. Its health check is
  `dotnet DocSearch.Api.dll healthcheck` (`HealthProbe`, before the host is built); diagnose with
  `docker compose logs api` or from the `postgres` container. Npgsql needs `GSS Encryption Mode=Disable` in the
  connection string (no Kerberos library; otherwise an error line per connection).
- SQLite on a bind mount of Docker Desktop (Windows) hangs on its locks: the AI cache must be in a named volume
  (`compose.smoke.yaml` copies the CI cache into it with the `seed-ai-cache` one-shot service, owner uid 1654).
- The compose project `docsearch` names containers `docsearch-<service>-1` and volumes `docsearch_<name>`; the
  AppHost's `docsearch-postgres` and `docsearch-postgres-data` are different. A local test run of the stack next to
  another one: `COMPOSE_PROJECT_NAME=docsearch-<suffix>` and other `HTTP_PORT` / `HTTPS_PORT` in `deploy/.env`
  (`COMPOSE_FILE=compose.yaml:compose.build.yaml:compose.smoke.yaml` with `COMPOSE_PATH_SEPARATOR=:`).
- The compose stack runs `Production`: no OpenAPI document; the admin endpoints need the admin of `ADMIN_EMAIL` /
  `ADMIN_PASSWORD` in `deploy/.env` (I18). The import runs on start (`Ingestion__ImportOnStartup`); with an empty AI
  cache volume it pays the Gemini embeddings (~$0.03).
- Sign-in in the stack (I18): the cookies are `Secure`, so only HTTPS or `localhost` / `127.0.0.1` keeps them; the data
  protection keys are in the volume `docsearch_dataprotection-keys` (`DataProtection__KeysPath`), else a restart signs
  everyone out. The stack smoke test signs in as the admin of `compose.smoke.yaml` (test values).
- The stack smoke test (`npm run e2e:stack`) asks a golden dev question: with the offline CI cache another question
  fails with a cache miss (`AiCacheMissException` in the API log). A change of a model input needs a new CI cache
  (I20) before the release workflow can pass.
- Git Bash on Windows converts `/…` arguments of `docker` commands to Windows paths: run the deploy scripts with
  `MSYS_NO_PATHCONV=1` locally.

## Git

- Only one branch: `main`. Commits go straight to `main` after the local checks.
- Commit message: **one subject line only**, imperative, English, may start with the iteration id:
  `I05: add paragraph-pack chunker`. No body, no trailers, no `Co-Authored-By`, no mention of AI tools.
- Commit or push only when the owner asks.

## Local environment notes

- OS of the owner: Windows 11; shells: PowerShell and Git Bash. Laptop: RTX 4070 Laptop GPU (8 GB VRAM), 63 GB RAM.
  On battery the GPU throttles and local model calls time out: run experiments on mains power.
- Local endpoints use `127.0.0.1`, not `localhost`: from .NET, `localhost` cost ~2 s per process (IPv6 is tried first;
  LM Studio listens on IPv4), and the system proxy lookup another ~2 s (the lab turns the proxy off for loopback).
- LM Studio models live in `D:\LM\Models\<publisher>\<repo>\` (setting `downloadsFolder`). `lms get` does not know
  most GGUF embedders by name, and Hugging Face URLs hung in its download queue: download with `curl -L` from
  `https://huggingface.co/<repo>/resolve/main/<file>` into that folder. A folder that a hung LM Studio download points
  at is not indexed until the job ends (restart the service: `lms server stop`, end `LM Studio.exe`, `lms ls`). LM
  Studio loads embedding models with a 2048-token context and `gemma-4-12b-qat` with 8192: pass `-c` for longer inputs.
  It returns 0 tokens in the usage of embedding calls.
- Local rerankers run in llama.cpp's server (`winget install ggml.llamacpp`, Vulkan build), not in LM Studio:
  `llama-server -m <reranker.gguf> --reranking --port 8012 -ngl 99 -c 8192 -ub 8192 -b 8192`. The first request of a
  new batch shape takes 3–10 s (shader compilation). LM Studio's bundled `llama-server.exe` does not run standalone.
- LM Studio: app `C:\Program Files\LM Studio\LM Studio.exe`, CLI `%USERPROFILE%\.lmstudio\bin\lms.exe`
  (`lms server start`, `lms ls`, `lms load <model> -y`, `lms ps`, `lms unload --all`, `lms server stop`). Server at
  `http://localhost:1234/v1`. Gemma 4 / Qwen think before answering unless `reasoning_effort: "none"` is sent. LM Studio
  shares one KV cache between parallel slots: load with a larger context for parallel runs
  (`lms load <model> -c 32768 --parallel 4 -y`). Unload models and stop the server when a session no longer needs them.
- OpenRouter key: user secrets of `DocSearch.Lab` (`AI:Providers:openrouter:ApiKey`), never in files. OpenRouter lists
  embedding models under `/embeddings/models` and rerankers under `/rerank/models`, not `/models`.
- Cyrillic or Swedish text passed to `curl -d "..."` from Git Bash on Windows is mangled: send a UTF-8 file
  (`--data-binary @query.json`) or use a script. The same applies to Cyrillic URL parts.
- `gh` CLI is available and logged in for GitHub operations.
