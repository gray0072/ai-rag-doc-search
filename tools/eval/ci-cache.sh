#!/usr/bin/env bash
# The CI cache of the AI evaluation (I20, ADR-0014, spec 14). Run from the repository root (Git Bash on Windows).
#
#   bash tools/eval/ci-cache.sh download   # fetch the file of evals/ci/cache.json from the release, check its SHA-256, unpack it
#   bash tools/eval/ci-cache.sh eval [...] # download, then `lab eval ci` offline from it: exactly what the CI job runs
#   bash tools/eval/ci-cache.sh publish    # upload the file of evals/ci/cache.json (written by `lab eval ci --export-cache .cache/ci`)
#
# The cache files are assets of the GitHub release `ci-cache`, named by their content (ai-cache-ci-<sha12>.db.gz), so
# every commit's manifest keeps pointing at the file it was made with. Needs `gh` (logged in, or GH_TOKEN in CI),
# `sha256sum` and `gzip`. Extra arguments of `eval` go to `lab eval ci` (e.g. --summary "$GITHUB_STEP_SUMMARY").
set -euo pipefail

manifest="evals/ci/cache.json"
folder=".cache/ci"
unpacked="$folder/ai-cache-ci.db"

field() {
  # A string or number field of the manifest (flat JSON written by the lab).
  sed -n "s/^  \"$1\": \"\{0,1\}\([^\",]*\)\"\{0,1\},\{0,1\}$/\1/p" "$manifest" | head -n 1
}

[ -f "$manifest" ] || { echo "No $manifest: run lab eval ci --export-cache $folder first." >&2; exit 2; }
file="$(field file)"
sha="$(field sha256)"
release="$(field release)"
[ -n "$file" ] && [ -n "$sha" ] && [ -n "$release" ] || { echo "$manifest: missing file, sha256 or release." >&2; exit 2; }

check() {
  echo "$sha  $folder/$file" | sha256sum --check --status \
    || { echo "$folder/$file does not match the SHA-256 of $manifest." >&2; exit 2; }
}

download() {
  mkdir -p "$folder"
  if [ ! -f "$folder/$file" ]; then
    gh release download "$release" --pattern "$file" --dir "$folder" \
      || { echo "Cannot download $file from the release '$release'. Was it published (bash tools/eval/ci-cache.sh publish)?" >&2; exit 2; }
  fi
  check
  # Always unpacked again (cheap): a local run may have written into the unpacked file, and CI replays the release.
  gzip -dc "$folder/$file" > "$unpacked"
  echo "CI cache: $folder/$file -> $unpacked"
}

case "${1:-}" in
  download)
    download
    ;;
  eval)
    shift
    download
    # Offline: a cache miss fails the run, no provider is called and no key is needed. The path is relative to the
    # repository root (the lab resolves it there), so it works the same in Git Bash and on Linux.
    DOCSEARCH_AI__Offline=true DOCSEARCH_AI__CachePath="$unpacked" \
      dotnet run --project src/DocSearch.Lab --configuration "${CONFIGURATION:-Release}" -- eval ci "$@"
    ;;
  publish)
    [ -f "$folder/$file" ] || { echo "No $folder/$file: run lab eval ci --export-cache $folder first." >&2; exit 2; }
    check
    if ! gh release view "$release" > /dev/null 2>&1; then
      gh release create "$release" --prerelease --title "CI evaluation cache" \
        --notes "AI cache files of the CI evaluation (I20, ADR-0014). Each commit's evals/ci/cache.json names the file it needs; do not delete files that a commit on main names."
    fi
    if gh release view "$release" --json assets --jq '.assets[].name' | grep -qx "$file"; then
      echo "$file is already in the release '$release'."
    else
      gh release upload "$release" "$folder/$file"
      echo "Published $file to the release '$release'."
    fi
    ;;
  *)
    echo "Usage: bash tools/eval/ci-cache.sh download | eval [lab eval ci options] | publish" >&2
    exit 2
    ;;
esac
