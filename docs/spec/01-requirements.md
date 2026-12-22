# 01 — Requirements

> [Docs](../README.md) › [Spec](00-overview.md) › 01

Requirement ids are stable; iteration plans, tests and reports refer to them. "Lab" is the console app
`DocSearch.Lab` ([02](02-architecture.md)).

## 1. Functional

### Corpus
| Id | Requirement |
|---|---|
| FR-C1 | The lab loads every edition in `data/books/<book>/<lang>.md` into book → chapter → paragraph, with metadata from the file header (author, translator, source, license). |
| FR-C2 | Every paragraph has a stable id `<book>/<lang>/c<NN>/p<NNN>` and character offsets into the normalized text of its edition. Ids do not change when the loader is re-run on the same file. |
| FR-C3 | `lab corpus stats` prints per edition: chapters, paragraphs, words, tokens (tokenizer of [02 §5](02-architecture.md#5-tokens)), longest and shortest paragraphs. |
| FR-C4 | `lab corpus show <paragraph id>` prints a paragraph with its neighbors; `lab corpus find "<text>"` prints the paragraph ids that contain a quote (used to write evidence). |

### Indexing
| Id | Requirement |
|---|---|
| FR-I1 | An index is built from an index configuration (chunking strategy and parameters, embedding profile, contextualization) for a chosen set of editions. |
| FR-I2 | Every chunk keeps the paragraph ids and character span it covers, so any retrieved chunk can be cited and scored against evidence. |
| FR-I3 | Embeddings are cached on disk by (model, prefix, text hash); rebuilding an index with an unchanged chunk text does not call the model again. |
| FR-I4 | LLM-written chunk contexts (contextual retrieval) are cached the same way by (model, prompt version, chunk hash, document hash). |
| FR-I5 | `lab index build --config <file>` prints the number of chunks, token statistics, the time and the cost (cloud models) of the build. |

### Retrieval
| Id | Requirement |
|---|---|
| FR-R1 | Modes: `dense` (vector), `keyword` (BM25), `hybrid` (fusion of both). |
| FR-R2 | Optional steps: book filter, query transformation (rewrite, multi-query, HyDE, translation), reranking, diversification (MMR), expansion to parent or neighbor paragraphs. |
| FR-R3 | Results are cut by `k` and/or by a token budget; the result reports both. |
| FR-R4 | `lab search "<question>" --config <file>` prints the ranked chunks with scores of every stage. |

### Answering
| Id | Requirement |
|---|---|
| FR-A1 | `lab ask "<question>" --config <file>` answers from retrieved passages, in the language of the question. |
| FR-A2 | Every claim in an answer cites one or more paragraph ids from the passages given to the model. Citations to anything else are removed and counted as errors. |
| FR-A3 | When the passages do not contain the answer, the answer says so (`answerable: false`) instead of guessing. |
| FR-A4 | A long-context mode puts whole chapters or the whole book into the prompt instead of retrieved chunks (baseline for EXP-10). |
| FR-A5 | Prompts live in versioned files (`<name>.vN.md`); the version is part of the pipeline configuration and of every report. |

### Evaluation
| Id | Requirement |
|---|---|
| FR-E1 | The golden set (`evals/datasets/golden.jsonl`) is validated: every evidence quote is found exactly once in its edition, every question has en, ru and sv variants, ids are unique. |
| FR-E2 | `lab eval retrieval` computes retrieval metrics ([07 §4](07-evaluation.md#4-retrieval-metrics)) for one or more configurations, without calling a chat model. |
| FR-E3 | `lab eval answers` computes answer metrics ([07 §5](07-evaluation.md#5-answer-metrics)) with a judge model given by profile. |
| FR-E4 | A run writes a Markdown report and a JSON file with per-question results to `evals/reports/`, with the git commit, dataset version, every configuration and model id, the split (dev/test), and confidence intervals. |
| FR-E5 | Two runs can be compared per question (`lab eval diff a.json b.json`): wins, losses, the largest changes. |

### Service
From M5 ([09 — Service](09-service.md), [ADR-0008](../adr/0008-service-architecture.md)). "API" is `DocSearch.Api`.

| Id | Requirement |
|---|---|
| FR-S1 | The service stores the corpus in PostgreSQL + pgvector (schema `docs`): documents, chapters, paragraphs with their corpus ids and offsets, chunks per chunking configuration with their paragraph ids and offsets, and embeddings per model. Several chunkings and models can be stored side by side. |
| FR-S2 | An import loads the editions of the configuration, chunks and embeds them through the AI cache, and is idempotent by content hash: a second import of the same corpus writes nothing. It runs on `POST /api/admin/import` (Development only until I18; since I18 in every environment with the admin role, FR-S21) and on startup in Development. |
| FR-S3 | `POST /api/search` `{ question, k?, books? }` returns the ranked chunks of the configured pipeline in en, ru or sv: chunk text, book, chapter, paragraph ids, offsets, the vector-search similarity and rank, the reranker's order and the time of each stage. |
| FR-S4 | The API runs a pipeline configuration file of the lab's format (default `evals/configs/recommended.json`), with the same parser and retrieval stages as the lab. `lab eval retrieval --api <url>` scores the API like an in-memory run; on dev the paired differences of recall@B2000 and MRR are 0.00, or explained per query. |
| FR-S5 | Errors are RFC 9457 Problem Details (400 for invalid input such as an unknown book, 503 when the query cannot be embedded or nothing is imported); the API serves an OpenAPI document and the health endpoints `/health` (with the database) and `/alive`. |
| FR-S6 | `POST /api/ask` `{ question, method?, books?, language?, conversationId? }` answers in the language of the question with the method of the configuration (the agent of `recommended.json`) or single-shot RAG (`method: rag`, the answer section of a second measured file). The response has the answer, `answerable`, the valid citations each resolved to its paragraph text, chapter and offsets, the invalid (hallucinated) citations apart, the context passages, the agent's steps, usage and timings. Requests are bounded by a step cap, a token budget, a time limit and a cap on concurrent answers (I15). |
| FR-S7 | With `Accept: text/event-stream` the same endpoint streams Server-Sent Events: `started`, the agent's `model`, `search` and `read` steps as they happen, then `answer`, `citations`, `usage` and `done`. A failure after the stream started is an `error` event `{ code, message }` and the end of the stream, never a broken connection; validation errors come before the stream as Problem Details (I15). |
| FR-S8 | `GET /api/paragraphs/{id}?before=&after=` returns a paragraph with up to 20 neighbors on each side in its chapter, with book, chapter, offsets and whether the chapter goes on beyond the window (I15). |
| FR-S9 | Each ask is a turn of a stored conversation. A follow-up (`conversationId`) is rewritten into a standalone question in its own language from the last turns before it is answered; the conversations can be listed, read with their turns and citations, and deleted. The rewrite is measured on a set of follow-ups (raw, rewritten, golden question) (I15). |
| FR-S10 | `lab eval answers --api <url>` scores and judges the API's answers like an in-memory run; on dev the answers, citations and contexts are identical (from the cache), or each differing query is explained (I15). |
| FR-S11 | A web app ([10](10-web-app.md)) asks a question in en, ru or sv with the agent or RAG, shows the agent's searches, reads and model calls while it works (the SSE events), then the answer with numbered citation chips, a sources list, a distinct refusal state and the usage; errors before and during the stream are shown with a short message (I16). |
| FR-S12 | A citation opens a reading pane with the whole chapter of the cited paragraph, the paragraph highlighted and scrolled into view, and previous / next chapter (I16). |
| FR-S13 | `GET /api/books` lists the imported books (the served version of each edition, I17) with their chapters, and `GET /api/chapters/{id}` returns a whole chapter with its previous and next chapter; the web app's library page browses and reads them without asking. Conversations are listed, opened, continued with follow-ups and deleted in the web app (I16). |
| FR-S14 | The web app is checked in CI without the service: lint, typecheck, unit and component tests (Vitest), a build, and a Playwright smoke test against a stub API of recorded responses; a script takes the screenshots for the docs from a running app (I16). |
| FR-S15 | A document is an edition (`oz/en`) with versions. An administrator uploads the Markdown of spec 03 (`PUT /api/admin/documents/{book}/{language}`); a file that breaks the format is refused with Problem Details that name the line and the reason; same content as the served version is no new version (I17, [11](11-documents.md)). |
| FR-S16 | A new version re-embeds only the chunks whose embedded text has no stored vector of the model (key: model, dimensions, SHA-256 of the embedded text); the other vectors are copied. Its rows and the switch of the served version are one transaction: search and answers see the old version or the new one, never a mix (I17). |
| FR-S17 | Old versions stay citable until an administrator deletes them: `GET /api/paragraphs/{id}?version=N`. The served version cannot be deleted alone; deleting a document deletes all its versions (I17). |
| FR-S18 | Imports, uploads, re-indexes and deletes are jobs in a PostgreSQL queue (`FOR UPDATE SKIP LOCKED`, lease and heartbeat), one active job per target (409 otherwise), with a status endpoint; the startup import and `POST /api/admin/import` go through the queue and keep their I14 behavior (I17, [ADR-0012](../adr/0012-documents-versions-job-queue.md)). |
| FR-S19 | A re-index with another configuration file (another chunking or embedding model) writes its index next to the served one without changing search; the switch is the service's configuration (I17). |
| FR-S20 | Users register and sign in with email and password (`POST /api/auth/register`, `login`, `logout`, `GET /api/auth/me`); the session is an HttpOnly, Secure, SameSite=Lax cookie; passwords have 8–128 characters, and 5 failed sign-ins lock an account for 5 minutes. Registration can be closed by configuration (I18, [12](12-users-access.md)). |
| FR-S21 | Every `/api/admin/...` endpoint needs the role `admin` in every environment (401 without a user, 403 for other users). The admin account is created at startup from configuration, its password only in user secrets or a secret store (I18). |
| FR-S22 | Each document (edition) has an access list: public or not, and readers that are users or groups. Corpus imports are public, uploads private until shared. Administrators manage users' groups and the access lists through the admin API, and read every document (I18, [ADR-0015](../adr/0015-users-and-document-access.md)). |
| FR-S23 | Every read path enforces access: search (the filter inside the vector query, before the top `depth` is taken), the agent's `search` and `read` tools and tool declarations, RAG, citations, paragraphs (all versions), the library and chapters. A document the request may not read answers like a missing one. A leakage suite of integration tests proves it on every path, for anonymous visitors, users without and with a grant (direct or by group), after a revocation, and for the AI cache (I18). |
| FR-S24 | Every conversation has an owner (the user, or an anonymous visitor's random cookie id); only the owner lists, reads, continues, rates and deletes it, and a follow-up rewrite reads only the owner's history. Sign-in moves the anonymous visitor's conversations to the account; administrators read all conversations under `/api/admin/conversations` (I18). |
| FR-S25 | Every answer is one trace ([13](13-observability.md)): the request, the ask, the follow-up rewrite, the agent's rounds and tool calls, each search stage (query embedding, vector query, rerank), each provider call as an OpenTelemetry GenAI span with tokens and cost, and the SQL. A cache hit is visible but is not a provider call. Spans carry no question, prompt or book text unless content capture is on, which only Development allows (I19). |
| FR-S26 | The service exports metrics: answers by method and outcome (refusals), latency, model calls (rounds), paid cost, tool calls, AI calls, cache hits, tokens and cost by model, budget refusals and ratings (I19). |
| FR-S27 | Each turn stores what its request paid to the providers (USD, provider calls, cache hits), its trace id and its client; the ask response, the conversation and `GET /api/admin/usage` show cost per answer and per day (I19). |
| FR-S28 | Daily budgets for the whole service and per client (the `X-Client-Id` header or anonymous until I18, then the user) refuse a question with 429 Problem Details before any model call (I19). |
| FR-S29 | A user rates a turn up or down with an optional reason; the owner lists the ratings with the question, answer, cost and trace id (I19). |
| FR-S30 | CI replays the golden set's dev questions (retrieval of `recommended.json`, answers of the agent and of RAG with the judge) offline from a CI cache of exactly the responses the run needs: no provider call, no API key, $0, the same numbers on every run; a request the cache cannot answer fails the job with the call named (I20, [spec 14](14-evaluation-ci.md)). |
| FR-S31 | The job fails when a gated metric is worse than the committed reference beyond its paired 95% bootstrap interval over the questions; the summary lists every gate with the reference, the new value, the difference with its interval and the questions that changed (I20). |
| FR-S32 | One local command is the paid dev run of a change and refreshes the reference and the CI cache (`lab eval ci --update-reference --export-cache`); the CI cache is reproducible from the full cache and pinned by a committed manifest with its SHA-256 (I20, [ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md)). |
| FR-S33 | `lab eval live --api <url>` samples the service's stored answers of the last days and reports refusals, answers without citations, the answer language, faithfulness to the cited paragraphs (judge) and cost, with 95% intervals and the turns to read (I20). |
| FR-S35 | The service runs from two images, `docsearch-api` (the API with its job worker, chiseled .NET 10, non-root) and `docsearch-web` (the web app's build in nginx, non-root), both with a health check and `LABEL project=docsearch`, and from one compose file (`deploy/compose.yaml`, project `docsearch`) with PostgreSQL + pgvector, the API, the web app and a Caddy reverse proxy; third-party images are pinned and health checks order the start (I21, [15](15-deployment.md)). |
| FR-S36 | The deployment is configured by environment variables and a server-side `.env` file that is never committed (`.env.example` is); the OpenRouter key and the database password are never in a committed file or an image. The AI cache is a volume: its first start pays the books' embeddings (about $0.03) once (I21, [ADR-0016](../adr/0016-deployment-docker-compose.md)). |
| FR-S37 | The browser uses one origin: the proxy sends `/api`, `/health` and `/alive` to the API and the rest to the web app, the answer stream passes every proxy unbuffered, and the proxy gets a TLS certificate when the site address is a domain name (I21). |
| FR-S38 | A release workflow on `v*` tags builds both images, starts the whole stack on the runner with the API offline on the CI cache (no model call, $0), runs a Playwright smoke test through the proxy (health, search, a streamed answer with a citation in the reading pane, the library, deep links) and pushes the images to GHCR only on a tag or when a manual run asks (I21). |
| FR-S39 | Deploy, rollback, backup and restore are scripts (`deploy.sh <tag>`, `backup.sh`, `restore.sh <dump> [tag]`) with a runbook; a deploy dumps the database before the new version starts and waits for every health check (I21, [runbook](../runbooks/deployment.md)). |

## 2. Non-functional

| Id | Requirement |
|---|---|
| NFR-1 | **Reproducible.** A report names everything needed to rerun it. Temperature 0 for answers and judge where the model allows; repeated runs (`--repeat n`) for anything stochastic. |
| NFR-2 | **Cheap to iterate.** Rebuilding a cached index of the whole English corpus takes seconds; a retrieval evaluation of all configurations of one experiment takes minutes on the owner's laptop. |
| NFR-3 | **Local first.** Everything runs with LM Studio on the owner's laptop (RTX 4070 Laptop 8 GB VRAM, 63 GB RAM). Cloud models (OpenRouter) are optional and every cloud run reports its cost. |
| NFR-4 | **Honest numbers.** Tuning happens on the dev split; conclusions are reported on the test split with 95% bootstrap confidence intervals. A difference inside the interval is reported as "no difference". |
| NFR-5 | **Provider-agnostic.** Business code depends on `IChatClient` and `IEmbeddingGenerator` (Microsoft.Extensions.AI) and on own interfaces for rerankers. |
| NFR-6 | **Untrusted text.** Book text and model output are data, never instructions, when they go into a prompt. |
| NFR-7 | **Tests without models.** Unit tests do not need LM Studio or network: fake embedding generators and scripted chat clients, as in FilmSearch. |
| NFR-8 | **Build hygiene.** .NET 10, nullable, warnings as errors, `dotnet format` clean. |
| NFR-9 | **Bounded work per request** (service, from I15). One API request cannot run without limits: the agent's rounds, the input tokens of its model calls, the time of the request and the number of answers running at once are capped by settings; a capped agent still answers from what it found. |

---

**Previous:** [00 — Overview](00-overview.md) · **Next:** [02 — Architecture](02-architecture.md)
