# ADR-0016 — Deployment: Docker Compose on one host, Caddy at the edge, the AI cache in a volume, a smoke test on the offline CI cache

> [Docs](../README.md) › [ADRs](README.md) › ADR-0016

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I21

## Context
Until I21 the service ran only through the Aspire AppHost on the owner's machine: PostgreSQL in a persistent
container, the API with `dotnet run`, the web app on the Vite dev server, the AI cache in the repository's `.cache/`.
To run anywhere else it needs images, a way to configure them per environment, secrets outside the repository, TLS, a
way back from a bad release, and backups. It is a learning project with a small cloud budget (the OpenRouter credit),
no server yet, and a sibling, FilmSearch, that solved the same problem in its ADR-0012
(`../ai-rag-film-search/docs/adr/0012-deployment-docker-compose-vps.md`).

Things specific to DocSearch:
- The service reads repository files at runtime: the pipeline configuration files (`evals/configs/*.json`) and the
  books (`data/books`), by paths relative to the repository root (`RepositoryPaths`, spec 09 §5).
- The books' vectors come from the AI cache at import (I14): an empty cache means the first import pays for the
  embeddings, and every uncached question pays for its model calls.
- The job worker runs inside the API (ADR-0012): one .NET image is enough.
- The answer is a Server-Sent Events stream (ADR-0010) that every proxy must pass unbuffered.
- A test of the deployed stack must not call paid models in CI, but should see real answers.

## Options

Platform:
1. **Docker Compose on one host** (FilmSearch ADR-0012): every piece visible, portable to any VPS, a few euros a month.
   One machine, our own backups.
2. **Azure Container Apps with `azd` from the AppHost**: little YAML, but tied to one cloud, a paid managed PostgreSQL,
   and it hides what a deployment needs.
3. **Kubernetes**: far more to run than four containers need.

Web server of the single-page app:
- a. **nginx (`nginxinc/nginx-unprivileged`)** in the web image: non-root and port 8080 out of the box, no volumes,
  SPA fallback and `/api` proxy in a few lines; the minor tag only (no patch tags are published).
- b. **Caddy** in the web image too: one tool, exact tags, but the official image runs as root and declares volumes
  that compose would create as anonymous volumes for a container that needs no state.
- c. **One Caddy image that is web server and edge proxy** (FilmSearch's first version): one container less, but the
  web image could not run alone without TLS settings, and the edge would be rebuilt with every web change.

Migrations:
- i. **On API start** (`Database:MigrateOnStartup`, as in Development): the migration takes a PostgreSQL advisory lock
  (I14), so replicas apply it one at a time; a failed migration stops that start, and the old containers are already
  gone.
- ii. **A one-off job before the start** (FilmSearch's `migrate` command of its Worker): fails a deploy before it
  touches the running version, but needs a second entry point and a compose service.

AI cache in production:
- A. **Start empty in a volume**: the first import embeds the 930 chunks with Gemini (about $0.03), later starts and
  repeated questions read it.
- B. **Ship a cache in the image**: free first start, but the image grows with every cached answer of research runs
  (the full cache is 700 MB) or needs an export step per release.
- C. **Seed the volume from the CI cache asset of I20** (17 MB): free import and free golden questions, but one more
  script and a dependency of the deployment on a GitHub release asset.

Smoke test of the stack in CI:
- I. **The real API offline on the CI cache** (`AI:Offline`, I20): real answers of the golden set, no key, $0, a miss
  fails loudly.
- II. **A fake OpenAI-compatible server** in compose: no cache file, but answers that never happened and one more image.
- III. **The stub API of I16**: tests the web image only, not the stack.

## Decision
Option **1** with **a**, **i**, **A** and **I**, reusing FilmSearch's layout (`deploy/` with `compose.yaml`,
`compose.build.yaml`, `Caddyfile`, `.env.example`, `deploy.sh`, `backup.sh`, `restore.sh`; Dockerfiles in
`deploy/docker/`; a release workflow on `v*` tags that tests the images before it pushes them to GHCR).

- **Images**: `docsearch-api` on `aspnet:10.0.16-noble-chiseled-extra` (no shell, user `app`, ICU for ru and sv), with
  the repository layout for the files it reads (`DocSearch.slnx`, `data/books` without `private/`, `evals/configs`), so
  the configured relative paths stay valid; its health check is the API's own `healthcheck` command (no curl in a
  chiseled image). `docsearch-web`: the Vite build in `nginx-unprivileged`, SPA fallback, `/api` proxied with buffering
  off. Both `LABEL project=docsearch`; third-party images pinned (`pgvector/pgvector:0.8.7-pg17`,
  `caddy:2.11.9-alpine`, `node:24.22.3-alpine`, `aspire-dashboard:13.6`, `nginx-unprivileged:1.30-alpine`).
- **Edge**: the official Caddy image with the committed `Caddyfile` mounted (no own image to build and push). `/api/*`,
  `/health`, `/alive` go straight to the API, the rest to the web app. `SITE_ADDRESS` `:80` is plain HTTP, a domain
  name gets a Let's Encrypt certificate. Only the edge publishes ports; PostgreSQL is reached with `docker compose exec`.
- **Configuration**: `appsettings.json` keeps the defaults; compose sets the environment (`Production`, the connection
  string, migrations and import on start, the cache path, budgets, the OTLP endpoint); secrets (the OpenRouter key, the
  database password) only in `deploy/.env` on the server (gitignored, `.env.example` committed).
- **Migrations on start** (i): the API already does it safely in Development and the integration tests; `deploy.sh`
  takes a dump before every start, and `restore.sh <dump> <old tag>` is the way back across a migration the old version
  cannot run on. Migrations must stay backward compatible (expand, then contract), as in FilmSearch.
- **AI cache** (A): volume `ai-cache`, empty on the first start; the cost of the first import (about $0.03) is stated in
  the runbook. The cache keeps users' questions and answers like the `turns` table does; it is not backed up (rebuilding
  costs money, not data).
- **Traces**: the optional standalone Aspire dashboard (profile `telemetry`, loopback only, in memory) as in
  FilmSearch; any OTLP endpoint (Langfuse, a hosted collector) is one variable (ADR-0013). Content capture stays off
  (startup refuses it outside Development, I19).
- **Smoke test** (I): `compose.smoke.yaml` copies the CI cache of `evals/ci/cache.json` into the cache volume and sets
  `AI__Offline=true`; a Playwright spec (`src/web/e2e/stack`) checks health, a search, an SSE answer with a citation in
  the reading pane, the library and SPA deep links through the edge.

## Consequences
- Easier: the same images run on any machine with Docker; the release workflow tests exactly what it ships; a deploy
  and a rollback are one command; the smoke test is free and deterministic.
- Harder: one host is a single point of failure; dumps stay on the same disk unless copied off; image, OS and Docker
  updates are ours (Dependabot watches the Dockerfiles and the compose file). A deploy restarts the API (Caddy holds
  requests up to 30 s). The smoke test needs the CI cache asset to be published (I20's rule) and its golden question to
  stay in the dev split.
- Watch: OpenRouter spend in production (the budgets of I19 are a soft cap; the key's credit limit is the hard one);
  the first import's cost if the embedding profile changes (then every chunk is embedded again).
- Reversal: the images are platform-neutral: Azure Container Apps or Kubernetes can run them with a managed PostgreSQL
  with pgvector and the platform's ingress instead of Caddy. Seeding the cache (option C) can be added later with a
  script and no change to the images.

---

**Previous:** [ADR-0015](0015-users-and-document-access.md) · **See also:** [Spec 15: deployment](../spec/15-deployment.md) ·
[I21 plan](../plan/iterations/I21-deployment.md) · [Runbook: deployment](../runbooks/deployment.md) · [All ADRs](README.md) · [Docs hub](../README.md)
