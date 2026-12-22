# ADR-0006 — LLM listwise reranking in the research baseline; no hybrid search, no book routing

> [Docs](../README.md) › [ADRs](README.md) › ADR-0006

- **Status:** Accepted
- **Date:** 2026-12-11
- **Iteration:** I07

## Context
EXP-05 and EXP-06 measured what can follow dense retrieval with Gemini embeddings over `paragraph-pack` 256 chunks:
BM25 and hybrid fusion, a book filter, and rerankers of three kinds (local cross-encoders in llama.cpp, cloud
cross-encoders through OpenRouter's `/rerank`, LLM listwise reranking with a chat model). The baseline decides what
every later experiment (answers in I08, enrichment, query transformations) is measured on.

Results (dev, then test; mean [95% CI]):
- **Hybrid** (RRF or weighted, any `k`, weight or depth) is worse than dense on dev (−0.02 to −0.08 recall@B2000) and
  equal at best on test (`hybrid-weighted-w0.7`: 0.00 [−0.02, +0.01]). Gemini already finds the rare names BM25 is good
  at (dev `detail` recall@10 1.00), and BM25 is noise for Russian and Swedish questions.
- **Book routing**: even the oracle filter gains nothing with Gemini (dev: identical metrics); the LLM router
  (DeepSeek V4.1 Flash) is right on 96–97% of queries but misroutes 2% on test, which costs evidence.
- **Rerankers**, top 20 on dev: bge-reranker-v2-m3 and Qwen3-Reranker-0.6B are clearly worse than no reranker
  (recall@B2000 0.79 / 0.80 vs 0.89), Cohere Rerank 5 fast equal, Qwen3-Reranker-8B slightly better at the top ranks,
  **LLM listwise with DeepSeek V4.1 Flash better on every metric** (recall@B2000 0.94, MRR 0.91 vs 0.71). Claude Haiku
  5.5 is as good but slower and three times dearer; local Gemma 4 E4B gains MRR +0.09 but returns incomplete rankings
  for 44% of queries and takes 4.7 s (p95 28 s). Test confirms DeepSeek: recall@B2000 +0.09 [+0.04, +0.14], MRR +0.15
  [+0.09, +0.22], recall@5 +0.13 [+0.08, +0.20], about equally in every language (recall@B2000 en +0.08, ru +0.08,
  sv +0.10).

## Options
1. **Dense only.** Fast (one embedding call, ~0.3 s cold), no chat model. But 0.15 MRR below the reranked pipeline:
   with a token budget of 1000 the answer model would miss 12–14% more evidence.
2. **Dense + Qwen3-Reranker-8B (OpenRouter `/rerank`).** A real cross-encoder, 0.4 s per query; but only recall@5,
   recall@B1000 and MRR improve (+0.07 / +0.08 / +0.08 on test), at $1.2 per 1000 queries, five times DeepSeek.
3. **Dense + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash.** Best on dev and test; ~0.75 s per
   query (p95 1.7 s) and $0.24 per 1000 queries; one chat call per question that can return invalid output (handled:
   one retry, then the usable part of the ranking, counted in the report).
4. **A local reranker** (cross-encoder or a small local LLM): free and offline, but every local option measured is
   worse than no reranker or unreliable.

## Decision
Option 3. `evals/configs/baseline.json` reranks the top 20 of dense Gemini retrieval with
`{ "method": "llm", "profile": "deepseek-flash", "depth": 20, "prompt": "rerank-listwise.v1" }`, over all books, no
BM25. Depth 20, not 50: equal quality (dev recall@B2000 0.94 vs 0.95, MRR 0.91 vs 0.92) at 40% of the tokens and
latency. The listwise answers are cached as chat responses (temperature 0), so a repeated evaluation is free.

## Consequences
- The baseline needs the OpenRouter key and the network for every question that is not cached, for the embedding and
  now also for the reranker; offline, a configuration sets `"rerank": { "method": "none" }`.
- Configurations of EXP-01..05 pin `"rerank": { "method": "none" }`, so their reports stay reproducible. The loader
  replaces an object whose `method`, `filter` or `strategy` differs from its base instead of merging it.
- Latency per question grows from ~0.3 s to ~1.1 s (cold); a service (M5) would stream or cache. The cost is logged in
  every report.
- The gain of the reranker partly fixes what the golden evidence measures: a reranker may rank a passage first that
  answers the question but is not the quoted evidence (seen with bge on `jungle-book-003`); the answer evaluation of I08
  will show whether the gain carries over to answers.
- Hybrid search and book routing are implemented and stay available as configuration (`retrieval.mode: hybrid`,
  `retrieval.books`) for EXP-11 (translated queries make BM25 useful for ru/sv) and EXP-13.
- Reversal: set `rerank` to `none` or to `{ "method": "cross-encoder", "profile": "qwen3-reranker-8b-cloud" }`; all
  scores and answers of the measured rerankers are cached.

---

**Previous:** [ADR-0005](0005-research-baseline-cloud-embedding.md) · **Next:** [ADR-0007](0007-recommended-pipeline.md) ·
**See also:** [Spec 05: retrieval](../spec/05-retrieval.md) · [Guide: rerankers](../guide/06-rerankers.md) · [I07 plan](../plan/iterations/I07-hybrid-rerank.md) · [All ADRs](README.md)
