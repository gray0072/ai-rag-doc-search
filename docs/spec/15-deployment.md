# 15 — Deployment

> [Docs](../README.md) › [Spec](00-overview.md) › 15 Deployment

How the service runs outside the AppHost (I21): Docker images, one compose file on one host, a reverse proxy with TLS,
configuration and secrets, the release workflow with its smoke test, and the scripts of the runbook. Decision:
[ADR-0016](../adr/0016-deployment-docker-compose.md). Requirements: FR-S35..S39 in [01](01-requirements.md#service).
Operations: [runbook](../runbooks/deployment.md).

## 1. Shape

```mermaid
flowchart LR
    B[browser] -->|80 / 443| P[proxy: Caddy]
    P -->|/api/*, /health, /alive| A[api: docsearch-api]
    P -->|everything else| W[web: docsearch-web]
    A --> D[(postgres: pgvector)]
    A --> C[(volume ai-cache)]
    A --> K[(volume dataprotection-keys)]
    A -.->|OTLP, optional| T[dashboard]
    A -->|HTTPS| M[OpenRouter]
```

| Service | Image | Port | State |
|---|---|---|---|
| `postgres` | `pgvector/pgvector:0.8.7-pg17` (the tag of the AppHost and the tests) | 5432, not published | volume `postgres-data` |
| `api` | `docsearch-api` (§2) | 8080, not published | volumes `ai-cache`, `dataprotection-keys` (I18) |
| `web` | `docsearch-web` (§2) | 8080, not published | none |
| `proxy` | `caddy:2.11.9-alpine` with `deploy/Caddyfile` mounted | 80, 443 (TCP and UDP) | volumes `caddy-data` (certificates), `caddy-config` |
| `dashboard` | `mcr.microsoft.com/dotnet/aspire-dashboard:13.6`, profile `telemetry` | 18888 on the host's loopback | memory only |

The compose project is `docsearch` (`deploy/compose.yaml`), so containers are `docsearch-<service>-1` and volumes
`docsearch_<name>`; the AppHost's own container `docsearch-postgres` and volume `docsearch-postgres-data` are separate.
Health checks order the start: `postgres` (pg_isready) → `api` (`/health`) → `web` → `proxy`
(`depends_on: condition: service_healthy`). The job worker runs in the API (`Jobs:RunWorker`, ADR-0012): no worker
image; several API replicas are safe (one job at a time across processes).

## 2. Images

Built from the repository root (`.dockerignore`: no `.git`, `.cache`, docs, tests, secrets or `data/books/private/`).

**`docsearch-api`** (`deploy/docker/api.Dockerfile`):
- Build: `mcr.microsoft.com/dotnet/sdk:10.0.405`, restore from the project files first (a cached layer), then
  `dotnet publish -c Release` (framework-dependent, no apphost).
- Runtime: `mcr.microsoft.com/dotnet/aspnet:10.0.16-noble-chiseled-extra`: no shell or package manager, user `app`
  (uid 1654), ICU for the ru and sv cultures. Port 8080 (`ASPNETCORE_HTTP_PORTS`).
- Files the service reads, in the repository layout under `/app` (the working folder): `DocSearch.slnx` (the root marker
  of `RepositoryPaths`), `data/books`, `evals/configs`. So `Pipeline:ConfigFile`, `Pipeline:RagConfigFile`,
  `Corpus:BooksPath` and the `configFile` of `POST /api/admin/reindex` keep their relative values.
- `/var/lib/docsearch/ai-cache` owned by `app`: the AI cache (`AI__CachePath`), a volume in compose.
- `/var/lib/docsearch/keys` owned by `app`: the data protection keys that sign the sign-in cookies
  (`DataProtection__KeysPath`, I18), a volume in compose, so a restart or a deploy does not sign everyone out.
- Health check: `dotnet /app/DocSearch.Api.dll healthcheck` gets `http://127.0.0.1:8080/health` (all checks, the
  database included) and exits 0 or 1 (`HealthProbe`; a chiseled image has no curl). Start period 180 s: the migrations
  and the first import run before the API listens.

**`docsearch-web`** (`deploy/docker/web.Dockerfile`):
- Build: `node:24.22.3-alpine`, `npm ci`, `npm run build` (typecheck and Vite).
- Runtime: `nginxinc/nginx-unprivileged:1.30-alpine`, user `nginx` (uid 101), port 8080. `dist/` with an SPA fallback
  (every unknown path is `index.html`, never cached); `/assets/*` (hashed names) cached for a year; `/api/` proxied to
  `API_URL` (default `http://api:8080`) with buffering off, so the image also works without the edge proxy. The API's
  name is looked up again every 10 s (Docker's DNS), so a replaced API container is found.
- Health check: `wget` of `/`.

Both carry `LABEL project=docsearch` (`docker images --filter label=project=docsearch`) and, when built by
`compose.build.yaml`, `org.opencontainers.image.source` and `.version`. Local names are `docsearch-api:local` and
`docsearch-web:local`; released ones `ghcr.io/<owner>/docsearch-api:<tag>` and `…/docsearch-web:<tag>`.

## 3. Edge proxy

`deploy/Caddyfile`:
- `SITE_ADDRESS` `:80` (the default) serves plain HTTP: a local run, or TLS that ends in front of the host. A domain
  name gets a Let's Encrypt certificate (ports 80 and 443 must reach the host) and HTTP is redirected to HTTPS;
  `localhost` uses Caddy's local CA.
- `/api/*`, `/health` and `/alive` go straight to `api:8080`: one hop for the answer stream and the real client address.
  Caddy flushes `text/event-stream` responses event by event; they are not compressed. Everything else goes to
  `web:8080`, compressed (zstd, gzip).
- While the API or the web app restarts, requests wait up to 30 s for it instead of failing with 502.
- Headers: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, no `Server`. JSON access log
  on stdout.
- The API trusts `X-Forwarded-For` and `X-Forwarded-Proto` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`): only the
  proxy can reach it.
- Sign-in (I18, [12](12-users-access.md)): the cookies `ds_auth` and `ds_anon` are always `Secure`. A browser keeps
  them over HTTPS (a domain in `SITE_ADDRESS`) and on `localhost` / `127.0.0.1`; on plain HTTP under another name it
  drops them, so nobody stays signed in and an anonymous visitor's follow-ups get 404. Use a domain (or TLS in front)
  for any deployment that others open.

## 4. Configuration and secrets

The API's `appsettings.json` keeps the defaults ([09 §5](09-service.md#5-configuration)); compose sets the rest by
environment, partly from `deploy/.env` (gitignored; `deploy/.env.example` is committed).

| Variable (`.env`) | API setting | Default | Meaning |
|---|---|---|---|
| `IMAGE_PREFIX`, `DOCSEARCH_TAG` | | `docsearch`, `local` | Image names: `${IMAGE_PREFIX}-api:${DOCSEARCH_TAG}`. |
| `SITE_ADDRESS`, `HTTP_PORT`, `HTTPS_PORT` | | `:80`, 80, 443 | The proxy's site and host ports (§3). |
| `POSTGRES_PASSWORD` | `ConnectionStrings__docsearch` | required | The database user `docsearch`; letters and digits. |
| `OPENROUTER_API_KEY` | `AI__Providers__openrouter__ApiKey` | empty | Needed for every model call that is not in the cache. |
| `ADMIN_EMAIL`, `ADMIN_PASSWORD` | `Auth__Admin__Email`, `Auth__Admin__Password` | empty | The admin account, created or promoted on every start (I18, [12 §2](12-users-access.md)); both empty: no admin. |
| `ALLOW_REGISTRATION` | `Auth__AllowRegistration` | true | false: `POST /api/auth/register` answers 403 `registrationClosed`. |
| `BUDGET_SERVICE_DAILY_USD`, `BUDGET_CLIENT_DAILY_USD` | `Budgets__*` | 1.00, 0.25 | Daily budgets ([13 §4](13-observability.md#budgets)). |
| `COMPOSE_PROFILES`, `OTEL_EXPORTER_OTLP_ENDPOINT` | `OTEL_EXPORTER_OTLP_ENDPOINT` | empty | `telemetry` and `http://dashboard:18889` for the dashboard; any OTLP endpoint works. |
| `DASHBOARD_PORT` | | 18888 | The dashboard's port on the host's loopback (profile `telemetry`; added to `.env.example` in I22). |

Fixed in `compose.yaml`: `ASPNETCORE_ENVIRONMENT=Production` (no OpenAPI document, no content capture; since I18 the
admin endpoints are mapped in every environment behind the role `admin`), `Database__MigrateOnStartup=true` (advisory lock, I14), `Ingestion__ImportOnStartup=true` (idempotent: an
unchanged book writes nothing), `AI__CachePath=/var/lib/docsearch/ai-cache/ai-cache.db`,
`DataProtection__KeysPath=/var/lib/docsearch/keys` (the image), `OTEL_SERVICE_NAME=api`.
Container logs rotate at 3 × 20 MB.

Secrets live only in `deploy/.env` on the server (or in the CI job's environment): never in a committed file, an image
layer or a build argument. Rotation: change `.env`, then `docker compose up -d` (runbook).

**AI cache** ([ADR-0016](../adr/0016-deployment-docker-compose.md)): the volume `ai-cache` starts empty. The first start
embeds the 930 chunks of the English books with Gemini (about $0.03, a minute); later starts and repeated questions read
the cache. It holds users' questions and answers like the `turns` table and is not backed up.

## 5. Release workflow and smoke test

`.github/workflows/release.yml`, on a tag `v*` (the CI cache's release tag `ci-cache` does not match) or by hand:

1. Image names: `ghcr.io/<owner>/docsearch-{api,web}`, tag = the git tag (`sha-<12>` for a manual run).
2. `docker compose build` with `compose.build.yaml`.
3. Download the CI cache of `evals/ci/cache.json` (I20, checked by SHA-256).
4. Start the stack with `compose.smoke.yaml`: a one-shot service `seed-ai-cache` copies that file into the API's
   cache volume (owned by uid 1654; SQLite on a bind mount of Docker Desktop hangs on its locks), and the API runs with
   `AI__Offline=true`, so every model call is a cache read and a miss fails the request: no API key, $0, the same
   answers on every run. `--wait` waits for every health check.
5. The Playwright stack smoke test (`src/web/e2e/stack`, `npm run e2e:stack`, `E2E_BASE_URL`) through the proxy:
   `/health`, the web app's headers, `POST /api/search` (5 reranked hits from the imported books), a question in the
   chat (the streamed answer, its sources, a source in the reading pane, the stored conversation after a reload), the
   library and a chapter opened by its URL, and a sign-in as the admin of `compose.smoke.yaml` (test values of the
   throwaway stack) with an admin endpoint before and after sign-out (I18). The question is a golden dev question, so
   it is in the CI cache.
6. On failure: the stack's logs and the Playwright report. Then `docker compose down -v`.
7. Push both images to GHCR only on a tag, or when the manual run's `publish` input is set.

The stub smoke test of I16 (`npm run e2e`, CI job `web`) ignores `e2e/stack`.

## 6. Operations

Scripts in `deploy/`, run on the server in the folder with `compose.yaml`, `Caddyfile` and `.env`:

| Script | What it does |
|---|---|
| `deploy.sh <tag>` | Pull, start PostgreSQL, `backup.sh`, start everything and wait for the health checks (300 s), then record the tag in `.env` and `deploy-history.log`. A failure prints the rollback command. `SKIP_PULL=1` for images built on the host. |
| `backup.sh` | `pg_dump --format=custom` into `backups/docsearch-<UTC>.dump`; keeps the last 10. |
| `restore.sh <dump> [tag]` | Stop the API, drop and create the database, `pg_restore`, then start the API (or `deploy.sh <tag>`). |

Rollback: `./deploy.sh <previous tag>`; across a migration the previous version cannot run on,
`./restore.sh <dump> <previous tag>` with the dump `deploy.sh` took. Traces, logs, the cost of answers and
`lab eval live` against the deployment: [runbook](../runbooks/deployment.md).

---

**Previous:** [14 — Evaluation in CI](14-evaluation-ci.md) ·
**See also:** [09 — Service](09-service.md) · [ADR-0016](../adr/0016-deployment-docker-compose.md) · [Runbook](../runbooks/deployment.md)
