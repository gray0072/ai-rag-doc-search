# Corpus tools

> [Docs](../../docs/README.md) › Corpus tools

Download the sources of the books and build the Markdown files in [data/books](../../data/books/README.md).

```bash
bash tools/corpus/download.sh                                   # into tools/corpus/.cache (gitignored), ~2 minutes
python -I tools/corpus/build.py tools/corpus/.cache data/books  # writes data/books/<book>/<lang>.md
git diff --stat data/books                                      # a rebuild of unchanged sources gives no diff
```

Run from Git Bash. Python 3.10+ without packages.

| File | What it does |
|---|---|
| `download.sh` | Project Gutenberg texts #55, #11, #236; Wikisource pages listed in `wikisource-pages.txt`, rendered HTML (`action=render`). Pages that do not exist (some *Jungle Book* songs in Russian) are skipped. |
| `wikisource-pages.txt` | `host\|page title\|file name`, one chapter page per line. |
| `build.py` | Converts Wikisource HTML to text (drops navigation, page numbers, images, footnote marks), strips Gutenberg headers, splits chapters, joins soft-wrapped lines, writes verse as blockquotes, and adds the metadata header. Per-edition rules are at the end of the file. |

Pitfalls:

- Wikimedia answered 429 to Python's `urllib` even for single requests, and to bursts; `curl` with 2 s between requests
  works.
- Cyrillic text in command-line arguments is mangled on Windows before it reaches `curl`; the script lets Python build
  percent-encoded URLs from the UTF-8 list file.
- `python -I` (isolated mode) ignores `PYTHONIOENCODING`; scripts that print Cyrillic call `sys.stdout.reconfigure(encoding="utf-8")`.

---

**See also:** [Books](../../data/books/README.md) · [Spec 03: corpus](../../docs/spec/03-corpus.md) ·
[ADR-0003](../../docs/adr/0003-corpus-public-domain-editions.md) · [I01 plan](../../docs/plan/iterations/I01-skeleton-corpus.md)
