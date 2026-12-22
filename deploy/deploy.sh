#!/usr/bin/env bash
# Deploys a version of DocSearch, or rolls back to an earlier one (docs/runbooks/deployment.md):
#   ./deploy.sh v1.2.0
# Steps: pull the images, start PostgreSQL, back up the database, start the new containers (the API applies the
# migrations and imports the books on start), wait until every service is healthy, record the tag in .env and in
# deploy-history.log. Run on the server in the folder with compose.yaml, Caddyfile and .env.
# SKIP_PULL=1: images built on this machine (docker compose -f compose.yaml -f compose.build.yaml build).
set -euo pipefail
cd "$(dirname "$0")"

tag="${1:?usage: ./deploy.sh <image tag>}"
[ -f .env ] || { echo "No .env here: cp .env.example .env and fill it in." >&2; exit 1; }
compose() { docker compose --env-file .env "$@"; }

running="$(sed -n 's/^DOCSEARCH_TAG=//p' .env)"
echo "Deploying ${tag} (configured: ${running:-none})"
if ! grep -q '^OPENROUTER_API_KEY=..*' .env; then
  echo "Warning: OPENROUTER_API_KEY is empty: questions that are not in the AI cache will fail." >&2
fi

# The shell variable wins over .env for this run; .env is updated only after a successful deploy.
export DOCSEARCH_TAG="${tag}"

if [ "${SKIP_PULL:-}" != "1" ]; then
  compose pull --quiet --ignore-buildable
fi
compose up -d --wait postgres

# A dump before the new version migrates the database: the way back if a migration is not backward compatible.
./backup.sh

# Waits for the health checks (the API's start period covers the migrations and the first import).
if ! compose up -d --remove-orphans --wait --wait-timeout "${WAIT_TIMEOUT:-300}"; then
  echo "The stack did not become healthy. Logs: docker compose logs api web proxy" >&2
  echo "Roll back with: ./deploy.sh ${running:-<previous tag>}" >&2
  exit 1
fi

if grep -q '^DOCSEARCH_TAG=' .env; then
  sed -i "s/^DOCSEARCH_TAG=.*/DOCSEARCH_TAG=${tag}/" .env
else
  echo "DOCSEARCH_TAG=${tag}" >> .env
fi
echo "$(date -u +%Y-%m-%dT%H:%M:%SZ) ${running:-none} -> ${tag}" >> deploy-history.log
echo "Deployed ${tag}."
