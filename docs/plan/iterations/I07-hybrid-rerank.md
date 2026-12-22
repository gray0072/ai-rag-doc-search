# I07 — Hybrid search, book routing, rerankers

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I07

| | |
|---|---|
| **Status** | done |
| **Depends on** | I06 |
| **Experiments** | [EXP-05](../../spec/08-research-plan.md#exp-05--keyword-hybrid-and-book-routing), [EXP-06](../../spec/08-research-plan.md#exp-06--rerankers) |
| **Spec** | [05 §3–7](../../spec/05-retrieval.md) |
| **Requirements** | FR-R1, FR-R2 |

## Goal
Know whether BM25, fusion, book routing and a reranker improve retrieval enough to pay for their latency and cost.

## You will learn
Hybrid search and RRF tuning; cross-encoder rerankers and how to serve them locally; LLM listwise reranking with structured output; latency budgets.

## Tasks
- [x] BM25 with stemming for en (ru, sv for I11); decide library vs own code (ADR if a dependency is added).
- [x] RRF and weighted fusion; candidate depth.
- [x] Book filter: none / oracle / LLM router / top-hit vote.
- [x] `IReranker` with an HTTP cross-encoder implementation (llama.cpp `llama-server --reranking` or a cloud API) and an LLM listwise implementation.
- [x] Run EXP-05 and EXP-06; latency p50/p95 per stage in the reports.
- [x] Choose the retrieval default; update spec 05.

## Out of scope
- Training a reranker.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Open questions
- Which local reranker runs on 8 GB VRAM next to the embedding model? (I02 note) — Answered: both GGUF cross-encoders
  (bge-reranker-v2-m3, Qwen3-Reranker-0.6B, < 1 GB each) run in llama-server next to anything, but neither helps on top
  of Gemini (EXP-06); no local reranker is in the pipeline.

## Result

Done in one session (S08). Hybrid search, book filters and two kinds of rerankers are implemented as configuration of
one retrieval pipeline, and measured on dev and test. **The baseline now reranks the top 20 of dense Gemini retrieval
with an LLM (DeepSeek V4.1 Flash, listwise)**; hybrid search and book routing add nothing and are not adopted
([ADR-0006](../../adr/0006-llm-listwise-reranking.md)). Reports: EXP-05
[BM25 tuning](../../../evals/reports/2026-12-11_EXP-05_bm25-tuning-dev.md),
[hybrid](../../../evals/reports/2026-12-11_EXP-05_hybrid-dev.md),
[book routing](../../../evals/reports/2026-12-11_EXP-05_books-dev.md); EXP-06
[bge-reranker](../../../evals/reports/2026-12-11_EXP-06_bge-reranker-dev.md),
[Qwen3-Reranker-0.6B](../../../evals/reports/2026-12-11_EXP-06_qwen3-reranker-dev.md),
[cloud rerankers and DeepSeek listwise](../../../evals/reports/2026-12-11_EXP-06_cloud-dev.md),
[Claude Haiku listwise](../../../evals/reports/2026-12-11_EXP-06_claude-haiku-dev.md),
[Gemma E4B listwise](../../../evals/reports/2026-12-11_EXP-06_gemma-e4b-dev.md),
[test](../../../evals/reports/2026-12-11_EXP-06_final-test.md); four rows in [findings](../../research/findings.md).

**What was built**
- **Core**: `SearchQuery.Books` (a book filter applied before the top k: dense, BM25 and random skip other books);
  `Fusion` (weighted RRF, weighted min-max fusion; a span counts once) and `HybridRetriever` (stages `embed`, `search`,
  `bm25`, `fusion`); `IBookRouter` with `VoteBookRouter` and `OracleBookRouter`; `IReranker`; `RetrievalPipeline`
  (route → candidates → rerank the top `depth`, the rest keep their order; stages `route`, `rerank`; fallbacks are
  recorded as problems). `QueryOutcome` keeps the routed books and the problems.
- **AI**: `RerankClient` over an HTTP rerank endpoint (llama.cpp and OpenRouter formats; scores cached per (query,
  passage) pair, kind `rerank`; tokens and the provider's cost in the ledger, operation `Rerank`); chat responses and
  query embeddings can skip the cache read (cold timing).
- **Lab**: configuration `retrieval.mode: hybrid` + `retrieval.fusion`, `retrieval.books` (`oracle`, `vote`, `router`),
  `retrieval.rerank` (`cross-encoder`, `llm`), validated and filled with defaults; `LlmBookRouter`
  (`book-router.v1`), `CrossEncoderReranker`, `LlmListwiseReranker` (`rerank-listwise.v1`; JSON Schema, one retry, then
  the usable part of the ranking); `eval retrieval --cold` (query-time calls skip the cache after a warm-up of three
  queries); report sections "Latency per stage", "Book routing" (right / all / wrong per language) and "Fallbacks";
  the Configurations table describes the pipeline; the Cost table shows the operation and output tokens. The loader
  replaces a base object whose `method` or `filter` differs (as it did for a chunking `strategy`).
- **Configs**: `evals/configs/exp-05/` (19) and `exp-06/` (14); `baseline.json` reranks with DeepSeek; the 34
  configurations of EXP-01..05 that inherit the baseline pin `"rerank": { "method": "none" }`.
- **Tests**: 22 new (293 in all): fusion arithmetic, hybrid stages, the book filter before top k, voting, gold books,
  the pipeline's rerank depth, the cross-encoder cache per pair, rerank response parsing, listwise ordering and repair,
  the router's fallback, configuration validation and defaults, an evaluation with every stage and the new report
  sections, and that only the baseline and EXP-06 configurations rerank.

**Choice on dev** (written before the test run): retrieval stays dense Gemini over all books; BM25 tuning, hybrid
fusion and book routing are not adopted (no dev gain). Candidate default: LLM listwise reranking of the top 20 with
`deepseek-flash` (`rerank-listwise.v1`); runner-up `qwen3-reranker-8b-cloud` at depth 20. Test confirms `none` (dense)
against `llm-deepseek-flash-20`, `qwen3-reranker-8b-cloud-20`, `hybrid-weighted-w0.7` and `books-router-deepseek`;
the reranker becomes the default only if it beats `none` on test outside the 95% CI.

**Numbers** (dev: 55 answerable questions × en/ru/sv; test: 80 × en/ru/sv; mean [95% CI]; latency cold, median / p95
of the whole query including the Gemini query embedding)

| Run | dev recall@B2000 | dev MRR | test recall@B2000 | test MRR | Query latency | USD / 1000 queries |
|---|---|---|---|---|---|---:|
| dense (old baseline) | 0.89 [0.82, 0.96] | 0.71 | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 331 / 978 ms | 0.003 |
| hybrid RRF k60 | 0.82 | 0.62 | | | +1 ms | |
| hybrid weighted, dense 0.7 | 0.87 | 0.71 | 0.82 | 0.69 | +1 ms | |
| books: oracle | 0.89 | 0.71 | | | | |
| books: LLM router (DeepSeek) | 0.89 | 0.71 | 0.81 | 0.70 | +0.4 s | 0.014 |
| rerank bge-reranker-v2-m3, top 20 | 0.79 | 0.63 | | | 617 / 1204 ms | local |
| rerank Qwen3-Reranker-0.6B, top 20 | 0.80 | 0.59 | | | 769 / 1359 ms | local |
| rerank Cohere 5 fast, top 20 | 0.86 | 0.75 | | | 666 / 1340 ms | 0.09 |
| rerank Qwen3-Reranker-8B, top 20 | 0.91 | 0.79 | 0.85 | 0.78 | 832 / 1622 ms | 1.2 |
| **LLM listwise DeepSeek, top 20 (new baseline)** | 0.94 [0.89, 0.98] | 0.91 | 0.91 [0.86, 0.95] | 0.86 [0.80, 0.91] | 1090 / 2108 ms | 0.24 |
| LLM listwise DeepSeek, top 50 | 0.95 | 0.92 | | | 1757 / 3595 ms | 0.59 |
| LLM listwise Claude Haiku 5.5, top 20 | 0.94 | 0.89 | | | 2217 / 3725 ms | 0.79 |
| LLM listwise Gemma 4 E4B (local), top 20 | 0.91 | 0.80 | | | 4714 / 28607 ms | local |

DeepSeek listwise − dense on test: recall@5 +0.13 [+0.08, +0.20], recall@B1000 +0.14 [+0.08, +0.20], recall@B2000
+0.09 [+0.04, +0.14], MRR +0.15 [+0.09, +0.22]; en / ru / sv recall@B2000 +0.08 / +0.08 / +0.10.

**Hypotheses** (research plan): EXP-05 "hybrid helps `detail` questions by a few points and does not hurt elsewhere" —
refuted (it hurts on dev; `detail` +0.04 on test, inside the CI); "routing gains little on English but matters for
`cross-book`" — refuted for `cross-book` (even the oracle gains nothing). EXP-06 "a cross-encoder raises MRR and
recall@1000 by 5+ points at 100–300 ms locally" — refuted (both local cross-encoders are worse, 0.3–0.45 s); "LLM
listwise is as good but seconds slower" — it is better, ~0.75 s slower; "depth 50 adds little over 20" — met.

**Deviations and decisions**
- **The reranker that won is an LLM, not a cross-encoder**, and it needs a cloud call per question: an ADR
  (0006) records why, and how to switch it off offline.
- **Cohere Rerank 5 fast and Claude Haiku added** to the candidates (both listed by OpenRouter); Jina reranker not tried.
- **Local LLM listwise** tried with Gemma 4 E4B only (LM Studio); its invalid rankings made a larger local model not
  worth the GPU time in this iteration.
- **`--cold` instead of a separate bench**: latency per stage comes from the evaluation itself, with the cache read
  switched off for query-time calls; the index still comes from the cache.
- **Caveat**: a reranker can rank first a passage that answers the question but is not the quoted evidence; the gains
  and losses here are measured against the evidence only. I08 will show whether they carry over to answers.
- No new packages. Cost of the session's runs: about $1.6 on OpenRouter.

**Follow-ups**
- I08: answers on top of the reranked top 10 (the baseline); measure whether the reranker's gain shows in answer
  quality, and the end-to-end latency (embedding + rerank + answer).
- I11: hybrid with translated queries (BM25 for ru/sv) and the router are implemented and can be re-measured there.
- Prompt `rerank-listwise.v2` candidates: score instead of order, or a shorter passage header; only if I08 shows the
  reranker as the bottleneck.

Session: S08.

---

**Previous:** [I06](I06-embedding-study.md) · **Next:** [I08](I08-grounded-answers.md) ·
**See also:** [Journal: M2](../../journal/m2-retrieval-research.md) · [Spec 05: retrieval](../../spec/05-retrieval.md) · [ADR-0006](../../adr/0006-llm-listwise-reranking.md) · [Guide: rerankers](../../guide/06-rerankers.md) · [Roadmap](../roadmap.md)
