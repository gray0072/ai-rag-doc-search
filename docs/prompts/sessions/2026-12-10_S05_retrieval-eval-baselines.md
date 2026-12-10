# Session S05 — 2026-12-10 — Retrieval evaluation runner and baselines

> [Docs](../../README.md) › [Prompt history](../README.md) › S05

- **Iteration:** I04 (Retrieval evaluation runner and baselines)
- **Agent:** Claude Code
- **Outcome:** I04 done: chunk model and `fixed` chunker, dense (exact cosine), BM25 (own Porter), random and oracle
  retrievers, evidence-span metrics with bootstrap CIs, config files with `base`/`--set`, `lab index build`, `search`,
  `eval retrieval|diff|closed-book`, report writer; EXP-01 measured (dense recall@5 0.67 over en/ru/sv, BM25 equal to
  dense on English and 0 on Russian, closed-book 43% / 13%); 100 new tests; OpenRouter key copied from FilmSearch.

---

## Prompt 1

English:

```text
let's do I04 and commit.
you can take the openrouter key from the neighboring project, store it the same way
```

Original (ru):

```text
делаем I04 и коммитим.
ключ к openrouter можешь взять в соседнем проекте, храни так же
```
