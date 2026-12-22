# Developer guide

> [Docs](../README.md) › [Handbook](README.md) › Developer

For a developer who changes DocSearch's code: where things live, the rules the code follows, how it is tested, what to
run before a push, and how a feature goes from the spec to the UI. Installing the tools and running the app is on the
[local setup page](local-setup.md). The rules for AI coding agents in this repository are in
[AGENTS.md](../../AGENTS.md); this page follows them, and AGENTS.md has the long list of pitfalls. AI-specific work
(models, prompts, evaluations) is on the [AI engineer page](ai-engineer.md).

**Contents:** [Getting started](#getting-started) · [Code map](#code-map) · [API modules](#api-modules) ·
[Conventions](#conventions) · [Testing](#testing) · [Before you push](#before-you-push) ·
[Walkthrough: a new endpoint](#walkthrough-a-new-endpoint) · [Pitfalls](#pitfalls) ·
[Where decisions are written](#where-decisions-are-written)

## Getting started

1. Prerequisites (.NET 10 SDK, Docker Desktop, Node.js 24, an OpenRouter key; LM Studio only for local models) and the
   first run: [local setup](local-setup.md).
2. `dotnet run --project src/DocSearch.AppHost` starts PostgreSQL with pgvector, the API and the web app. Open the
   **web** URL from the Aspire dashboard.
3. `dotnet test` (Docker running) and, in `src/web`, `npm test`.
4. Admin endpoints need the admin password in the API's user secrets ([local setup](local-setup.md#4-secrets)).

The work is organised in iterations ([roadmap](../plan/roadmap.md), one plan per iteration in
[docs/plan/iterations/](../plan/iterations/)); the [spec](../spec/00-overview.md) is the source of truth for behavior.
Everything happens on `main`: no branches and no pull requests (owner's decision).

## Code map

```mermaid
flowchart TB
    apphost["DocSearch.AppHost<br/>Aspire: PostgreSQL, API, web"] --> api & web
    web["src/web<br/>Vite + React"] -- "/api (proxy)" --> api
    api["DocSearch.Api<br/>modules, endpoints"] --> infra & sd
    infra["DocSearch.Infrastructure<br/>EF Core, ingestion, search,<br/>answers, jobs, access, usage"] --> pipeline
    lab["DocSearch.Lab<br/>research console, harness"] --> pipeline
    pipeline["DocSearch.Pipeline<br/>config, factory, LLM stages,<br/>answerers, agent"] --> ai & core
    ai["DocSearch.AI<br/>providers, caches, prompts,<br/>telemetry, usage"] --> core
    core["DocSearch.Core<br/>corpus, chunking, retrieval,<br/>answering, evaluation"]
    sd["DocSearch.ServiceDefaults<br/>OpenTelemetry, health"]
```

| Path | What lives there |
|---|---|
| `src/DocSearch.Core` | No provider types: `Corpus/` (the Markdown model of an edition, paragraph ids), `Chunking/` (the seven strategies, headers), `Retrieval/` (`IRetriever`, BM25, fusion, edition languages), `Answering/` (grounded answers, citations, long-context scopes), `Evaluation/` (golden set and its validator, metrics, bootstrap), `Text/` (tokenizer, stemmers, language detection) |
| `src/DocSearch.AI` | `Providers/` (`AiOptions`, `AiProviders`: OpenAI-compatible clients per profile), `Caching/` (the SQLite cache of embeddings and chat responses, offline mode), `Chat/` (`StructuredChat`), `Embeddings/`, `Rerank/`, `Prompts/` (versioned `.md` files, `PromptLibrary`), `Telemetry/`, `Usage/` (ledger, `AiUsageScope`) |
| `src/DocSearch.Pipeline` | Shared by the lab and the service ([ADR-0008](../adr/0008-service-architecture.md)): `PipelineConfig` and `PipelineConfigLoader` (the configuration files), `PipelineFactory`, `IndexEmbedder`, `LlmRetrievalStages`, `FallbackReranker`, `IPipelineAi`; `Answering/` (`LlmAnswerer`, `AgentAnswerer`, `AnswerFactory`, `QuestionCondenser`) |
| `src/DocSearch.Lab` | The console: `Corpus/`, `Ai/`, `Dataset/` (golden set tools), `Pipeline/` (in-memory index build, `chunks inspect`, embedding bench), `Answering/` (`AnswerPipeline`, `AnswerJudge`), `Eval/` (retrieval and answer reports, `--api` parity, `eval ci`, `eval live`), `appsettings.json` |
| `src/DocSearch.Infrastructure` | `Persistence/` (`DocSearchDbContext`, schema `docs`, `Migrations/`), `Hosting/` (`AiSetup`, `PipelineSetup`), `Ingestion/`, `Documents/` (`DocumentIndexer`), `Jobs/` (queue, `JobWorker`), `Search/` (`VectorQuery`, `PgVectorRetriever`, `SearchService`), `Answers/` (`AnswerService`, `AnswersOptions`), `Conversations/`, `Reading/` (`ParagraphReader`, `LibraryReader`), `Access/` (`AccessScope`, `AccessQueries`), `Identity/`, `Usage/` (budgets, feedback), `Telemetry/` |
| `src/DocSearch.Api` | `Program.cs` (a list of modules), `Modules/` (one folder per module), `Hosting/` (`Visitor`, client identity, `HealthProbe`), `appsettings*.json` |
| `src/DocSearch.ServiceDefaults` | OpenTelemetry (sources and meters `DocSearch`, `DocSearch.AI`), `/health` and `/alive` |
| `src/DocSearch.AppHost` | `AppHost.cs`: the `docsearch-postgres` container, the API, the web app |
| `src/web` | Vite + React + TypeScript ([ADR-0011](../adr/0011-web-app-stack.md)): `src/api` (hand-written types of the contract, `fetch` helpers, error messages), `src/features/{chat,reader,auth}`, `src/pages` (chat, library, reader, sign-in), `src/app` (routes, layout), `src/test` (`mockApi`, `renderApp`), `e2e/` (Playwright: stub smoke test, `stack/`), `scripts/screenshots.mjs` |
| `tests/DocSearch.UnitTests` | `AI/`, `Answering/`, `Chunking/`, `Corpus/`, `Evaluation/`, `Lab/`, `Pipeline/`, `Retrieval/`, `Text/` |
| `tests/DocSearch.IntegrationTests` | One file per area (`SearchTests`, `AnswersTests`, `AccessTests`, `DocumentsTests`, `TelemetryTests`, …); `Infrastructure/` (`PostgresFixture`, `DocSearchApiFactory`) |
| `tests/DocSearch.Testing` | `FakeOpenAIProvider` (embeddings, chat, model lists, scripted failures, in memory), `SpanCollector` |
| `tools/corpus` | Download and build of the books ([README](../../tools/corpus/README.md)) |
| `tools/eval` | `ci-cache.sh` (the CI cache: download, publish, replay), `factorial.py` |
| `deploy/` | Dockerfiles, compose files, Caddyfile, deploy and backup scripts ([spec 15](../spec/15-deployment.md)) |
| `evals/` | Golden set, configurations, reports, the CI suite ([README](../../evals/README.md)) |

Package versions are central in `Directory.Packages.props`; build rules in `Directory.Build.props` (nullable on,
warnings are errors); the SDK and the test runner (Microsoft.Testing.Platform) in `global.json`; the solution is
`DocSearch.slnx`.

## API modules

Each module registers itself with `AddXxxModule()` and maps its endpoints with `MapXxxEndpoints()`, so `Program.cs`
stays a list:

| Module | Endpoints | Spec |
|---|---|---|
| Auth | `/api/auth/register`, `login`, `logout`, `me`; the admin route group (`MapAdminGroup`) | [12 §2](../spec/12-users-access.md#2-users-and-sign-in) |
| Access | `/api/admin/users`, `/api/admin/groups/...`, `/api/admin/documents/{book}/{language}/access/...` | [12 §4](../spec/12-users-access.md#4-admin-api) |
| Ingestion | `POST /api/admin/import` | [09 §3](../spec/09-service.md#3-ingestion) |
| Search | `POST /api/search` | [09 §4](../spec/09-service.md#post-apisearch) |
| Answers | `POST /api/ask` (JSON or SSE) | [09 §4](../spec/09-service.md#post-apiask) |
| Paragraphs | `GET /api/paragraphs/{**id}` | [09 §4](../spec/09-service.md#get-apiparagraphsid) |
| Conversations | `/api/conversations`, `/api/admin/conversations` | [09 §4](../spec/09-service.md#conversations) |
| Library | `GET /api/books`, `GET /api/chapters/{**id}` | [10 §3](../spec/10-web-app.md#library-endpoints-module-library-i16) |
| Documents | `/api/admin/documents/...`, `/api/admin/reindex`, `/api/admin/jobs/...` | [11 §6](../spec/11-documents.md#6-admin-api) |
| Feedback | `POST /api/conversations/{id}/turns/{turn}/feedback`, `GET /api/admin/feedback` | [13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback) |
| Usage | `GET /api/admin/usage` | 13 §4 |

## Conventions

From [AGENTS.md, "Engineering rules"](../../AGENTS.md#engineering-rules):

- **.NET**: .NET 10, nullable on, warnings are errors, file-scoped namespaces, `sealed` by default. Async all the way
  with `CancellationToken`; `TimeProvider` instead of `DateTime.UtcNow`. Options classes are validated at startup.
- **Errors** are Problem Details with a machine-readable `code` (`indexNotReady`, `budgetExceeded`, …); the web app
  maps codes to messages in `src/web/src/api/client.ts`.
- **AI code** depends only on `IChatClient` and `IEmbeddingGenerator`; provider details stay in `DocSearch.AI`. Shared
  code gets models through `IPipelineAi`, never through lab types. `Core` has no provider types.
- **Prompts** are versioned files; a meaningful change is a new version ([AI engineer guide](ai-engineer.md#prompts)).
- **Access**: every read path filters with `AccessQueries.ReadableEditions` (one rule, composed into each SQL query);
  a new read path gets a case in the leakage suite (`AccessTests`, [spec 12 §8](../spec/12-users-access.md#8-leakage-suite)).
- **Vector SQL** lives only in `VectorQuery`: the HNSW index is used only when the query repeats its expression
  literally ([ADR-0009](../adr/0009-vector-storage-pgvector.md)).
- **EF Core**: a migration per change, named after the iteration:
  `dotnet ef migrations add I23_AddSomething --project src/DocSearch.Infrastructure --output-dir Persistence/Migrations`
  (`dotnet tool restore` once). Convert the generated files to LF before committing.
- **Web**: the TypeScript types of the API in `src/web/src/api/types.ts` are written by hand from the C# records: a
  change of a record changes that file too ([ADR-0011](../adr/0011-web-app-stack.md)).
- **New packages** need a reason in the iteration Result (or an ADR); versions in `Directory.Packages.props`.
- **Commits**: one subject line, imperative, may start with the iteration id; only when the owner asks.

## Testing

| Layer | Tooling | Helpers worth knowing |
|---|---|---|
| Unit (`tests/DocSearch.UnitTests`) | xUnit v3 on Microsoft.Testing.Platform, Shouldly | `FakeOpenAIProvider` passed to `AiProviders` as transport; lab commands through `LabCli.Create(output, error, ai)` with a temp cache file |
| Integration (`tests/DocSearch.IntegrationTests`) | Testcontainers (`pgvector/pgvector:0.8.7-pg17`), `WebApplicationFactory` | `PostgresFixture` (one container per assembly, `CreateDatabaseAsync`), `DocSearchApiFactory` (environment `Testing`, `AI:CachePath` `:memory:`, `factory.Transport` for AI calls), `SearchApiFixture`, `AnswersApiFixture` (`Script`, `ScriptRewrite`, `FailRewrite`), `SpanCollector` |
| Web (`src/web`, Vitest) | Testing Library, jsdom | `mockApi` (canned responses), `renderApp` |
| Smoke, stub (`src/web/e2e`) | Playwright | `npm run build && npm run e2e` against the stub API (`e2e/stub-api`, recorded answers) |
| Smoke, stack (`src/web/e2e/stack`) | Playwright | `npm run e2e:stack` against the composed stack ([runbook §8](../runbooks/deployment.md#8-run-the-stack-locally)) |
| AI evaluation replay | `lab eval ci` | `bash tools/eval/ci-cache.sh eval` ([spec 14](../spec/14-evaluation-ci.md)) |

Rules that save time:

- Unit tests never need LM Studio, Docker or the network. Integration tests need Docker, not the network: every AI
  call goes to the fake provider (`factory.Transport` throws by default).
- The integration database is shared: assert on properties of results, or create an own database.
- Chat responses are cached in memory per factory: a test that must reach the fake uses a new question.
- Runner options go after `--`: `dotnet test -- --filter-method "*Splitter*"`;
  `dotnet test --project tests/DocSearch.UnitTests` runs the unit tests without Docker.
- The migrations test fails when the model changed without a migration (`HasPendingModelChanges()`).

## Before you push

The same checks as CI (`.github/workflows/ci.yml`: jobs `dotnet`, `web`, `eval`), all green locally first:

```bash
dotnet build                                   # warnings are errors
dotnet format --verify-no-changes
dotnet test                                    # unit + integration, Docker running
bash tools/eval/ci-cache.sh eval               # the AI evaluation replay (exit 4: a model input changed)
cd src/web
npm run lint && npm run format:check && npm run typecheck && npm test && npm run build && npm run e2e
```

Then push `main` and check the run: `gh run list --branch main`. A red run is fixed right away.

## Walkthrough: a new endpoint

The path of any new read endpoint of the service (for example, something the web app shows about a document):

1. **Plan and spec.** Find or write the iteration plan; add the endpoint to the spec of its area (09–13) and a
   requirement to [spec 01](../spec/01-requirements.md) in the same change.
2. **Query.** Put the code in `DocSearch.Infrastructure` next to its neighbors (a reader in `Reading/`, a store in
   its area). Start the query from `AccessQueries.ReadableEditions(db, scope)` so a hidden document behaves like a
   missing one.
3. **Schema.** A new table or column is an EF Core configuration and a migration (`I<nn>_…`), converted to LF.
4. **Module.** In `src/DocSearch.Api/Modules/<Name>/`: `Add<Name>Module` (services, options with startup validation)
   and `Map<Name>Endpoints` (minimal API, Problem Details with a `code`). Register both in `Program.cs`. An admin
   endpoint goes into `app.MapAdminGroup()`.
5. **Web.** The type in `src/web/src/api/types.ts`, a query in `src/api/queries.ts`, the UI in `src/features` or
   `src/pages`, a message for each new error code in `client.ts`.
6. **Tests.** Unit tests for the logic; an integration test through `DocSearchApiFactory`; a leakage case in
   `AccessTests` for a read path; Vitest with `mockApi` for the UI.
7. **Docs and checks.** Run [the pre-push list](#before-you-push); tick the plan; write the Result; update the
   [handbook](README.md) page of the role that sees the change.

A change that sends different text to a model (a prompt, a tool declaration, a message) is an AI change: it misses
the cache and fails the CI replay on purpose. Follow [change a model or a prompt](change-a-model-or-prompt.md).

## Pitfalls

The full list is in [AGENTS.md](../../AGENTS.md) ("Pitfalls", "Service pitfalls"). The ones that cost most time:

- The API's AI profiles must equal the lab's (`ServiceSettingsTests`), or the cache keys split and the import pays.
- Configuration files are strict: an unknown key is an error.
- A running `lab` process locks `src/DocSearch.Lab/bin`: build meanwhile with `--artifacts-path .cache/artifacts`.
- Migration files come out with CRLF: convert them to LF.
- Text written for a model must not depend on the OS: a CRLF/LF difference in the rerank prompt made every cached
  rerank miss on Linux ([I21 Result](../plan/iterations/I21-deployment.md#result)).
- Cyrillic and Swedish text in `curl -d` from Git Bash is mangled: send a UTF-8 file with `--data-binary @file.json`.
- Use `127.0.0.1`, not `localhost`, for local endpoints from .NET (about 2 s per process otherwise).

## Where decisions are written

| Question | Read |
|---|---|
| What must the system do? | [Spec](../spec/00-overview.md) |
| Why this database, framework, queue, auth, deployment? | [ADRs](../adr/README.md) |
| What was planned and what really happened? | [Journal](../journal/README.md), iteration plans' "Result" sections |
| Why does the AI part work this way? | [Guide](../guide/README.md) |
| What did the owner ask for in a session? | [Prompt history](../prompts/README.md) |
| How good is retrieval or answering? | [Evaluation reports](../../evals/reports/), [findings](../research/findings.md) |

---

**See also:** [Local setup](local-setup.md) · [AI engineer guide](ai-engineer.md) · [Operator guide](operator.md) ·
[Configuration reference](configuration.md) · [Guide 14: From the lab to a service](../guide/14-from-lab-to-service.md) ·
[Spec 02 Architecture](../spec/02-architecture.md) · [ADR-0008](../adr/0008-service-architecture.md) ·
[Journal](../journal/README.md) · [AGENTS.md](../../AGENTS.md) · [Handbook](README.md)
