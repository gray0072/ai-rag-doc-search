#!/usr/bin/env bash
# Restores a dump of backup.sh (docs/runbooks/deployment.md). Data written after the dump is lost.
#   ./restore.sh backups/docsearch-20261222T120000Z.dump           # the same version again on the dump
#   ./restore.sh backups/docsearch-20261222T120000Z.dump v1.1.0    # and deploy that version (a rollback across a migration)
set -euo pipefail
cd "$(dirname "$0")"

dump="${1:?usage: ./restore.sh <dump file> [image tag]}"
tag="${2:-}"
compose() { docker compose --env-file .env "$@"; }

[ -f "${dump}" ] || { echo "No such dump: ${dump}" >&2; exit 1; }

# The API is the only client of the database; the web app and the proxy keep running (requests wait or fail).
compose stop api
compose exec -T postgres psql -U docsearch -d postgres -v ON_ERROR_STOP=1 \
  -c "DROP DATABASE IF EXISTS docsearch WITH (FORCE)" \
  -c "CREATE DATABASE docsearch OWNER docsearch"
compose exec -T postgres pg_restore -U docsearch -d docsearch --no-owner --exit-on-error < "${dump}"
echo "Restored ${dump}."

if [ -n "${tag}" ]; then
  # The dump holds the schema of its time: the version's API applies only the migrations that are missing.
  ./deploy.sh "${tag}"
else
  compose up -d --wait api
  echo "The API runs on the restored database."
fi
