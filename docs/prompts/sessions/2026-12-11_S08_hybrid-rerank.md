# Session S08 — 2026-12-11 — Hybrid search, book routing, rerankers

> [Docs](../../README.md) › [Prompt history](../README.md) › S08

- **Iteration:** I07 (Hybrid search, book routing, rerankers)
- **Agent:** Claude Code
- **Outcome:** I07 done: hybrid mode (RRF / weighted fusion), book filters (oracle / vote / LLM router), rerankers
  (HTTP cross-encoder with a per-pair cache, LLM listwise), `eval retrieval --cold`, latency per stage, routing and
  fallback sections in reports; EXP-05: hybrid and routing add nothing on top of Gemini, BM25 parameters do not matter;
  EXP-06: local cross-encoders hurt, LLM listwise with DeepSeek wins (test recall@B2000 0.91 vs 0.82, MRR 0.86 vs 0.71)
  and becomes the baseline (ADR-0006); 22 new tests; committed.

---

## Prompt 1

English:

```text
let's do I07 and commit
```

Original (ru):

```text
делаем I07 и коммитим
```
