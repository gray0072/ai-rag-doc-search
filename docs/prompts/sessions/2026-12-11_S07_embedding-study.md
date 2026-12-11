# Session S07 — 2026-12-11 — Embedding model study

> [Docs](../../README.md) › [Prompt history](../README.md) › S07

- **Iteration:** I06 (Embedding model study)
- **Agent:** Claude Code
- **Outcome:** I06 done: `index.dimensions` (Matryoshka) and `index.prefixes`, cold `lab index bench`; EXP-04 over
  11 models on dev and test; baseline embedding now `gemini-embedding` via OpenRouter (test recall@B2000 0.82 vs 0.71,
  ADR-0005); local Qwen3-8B without its instruction equal on test; Qwen3 works better without the instruction;
  truncation to 256 costs 4–9 points, mostly ru/sv; 7 new tests; committed.

---

## Prompt 1

English:

```text
let's do I06 and commit
```

Original (ru):

```text
делаем I06 и коммитим
```
