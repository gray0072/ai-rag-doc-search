# I21 — Containers and deployment

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I21 · ← [I20](I20-evaluation-ci.md) · [I22](I22-documentation-showcase.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I16, I19 |
| **Parallel with** | I18, I22 |
| **Spec** | [15 Deployment](../../spec/15-deployment.md) (new), [09 Service](../../spec/09-service.md) (§5 configuration); [ADR-0016](../../adr/0016-deployment-docker-compose.md) |
| **Requirements** | [FR-S35..S39](../../spec/01-requirements.md#service) |

## Goal
The service runs from Docker images with one compose file on one host: PostgreSQL with pgvector, the API (with its job
worker), the web app and a reverse proxy with TLS. A release workflow builds the images, starts the stack in CI,
runs a browser smoke test against it with no paid model call, and pushes the images to GHCR on a version tag. Scripts
and a runbook cover deploy, rollback, backup and restore.

## You will learn
- **Production images of a .NET service**: a multi-stage build, a chiseled base image (no shell, non-root), a health
  check without curl, and which files of the repository the service still reads at runtime.
- **A single-page app behind proxies**: static files with an SPA fallback, `/api` on the same origin (no CORS), and a
  Server-Sent Events stream that must pass every proxy unbuffered.
- **Configuration and secrets per environment**: `appsettings.json` for defaults, environment variables for the
  deployment, an `.env` file on the server that is never committed.
- **AI caches in production**: what an empty cache costs on the first start, and why a test of the deployed stack can
  still be free and deterministic (the CI cache in offline mode, I20).
- **Release mechanics**: images tested before they are pushed, tags that name versions, rollback by tag, backups before
  every migration.

## Design

```mermaid
flowchart LR
    B[browser] -->|80 / 443| P[proxy<br/>caddy:2.11.9-alpine<br/>TLS when SITE_ADDRESS is a domain]
    P -->|/api/*, /health, /alive| A[api<br/>docsearch-api<br/>chiseled .NET 10, non-root]
    P -->|everything else| W[web<br/>docsearch-web<br/>nginx-unprivileged, dist/ + SPA fallback]
    W -.->|/api when run alone| A
    A --> D[(postgres<br/>pgvector/pgvector:0.8.7-pg17<br/>volume postgres-data)]
    A --> C[(ai-cache volume<br/>SQLite AI cache)]
    A -.->|OTLP, profile telemetry| T[dashboard<br/>aspire-dashboard:13.6]
    A -->|OpenRouter| M[models]
```

- **Images** (`deploy/docker/`): `docsearch-api` is built from `api.Dockerfile` (SDK image, `dotnet publish`, then
  `aspnet:…-noble-chiseled-extra`; ICU for ru and sv). The image keeps the repository layout for the files the service
  reads: `DocSearch.slnx` (the root marker of `RepositoryPaths`), `data/books` (without `private/`) and
  `evals/configs`, so the relative paths of `appsettings.json` and of `POST /api/admin/reindex` work unchanged. The
  health check is the API itself: `dotnet DocSearch.Api.dll healthcheck` gets `/health` (no shell and no curl in a
  chiseled image). `docsearch-web` is built with Node and served by `nginx-unprivileged` (port 8080, non-root): `dist/`
  with an SPA fallback to `index.html`, long cache for hashed assets, and `/api` proxied to `API_URL` with buffering off
  (so the image also works without the edge proxy). Both carry `LABEL project=docsearch`.
- **Compose** (`deploy/compose.yaml`, `name: docsearch`): `postgres`, `api`, `web`, `proxy` (the official Caddy image
  with `deploy/Caddyfile` mounted), and `dashboard` behind the profile `telemetry`. Health checks on all four;
  `depends_on: condition: service_healthy` orders the start (postgres → api → web → proxy). Volumes `postgres-data`,
  `ai-cache`, `caddy-data`, `caddy-config`. `compose.build.yaml` builds the images from source; `compose.smoke.yaml`
  makes the API offline on the CI cache.
- **Edge**: the proxy routes `/api/*`, `/health` and `/alive` straight to the API (one hop for the SSE stream, the real
  client address in `X-Forwarded-For`) and everything else to `web`. `SITE_ADDRESS` `:80` (the default) is plain HTTP;
  a domain name gets a Let's Encrypt certificate. The API trusts `X-Forwarded-*` (`ASPNETCORE_FORWARDEDHEADERS_ENABLED`).
- **Configuration**: environment `Production`; `Database__MigrateOnStartup` and `Ingestion__ImportOnStartup` true (the
  migration takes the advisory lock of I14; the import is idempotent); `AI__CachePath` in the volume; the OpenRouter
  key, the database password and the budgets from `deploy/.env` (gitignored; `.env.example` committed).
- **AI cache**: a named volume, empty on the first start, so the first import embeds the 930 chunks with Gemini (about
  $0.03), and later starts and repeated questions read it. Not seeded from the CI cache (ADR-0016).
- **Release** (`.github/workflows/release.yml`): on `v*` tags and by hand. Build both images, download the CI cache of
  I20, start the stack with `compose.smoke.yaml` (`AI__Offline=true`: every model call is a cache read; a miss fails,
  $0), wait for health, run the Playwright stack smoke test (`src/web/e2e/stack`) against the proxy, print the logs
  on failure, push `ghcr.io/<owner>/docsearch-api|web:<tag>` only on a tag or when a manual run asks for it.
- **Scripts** (`deploy/`): `deploy.sh <tag>` (pull, back up, start, wait for health, record the tag),
  `backup.sh` (`pg_dump` custom format into `deploy/backups/`, keep 10), `restore.sh <dump> [tag]`.
- AI note: the stack smoke test asks a golden dev question through the browser. Offline mode turns the AI cache into a
  recording of the models, so the test checks the whole path (proxy, SSE, agent, citations, reading pane) with real
  answers, for free and the same on every run.

## Tasks

### Step 1: docs first
- [x] This plan; roadmap status.
- [x] [ADR-0016](../../adr/0016-deployment-docker-compose.md): Compose on one host (FilmSearch ADR-0012), the web
  server, migrations on startup or a job, the AI cache in production, the trace store, where the smoke test gets its
  answers.
- [x] [Spec 15](../../spec/15-deployment.md) (new); FR-S35..S39 in spec 01; spec 00 (list, I21 line, "Next"); spec 09
  §5 (paths in the image).

### Step 2: images
- [x] `.dockerignore` (small context, no secrets, no `.cache/`, no `data/books/private/`).
- [x] `deploy/docker/api.Dockerfile`; `healthcheck` command of the API (`HealthProbe`) with tests.
- [x] `deploy/docker/web.Dockerfile` and `web.nginx.conf.template`.
- [x] Build both; check the size, the user, the files in the image.

### Step 3: compose and proxy
- [x] `deploy/compose.yaml`, `compose.build.yaml`, `compose.smoke.yaml`, `Caddyfile`, `.env.example`; `.gitignore`.
- [x] Start the stack locally under its own project name and ports; check health, the import, a search, an SSE ask
  through the proxy, deep links of the SPA.

### Step 4: smoke test and release workflow
- [x] `src/web/e2e/stack/stack.spec.ts` and `playwright.stack.config.ts` (`npm run e2e:stack`, `E2E_BASE_URL`); the
  stub smoke test ignores the folder.
- [x] `.github/workflows/release.yml`; Dependabot for the Dockerfiles and the compose file.
- [x] Run the smoke test locally against the stack with the CI cache offline.

### Step 5: scripts and runbook
- [x] `deploy/deploy.sh`, `backup.sh`, `restore.sh`.
- [x] Back up and restore once on the local stack; then `docker compose down -v` and remove the test images.
- [x] [Runbook](../../runbooks/deployment.md): first deploy, deploy, roll back, back up and restore, rotate a secret,
  logs and traces, `lab eval live` against the deployment.

### Step 6: docs and Result
- [x] README (run with Docker), AGENTS.md (where things are, commands, pitfalls; the CI paragraph), docs hub, this
  Result, roadmap.

## Out of scope
- A server and a public URL; a deploy job over SSH in the workflow (the runbook deploys by hand; FilmSearch's job can be
  copied when a server exists).
- A scheduled `lab eval live` (needs a public URL; documented in the runbook).
- Kubernetes, Azure Container Apps, several hosts, off-site backups.
- A persistent trace store: the optional Aspire dashboard keeps telemetry in memory (ADR-0016).
- Users and sign-in (I18): what the deployment needs for it is listed in the Result.

## Acceptance criteria
- [x] `docker compose -f compose.yaml -f compose.build.yaml build` builds `docsearch-api:local` and `docsearch-web:local`
  with `LABEL project=docsearch`; both run as non-root and have health checks.
- [x] The stack starts with one command and comes up healthy in order; the API imports the books; search, an SSE answer
  and the reading pane work through the proxy.
- [x] The Playwright stack smoke test passes locally against the stack with the CI cache offline (no model call, $0).
- [x] The release workflow builds, starts the stack, runs the smoke test and pushes only on a tag (YAML checked).
- [x] A backup and a restore work on the local stack.
- [x] No secret in a committed file or an image; third-party images pinned.
- [x] Build, format and all tests green locally; web lint, typecheck, tests and build green.
- [x] Cloud spend within $0.05.

## Open questions
- nginx or Caddy for the web image? Decided: nginx-unprivileged (ADR-0016).
- Migrations on startup or a separate job? Decided: on startup with the advisory lock, a dump before every deploy
  (ADR-0016).

## Result

### What was done
- **Images** (`deploy/docker/`): `docsearch-api` (`api.Dockerfile`: SDK 10.0.405 → `aspnet:10.0.16-noble-chiseled-extra`,
  user `app`, the repository layout `/app/{DocSearch.slnx,data/books,evals/configs}`, the cache folder owned by `app`,
  health check `dotnet DocSearch.Api.dll healthcheck`) and `docsearch-web` (`web.Dockerfile`: `node:24.22.3-alpine`
  build → `nginx-unprivileged:1.30-alpine`, `web.nginx.conf.template`: SPA fallback, cached `/assets/`, `/api` proxied
  with buffering off and a re-resolving upstream). `.dockerignore` (no `.git`, `.cache`, docs, tests, secrets,
  `data/books/private/`; `evals/` only `configs/`).
- **API**: `HealthProbe` (`Hosting/HealthProbe.cs`) runs before the host is built when the first argument is
  `healthcheck`; `Program.cs` returns an exit code. `HealthProbeTests` (7 integration tests).
- **Compose** (`deploy/`): `compose.yaml` (`name: docsearch`; `postgres`, `api`, `web`, `proxy`, `dashboard` in the
  profile `telemetry`; health checks with start intervals, `depends_on: service_healthy`, log rotation, volumes
  `postgres-data`, `ai-cache`, `caddy-data`, `caddy-config`), `compose.build.yaml` (build from source, OCI labels),
  `compose.smoke.yaml` (the one-shot `seed-ai-cache` copies the CI cache into the cache volume; `AI__Offline=true`),
  `Caddyfile` (`SITE_ADDRESS`, `/api/*` `/health` `/alive` to the API, the rest to the web app, security headers, JSON
  access log, a `:2020/ready` health site), `.env.example`; `.gitignore` keeps `.env` out and `.env.example` in.
- **Release workflow** (`.github/workflows/release.yml`): `v*` tags and `workflow_dispatch` (input `publish`); build,
  download the CI cache, start the stack offline, Playwright stack smoke test, logs and report on failure, `down -v`,
  push `ghcr.io/<owner>/docsearch-api|web:<tag>` on a tag or when asked. Checked with `actionlint` 1.7.7 (clean).
  Dependabot: `docker` (`/deploy/docker`) and `docker-compose` (`/deploy`).
- **Smoke test** (`src/web/e2e/stack/stack.spec.ts`, `playwright.stack.config.ts`, `npm run e2e:stack`): health and
  headers, `POST /api/search` (5 reranked Oz hits, no problems), an ask in the chat (sources, the reading pane with the
  highlighted paragraph, the stored conversation after a reload), the library and a chapter by its URL. The stub smoke
  test ignores `e2e/stack`.
- **Scripts** (`deploy/deploy.sh`, `backup.sh`, `restore.sh`) and the [runbook](../../runbooks/deployment.md).
- **Docs**: [spec 15](../../spec/15-deployment.md) (new), FR-S35..S39, spec 00 (list, I21 line, "Next"), spec 09 §5
  (paths in the image), spec 10 §9, spec 14 §4 (`lab eval live` against the deployment), [ADR-0016](../../adr/0016-deployment-docker-compose.md),
  README (I21 paragraph, "Run with Docker", status), AGENTS.md (where things are, commands, the CI paragraph,
  deployment pitfalls), the docs hub, the ADR index, the roadmap.

### Numbers
Local, on the owner's laptop (Docker Desktop 29.2, WSL 2), project `docsearch-i21` on port 18488, API offline on the
CI cache:

| What | Value |
|---|---|
| `docsearch-api:local` | 325 MB (uncompressed; the chiseled-extra base and the published app) |
| `docsearch-web:local` | 90.8 MB |
| Build, cold layer cache (base images pulled) | API 2 min 37 s, web 3 min 25 s |
| API start → listening | 36 s on a new database: migrations 7 s, the import of 930 chunks from the cache 21–24 s (`0 provider requests, 0 USD`); 5–10 s when nothing changed |
| `up --wait` → all healthy | 122 s on Windows, including 28 s to copy the 26 MB CI cache from the bind mount into the volume |
| Stack smoke test | 4 tests in 16.4 s (25 s with the Playwright start) |
| Memory at rest | api 159 MiB, postgres 74 MiB, web 19 MiB, proxy 12 MiB |
| Backup | `pg_dump` custom format: 15 MB (930 vectors of 3,072 dimensions, 3 conversations) |
| Restore | 129 s with the API restart (the smoke stack also copies the cache again); the 3 deleted turns came back |
| `deploy.sh local` (`SKIP_PULL=1`) | backup, `up --wait`, tag and history line: green |
| Cloud spend | $0 (every model call of the stack was a cache read; no paid run) |
| Checks | `dotnet build` 0 warnings, `dotnet format` clean, `dotnet test` 622 green (455 unit, 167 integration); web lint, format, typecheck, 34 Vitest tests, build and the 3 stub smoke tests green |

The first start of a production stack has an empty cache: the import embeds the 930 chunks with Gemini, about $0.03
(I17 measured $0.009 for Oz's 279 chunks).

### Deviations from the plan
- **The rerank prompt's line breaks depended on the OS** (found by the stack smoke test): `LlmListwiseReranker` wrote
  the user message with `AppendLine`, CRLF on Windows (where the research measured and cached it) and LF on Linux. The
  message text is part of the cache key, so in the container every rerank missed the cache (offline: `rerank:
  unavailable`, the agent failed on its first search). The same would have failed I20's `eval` job on the ubuntu
  runner, which had only run on Windows. Fixed: a constant CRLF (`LineBreak`), the measured text; nothing changes on
  Windows and every cached rerank stays valid; a unit test pins the bytes. Shown in a Linux SDK container
  (`bash tools/eval/ci-cache.sh eval`): with the fix every gate is `same` (3 runs × 183 queries, 5,519 AI calls, all
  from the CI cache); with `Environment.NewLine` the replay stops with exit code 4 on its first rerank. The other prompts
  use `\n` explicitly or prompt files normalized to LF.
- **SQLite on a Docker Desktop bind mount hangs** on its locks (the import job stopped with no error): the smoke stack
  copies the CI cache into the cache volume with a one-shot `seed-ai-cache` service instead of mounting it.
- **`GSS Encryption Mode=Disable`** in the connection string: the chiseled image has no Kerberos library and Npgsql
  logged `libgssapi_krb5.so.2` errors (FilmSearch had the same setting).
- **No worker image** (I17: the worker runs in the API) and **no own proxy image**: the edge is the official Caddy image
  with the committed `Caddyfile` mounted, so only `docsearch-api` and `docsearch-web` are built and pushed.
- The nginx-unprivileged image publishes only minor tags (`1.30-alpine`); every other image is pinned to a patch tag.
- No deploy job over SSH (no server): the runbook deploys by hand. `lab eval live` is documented, not scheduled.

### Decisions
- [ADR-0016](../../adr/0016-deployment-docker-compose.md): Compose on one host (FilmSearch ADR-0012's layout and
  scripts), nginx for the web image, migrations on API start with a dump before every deploy, the AI cache in a volume
  that starts empty, the optional in-memory Aspire dashboard for traces, the smoke test on the offline CI cache.
- The image keeps the repository layout instead of absolute paths, so `appsettings.json` and the reindex endpoint need
  no deployment-specific paths.
- The API's health check is the API itself (`healthcheck` argument), not a shell or curl added to a chiseled image.
- New tool: `rhysd/actionlint:1.7.7` (container, run once) to check the workflow YAML. No new package.

### For I18 and I22
- I18 (sign-in with cookies): the deployment then needs the admin seed password in `.env` and compose, the data
  protection keys in a volume (sign-ins survive a restart), and `Secure` cookies behind the proxy (the API already
  trusts `X-Forwarded-Proto`); the stack smoke test may need a sign-in.
- I22: the stack for screenshots is the runbook §8 (`compose.yaml` + `compose.build.yaml`, with the key) or the
  offline variant (`+ compose.smoke.yaml`, golden dev questions only); `BASE_URL=http://127.0.0.1:<HTTP_PORT> npm run
  screenshots`.

### Follow-ups
- A deploy job over SSH when a server exists (FilmSearch's `release.yml` has one), then a weekly `lab eval live`.
- Off-site copies of the dumps; a lasting trace store (an OTLP collector or Langfuse) if the dashboard is not enough.
- Seeding a new production cache from the CI cache (ADR-0016 option C) if the first import's $0.03 or the first answers
  should be free.

### Sessions
- S18 (2026-12-22): this iteration, in a parallel worktree next to I18.

### Review (S18)

- `release.yml` put `github.ref_name` (the tag) and other context values into the script text; they now reach it as
  environment variables (no script injection through a tag name).
- `deploy/backup.sh` left a partial `.dump` when `pg_dump` failed, and it counted among the 10 kept dumps; it now
  writes a `.tmp` file and renames it on success.
- `deploy/.env.example` now warns that the API's cookies are Secure, so `SITE_ADDRESS=:80` on a server address (not
  localhost) breaks signing in.
- Dependabot and AGENTS.md: the pgvector tag is in four places (also `compose.smoke.yaml`); the comment said three.

---

**Previous:** [I20](I20-evaluation-ci.md) · **Next:** [I22](I22-documentation-showcase.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 15: deployment](../../spec/15-deployment.md) · [ADR-0016](../../adr/0016-deployment-docker-compose.md) · [Runbook: deployment](../../runbooks/deployment.md) · [Roadmap](../roadmap.md)
