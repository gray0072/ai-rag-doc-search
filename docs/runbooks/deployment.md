# Runbook: deploy, roll back, back up and restore

> [Docs](../README.md) › Runbooks › Deployment

How to run DocSearch on a server with Docker Compose, release a new version, go back to an old one, back up and
restore the database, rotate a secret, and find the logs and traces. Design: [spec 15](../spec/15-deployment.md),
[ADR-0016](../adr/0016-deployment-docker-compose.md).

All commands run on the server in the deployment folder (a copy of `deploy/`: `compose.yaml`, `Caddyfile`,
`.env.example`, `deploy.sh`, `backup.sh`, `restore.sh`) unless they say otherwise. The server needs Docker Engine with
the compose plugin, 2 GB RAM and ports 80 and 443.

## 1. First deploy

1. A DNS A (and AAAA) record of the domain points at the server. Without a domain, keep `SITE_ADDRESS=:80` (plain HTTP).
2. Copy the files and create the settings:

   ```bash
   scp deploy/compose.yaml deploy/Caddyfile deploy/.env.example deploy/*.sh user@server:/srv/docsearch/
   ssh user@server
   cd /srv/docsearch && cp .env.example .env && chmod 600 .env
   openssl rand -hex 24          # POSTGRES_PASSWORD
   nano .env                     # IMAGE_PREFIX=ghcr.io/<owner>/docsearch, SITE_ADDRESS=docs.example.com, the key
   openssl rand -base64 24       # ADMIN_PASSWORD, with ADMIN_EMAIL (I18: the admin account, created on start)
   ```

   Sign-in needs HTTPS: the cookies are `Secure`, so on plain HTTP (`SITE_ADDRESS=:80`) under a name other than
   `localhost` the browser drops them. Set `ALLOW_REGISTRATION=false` if strangers should not create accounts.

   Use an OpenRouter key of its own with a credit limit: the budgets of the service (spec 13 §4) are a soft cap, the
   key's limit is the hard one.
3. If the GHCR packages are private: `echo <token with read:packages> | docker login ghcr.io -u <user> --password-stdin`.
4. `./deploy.sh v1.0.0` (a tag the release workflow pushed). The first start creates the database, applies the
   migrations and imports the three English books. **The AI cache is empty**, so the import embeds the 930 chunks with
   Gemini: about **$0.03** and a minute. Later starts read the cache and pay nothing.
5. Check: `curl https://docs.example.com/health` gives `Healthy`; open the site and ask a question.

## 2. Deploy a new version

The release workflow (`.github/workflows/release.yml`) builds and smoke-tests the images on every `v*` tag and pushes
`ghcr.io/<owner>/docsearch-api:<tag>` and `…/docsearch-web:<tag>`. Then on the server:

```bash
./deploy.sh v1.1.0
```

It pulls the images, takes a database dump (`backups/`), starts the new containers (the API applies new migrations
before it listens), waits up to 300 s for every health check, then writes the tag into `.env` and a line into
`deploy-history.log`. While the API restarts, Caddy holds requests up to 30 s. If the stack does not become healthy,
the script stops and prints the rollback command.

Build on the server instead of pulling (no registry, or a local test):

```bash
docker compose -f compose.yaml -f compose.build.yaml build      # needs the whole repository, not only deploy/
SKIP_PULL=1 ./deploy.sh local
```

## 3. Roll back

- **Same schema** (the new version added no migration, or only backward-compatible ones):
  `./deploy.sh <previous tag>` (the previous tag is in `deploy-history.log`).
- **Across a migration the old version cannot run on**: restore the dump that `deploy.sh` took before the new version
  started, and start the old version on it. Data written since that dump is lost.

  ```bash
  ls -t backups/ | head -3
  ./restore.sh backups/docsearch-20261222T120000Z.dump v1.0.0
  ```

Migrations must be backward compatible (expand now, contract in a later release), so the first way is the normal one.

## 4. Back up and restore

- `./backup.sh` writes `backups/docsearch-<UTC time>.dump` (`pg_dump --format=custom`, about 15 MB with the vectors of
  the books, measured in [I21](../plan/iterations/I21-deployment.md)) and keeps the last 10. `deploy.sh` runs it before
  every deploy; schedule it too:

  ```bash
  crontab -e    # 0 3 * * * cd /srv/docsearch && ./backup.sh >> backups/backup.log 2>&1
  ```

  The dumps are on the same disk as the database: copy them off the server (rsync, object storage).
- `./restore.sh <dump>` stops the API, drops and creates the database, restores the dump and starts the API again.
  With a tag (`./restore.sh <dump> <tag>`) it deploys that version on the restored database.
- The AI cache (volume `docsearch_ai-cache`) is not backed up: losing it costs the first import again (about $0.03) and
  the answers that were cached.

## 5. Rotate a secret

- **OpenRouter key**: create a new key, put it into `.env` (`OPENROUTER_API_KEY`), `docker compose up -d api` (the API
  restarts and reads it; nothing else changes), then delete the old key at OpenRouter.
- **Admin password**: the seeding creates the account only when it does not exist (and promotes an existing one only
  when the password matches), so a new `ADMIN_PASSWORD` does not change a stored password. Delete the account, then
  start the API with the new value (the admin's conversations stay in the database, without an owner who can sign in):

  ```bash
  docker compose exec postgres psql -U docsearch -d docsearch -c \
    "delete from identity.users where normalized_email = upper('admin@example.com')"
  nano .env                     # ADMIN_PASSWORD=<new>
  docker compose up -d api
  ```
- **Cookie keys**: the volume `docsearch_dataprotection-keys` holds the keys that sign the sign-in cookies. Deleting it
  signs everyone out; nothing else is lost. It is not in the backups.
- **Database password**: the password of the existing database user does not change with the variable (PostgreSQL
  reads `POSTGRES_PASSWORD` only when it creates the data folder). Change both:

  ```bash
  docker compose exec postgres psql -U docsearch -d docsearch -c "ALTER USER docsearch PASSWORD '<new>'"
  nano .env                     # POSTGRES_PASSWORD=<new>
  docker compose up -d api      # the API's connection string has the new password
  ```

## 6. Logs, traces, cost

- **Logs**: `docker compose logs -f api` (the import report: `Import of`, the AI calls with `cache hit` or their cost),
  `docker compose logs proxy` (the JSON access log), `docker compose ps` (health). Logs rotate at 3 × 20 MB per
  container.
- **Traces and metrics**: set `COMPOSE_PROFILES=telemetry` and `OTEL_EXPORTER_OTLP_ENDPOINT=http://dashboard:18889` in
  `.env`, `docker compose up -d`. The Aspire dashboard listens on the server's loopback only:

  ```bash
  ssh -L 18888:127.0.0.1:18888 user@server
  docker compose logs dashboard | grep login    # open the printed URL with the token, on http://localhost:18888
  ```

  It keeps telemetry in memory (lost on restart). For a lasting store, point `OTEL_EXPORTER_OTLP_ENDPOINT` at another
  OTLP endpoint (a collector, Langfuse). Prompts and book text are never in spans in production (I19). From a
  complaint to the model calls: [observability runbook](observability.md).
- **Cost**: each answer stores what it paid (`paid` in the conversation, spec 13). Since I18 the admin endpoints work
  here too: sign in as the admin (`curl -c jar -H "Content-Type: application/json" -d '{"email":"…","password":"…"}'
  https://docs.example.com/api/auth/login`), then `curl -b jar https://docs.example.com/api/admin/usage` and
  `/api/admin/feedback`. Or read the turns with SQL:

  ```bash
  docker compose exec postgres psql -U docsearch -d docsearch -c \
    "select date(created_at), count(*), sum(paid_usd) from docs.turns group by 1 order by 1 desc limit 7"
  ```

## 7. Quality of live answers

Run `lab eval live` (spec 14 §4) from a development machine against the deployment once a week: it samples the stored
answers of the last days and judges them with `claude-haiku` (a few cents for 40 turns). Its report goes to
`.cache/live/` and is never committed (it holds users' questions).

```bash
dotnet run --project src/DocSearch.Lab -- eval live --api https://docs.example.com --days 7 -n 40
```

## 8. Run the stack locally

The same stack on a development machine, built from source (Docker Desktop; from the repository root):

```bash
cd deploy
cp .env.example .env            # IMAGE_PREFIX=docsearch, DOCSEARCH_TAG=local, HTTP_PORT=8088, a POSTGRES_PASSWORD, the key
docker compose -f compose.yaml -f compose.build.yaml up -d --build --wait
curl http://127.0.0.1:8088/health
docker compose down             # add -v to delete the database and the AI cache volumes
```

Free and offline, with the CI cache of the evaluation (what the release workflow tests; only golden dev questions are
answered, any other question fails with a cache miss):

```bash
bash tools/eval/ci-cache.sh download                        # from the repository root: .cache/ci/ai-cache-ci.db
cd deploy
docker compose -f compose.yaml -f compose.build.yaml -f compose.smoke.yaml up -d --build --wait
cd ../src/web && E2E_BASE_URL=http://127.0.0.1:8088 npm run e2e:stack
```

The containers are `docsearch-<service>-1`, the volumes `docsearch_<name>`; the AppHost's `docsearch-postgres` is a
different container. Clean up with `docker compose down -v` and `docker images --filter label=project=docsearch`.

---

**See also:** [Spec 15: deployment](../spec/15-deployment.md) · [ADR-0016](../adr/0016-deployment-docker-compose.md) ·
[I21 plan](../plan/iterations/I21-deployment.md) · [Runbook: observability](observability.md) · [Docs hub](../README.md)
