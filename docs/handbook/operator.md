# Operator guide

> [Docs](../README.md) › [Handbook](README.md) › Operator

For the person who runs DocSearch: where it runs, how it is deployed and rolled back, where the secrets live, how to
see what an answer did and what it cost, and what to do in an incident. The step-by-step commands are in two runbooks;
this page is the map: [deployment runbook](../runbooks/deployment.md) (deploy, roll back, back up, restore, rotate
secrets) and [observability runbook](../runbooks/observability.md) (from a complaint to the model calls). Design:
[spec 15](../spec/15-deployment.md), [ADR-0016](../adr/0016-deployment-docker-compose.md),
[spec 13](../spec/13-observability.md).

**Contents:** [Two ways to run it](#two-ways-to-run-it) · [The compose stack](#the-compose-stack) ·
[Deploy and roll back](#deploy-and-roll-back) · [Backup and restore](#backup-and-restore) · [Secrets](#secrets) ·
[Health, logs and traces](#health-logs-and-traces) · [Cost and budgets](#cost-and-budgets) ·
[Incidents](#incidents) · [Settings you own](#settings-you-own)

## Two ways to run it

| | Aspire AppHost (development) | Docker Compose (server, or a local copy of it) |
|---|---|---|
| Start | `dotnet run --project src/DocSearch.AppHost` | `deploy/compose.yaml` with `deploy.sh <tag>` ([runbook §1](../runbooks/deployment.md#1-first-deploy)) |
| Parts | PostgreSQL + pgvector (`docsearch-postgres`, persistent), the API, the Vite dev server of the web app | `postgres`, `api` (with the job worker), `web` (nginx), `proxy` (Caddy, the only published service), optional `dashboard` |
| Environment | Development: migrations, import, admin email, OpenAPI document on | Production: migrations and import on (set in `compose.yaml`), no OpenAPI document, content capture refused |
| Settings | `appsettings*.json`, user secrets of `DocSearch.Api` | `deploy/.env` → environment variables (`Section__Key`) |
| AI cache | `.cache/ai-cache.db` of the repository, shared with the lab | the volume `ai-cache`, empty on the first start |
| Telemetry | the Aspire dashboard of the AppHost (URL in the console) | `COMPOSE_PROFILES=telemetry` starts a standalone Aspire dashboard, or any OTLP endpoint |
| How to | [local setup](local-setup.md) | [deployment runbook](../runbooks/deployment.md) |

## The compose stack

`deploy/compose.yaml` (project `docsearch`): PostgreSQL 17 with pgvector 0.8.7, the API image
`${IMAGE_PREFIX}-api:${DOCSEARCH_TAG}`, the web image `${IMAGE_PREFIX}-web:${DOCSEARCH_TAG}` and Caddy 2.11.9 in front.
Caddy sends `/api/*`, `/health` and `/alive` to the API and the rest to the web app; with a domain name in
`SITE_ADDRESS` it gets a Let's Encrypt certificate. The server needs Docker Engine with the compose plugin, 2 GB RAM and
ports 80 and 443 ([runbook](../runbooks/deployment.md)).

Volumes: `postgres-data` (the database), `ai-cache` (cached model answers), `dataprotection-keys` (the keys that sign
the sign-in cookies: without it every restart signs everyone out), `caddy-data`, `caddy-config`. Container logs rotate
at 3 × 20 MB.

Measured in I21 on the owner's laptop ([I21 Result](../plan/iterations/I21-deployment.md#result)): API image 325 MB, web
image 90.8 MB; memory at rest api 159 MiB, postgres 74 MiB, web 19 MiB, proxy 12 MiB; API start 36 s on a new
database (5–10 s when nothing changed).

To run the same stack on a development machine: [runbook §8](../runbooks/deployment.md#8-run-the-stack-locally).

## Deploy and roll back

- **Release**: a `v*` tag runs `.github/workflows/release.yml`. It builds both images, starts the whole stack offline
  from the evaluation's CI cache, runs the Playwright stack smoke test, and only then pushes the images to GHCR.
- **Deploy**: `./deploy.sh <tag>` pulls, takes a database dump, starts the new containers (the API applies migrations
  before it listens), waits for every health check, and writes the tag into `.env` and `deploy-history.log`.
- **Roll back**: `./deploy.sh <previous tag>` when the schema did not change in an incompatible way; otherwise
  `./restore.sh <dump> <tag>` with the dump taken before the deploy (data written since is lost). Migrations are kept
  backward compatible, so the first way is the normal one.

Details: [runbook §2–3](../runbooks/deployment.md#2-deploy-a-new-version).

## Backup and restore

`./backup.sh` writes a `pg_dump` (custom format) into `backups/` and keeps the last 10; `deploy.sh` runs it before
every deploy. Schedule it with cron and copy the dumps off the server. `./restore.sh <dump>` restores one. The AI cache
and the cookie keys are not backed up: losing the cache costs the first import again (about $0.03) and the cached
answers; losing the keys signs everyone out. [Runbook §4](../runbooks/deployment.md#4-back-up-and-restore).

## Secrets

| Secret | Development | Compose stack |
|---|---|---|
| OpenRouter key | `dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Api` | `OPENROUTER_API_KEY` |
| Admin password | `dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api` | `ADMIN_PASSWORD` (with `ADMIN_EMAIL`) |
| Database password | generated by Aspire, kept in the AppHost's user secrets | `POSTGRES_PASSWORD` (letters and digits) |

Secrets live only in user secrets or in `deploy/.env` on the server (`chmod 600`), never in a committed file, an image
layer or a build argument. Use an OpenRouter key of its own with a credit limit: that limit is the hard cap on spend.
Rotation of each secret: [runbook §5](../runbooks/deployment.md#5-rotate-a-secret).

## Health, logs and traces

- **Health**: `GET /health` (checks the database too) and `GET /alive`. The API image probes itself
  (`dotnet DocSearch.Api.dll healthcheck`, no curl in the image).
- **Logs**: `docker compose logs -f api`: the import report (`Import of`, cache hits), each AI call with `cache hit` or
  its cost; `docker compose logs proxy`: the JSON access log.
- **Traces**: one trace per answer: the request, the `ask` span, the agent's rounds, each tool call, each search
  stage (query embedding, vector SQL, rerank) and each model call with its tokens and cost
  ([spec 13 §2](../spec/13-observability.md#2-spans)). A cache hit is a `cache chat` span without a model call under
  it. Spans carry no question, prompt or book text outside Development: `Telemetry:CaptureContent` is refused at startup
  there.
- **Metrics**: answers by outcome, latency, model calls, cost, budget refusals, feedback, AI calls, cache hits, tokens
  ([spec 13 §3](../spec/13-observability.md#3-metrics)).

In the compose stack set `COMPOSE_PROFILES=telemetry` and `OTEL_EXPORTER_OTLP_ENDPOINT=http://dashboard:18889`; the
dashboard listens on the server's loopback only (SSH tunnel) and keeps data in memory
([runbook §6](../runbooks/deployment.md#6-logs-traces-cost)).

## Cost and budgets

- Each answer stores what it **paid** (`paid_usd`, provider calls, cache hits) and its trace id. `GET /api/admin/usage`
  (admin role) sums it per UTC day and lists the most expensive answers.
- `Budgets:ServiceDailyUsd` (1.00) and `Budgets:ClientDailyUsd` (0.25) refuse questions with 429 `budgetExceeded`
  before any model call once the day's paid sum reaches them; 0 turns a budget off
  ([spec 13 §4](../spec/13-observability.md#budgets)). Search (`POST /api/search`) is not budgeted.
- Budgets are a soft cap (parallel answers can pass them by up to `Answers:MaxConcurrent` answers; failed answers are
  not counted). The OpenRouter key's credit limit is the hard cap.

## Incidents

| Symptom | First look | Usually |
|---|---|---|
| 503 `indexNotReady` | API log: `Import of` | The import is still running after a start, or it failed (the API starts anyway); `POST /api/admin/import` shows the error |
| 503 `embeddingUnavailable`, `answerModelUnavailable`; answers fail | API log, the failing span in the trace | OpenRouter key missing, out of credit, or the provider is down. In a smoke stack with `AI__Offline=true`: a question that is not in the CI cache |
| `rerank: unavailable (...)` in `problems` | the `search.rerank` span | The rerank call failed; hits come in vector order (`reranked: false`) |
| 429 `budgetExceeded` | `GET /api/admin/usage` | The day's budget is spent; raise it or wait for the next UTC day |
| 429 `tooManyRequests` | metric `docsearch.answers` | More than `Answers:MaxConcurrent` answers at once |
| 504 `answerTimeout` | the trace of the turn | An answer over `Answers:TimeoutSeconds` (a slow provider) |
| Spend higher than expected | `GET /api/admin/usage?top=10`, then the traces | Many uncached questions; an import that re-embeds (a cache key differs, see [AGENTS.md](../../AGENTS.md)) |
| "This answer is wrong" | [observability runbook](../runbooks/observability.md) | Find the turn, open its trace, read the model calls |
| Everyone signed out after a deploy | the `dataprotection-keys` volume | The volume was removed or not mounted |
| The API does not start | `docker compose logs api` | An invalid setting: options are validated at startup and the message names the key |

## Settings you own

`Budgets:*`, `Answers:*`, `Jobs:*`, `Search:VectorIndex`, `Search:HnswEfSearch`, `Auth:AllowRegistration`,
`Telemetry:CaptureContent`, the compose `.env` variables, and the secrets. Defaults and meaning: the
[configuration reference](configuration.md).

---

**See also:** [Deployment runbook](../runbooks/deployment.md) · [Observability runbook](../runbooks/observability.md) ·
[Configuration reference](configuration.md) · [Administrator guide](administrator.md) · [Developer guide](developer.md) ·
[Spec 15 Deployment](../spec/15-deployment.md) · [Handbook](README.md)
