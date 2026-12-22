# Configuration reference

> [Docs](../README.md) › [Handbook](README.md) › Configuration

Every setting of DocSearch: the pipeline files of the lab and the service, the `AI` section (lab and API), the other
sections the API binds, user secrets, the compose `.env` variables and the environment of the web app. Defaults are
copied from the files and the options classes; where a file and the code differ, both are given. "Who" is the role
that normally changes the setting ([roles](README.md#roles)).

**Contents:** [Where settings come from](#where-settings-come-from) ·
[Pipeline files](#pipeline-files-evalsconfigsjson) · [The AI section](#the-ai-section-lab-and-api) ·
[API sections](#api-sections) · [User secrets](#user-secrets) · [Compose .env](#compose-env-variables) ·
[Fixed in the images and compose](#fixed-in-the-images-and-compose) · [Web app and tests](#web-app-and-tests) ·
[Lab environment](#lab-environment)

## Where settings come from

| Program | Sources, later wins | Notes |
|---|---|---|
| API (`src/DocSearch.Api`) | `appsettings.json`, `appsettings.{Environment}.json`, user secrets (Development), environment variables, command line | The ASP.NET Core defaults. An environment variable writes a key with `__` for `:` (`Budgets__ServiceDailyUsd`). Options are validated at startup: a bad value stops the API with a message that names the key. |
| Lab (`src/DocSearch.Lab`) | `appsettings.json`, user secrets of the lab, environment variables with the prefix `DOCSEARCH_` | `DOCSEARCH_AI__DefaultChatProfile=…` (`LabAi.LoadConfiguration`). The lab reads only the `AI` section. |
| Pipeline files (`evals/configs/*.json`) | the file, its `base` files, then each `--set path=value` of the lab | Read by the lab and by the API (`Pipeline:ConfigFile`). JSON with comments and trailing commas; **an unknown key is an error**. |

Relative paths in the API (`Pipeline:*`, `Corpus:BooksPath`, `AI:CachePath`) are resolved against the repository root
(the folder with `DocSearch.slnx`); the API image keeps that layout under `/app`.

## Pipeline files (`evals/configs/*.json`)

The format of `PipelineConfig` (`src/DocSearch.Pipeline/PipelineConfig.cs`), validated by `PipelineConfigLoader`.
A file may name a `base` file; its objects are merged key by key, and an object with another `strategy` (chunking),
`method` (fusion, rerank, answer) or `filter` (books) replaces the base object. The loader fills in the defaults, and
the effective configuration is printed and stored with every report. More detail and examples:
[evals/README.md, "Configurations"](../../evals/README.md#configurations), [spec 02 §4](../spec/02-architecture.md#4-configuration).

**Who:** the AI engineer writes and measures files; the operator only points the service at a measured file
(`Pipeline:ConfigFile`). The service accepts only `retrieval.mode` `dense` and `answer.method` `agent` or `rag`
([spec 09 §5](../spec/09-service.md#5-configuration)).

### Top level and index

| Key | Default | What it does |
|---|---|---|
| `base` | none | A relative path of a file whose values this file overrides. |
| `name` | required | The run name in reports and in the service's responses. |
| `description` | none | Free text. |
| `editions` | required | Edition ids to index: `oz/en`, `alice/en`, `jungle-book/en` (translations such as `alice/ru` only in the lab). |
| `index.chunking.strategy` | required | `fixed`, `sentence-pack`, `paragraph-pack`, `paragraph`, `sentence-window`, `parent-child`, `semantic`. Only the parameters of the strategy are allowed. |
| `index.chunking.size`, `overlap` | 512, 0 | `fixed`: window and overlap in tokens. |
| `index.chunking.maxTokens` | 256 (`sentence-pack`), 512 (`paragraph-pack`, `paragraph`, `semantic`) | Size limit of a chunk. |
| `index.chunking.overlapSentences` | 0 | `sentence-pack`. |
| `index.chunking.overlapParagraphs` | 0 | `paragraph-pack` (the recommended file: 1). |
| `index.chunking.minTokens` | 64 | `paragraph`, `semantic`: smaller chunks are merged with the next. |
| `index.chunking.window` | 2 | `sentence-window`: sentences on each side. |
| `index.chunking.childTokens`, `parentTokens` | 128, 1024 | `parent-child`. |
| `index.chunking.breakpointPercentile` | 95 | `semantic` (1–99); needs `index.embedding`. |
| `index.headers` | `none` | `book-chapter`: a header line indexed before each chunk. |
| `index.context` | absent | Contextual retrieval: `profile` (required), `prompt` (`chunk-context.v1`), `parallel` (8), `maxTokens` (160). |
| `index.embedding` | none | Embedding profile (`AI:EmbeddingProfiles`); required by `dense` and `hybrid`. |
| `index.dimensions` | the profile's | Matryoshka truncation; only for profiles with `Matryoshka: true`. |
| `index.prefixes` | `true` | Add the profile's query and document prefixes. |

### Retrieval

| Key | Default | What it does |
|---|---|---|
| `retrieval.mode` | required | `dense`, `bm25`, `hybrid`, `random`, `oracle`. |
| `retrieval.k` | 10 | Chunks passed on to the answer. |
| `retrieval.depth` | 100 | Chunks a search returns (≥ `k`). |
| `retrieval.bm25.k1`, `.b` | 1.2, 0.75 | BM25 parameters. |
| `retrieval.fusion` | `rrf`, `k` 60, `denseWeight` 0.5, `candidates` 50 | Only `hybrid`: `method` `rrf` or `weighted`. |
| `retrieval.query` | absent | Query transformation: `method` (`none`, `rewrite`, `multi-query`, `hyde`, `step-back`, `translate-to-en`), `profile` (required unless `none`), `prompt` (`query-<method>.v1`, `query-multi.v1` for `multi-query`), `count` (3, only `multi-query`, 1–10), `original` (true for `multi-query` and `step-back`), `fusionK` (60). |
| `retrieval.books` | absent (all books) | Book filter: `filter` `none`, `oracle`, `vote` (`votes` 5, `share` 0.6) or `router` (`profile` required, `prompt` `book-router.v1`). |
| `retrieval.editionLanguages` | absent (`any`) | `any`, `question`, `question+en`: which editions a question searches when translations are indexed. |
| `retrieval.rerank` | absent | `method` `none`, `cross-encoder` (`profile` of `AI:RerankProfiles`) or `llm` (chat `profile`, `prompt` `rerank-listwise.v1`); `depth` 20. |
| `retrieval.seed` | 1 | Seed of `random`. |

### Answer

| Key | Default | What it does |
|---|---|---|
| `answer` | absent (retrieval only) | The answer stage. |
| `answer.method` | `rag` | `rag`, `closed-book`, `long-context`, `agent`. |
| `answer.profile` | required | Chat profile of the answer model. |
| `answer.prompt` | `answer.v1` (`rag`, `long-context`), `answer-closed-book.v1`, `agent.v1` | Prompt id. The recommended file pins `agent.v2`. |
| `answer.contextBudget` | 2000 | `rag`: tokens of the passage block; `agent`: new passage tokens per search. At least 100. |
| `answer.order` | `rank` | `rag`: `rank` or `book`. |
| `answer.neighbors` | 0 | `rag`: paragraphs added before and after each passage (0–10). |
| `answer.scope` | required for `long-context` | `oracle-chapter`, `retrieved-chapter`, `book`, `routed-book` (needs the `router` book filter), `all`. |
| `answer.steps` | 6 | `agent`: most rounds of tool calls (1–12). |

The files the service uses: [`recommended.json`](../../evals/configs/recommended.json) (agent) and
[`baseline.json`](../../evals/configs/baseline.json) (RAG).

## The AI section (lab and API)

`AiOptions` (`src/DocSearch.AI/Providers/AiOptions.cs`). The lab's file has every research profile; the API's file has
only `openrouter`, `deepseek-flash`, `gemini-embedding` and their prices. **A profile the API has must equal the
lab's** (`ServiceSettingsTests`), or the cache keys split. **Who:** the AI engineer; the operator sets the keys.

| Key | Default in code | Lab file | API file | What it does |
|---|---|---|---|---|
| `AI:CachePath` | `.cache/ai-cache.db` | same | same (compose: `/var/lib/docsearch/ai-cache/ai-cache.db`) | The SQLite cache of embeddings and chat responses; `:memory:` in the integration tests. |
| `AI:Offline` | false | — | — (compose smoke stack: true) | Every model call must come from the cache; a miss is an error. CI and the smoke stack. |
| `AI:DefaultChatProfile` | empty | `gemma-e4b` | — | The lab's chat profile when `--profile` is not given. |
| `AI:DefaultEmbeddingProfile` | empty | `embeddinggemma` | — | The lab's embedding profile when `--profile` is not given. |
| `AI:Providers:<name>:Endpoint` | empty | `lmstudio` `http://127.0.0.1:1234/v1`, `openrouter` `https://openrouter.ai/api/v1`, `llamacpp` `http://127.0.0.1:8012/v1` | `openrouter` only | Base URL of an OpenAI-compatible API. |
| `…:ApiKey` | none | `lm-studio`, `unused` for the local ones | — | The key; cloud keys only in user secrets or the environment. |
| `…:RequiresApiKey` | false | `openrouter`: true | true | Calls fail early without a key. |
| `…:ModelsPaths` | empty (`/models`) | LM Studio `/../api/v0/models`; OpenRouter `/models`, `/embeddings/models`, `/rerank/models` | OpenRouter's three | Where `lab models list` reads the model lists. |
| `…:TimeoutSeconds` | 120 | 300 (LM Studio), 120 | 120 | Timeout of one attempt. |
| `…:MaxRetries` | 3 | 2, 3, 1 | 3 | Retries of connection errors, 429, 502, 503, 504. |
| `…:RetryDelayMs` | 1000 | — | — | Base delay of the exponential backoff; `Retry-After` wins. |
| `AI:ChatProfiles:<name>:Provider`, `Model` | empty | e.g. `deepseek-flash`: `openrouter`, `deepseek/deepseek-v4.1-flash-1017` | same | The model on a provider. |
| `…:Temperature` | none | 0 | 0 | Default temperature. Only temperature-0 calls are cached. |
| `…:MaxOutputTokens` | none | 1024 (`deepseek-flash`) | 1024 | Default output limit. |
| `…:ReasoningEffort` | none (model default) | `None` for most | `None` | `reasoning_effort` on the wire; `None` turns thinking off. |
| `…:CacheResponses` | false | — | — | Default of `lab chat --cache`; the pipeline stages cache their calls themselves. |
| `…:ContextTokens` | none | e.g. 131072 | — | Context window, informational (long-context runs). |
| `…:ExtraBody` | empty | `claude-haiku`, `claude-sonnet`: `reasoning` | — | Extra top-level request fields as JSON text; part of the cache key. |
| `…:TimeoutSeconds` | the provider's | 600, 900 for large local models | — | Overrides the provider timeout. |
| `AI:EmbeddingProfiles:<name>:Dimensions` | 0 | e.g. 768, 3072 | 3072 | Vector length, checked on every call. |
| `…:Matryoshka` | false | true for Gemini, EmbeddingGemma, Qwen3 | true | Allows `index.dimensions`. |
| `…:RequestDimensions` | false | — | — | Ask the provider for `Dimensions` (server-side truncation). |
| `…:QueryPrefix`, `DocumentPrefix` | empty | per model | — | Task prefixes; part of the embedded text and the cache key. |
| `…:MaxInputTokens` | none | e.g. 2048, 20000 | 20000 | Informational; chunkers check it. |
| `…:BatchSize` | 32 | 64 for Gemini | 64 | Texts per request when indexing. |
| `AI:RerankProfiles:<name>:RerankPath` | `/rerank` | — | — | Path of the rerank endpoint (llama.cpp, OpenRouter). |
| `…:BatchSize` | 64 | — | — | Documents per rerank request. |
| `AI:Pricing:<model id>:InputPerMTokUsd`, `OutputPerMTokUsd`, `CachedInputPerMTokUsd` | 0, 0, none | per model | DeepSeek 0.036 / 0.5 / 0.01; Gemini embedding 0.15 | USD per million tokens. No entry: no cost estimate (local models). |

Every profile with its model id and status: [models](../research/models.md).

## API sections

`src/DocSearch.Api/appsettings.json` and `appsettings.Development.json`; specs: [09 §5](../spec/09-service.md#5-configuration),
[11 §7](../spec/11-documents.md#7-configuration), [12 §6](../spec/12-users-access.md#6-configuration),
[13 §6](../spec/13-observability.md#6-configuration).

| Key | Default | What it does | Who |
|---|---|---|---|
| `ConnectionStrings:docsearch` | injected by Aspire; compose builds it from `POSTGRES_PASSWORD` | The PostgreSQL database. | Operator |
| `Database:MigrateOnStartup` | false; true in `appsettings.Development.json` and compose | Apply pending migrations at startup (advisory lock). | Operator |
| `Ingestion:ImportOnStartup` | false; true in `appsettings.Development.json` and compose | Import the books folder at startup, before serving; idempotent. | Operator |
| `Pipeline:ConfigFile` | `evals/configs/recommended.json` | The pipeline file the service runs; checked at startup. | AI engineer decides, operator sets |
| `Pipeline:RagConfigFile` | `evals/configs/baseline.json` | The file whose `answer` serves `method: rag`; same editions, index and retrieval as `ConfigFile`. | AI engineer |
| `Corpus:BooksPath` | `data/books` | The books folder of the import. | Operator |
| `Search:VectorIndex` | `Exact` | `Exact` scan or `Hnsw` (HNSW on `halfvec`, at most 4000 dimensions) ([ADR-0009](../adr/0009-vector-storage-pgvector.md)). | Operator, after the AI engineer measured it |
| `Search:HnswEfSearch` | 200 | `hnsw.ef_search` in `Hnsw` mode (1–1000; at least `retrieval.depth` is used). | Operator |
| `Answers:MaxSteps` | 6 | Cap of agent rounds: `min(MaxSteps, answer.steps)`. | Operator, AI engineer |
| `Answers:MaxInputTokens` | 60000 | Input tokens of the agent's model calls per request; then it answers from what it has. | Operator, AI engineer |
| `Answers:TimeoutSeconds` | 90 | Time limit of one ask (504 `answerTimeout`, or the `timeout` event). | Operator |
| `Answers:MaxConcurrent` | 4 | Answers at once in the process; more get 429 `tooManyRequests`. | Operator |
| `Answers:HistoryTurns` | 3 | Previous turns given to the follow-up rewrite. | AI engineer |
| `Jobs:RunWorker` | true | Run the job worker in this process. | Operator |
| `Jobs:PollIntervalMs` | 1000 | How often an idle worker looks for jobs of other processes (≥ 10). | Operator |
| `Jobs:HeartbeatIntervalMs` | 2000 | How often a running job writes its heartbeat (≥ 10). | Operator |
| `Jobs:LeaseSeconds` | 60 | A running job without a heartbeat this long is taken by another worker. | Operator |
| `Jobs:MaxAttempts` | 3 | Starts of a job before a lost job is failed. | Operator |
| `Documents:MaxUploadBytes` | 5242880 | The largest Markdown upload (5 MB); more is 413 `documentTooLarge`. | Operator |
| `Budgets:ServiceDailyUsd` | 1.00 | USD per UTC day for all answers; 0: no limit. | Product owner decides, operator sets |
| `Budgets:ClientDailyUsd` | 0.25 | USD per UTC day per client (a user, or the `X-Client-Id` header, or `anonymous`); 0: no limit. | Product owner decides, operator sets |
| `Auth:AllowRegistration` | true | Anyone may create an account; false: 403 `registrationClosed`. | Product owner decides, operator sets |
| `Auth:Admin:Email` | none; `admin@docsearch.local` in `appsettings.Development.json` | The admin account seeded at startup. | Operator |
| `Auth:Admin:Password` | none (user secrets, or `ADMIN_PASSWORD`) | Its password; without it no admin account is created. | Operator |
| `DataProtection:KeysPath` | empty (ASP.NET Core's default folder); `/var/lib/docsearch/keys` in the API image | Folder of the keys that sign the cookies; a volume in compose. | Operator |
| `Telemetry:CaptureContent` | false | Spans carry questions, prompts and answers. Allowed only in Development (and the tests' `Testing`); the API refuses to start with it elsewhere. | Developer, locally |
| `AI:*` | see [above](#the-ai-section-lab-and-api) | Providers, profiles, prices, the cache. | AI engineer |
| `Logging:LogLevel:*` | `Information`; `Microsoft.AspNetCore` and `Microsoft.EntityFrameworkCore.Database.Command` `Warning` | Log levels. | Operator |
| `AllowedHosts` | `*` | ASP.NET Core host filtering. | Operator |
| `OTEL_EXPORTER_OTLP_ENDPOINT` (environment) | set by the AppHost; empty in compose | Where traces, metrics and logs go (ServiceDefaults). | Operator |

## User secrets

Never in a file of the repository ([AGENTS.md](../../AGENTS.md)):

| Secret | Command | Used by |
|---|---|---|
| OpenRouter key of the API | `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api` | the AppHost's API |
| Admin password | `dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api` | the AppHost's API |
| OpenRouter key of the lab | `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Lab` | the lab |
| Database password | generated by Aspire, in the AppHost's user secrets | the AppHost |

The integration tests run in the environment `Testing`, so the API's user secrets are not loaded there.

## Compose .env variables

`deploy/.env` (copied from `deploy/.env.example`, never committed; [spec 15 §4](../spec/15-deployment.md#4-configuration-and-secrets)).
**Who:** the operator.

| Variable | Default in `compose.yaml` | API setting | What it does |
|---|---|---|---|
| `IMAGE_PREFIX` | `docsearch` (example file: `ghcr.io/<github-owner>/docsearch`) | | Image names `${IMAGE_PREFIX}-api`, `-web`. |
| `DOCSEARCH_TAG` | `local` (example: `v1.0.0`) | | Image tag; `deploy.sh` writes it. |
| `SITE_ADDRESS` | `:80` | | Caddy's site: `:80` plain HTTP, or a domain name with a Let's Encrypt certificate. |
| `HTTP_PORT`, `HTTPS_PORT` | 80, 443 | | Host ports of the proxy. |
| `POSTGRES_PASSWORD` | required | `ConnectionStrings__docsearch` | The database user `docsearch`; letters and digits only. |
| `OPENROUTER_API_KEY` | empty | `AI__Providers__openrouter__ApiKey` | Needed for every model call that is not cached. |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | empty | `Auth__Admin__Email`, `Auth__Admin__Password` | The admin account; both empty: no admin. |
| `ALLOW_REGISTRATION` | true | `Auth__AllowRegistration` | false: only existing accounts. |
| `BUDGET_SERVICE_DAILY_USD`, `BUDGET_CLIENT_DAILY_USD` | 1.00, 0.25 | `Budgets__ServiceDailyUsd`, `Budgets__ClientDailyUsd` | Daily budgets. |
| `COMPOSE_PROFILES` | empty | | `telemetry` starts the Aspire dashboard. |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | empty | `OTEL_EXPORTER_OTLP_ENDPOINT` | `http://dashboard:18889` with the dashboard; any OTLP endpoint. |
| `DASHBOARD_PORT` | 18888 | | Loopback port of the dashboard on the host. |

## Fixed in the images and compose

Not meant to be changed per deployment:

| Where | Setting |
|---|---|
| `compose.yaml`, `api` | `ASPNETCORE_ENVIRONMENT=Production`, `Database__MigrateOnStartup=true`, `Ingestion__ImportOnStartup=true`, `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, `AI__CachePath=/var/lib/docsearch/ai-cache/ai-cache.db`, `OTEL_SERVICE_NAME=api` |
| `deploy/docker/api.Dockerfile` | `ASPNETCORE_HTTP_PORTS=8080`, `AI__CachePath`, `DataProtection__KeysPath=/var/lib/docsearch/keys` |
| `deploy/docker/web.Dockerfile` | `API_URL=http://api:8080` (nginx proxies `/api` there) |
| `compose.smoke.yaml` | `AI__Offline=true`, a test admin account, the CI cache copied into the cache volume |

## Web app and tests

| Variable | Default | What it does | Who |
|---|---|---|---|
| `API_URL` | none | The API the Vite proxy (`npm run dev`, `vite preview`) forwards `/api` to; wins over the Aspire variables. | Developer |
| `API_HTTP`, `services__api__http__0` (and the https ones) | set by the AppHost | The API address from Aspire's service discovery. | — |
| `PORT` | 5173 (dev), 4173 (preview) | Port of the Vite server; the AppHost sets it. | — |
| `E2E_BASE_URL` | `http://127.0.0.1:8088` | The stack the `npm run e2e:stack` smoke test drives ([runbook §8](../runbooks/deployment.md#8-run-the-stack-locally)). | Developer |
| `BASE_URL`, `OUT_DIR` | `http://localhost:5173`, `docs/images/screenshots` | `npm run screenshots`: the running app and the output folder ([spec 10 §8](../spec/10-web-app.md#8-tests-and-screenshots)). | Developer |

## Lab environment

| Variable | What it does |
|---|---|
| `DOCSEARCH_AI__…` | Any key of the lab's `AI` section, e.g. `DOCSEARCH_AI__Offline=true` (the CI replay). |
| `DOCSEARCH_ADMIN_EMAIL` | `lab eval live`: the admin email when `--email` is not given. |
| `DOCSEARCH_ADMIN_PASSWORD` | `lab eval live`: the admin password (the variable named by `--password-env`); never on the command line. |

---

**See also:** [Local setup](local-setup.md) · [Operator guide](operator.md) · [AI engineer guide](ai-engineer.md) ·
[evals/README.md](../../evals/README.md) · [Spec 09 §5](../spec/09-service.md#5-configuration) ·
[Spec 15 §4](../spec/15-deployment.md#4-configuration-and-secrets) · [Handbook](README.md)
