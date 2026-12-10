# Research findings

> [Docs](../README.md) › Findings

The living summary of what the experiments showed. One row per conclusion, newest first, with the numbers that support
it (test split, 95% CI) and a link to the report. A conclusion that a later experiment overturns is not deleted: it is
struck through with a link to the newer row.

Experiments are defined in the [research plan](../spec/08-research-plan.md).

| Date | Experiment | Conclusion | Numbers | Report |
|---|---|---|---|---|
| 2026-12-10 | EXP-01 | Closed-book answers are mostly wrong or refused: the golden questions ask details the models do not remember, so a correct RAG answer mostly proves retrieval. Hypothesis (≥ 60%) refuted. | 30 English test questions, graded by the agent: deepseek-flash 43% [27%, 61%] correct, 37% refusals; gemma-e4b 13% [5%, 30%], 30% refusals | [deepseek-flash](../../evals/reports/2026-12-10_EXP-01_closed-book-deepseek-flash.md), [gemma-e4b](../../evals/reports/2026-12-10_EXP-01_closed-book-gemma-e4b.md) |
| 2026-12-10 | EXP-01 | Dense EmbeddingGemma retrieval works across languages, but Swedish is its weak language. | test, recall@10: en 0.82 [0.74, 0.89], ru 0.79 [0.70, 0.87], sv 0.67 [0.56, 0.77]; recall@B2000 en 0.71, ru 0.64, sv 0.42 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md) |
| 2026-12-10 | EXP-01 | On English questions BM25 is as good as dense (also on paraphrase questions, against the hypothesis); on Russian it finds nothing and on Swedish only shared names. Hybrid needs English queries. | test, en, bm25 − dense: recall@10 −0.02 [−0.10, +0.05], recall@5 −0.01 [−0.10, +0.07]; bm25 recall@10 ru 0.00, sv 0.16 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md) |
| 2026-12-10 | EXP-01 | Baseline fixed-512 + EmbeddingGemma + dense: recall@5 0.73 on English (hypothesis 0.6–0.7: met), 0.67 over en/ru/sv. A 2000-token budget (3 chunks) loses a quarter of the evidence; chunk boundaries and multi-span questions are the main failures. Harness check: oracle 1.00, random 0.01–0.03. | test (80 answerable questions × 3 languages): recall@5 0.67 [0.59, 0.75], recall@10 0.76 [0.68, 0.83], full@10 0.71, recall@B2000 0.59, MRR 0.53, 4,757 tokens@10 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md), [dev](../../evals/reports/2026-12-10_EXP-01_baselines-dev.md) |

## Current defaults

What the baseline configuration uses now, and why. Updated when an experiment changes a default.

| Choice | Default | Decided by |
|---|---|---|
| Chunking | `fixed`, 512 tokens, no overlap | Starting point; measured in EXP-01 (recall@10 0.76 over en/ru/sv), compared in EXP-02 |
| Embedding model | EmbeddingGemma 300M (LM Studio) | FilmSearch I05/I06 on movie texts; to be measured in EXP-04 |
| Retrieval | dense, k = 10 | Starting point; BM25 equal on English, useless on ru/sv (EXP-01) |
| Reranker | none | Starting point |
| Answer model | `google/gemma-4-e4b` (LM Studio) | FilmSearch I05; to be measured in EXP-07 |
