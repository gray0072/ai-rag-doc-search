#!/usr/bin/env bash
# Dumps the database to backups/docsearch-<UTC time>.dump (pg_dump custom format) and keeps the last 10 dumps
# (docs/runbooks/deployment.md). deploy.sh runs it before every deploy; restore a dump with restore.sh.
# The AI cache volume is not backed up: it is a cache (rebuilding it costs about $0.03 for the books' embeddings).
set -euo pipefail
cd "$(dirname "$0")"

compose() { docker compose --env-file .env "$@"; }

if [ -z "$(compose ps --status running -q postgres)" ]; then
  echo "PostgreSQL is not running: no backup (first deploy?)."
  exit 0
fi

mkdir -p backups
file="backups/docsearch-$(date -u +%Y%m%dT%H%M%SZ).dump"
# A failed dump leaves no partial file among the kept ones.
compose exec -T postgres pg_dump -U docsearch -d docsearch --format=custom > "${file}.tmp"
mv "${file}.tmp" "${file}"
echo "Backup: ${file} ($(du -h "${file}" | cut -f1))"

ls -1t backups/*.dump | tail -n +11 | xargs -r rm --
