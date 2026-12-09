#!/usr/bin/env bash
# Downloads the sources of the corpus into a work folder (default: tools/corpus/.cache, not committed).
# Then build the Markdown books with:  python -I tools/corpus/build.py tools/corpus/.cache data/books
#
# Project Gutenberg: plain text files. Wikisource: one rendered page per chapter (action=render), listed in
# wikisource-pages.txt as "host|page title|file name". URLs are percent-encoded by Python, because Cyrillic text on
# the Windows command line is mangled before it reaches curl. Requests are spaced by 2 s (Wikimedia answers 429 to
# bursts).
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
out="${1:-$here/.cache}"
mkdir -p "$out/html"
ua="ai-rag-doc-search-corpus/0.1"

for id in 55 11 236; do
  curl -sSfL -A "$ua" -o "$out/pg$id.txt" "https://www.gutenberg.org/cache/epub/$id/pg$id.txt"
  echo "pg$id.txt"
  sleep 2
done

python -I - "$here/wikisource-pages.txt" <<'EOF' | tr -d '\r' | while read -r name url; do
import sys, urllib.parse
for line in filter(None, open(sys.argv[1], encoding="utf-8").read().split("\n")):
    host, title, name = line.split("|")
    print(name, f"https://{host}/w/index.php?" + urllib.parse.urlencode({"title": title, "action": "render"}))
EOF
  if curl -sSfL -A "$ua" -o "$out/html/$name.html" "$url"; then echo "$name.html"; else echo "$name: not found (skipped)"; fi
  sleep 2
done
