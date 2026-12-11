# EXP-06 — final-test

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `7488af1+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.0 s | 4.87 / 6.29 ms |
| `llm-deepseek-flash-20` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 717 / 1459 ms |
| `qwen3-reranker-8b-cloud-20` | dense; rerank cross-encoder qwen3-reranker-8b-cloud @20 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 382 / 866 ms |
| `hybrid-weighted-w0.7` | hybrid weighted w0.7 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 1.51 / 2.08 ms |
| `books-router-deepseek` | dense; books router deepseek-flash book-router.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 433 / 874 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | 0.76 [0.68, 0.85] | 0.85 [0.78, 0.91] | 0.81 [0.72, 0.89] | 0.75 [0.66, 0.84] | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 2,098 |
| `llm-deepseek-flash-20` | **0.90 [0.84, 0.95]** | **0.91 [0.86, 0.95]** | **0.85 [0.78, 0.93]** | **0.88 [0.82, 0.93]** | **0.91 [0.86, 0.95]** | **0.86 [0.80, 0.91]** | 2,114 |
| `qwen3-reranker-8b-cloud-20` | 0.83 [0.76, 0.90] | 0.86 [0.79, 0.92] | 0.81 [0.73, 0.89] | 0.83 [0.75, 0.90] | 0.85 [0.78, 0.92] | 0.78 [0.72, 0.85] | 2,120 |
| `hybrid-weighted-w0.7` | 0.77 [0.69, 0.85] | 0.85 [0.78, 0.91] | 0.81 [0.73, 0.89] | 0.75 [0.67, 0.83] | 0.82 [0.75, 0.89] | 0.69 [0.62, 0.77] | 2,109 |
| `books-router-deepseek` | 0.75 [0.67, 0.84] | 0.84 [0.77, 0.90] | 0.80 [0.71, 0.88] | 0.74 [0.65, 0.83] | 0.81 [0.74, 0.88] | 0.70 [0.62, 0.78] | 2,102 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.53 | 0.71 | 0.76 | 0.85 | 0.91 | 0.48 | 0.66 | 0.71 | 0.81 | 0.87 | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.92 | 0.71 | 214 | 642 | 1,062 | 2,098 | 4,159 | 0.008 |
| `llm-deepseek-flash-20` | 0.73 | 0.86 | 0.90 | 0.91 | 0.91 | 0.68 | 0.81 | 0.83 | 0.85 | 0.87 | 0.82 | 0.88 | 0.90 | 0.91 | 0.91 | 0.92 | 0.86 | 217 | 642 | 1,063 | 2,114 | 4,159 | 0.009 |
| `qwen3-reranker-8b-cloud-20` | 0.65 | 0.78 | 0.83 | 0.86 | 0.91 | 0.59 | 0.73 | 0.78 | 0.81 | 0.87 | 0.73 | 0.83 | 0.85 | 0.85 | 0.89 | 0.91 | 0.78 | 221 | 649 | 1,068 | 2,120 | 4,159 | 0.008 |
| `hybrid-weighted-w0.7` | 0.51 | 0.71 | 0.77 | 0.85 | 0.90 | 0.46 | 0.65 | 0.72 | 0.81 | 0.85 | 0.64 | 0.75 | 0.78 | 0.82 | 0.89 | 0.90 | 0.69 | 215 | 640 | 1,063 | 2,109 | 4,172 | 0.008 |
| `books-router-deepseek` | 0.53 | 0.70 | 0.75 | 0.84 | 0.91 | 0.47 | 0.65 | 0.70 | 0.80 | 0.86 | 0.64 | 0.74 | 0.77 | 0.81 | 0.88 | 0.91 | 0.70 | 211 | 639 | 1,059 | 2,102 | 4,176 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | **0.92** | ≈ 10 |
| `llm-deepseek-flash-20` | **0.82** | **0.88** | **0.90** | **0.91** | **0.91** | **0.92** | ≈ 10 |
| `qwen3-reranker-8b-cloud-20` | 0.73 | 0.83 | 0.85 | 0.85 | 0.89 | 0.91 | ≈ 10 |
| `hybrid-weighted-w0.7` | 0.64 | 0.75 | 0.78 | 0.82 | 0.89 | 0.90 | ≈ 10 |
| `books-router-deepseek` | 0.64 | 0.74 | 0.77 | 0.81 | 0.88 | 0.91 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `llm-deepseek-flash-20` | +0.13 [+0.08, +0.20] better | +0.05 [+0.03, +0.09] better | +0.05 [+0.01, +0.08] better | +0.14 [+0.08, +0.20] better | +0.09 [+0.04, +0.14] better | +0.15 [+0.09, +0.22] better |
| `qwen3-reranker-8b-cloud-20` | +0.07 [+0.02, +0.13] better | 0.00 [-0.03, +0.04] no difference | 0.00 [-0.03, +0.04] no difference | +0.08 [+0.03, +0.14] better | +0.03 [0.00, +0.06] better | +0.08 [+0.03, +0.14] better |
| `hybrid-weighted-w0.7` | +0.01 [0.00, +0.02] no difference | 0.00 [-0.01, +0.01] no difference | 0.00 [-0.01, +0.01] no difference | 0.00 [-0.01, +0.02] no difference | 0.00 [-0.02, +0.01] no difference | -0.02 [-0.03, 0.00] no difference |
| `books-router-deepseek` | -0.01 [-0.04, +0.01] no difference | -0.01 [-0.04, +0.01] no difference | -0.01 [-0.04, +0.01] no difference | -0.01 [-0.03, +0.01] no difference | -0.01 [-0.03, +0.01] no difference | -0.01 [-0.02, 0.00] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.86 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `none` | ru | 0.72 [0.63, 0.82] | 0.83 [0.75, 0.91] | 0.78 [0.68, 0.88] | 0.72 [0.62, 0.82] | 0.81 [0.73, 0.89] | 0.69 [0.61, 0.78] |
| `none` | sv | 0.77 [0.68, 0.86] | 0.83 [0.75, 0.90] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.79 [0.71, 0.87] | 0.71 [0.63, 0.79] |
| `llm-deepseek-flash-20` | en | 0.93 [0.88, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.95] |
| `llm-deepseek-flash-20` | ru | 0.89 [0.82, 0.94] | 0.89 [0.83, 0.95] | 0.84 [0.74, 0.93] | 0.87 [0.80, 0.93] | 0.89 [0.83, 0.95] | 0.85 [0.77, 0.91] |
| `llm-deepseek-flash-20` | sv | 0.87 [0.81, 0.94] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.93] | 0.86 [0.78, 0.93] | 0.89 [0.82, 0.95] | 0.83 [0.75, 0.89] |
| `qwen3-reranker-8b-cloud-20` | en | 0.87 [0.80, 0.93] | 0.90 [0.84, 0.95] | 0.85 [0.76, 0.93] | 0.87 [0.80, 0.93] | 0.89 [0.82, 0.94] | 0.82 [0.75, 0.89] |
| `qwen3-reranker-8b-cloud-20` | ru | 0.82 [0.73, 0.89] | 0.84 [0.76, 0.91] | 0.80 [0.70, 0.89] | 0.81 [0.73, 0.89] | 0.83 [0.75, 0.91] | 0.78 [0.70, 0.85] |
| `qwen3-reranker-8b-cloud-20` | sv | 0.81 [0.73, 0.89] | 0.83 [0.75, 0.90] | 0.79 [0.69, 0.88] | 0.80 [0.71, 0.88] | 0.83 [0.75, 0.90] | 0.75 [0.67, 0.83] |
| `hybrid-weighted-w0.7` | en | 0.83 [0.75, 0.90] | 0.90 [0.83, 0.95] | 0.86 [0.78, 0.94] | 0.79 [0.70, 0.87] | 0.85 [0.78, 0.92] | 0.69 [0.61, 0.78] |
| `hybrid-weighted-w0.7` | ru | 0.72 [0.63, 0.82] | 0.83 [0.75, 0.91] | 0.78 [0.68, 0.88] | 0.72 [0.62, 0.82] | 0.81 [0.73, 0.89] | 0.69 [0.61, 0.78] |
| `hybrid-weighted-w0.7` | sv | 0.77 [0.68, 0.86] | 0.82 [0.74, 0.90] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.79 [0.70, 0.87] | 0.69 [0.61, 0.77] |
| `books-router-deepseek` | en | 0.79 [0.69, 0.87] | 0.88 [0.80, 0.95] | 0.85 [0.75, 0.93] | 0.77 [0.67, 0.86] | 0.85 [0.77, 0.92] | 0.71 [0.63, 0.80] |
| `books-router-deepseek` | ru | 0.72 [0.62, 0.81] | 0.83 [0.75, 0.90] | 0.78 [0.68, 0.86] | 0.72 [0.61, 0.81] | 0.83 [0.75, 0.90] | 0.68 [0.59, 0.76] |
| `books-router-deepseek` | sv | 0.74 [0.65, 0.84] | 0.80 [0.73, 0.89] | 0.76 [0.66, 0.86] | 0.73 [0.63, 0.82] | 0.77 [0.68, 0.85] | 0.70 [0.62, 0.79] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.69 [0.50, 0.88] | 0.76 [0.57, 0.93] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.89 [0.78, 0.98] | 0.92 [0.79, 1.00] | 0.67 [0.45, 0.86] | 0.76 [0.57, 0.94] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.90 [0.80, 0.97] | 0.90 [0.74, 1.00] | 0.68 [0.48, 0.88] | 0.76 [0.57, 0.93] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `books-router-deepseek` | 0.91 [0.82, 0.98] | 0.85 [0.67, 1.00] | 0.69 [0.50, 0.88] | 0.76 [0.57, 0.93] | 0.81 [0.67, 0.96] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.51 [0.26, 0.77] | 0.70 [0.41, 0.93] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.89 [0.78, 0.98] | 0.92 [0.79, 1.00] | 0.54 [0.31, 0.77] | 0.56 [0.22, 0.89] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.90 [0.80, 0.97] | 0.90 [0.74, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `books-router-deepseek` | 0.91 [0.82, 0.98] | 0.85 [0.67, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.81 [0.67, 0.96] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.94 [0.84, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.51, 0.90] | 0.72 [0.50, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `books-router-deepseek` | 0.97 [0.91, 1.00] | 0.85 [0.62, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.70 [0.52, 0.87] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.84 [0.69, 0.97] | 0.92 [0.77, 1.00] | 0.62 [0.36, 0.85] | 0.78 [0.61, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `books-router-deepseek` | 0.88 [0.75, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.78 [0.56, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.87] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.77 [0.62, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.61, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.69 [0.49, 0.87] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `books-router-deepseek` | 0.88 [0.75, 0.97] | 0.77 [0.54, 1.00] | 0.72 [0.54, 0.87] | 0.78 [0.56, 0.94] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.83 [0.70, 0.94] | 0.82 [0.62, 1.00] | 0.56 [0.34, 0.78] | 0.69 [0.46, 0.89] | 0.67 [0.41, 0.93] | 0.75 [0.25, 1.00] |
| `llm-deepseek-flash-20` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.63 [0.44, 0.81] | 0.83 [0.67, 0.96] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.88 [0.77, 0.97] | 0.92 [0.79, 1.00] | 0.55 [0.32, 0.77] | 0.74 [0.57, 0.89] | 0.96 [0.89, 1.00] | 0.92 [0.75, 1.00] |
| `hybrid-weighted-w0.7` | 0.83 [0.71, 0.94] | 0.82 [0.62, 1.00] | 0.57 [0.35, 0.79] | 0.67 [0.44, 0.89] | 0.70 [0.44, 0.93] | 0.75 [0.25, 1.00] |
| `books-router-deepseek` | 0.84 [0.72, 0.95] | 0.77 [0.56, 0.95] | 0.56 [0.34, 0.78] | 0.69 [0.46, 0.89] | 0.63 [0.37, 0.89] | 0.75 [0.25, 1.00] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.85 [0.74, 0.95] | 0.90 [0.72, 1.00] | 0.67 [0.46, 0.86] | 0.74 [0.56, 0.91] | 0.81 [0.63, 0.96] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.89 [0.78, 0.98] | 0.92 [0.79, 1.00] | 0.64 [0.42, 0.85] | 0.76 [0.57, 0.94] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.85 [0.74, 0.95] | 0.90 [0.74, 1.00] | 0.66 [0.44, 0.86] | 0.72 [0.54, 0.89] | 0.85 [0.70, 0.96] | 0.92 [0.75, 1.00] |
| `books-router-deepseek` | 0.88 [0.77, 0.96] | 0.85 [0.67, 1.00] | 0.67 [0.46, 0.86] | 0.74 [0.56, 0.91] | 0.74 [0.56, 0.89] | 1.00 [1.00, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.86 [0.75, 0.95] | 0.94 [0.87, 0.99] | 0.75 [0.61, 0.88] |
| `llm-deepseek-flash-20` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `qwen3-reranker-8b-cloud-20` | 0.85 [0.74, 0.94] | 0.94 [0.86, 1.00] | 0.79 [0.62, 0.92] |
| `hybrid-weighted-w0.7` | 0.86 [0.74, 0.95] | 0.94 [0.87, 0.99] | 0.75 [0.61, 0.88] |
| `books-router-deepseek` | 0.82 [0.70, 0.92] | 0.95 [0.90, 0.99] | 0.75 [0.61, 0.88] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.73 [0.58, 0.86] | 0.86 [0.76, 0.95] | 0.65 [0.49, 0.82] |
| `llm-deepseek-flash-20` | 0.87 [0.78, 0.95] | 0.92 [0.84, 0.99] | 0.86 [0.74, 0.97] |
| `qwen3-reranker-8b-cloud-20` | 0.81 [0.69, 0.91] | 0.92 [0.84, 0.99] | 0.75 [0.59, 0.89] |
| `hybrid-weighted-w0.7` | 0.73 [0.58, 0.87] | 0.87 [0.76, 0.96] | 0.66 [0.52, 0.81] |
| `books-router-deepseek` | 0.70 [0.55, 0.83] | 0.88 [0.78, 0.96] | 0.65 [0.49, 0.82] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.83 [0.71, 0.93] | 0.90 [0.82, 0.97] | 0.73 [0.59, 0.86] |
| `llm-deepseek-flash-20` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `qwen3-reranker-8b-cloud-20` | 0.84 [0.74, 0.94] | 0.93 [0.86, 1.00] | 0.78 [0.61, 0.91] |
| `hybrid-weighted-w0.7` | 0.81 [0.70, 0.92] | 0.91 [0.83, 0.97] | 0.73 [0.59, 0.86] |
| `books-router-deepseek` | 0.79 [0.66, 0.89] | 0.92 [0.85, 0.97] | 0.74 [0.61, 0.88] |

## Book routing

Answerable queries. Right: searched exactly the book(s) of the evidence; all: searched all books (fallback); wrong: an evidence book was excluded, so its evidence cannot be found.

| Run | Language | Queries | Right | All books | Wrong |
|---|---|---:|---:|---:|---:|
| `books-router-deepseek` | all | 240 | 97 % | 2 % | 2 % |
| `books-router-deepseek` | en | 80 | 97 % | 1 % | 1 % |
| `books-router-deepseek` | ru | 80 | 97 % | 1 % | 1 % |
| `books-router-deepseek` | sv | 80 | 95 % | 3 % | 3 % |

Wrong routes (first 20):

- `books-router-deepseek` oz-030/en (paraphrase) → jungle-book, evidence in oz: Which beasts, half bear and half tiger, chased the travellers across the gulf?
- `books-router-deepseek` oz-030/sv (paraphrase) → jungle-book, evidence in oz: Vilka djur, hälften björn och hälften tiger, jagade resenärerna över avgrunden?
- `books-router-deepseek` oz-046/sv (detail) → jungle-book, evidence in oz: Hur många gånger kan ägaren av den gyllene mössan kalla på de bevingade aporna?
- `books-router-deepseek` oz-051/ru (detail) → jungle-book, evidence in oz: Во что был одет Келала, когда Обезьяны сбросили его в реку?

## Latency per stage

Milliseconds per query, median / p95 over 267 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | route | embed | search | bm25 | fusion | rerank | total |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | — | 0.53 / 0.94 | 4.36 / 5.62 | — | — | — | 4.87 / 6.29 |
| `llm-deepseek-flash-20` | — | 0.46 / 0.95 | 0.65 / 1.11 | — | — | 715 / 1458 | 717 / 1459 |
| `qwen3-reranker-8b-cloud-20` | — | 0.52 / 0.75 | 0.72 / 1.15 | — | — | 380 / 865 | 382 / 866 |
| `hybrid-weighted-w0.7` | — | 0.52 / 0.79 | 0.74 / 1.03 | 0.10 / 0.18 | 0.10 / 0.22 | — | 1.51 / 2.08 |
| `books-router-deepseek` | 432 / 872 | 0.46 / 0.79 | 0.92 / 1.39 | — | — | — | 433 / 874 |

## Failures

### Worst questions of `none`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00; first hit: en 11, ru 22, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00; first hit: en 17, ru 15, sv 17  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.11; first hit: en 15, ru 28, sv 7  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c07#009` “So once more the little company set off upon the journey, the Lion walking with stately strides at Dorothy’s side. Toto did not approve of this new comrade at f…”
- `oz/en/c19#007` ““I have,” said the Scarecrow.  “I shall go with Dorothy,” declared the Lion, “for I am tired of your city and long for the woods and the country again. I am rea…”
- `oz/en/c07#008` ““Or send me back to Kansas,” said Dorothy.  “Then, if you don’t mind, I’ll go with you,” said the Lion, “for my life is simply unbearable without a bit of coura…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.17; first hit: en 25, ru 7, sv 12  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.22; first hit: en 12, ru 10, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22; first hit: en 9, ru 12, sv 5  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.33; first hit: en 6, ru 1, sv 1  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#037` ““It was most firmly driven into him,” said Bagheera. “But I am proud of him, and now we must go to the Cold Lairs.”  They all knew where that place was, but few…”
- `jungle-book/en/c03#040` “In the Cold Lairs the Monkey-People were not thinking of Mowgli’s friends at all. They had brought the boy to the Lost City, and were very much pleased with the…”
- `jungle-book/en/c03#043` “Mowgli, who had been trained under the Law of the Jungle, did not like or understand this kind of life. The monkeys dragged him into the Cold Lairs late in the …”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.33; first hit: en 10, ru 11, sv 20  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**jungle-book-013** (fact) Where did the great review take place, and whom was the Viceroy receiving there?  
recall@10 0.33; first hit: en 5, ru 23, sv 22  
Evidence: “at a place called Rawal Pindi, to be reviewed by the Viceroy of India” · “He was receiving a visit from the Amir of Afghanistan”  
Top 3 (en):

- `jungle-book/en/c13#044` “The big parade of all the thirty thousand men was held that afternoon, and Vixen and I had a good place close to the Viceroy and the Amir of Afghanistan, with h…”
- `jungle-book/en/c13#046` “The rain began to fall again, and for a while it was too misty to see what the troops were doing. They had made a big half circle across the plain, and were spr…”
- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33; first hit: en 4, ru 24, sv 39  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

### Largest losses of `llm-deepseek-flash-20` against `none`

**alice-028** (aggregation) What did Alice eat or drink in Wonderland that changed her size?  
recall@10 0.92, baseline 1.00 (−0.08); first hit: en 1, ru 1, sv 2  
Evidence: “a very small cake, on which the words “EAT ME” were beautifully marked in currants” · “her eye fell upon a little bottle that stood near the looking-glass” · “the pebbles were all turning into little cakes” · “One side will make you grow taller”  
Top 3 (en):

- `alice/en/c01#019` “Soon her eye fell on a little glass box that was lying under the table: she opened it, and found in it a very small cake, on which the words “EAT ME” were beaut…”
- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”

### Largest losses of `qwen3-reranker-8b-cloud-20` against `none`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 17, sv 16  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#008` “After a great deal of hard work, for the Lion was heavy, they managed to get him up on the truck. Then the Queen hurriedly gave her people the order to start, f…”
- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c10#007` ““Permit me to introduce to you her Majesty, the Queen.”  Dorothy nodded gravely and the Queen made a curtsy, after which she became quite friendly with the litt…”

**alice-031** (multi-hop) Why is it always six o'clock at the Hatter's tea-table?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “He’s murdering the time! Off with his head!” · “It’s always six o’clock now”  
Top 3 (en):

- `alice/en/c07#009` ““How dreadfully savage!” exclaimed Alice.  “And ever since that,” the Hatter went on in a mournful tone, “he won’t do a thing I ask! It’s always six o’clock now…”
- `alice/en/c07#005` “The March Hare took the watch and looked at it gloomily: then he dipped it into his cup of tea, and looked at it again: but he could think of nothing better to …”
- `alice/en/c07#007` ““Perhaps not,” Alice cautiously replied: “but I know I have to beat time when I learn music.”  “Ah! that accounts for it,” said the Hatter. “He won’t stand beat…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.11, baseline 0.33 (−0.22); first hit: en 9, ru 11, sv 12  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#050` ““Good hunting,” said Kaa grimly, and glided away to the west wall. That happened to be the least ruined of any, and the big snake was delayed awhile before he c…”
- `jungle-book/en/c03#061` ““Take him away. He dances like Mao the Peacock. He will crush our young,” said the cobras inside.  “Hah!” said Kaa with a chuckle, “he has friends everywhere, t…”
- `jungle-book/en/c03#056` “Kaa had only just worked his way over the west wall, landing with a wrench that dislodged a coping stone into the ditch. He had no intention of losing any advan…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 20, ru 20, sv 12  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c13#023` ““And yet,” said Billy, “you dream bad dreams and upset the camp at night. Well, well! Before I’d lie down, not to speak of sitting down, and let a man fire acro…”
- `jungle-book/en/c13#010` ““Then why didn’t you stay and carry baggage for the 39th Native Infantry, instead of running all round the camp?” said the mule.  “They were such very bad dream…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

### Largest losses of `hybrid-weighted-w0.7` against `none`

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 9, sv 28  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c16#012` ““I was born in Omaha—”  “Why, that isn’t very far from Kansas!” cried Dorothy.  “No, but it’s farther from here,” he said, shaking his head at her sadly. “When …”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 20, ru 28, sv 12  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c07#009` “So once more the little company set off upon the journey, the Lion walking with stately strides at Dorothy’s side. Toto did not approve of this new comrade at f…”
- `oz/en/c19#007` ““I have,” said the Scarecrow.  “I shall go with Dorothy,” declared the Lion, “for I am tired of your city and long for the woods and the country again. I am rea…”
- `oz/en/c07#008` ““Or send me back to Kansas,” said Dorothy.  “Then, if you don’t mind, I’ll go with you,” said the Lion, “for my life is simply unbearable without a bit of coura…”

### Largest losses of `books-router-deepseek` against `none`

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en —, ru 4, sv —  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c07#028` ““The white seal is coming after us,” cried Patalamon. “That’s the first time a seal has ever come to the killing-grounds alone.”  “Hsh! Don’t look behind you,” …”
- `jungle-book/en/c07#037` ““Go and find out,” said Sea Vitch, shutting his eyes. “Run away. We’re busy here.”  Kotick made his dolphin-jump in the air and shouted as loud as he could: “Cl…”
- `jungle-book/en/c07#025` ““I didn’t get it,” said Kotick. “It grew.” And just as he was going to roll the speaker over, a couple of black-haired men with flat red faces came from behind …”

**oz-046** (detail) How many times can the owner of the Golden Cap call the Winged Monkeys?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 6, sv —  
Evidence: “should ever after do three times the bidding of the owner”  
Top 3 (en):

- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”

**oz-051** (detail) What was Quelala wearing when the Monkeys dropped him into the river?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 2  
Evidence: “a rich costume of pink silk and purple velvet”  
Top 3 (en):

- `oz/en/c15#010` ““My grandfather was at that time the King of the Winged Monkeys which lived in the forest near Gayelette’s palace, and the old fellow loved a joke better than a…”
- `oz/en/c15#011` ““‘Swim out, my fine fellow,’ cried my grandfather, ‘and see if the water has spotted your clothes.’ Quelala was much too wise not to swim, and he was not in the…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `llm-deepseek-flash-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `llm-deepseek-flash-20` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 268 | 0 | 268 | 1,287,638 | 17,158 | 0.062233 | 210.8 s |
| `qwen3-reranker-8b-cloud-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `qwen3-reranker-8b-cloud-20` | rerank | qwen3-reranker-8b-cloud | `qwen/qwen3-reranker-8b` | 5,340 | 0 | 267 | 1,603,175 | 0 | 0.320635 | 126.3 s |
| `hybrid-weighted-w0.7` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 267 | 0 | 267 | 57,162 | 2,104 | 0.003098 | 132.6 s |

## Effective configurations

<details><summary><code>none</code></summary>

```json
{
  "name": "none",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>llm-deepseek-flash-20</code></summary>

```json
{
  "name": "llm-deepseek-flash-20",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>qwen3-reranker-8b-cloud-20</code></summary>

```json
{
  "name": "qwen3-reranker-8b-cloud-20",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "cross-encoder",
      "profile": "qwen3-reranker-8b-cloud",
      "depth": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-weighted-w0.7</code></summary>

```json
{
  "name": "hybrid-weighted-w0.7",
  "description": "Gemini dense + BM25, reciprocal rank fusion (k 60, equal weights, 50 candidates each).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "hybrid",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "fusion": {
      "method": "weighted",
      "k": 60,
      "denseWeight": 0.7,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>books-router-deepseek</code></summary>

```json
{
  "name": "books-router-deepseek",
  "description": "An LLM (DeepSeek V4.1 Flash) names the book of the question, or all.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "books": {
      "filter": "router",
      "profile": "deepseek-flash",
      "prompt": "book-router.v1"
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

Test, 80 answerable questions × en/ru/sv. The choice was made on dev and written into the I07 plan before this run.

- **Confirmed: LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash beats dense retrieval alone**: recall@5
  +0.13 [+0.08, +0.20], recall@10 +0.05 [+0.03, +0.09], recall@B1000 +0.14 [+0.08, +0.20], recall@B2000 +0.09 [+0.04,
  +0.14] (0.91 vs 0.82), MRR +0.15 [+0.09, +0.22] (0.86 vs 0.71); in every language (B2000 en +0.08, ru +0.08, sv +0.10)
  and type (`detail` 0.81 → 0.96). It becomes the baseline (ADR-0006).
- **Qwen3-Reranker-8B** is better at the top (recall@5 +0.07, recall@B1000 +0.08, MRR +0.08, all outside the CI) but
  only +0.03 at B2000 and half the DeepSeek gain, at five times the price.
- **Hybrid** (weighted, dense 0.7) and the **LLM book router** are equal to dense: no difference on any metric. The
  router misrouted 2% of the queries on test.
