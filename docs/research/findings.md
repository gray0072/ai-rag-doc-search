# Research findings

> [Docs](../README.md) › Findings

The living summary of what the experiments showed. One row per conclusion, newest first, with the numbers that support
it (test split, 95% CI) and a link to the report. A conclusion that a later experiment overturns is not deleted: it is
struck through with a link to the newer row.

Experiments are defined in the [research plan](../spec/08-research-plan.md).

| Date | Experiment | Conclusion | Numbers | Report |
|---|---|---|---|---|
| — | — | No experiments yet. The first is EXP-01 in [I04](../plan/iterations/I04-retrieval-eval-baselines.md). | — | — |

## Current defaults

What the baseline configuration uses now, and why. Updated when an experiment changes a default.

| Choice | Default | Decided by |
|---|---|---|
| Chunking | `fixed`, 512 tokens, no overlap | Starting point, not measured yet |
| Embedding model | EmbeddingGemma 300M (LM Studio) | FilmSearch I05/I06 on movie texts; to be measured in EXP-04 |
| Retrieval | dense, k = 10 | Starting point |
| Reranker | none | Starting point |
| Answer model | `google/gemma-4-e4b` (LM Studio) | FilmSearch I05; to be measured in EXP-07 |
