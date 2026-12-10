# Research findings

> [Docs](../README.md) › Findings

The living summary of what the experiments showed. One row per conclusion, newest first, with the numbers that support
it (test split, 95% CI) and a link to the report. A conclusion that a later experiment overturns is not deleted: it is
struck through with a link to the newer row.

Experiments are defined in the [research plan](../spec/08-research-plan.md).

| Date | Experiment | Conclusion | Numbers | Report |
|---|---|---|---|---|
| 2026-12-10 | EXP-03 | **New default chunking: `paragraph-pack`, 256 tokens, one paragraph of overlap** (chosen on dev, confirmed on test). Against `fixed-512` it finds much more evidence within a token budget at no loss in recall@k, with half the tokens; the gain is largest for Russian and Swedish questions. Sizes 128–256 are best at a budget, 1024 worst; `paragraph-pack-128` is equal at the budgets (B2000 +0.04, inside the CI) but worse at the top ranks. | test, − `fixed-512`: recall@B1000 +0.22 [+0.13, +0.31], recall@B2000 +0.12 [+0.05, +0.20] (ru +0.13, sv +0.16, en +0.07 [−0.01, +0.16]), recall@10 −0.03 [−0.10, +0.04]; tokens@10 2,053 vs 4,757 | [test](../../evals/reports/2026-12-10_EXP-03_sizes-test.md), dev: [paragraph-pack](../../evals/reports/2026-12-10_EXP-03_paragraph-pack-dev.md), [parent-child](../../evals/reports/2026-12-10_EXP-03_parent-child-dev.md), [fixed](../../evals/reports/2026-12-10_EXP-03_fixed-dev.md) |
| 2026-12-10 | EXP-03 | Overlap matters little: one paragraph at 256 tokens adds a few points (inside the CI on test), two paragraphs are worse than one; 20% overlap helps `fixed-256` a little and does nothing for `fixed-512`. Hypothesis "helps `fixed`, useless for paragraph chunks": roughly met. | test: `paragraph-pack-256` o1 − o0 recall@B2000 +0.03 [−0.01, +0.07]; `fixed-256` o20% 0.70 vs o0 0.64; dev: `fixed-512` o10%/o20% ±0.01 | [test](../../evals/reports/2026-12-10_EXP-03_sizes-test.md), [dev](../../evals/reports/2026-12-10_EXP-03_fixed-dev.md) |
| 2026-12-10 | EXP-02 | At a fixed budget, small structure-aware chunks beat `fixed-512`; respecting paragraphs adds a few points over cutting anywhere at the same size (hypothesis met at B1000). `paragraph` (64–512) is best at the budgets, not worst on *Alice* (refuted). `parent-child-128-1024` is best at recall@k but not at a budget (refuted). | test, − `fixed-512` recall@B2000: `paragraph-64-512` +0.14 [+0.06, +0.22], `paragraph-pack-256` +0.10 [+0.04, +0.16], `parent-child-128-512` +0.09; at 256 tokens `paragraph-pack` − `fixed` B1000 +0.08 [+0.00, +0.16]; `parent-child-128-1024` recall@10 0.88 with 8.9k tokens@10 | [test](../../evals/reports/2026-12-10_EXP-02_strategies-test.md), [dev](../../evals/reports/2026-12-10_EXP-02_strategies-dev.md) |
| 2026-12-10 | EXP-02 | Negative results: `sentence-window` is the worst strategy (one sentence is a poor embedding unit: the evidence sentence lacks the names the question uses), and `semantic` splitting does not justify one embedding per sentence (hypothesis met). | test: `sentence-window-2` recall@10 0.52, MRR 0.39 (baseline 0.76, 0.53); `semantic-p95` recall@B2000 0.66, equal to `sentence-pack-512` 0.67 | [test](../../evals/reports/2026-12-10_EXP-02_strategies-test.md) |
| 2026-12-10 | EXP-01 | Closed-book answers are mostly wrong or refused: the golden questions ask details the models do not remember, so a correct RAG answer mostly proves retrieval. Hypothesis (≥ 60%) refuted. | 30 English test questions, graded by the agent: deepseek-flash 43% [27%, 61%] correct, 37% refusals; gemma-e4b 13% [5%, 30%], 30% refusals | [deepseek-flash](../../evals/reports/2026-12-10_EXP-01_closed-book-deepseek-flash.md), [gemma-e4b](../../evals/reports/2026-12-10_EXP-01_closed-book-gemma-e4b.md) |
| 2026-12-10 | EXP-01 | Dense EmbeddingGemma retrieval works across languages, but Swedish is its weak language. | test, recall@10: en 0.82 [0.74, 0.89], ru 0.79 [0.70, 0.87], sv 0.67 [0.56, 0.77]; recall@B2000 en 0.71, ru 0.64, sv 0.42 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md) |
| 2026-12-10 | EXP-01 | On English questions BM25 is as good as dense (also on paraphrase questions, against the hypothesis); on Russian it finds nothing and on Swedish only shared names. Hybrid needs English queries. | test, en, bm25 − dense: recall@10 −0.02 [−0.10, +0.05], recall@5 −0.01 [−0.10, +0.07]; bm25 recall@10 ru 0.00, sv 0.16 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md) |
| 2026-12-10 | EXP-01 | Baseline fixed-512 + EmbeddingGemma + dense: recall@5 0.73 on English (hypothesis 0.6–0.7: met), 0.67 over en/ru/sv. A 2000-token budget (3 chunks) loses a quarter of the evidence; chunk boundaries and multi-span questions are the main failures. Harness check: oracle 1.00, random 0.01–0.03. | test (80 answerable questions × 3 languages): recall@5 0.67 [0.59, 0.75], recall@10 0.76 [0.68, 0.83], full@10 0.71, recall@B2000 0.59, MRR 0.53, 4,757 tokens@10 | [report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md), [dev](../../evals/reports/2026-12-10_EXP-01_baselines-dev.md) |

## Current defaults

What the baseline configuration uses now, and why. Updated when an experiment changes a default.

| Choice | Default | Decided by |
|---|---|---|
| Chunking | `paragraph-pack`, 256 tokens, one paragraph of overlap | EXP-02/03 (test: recall@B2000 0.71 vs 0.59 for `fixed-512`, recall@10 0.73 vs 0.76, half the tokens) |
| Embedding model | EmbeddingGemma 300M (LM Studio) | FilmSearch I05/I06 on movie texts; to be measured in EXP-04 |
| Retrieval | dense, k = 10 | Starting point; BM25 equal on English, useless on ru/sv (EXP-01) |
| Reranker | none | Starting point |
| Answer model | `google/gemma-4-e4b` (LM Studio) | FilmSearch I05; to be measured in EXP-07 |
