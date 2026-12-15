# EXP-09 — query-test

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.3 s | 7.66 / 9.39 ms |
| `hyde+original` | dense; query hyde deepseek-flash query-hyde.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.9 s | 2969 / 4033 ms |
| `multi-query-5` | dense; query multi-query 5 deepseek-flash query-multi.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 2605 / 3794 ms |
| `none-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.97 / 1.28 ms |
| `hyde+original-dense` | dense; query hyde deepseek-flash query-hyde.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.71 / 2.52 ms |
| `multi-query-5-dense` | dense; query multi-query 5 deepseek-flash query-multi.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 2.09 / 3.26 ms |
| `rewrite-dense` | dense; query rewrite deepseek-flash query-rewrite.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 968 / 1926 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | 0.90 [0.84, 0.95] | 0.91 [0.86, 0.95] | 0.85 [0.78, 0.93] | 0.88 [0.82, 0.93] | 0.91 [0.86, 0.95] | 0.86 [0.80, 0.91] | 2,114 |
| `hyde+original` | 0.91 [0.86, 0.95] | 0.93 [0.88, 0.96] | 0.88 [0.81, 0.94] | 0.91 [0.85, 0.95] | 0.93 [0.88, 0.96] | 0.90 [0.85, 0.94] | 2,131 |
| `multi-query-5` | **0.93 [0.89, 0.97]** | **0.95 [0.91, 0.98]** | **0.90 [0.83, 0.95]** | **0.92 [0.88, 0.96]** | **0.95 [0.91, 0.98]** | **0.93 [0.89, 0.96]** | 2,114 |
| `none-dense` | 0.76 [0.68, 0.85] | 0.85 [0.78, 0.91] | 0.81 [0.72, 0.89] | 0.75 [0.66, 0.84] | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 2,098 |
| `hyde+original-dense` | 0.81 [0.73, 0.87] | 0.90 [0.84, 0.94] | 0.85 [0.77, 0.92] | 0.78 [0.70, 0.85] | 0.88 [0.82, 0.93] | 0.73 [0.66, 0.80] | 2,137 |
| `multi-query-5-dense` | 0.79 [0.70, 0.86] | 0.86 [0.79, 0.92] | 0.81 [0.73, 0.89] | 0.76 [0.68, 0.85] | 0.84 [0.76, 0.90] | 0.68 [0.60, 0.76] | 2,107 |
| `rewrite-dense` | 0.75 [0.66, 0.84] | 0.85 [0.78, 0.92] | 0.81 [0.72, 0.90] | 0.73 [0.63, 0.82] | 0.84 [0.76, 0.90] | 0.67 [0.59, 0.75] | 2,088 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.73 | 0.86 | 0.90 | 0.91 | 0.91 | 0.68 | 0.81 | 0.83 | 0.85 | 0.87 | 0.82 | 0.88 | 0.90 | 0.91 | 0.91 | 0.92 | 0.86 | 217 | 642 | 1,063 | 2,114 | 4,159 | 0.009 |
| `hyde+original` | 0.78 | 0.90 | 0.91 | 0.93 | 0.94 | 0.72 | 0.84 | 0.85 | 0.88 | 0.90 | 0.85 | 0.91 | 0.92 | 0.93 | 0.93 | 0.94 | 0.90 | 219 | 642 | 1,066 | 2,131 | 4,226 | 0.009 |
| `multi-query-5` | 0.80 | 0.91 | 0.93 | 0.95 | 0.96 | 0.73 | 0.85 | 0.86 | 0.90 | 0.92 | 0.87 | 0.92 | 0.93 | 0.95 | 0.95 | 0.96 | 0.93 | 221 | 650 | 1,067 | 2,114 | 4,177 | 0.009 |
| `none-dense` | 0.53 | 0.71 | 0.76 | 0.85 | 0.91 | 0.48 | 0.66 | 0.71 | 0.81 | 0.87 | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.92 | 0.71 | 214 | 642 | 1,062 | 2,098 | 4,159 | 0.008 |
| `hyde+original-dense` | 0.55 | 0.73 | 0.81 | 0.90 | 0.94 | 0.49 | 0.68 | 0.75 | 0.85 | 0.90 | 0.67 | 0.78 | 0.85 | 0.88 | 0.91 | 0.93 | 0.73 | 217 | 648 | 1,078 | 2,137 | 4,226 | 0.008 |
| `multi-query-5-dense` | 0.50 | 0.70 | 0.79 | 0.86 | 0.96 | 0.45 | 0.65 | 0.73 | 0.81 | 0.92 | 0.63 | 0.76 | 0.80 | 0.84 | 0.93 | 0.96 | 0.68 | 214 | 640 | 1,065 | 2,107 | 4,177 | 0.008 |
| `rewrite-dense` | 0.50 | 0.67 | 0.75 | 0.85 | 0.91 | 0.45 | 0.62 | 0.69 | 0.81 | 0.86 | 0.63 | 0.73 | 0.79 | 0.84 | 0.89 | 0.92 | 0.67 | 213 | 632 | 1,054 | 2,088 | 4,123 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.82 | 0.88 | 0.90 | 0.91 | 0.91 | 0.92 | ≈ 10 |
| `hyde+original` | 0.85 | 0.91 | 0.92 | 0.93 | 0.93 | 0.94 | ≈ 10 |
| `multi-query-5` | **0.87** | **0.92** | **0.93** | **0.95** | **0.95** | **0.96** | ≈ 10 |
| `none-dense` | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.92 | ≈ 10 |
| `hyde+original-dense` | 0.67 | 0.78 | 0.85 | 0.88 | 0.91 | 0.93 | ≈ 10 |
| `multi-query-5-dense` | 0.63 | 0.76 | 0.80 | 0.84 | 0.93 | 0.96 | ≈ 10 |
| `rewrite-dense` | 0.63 | 0.73 | 0.79 | 0.84 | 0.89 | 0.92 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `hyde+original` | +0.02 [-0.01, +0.05] no difference | +0.02 [-0.01, +0.06] no difference | +0.03 [0.00, +0.07] no difference | +0.02 [-0.01, +0.06] no difference | +0.02 [-0.01, +0.05] no difference | +0.04 [+0.01, +0.08] better |
| `multi-query-5` | +0.03 [+0.01, +0.07] better | +0.04 [+0.01, +0.09] better | +0.04 [+0.01, +0.09] better | +0.04 [+0.01, +0.08] better | +0.04 [+0.01, +0.08] better | +0.07 [+0.03, +0.11] better |
| `none-dense` | -0.13 [-0.20, -0.08] worse | -0.05 [-0.09, -0.03] worse | -0.05 [-0.08, -0.01] worse | -0.14 [-0.20, -0.08] worse | -0.09 [-0.14, -0.04] worse | -0.15 [-0.22, -0.09] worse |
| `hyde+original-dense` | -0.09 [-0.14, -0.05] worse | -0.01 [-0.03, +0.02] no difference | 0.00 [-0.03, +0.03] no difference | -0.11 [-0.16, -0.06] worse | -0.03 [-0.06, 0.00] worse | -0.13 [-0.18, -0.07] worse |
| `multi-query-5-dense` | -0.11 [-0.18, -0.05] worse | -0.04 [-0.10, +0.01] no difference | -0.04 [-0.10, +0.01] no difference | -0.12 [-0.19, -0.06] worse | -0.07 [-0.13, -0.02] worse | -0.18 [-0.25, -0.13] worse |
| `rewrite-dense` | -0.15 [-0.22, -0.09] worse | -0.05 [-0.10, -0.02] worse | -0.04 [-0.08, 0.00] worse | -0.16 [-0.22, -0.10] worse | -0.07 [-0.12, -0.03] worse | -0.19 [-0.26, -0.13] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.93 [0.88, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.95] |
| `none` | ru | 0.89 [0.82, 0.94] | 0.89 [0.83, 0.95] | 0.84 [0.74, 0.93] | 0.87 [0.80, 0.93] | 0.89 [0.83, 0.95] | 0.85 [0.77, 0.91] |
| `none` | sv | 0.87 [0.81, 0.94] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.93] | 0.86 [0.78, 0.93] | 0.89 [0.82, 0.95] | 0.83 [0.75, 0.89] |
| `hyde+original` | en | 0.94 [0.89, 0.97] | 0.95 [0.91, 0.98] | 0.91 [0.84, 0.96] | 0.93 [0.88, 0.97] | 0.95 [0.91, 0.98] | 0.93 [0.89, 0.97] |
| `hyde+original` | ru | 0.92 [0.87, 0.97] | 0.94 [0.89, 0.98] | 0.90 [0.83, 0.96] | 0.92 [0.86, 0.96] | 0.94 [0.89, 0.98] | 0.92 [0.87, 0.97] |
| `hyde+original` | sv | 0.88 [0.81, 0.94] | 0.89 [0.83, 0.95] | 0.84 [0.74, 0.91] | 0.87 [0.80, 0.93] | 0.89 [0.82, 0.94] | 0.85 [0.77, 0.91] |
| `multi-query-5` | en | 0.94 [0.89, 0.97] | 0.96 [0.93, 0.99] | 0.91 [0.84, 0.96] | 0.93 [0.89, 0.97] | 0.96 [0.93, 0.98] | 0.95 [0.92, 0.99] |
| `multi-query-5` | ru | 0.93 [0.87, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.96] | 0.94 [0.89, 0.98] | 0.89 [0.83, 0.95] |
| `multi-query-5` | sv | 0.93 [0.88, 0.97] | 0.95 [0.91, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.96] | 0.95 [0.91, 0.98] | 0.93 [0.89, 0.97] |
| `none-dense` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.86 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `none-dense` | ru | 0.72 [0.63, 0.82] | 0.83 [0.75, 0.91] | 0.78 [0.68, 0.88] | 0.72 [0.62, 0.82] | 0.81 [0.73, 0.89] | 0.69 [0.61, 0.78] |
| `none-dense` | sv | 0.77 [0.68, 0.86] | 0.83 [0.75, 0.90] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.79 [0.71, 0.87] | 0.71 [0.63, 0.79] |
| `hyde+original-dense` | en | 0.84 [0.77, 0.91] | 0.93 [0.88, 0.97] | 0.88 [0.79, 0.95] | 0.82 [0.73, 0.89] | 0.92 [0.87, 0.96] | 0.75 [0.68, 0.83] |
| `hyde+original-dense` | ru | 0.80 [0.72, 0.88] | 0.90 [0.84, 0.95] | 0.86 [0.78, 0.94] | 0.76 [0.67, 0.85] | 0.86 [0.79, 0.92] | 0.70 [0.61, 0.79] |
| `hyde+original-dense` | sv | 0.77 [0.68, 0.86] | 0.86 [0.78, 0.93] | 0.83 [0.73, 0.91] | 0.76 [0.66, 0.84] | 0.85 [0.78, 0.93] | 0.73 [0.65, 0.82] |
| `multi-query-5-dense` | en | 0.78 [0.69, 0.87] | 0.86 [0.78, 0.92] | 0.83 [0.73, 0.90] | 0.78 [0.68, 0.86] | 0.82 [0.73, 0.90] | 0.68 [0.60, 0.77] |
| `multi-query-5-dense` | ru | 0.80 [0.71, 0.88] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.91] | 0.76 [0.67, 0.85] | 0.86 [0.79, 0.93] | 0.66 [0.58, 0.74] |
| `multi-query-5-dense` | sv | 0.78 [0.69, 0.86] | 0.84 [0.77, 0.91] | 0.78 [0.69, 0.86] | 0.75 [0.66, 0.83] | 0.83 [0.75, 0.90] | 0.69 [0.61, 0.79] |
| `rewrite-dense` | en | 0.72 [0.63, 0.82] | 0.82 [0.73, 0.90] | 0.79 [0.69, 0.88] | 0.69 [0.58, 0.79] | 0.80 [0.71, 0.88] | 0.66 [0.58, 0.75] |
| `rewrite-dense` | ru | 0.76 [0.67, 0.86] | 0.87 [0.80, 0.94] | 0.83 [0.74, 0.90] | 0.74 [0.64, 0.83] | 0.86 [0.79, 0.92] | 0.67 [0.59, 0.75] |
| `rewrite-dense` | sv | 0.76 [0.67, 0.85] | 0.87 [0.80, 0.94] | 0.83 [0.74, 0.90] | 0.76 [0.67, 0.85] | 0.85 [0.78, 0.92] | 0.67 [0.59, 0.75] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.97 [0.92, 1.00] | 0.80 [0.63, 0.93] | 0.85 [0.70, 0.96] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.75, 0.94] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.69 [0.50, 0.88] | 0.76 [0.57, 0.93] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.98 [0.95, 1.00] | 0.90 [0.77, 1.00] | 0.73 [0.54, 0.89] | 0.81 [0.63, 0.94] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.92 [0.81, 1.00] | 0.87 [0.69, 1.00] | 0.72 [0.56, 0.88] | 0.85 [0.72, 0.96] | 0.81 [0.59, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.90 [0.80, 0.98] | 0.90 [0.74, 1.00] | 0.66 [0.43, 0.87] | 0.78 [0.61, 0.93] | 0.96 [0.89, 1.00] | 0.92 [0.75, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.51 [0.26, 0.77] | 0.70 [0.41, 0.93] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.97 [0.92, 1.00] | 0.62 [0.38, 0.82] | 0.70 [0.41, 0.93] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.59 [0.33, 0.85] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.98 [0.95, 1.00] | 0.90 [0.77, 1.00] | 0.56 [0.31, 0.79] | 0.67 [0.33, 0.89] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.92 [0.81, 1.00] | 0.87 [0.69, 1.00] | 0.51 [0.28, 0.77] | 0.70 [0.44, 0.93] | 0.81 [0.59, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.90 [0.80, 0.98] | 0.90 [0.74, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.89] | 0.96 [0.89, 1.00] | 0.92 [0.75, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.79 [0.62, 0.95] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.72, 0.95] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 1.00 [1.00, 1.00] | 0.92 [0.77, 1.00] | 0.77 [0.59, 0.90] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.67 [0.46, 0.87] | 0.89 [0.72, 1.00] | 0.78 [0.56, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.64 [0.41, 0.87] | 0.78 [0.56, 0.94] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.70 [0.52, 0.87] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.64, 0.97] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.94 [0.84, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.74, 0.95] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.46, 0.87] | 0.83 [0.67, 0.94] | 0.78 [0.56, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.91 [0.78, 1.00] | 0.92 [0.77, 1.00] | 0.77 [0.62, 0.90] | 0.89 [0.72, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.91 [0.81, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.61, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.77 [0.62, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.78 [0.60, 0.93] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.97 [0.91, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.77, 0.92] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.87] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.94 [0.84, 1.00] | 0.77 [0.54, 1.00] | 0.74 [0.54, 0.92] | 0.78 [0.56, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.91 [0.78, 1.00] | 0.85 [0.62, 1.00] | 0.73 [0.57, 0.88] | 0.78 [0.61, 0.94] | 0.78 [0.56, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.91 [0.81, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.61, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.63 [0.44, 0.81] | 0.83 [0.67, 0.96] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.97 [0.92, 1.00] | 0.66 [0.48, 0.82] | 0.83 [0.67, 0.94] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.58, 0.85] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.83 [0.70, 0.94] | 0.82 [0.62, 1.00] | 0.56 [0.34, 0.78] | 0.69 [0.46, 0.89] | 0.67 [0.41, 0.93] | 0.75 [0.25, 1.00] |
| `hyde+original-dense` | 0.88 [0.76, 0.97] | 0.77 [0.56, 0.95] | 0.58 [0.36, 0.79] | 0.70 [0.52, 0.89] | 0.74 [0.56, 0.93] | 0.92 [0.75, 1.00] |
| `multi-query-5-dense` | 0.84 [0.71, 0.95] | 0.82 [0.62, 1.00] | 0.58 [0.36, 0.79] | 0.67 [0.52, 0.81] | 0.74 [0.48, 0.96] | 0.75 [0.25, 1.00] |
| `rewrite-dense` | 0.78 [0.63, 0.91] | 0.85 [0.67, 1.00] | 0.57 [0.35, 0.78] | 0.59 [0.39, 0.80] | 0.70 [0.41, 0.93] | 0.75 [0.25, 1.00] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.97 [0.92, 1.00] | 0.78 [0.62, 0.92] | 0.85 [0.70, 0.96] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.73, 0.93] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `none-dense` | 0.85 [0.74, 0.95] | 0.90 [0.72, 1.00] | 0.67 [0.46, 0.86] | 0.74 [0.56, 0.91] | 0.81 [0.63, 0.96] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.97 [0.93, 1.00] | 0.85 [0.67, 1.00] | 0.71 [0.52, 0.88] | 0.78 [0.61, 0.94] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.89 [0.76, 0.98] | 0.85 [0.67, 1.00] | 0.70 [0.51, 0.87] | 0.81 [0.67, 0.94] | 0.81 [0.59, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite-dense` | 0.88 [0.77, 0.97] | 0.90 [0.74, 1.00] | 0.66 [0.43, 0.87] | 0.70 [0.52, 0.89] | 0.96 [0.89, 1.00] | 0.92 [0.75, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `hyde+original` | 0.93 [0.89, 0.98] | 0.97 [0.92, 1.00] | 0.88 [0.76, 0.97] |
| `multi-query-5` | 0.96 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.88 [0.79, 0.96] |
| `none-dense` | 0.86 [0.75, 0.95] | 0.94 [0.87, 0.99] | 0.75 [0.61, 0.88] |
| `hyde+original-dense` | 0.87 [0.79, 0.95] | 0.97 [0.93, 1.00] | 0.86 [0.74, 0.96] |
| `multi-query-5-dense` | 0.85 [0.75, 0.94] | 0.96 [0.88, 1.00] | 0.78 [0.64, 0.91] |
| `rewrite-dense` | 0.83 [0.73, 0.93] | 0.97 [0.92, 1.00] | 0.76 [0.59, 0.90] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.87 [0.78, 0.95] | 0.92 [0.84, 0.99] | 0.86 [0.74, 0.97] |
| `hyde+original` | 0.91 [0.85, 0.96] | 0.94 [0.86, 1.00] | 0.86 [0.73, 0.97] |
| `multi-query-5` | 0.93 [0.88, 0.98] | 0.97 [0.92, 1.00] | 0.86 [0.76, 0.96] |
| `none-dense` | 0.73 [0.58, 0.86] | 0.86 [0.76, 0.95] | 0.65 [0.49, 0.82] |
| `hyde+original-dense` | 0.74 [0.61, 0.85] | 0.91 [0.83, 0.97] | 0.70 [0.54, 0.84] |
| `multi-query-5-dense` | 0.74 [0.61, 0.87] | 0.91 [0.82, 0.99] | 0.63 [0.46, 0.80] |
| `rewrite-dense` | 0.71 [0.57, 0.85] | 0.85 [0.73, 0.96] | 0.62 [0.45, 0.78] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `hyde+original` | 0.93 [0.88, 0.98] | 0.97 [0.92, 1.00] | 0.88 [0.76, 0.97] |
| `multi-query-5` | 0.96 [0.92, 0.99] | 1.00 [1.00, 1.00] | 0.88 [0.78, 0.96] |
| `none-dense` | 0.83 [0.71, 0.93] | 0.90 [0.82, 0.97] | 0.73 [0.59, 0.86] |
| `hyde+original-dense` | 0.84 [0.74, 0.92] | 0.96 [0.90, 1.00] | 0.85 [0.73, 0.96] |
| `multi-query-5-dense` | 0.84 [0.73, 0.93] | 0.96 [0.88, 1.00] | 0.71 [0.57, 0.86] |
| `rewrite-dense` | 0.79 [0.68, 0.90] | 0.97 [0.92, 1.00] | 0.75 [0.61, 0.88] |

## Latency per stage

Milliseconds per query, median / p95 over 267 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | transform | total |
|---|---:|---:|---:|---:|---:|
| `none` | 0.44 / 0.87 | 5.35 / 6.29 | 1.74 / 2.86 | — | 7.66 / 9.39 |
| `hyde+original` | 569 / 1008 | 0.72 / 1.13 | 764 / 1322 | 1451 / 2160 | 2969 / 4033 |
| `multi-query-5` | 949 / 1086 | 0.81 / 1.45 | 775 / 1334 | 969 / 1589 | 2605 / 3794 |
| `none-dense` | 0.39 / 0.66 | 0.56 / 0.70 | — | — | 0.97 / 1.28 |
| `hyde+original-dense` | 0.40 / 0.96 | 0.59 / 0.84 | — | 0.66 / 1.15 | 1.71 / 2.52 |
| `multi-query-5-dense` | 0.61 / 1.28 | 0.65 / 1.46 | — | 0.71 / 1.13 | 2.09 / 3.26 |
| `rewrite-dense` | 338 / 1001 | 0.65 / 1.02 | — | 578 / 1098 | 968 / 1926 |

## Failures

### Worst questions of `none`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.22; first hit: en 5, ru 28, sv 5  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c04#012` ““Did you speak?” asked the girl, in wonder.  “Certainly,” answered the Scarecrow. “How do you do?”  “I’m pretty well, thank you,” replied Dorothy politely. “How…”
- `oz/en/c04#013` ““Who are you?” asked the Scarecrow when he had stretched himself and yawned. “And where are you going?”  “My name is Dorothy,” said the girl, “and I am going to…”
- `oz/en/c04#014` ““I cannot tell,” she returned, “but you may come with me, if you like. If Oz will not give you any brains you will be no worse off than you are now.”  “That is …”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.33; first hit: en 5, ru 5, sv 9  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#048` “That same cloud was being watched by two good friends in the ruined ditch below the city wall, for Bagheera and Kaa, knowing well how dangerous the Monkey-Peopl…”
- `jungle-book/en/c03#037` ““It was most firmly driven into him,” said Bagheera. “But I am proud of him, and now we must go to the Cold Lairs.”  They all knew where that place was, but few…”
- `jungle-book/en/c03#036` ““What is it?” said Baloo.  “I have seen Mowgli among the Bandar-log. He bade me tell you. I watched. The Bandar-log have taken him beyond the river to the monke…”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33; first hit: en 1, ru 24, sv 39  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#002` “And she went on planning to herself how she would manage it. “They must go by the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s ow…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.33; first hit: en 1, ru 22, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c20#003` “The sun shone brightly as our friends turned their faces toward the Land of the South. They were all in the best of spirits, and laughed and chatted together. D…”
- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”

**jungle-book-013** (fact) Where did the great review take place, and whom was the Viceroy receiving there?  
recall@10 0.33; first hit: en 1, ru 23, sv 22  
Evidence: “at a place called Rawal Pindi, to be reviewed by the Viceroy of India” · “He was receiving a visit from the Amir of Afghanistan”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#046` “The rain began to fall again, and for a while it was too misty to see what the troops were doing. They had made a big half circle across the plain, and were spr…”
- `jungle-book/en/c13#044` “The big parade of all the thirty thousand men was held that afternoon, and Vixen and I had a good place close to the Viceroy and the Amir of Afghanistan, with h…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.33; first hit: en 25, ru 1, sv 1  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#003` “At that moment several mice were seen running up as fast as their little legs could carry them, and when they saw their Queen they exclaimed:  “Oh, your Majesty…”
- `oz/en/c10#004` “At this the Queen of the Mice stuck her head out from underneath a clump of grass and asked, in a timid voice, “Are you sure he will not bite us?”  “I will not …”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.44; first hit: en 3, ru 3, sv 4  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c13#021` ““Oh, no, you wouldn’t. You know that as soon as the guns are in position they’ll do all the charging. That’s scientific and neat. But knives--pah!”  The baggage…”
- `jungle-book/en/c13#023` ““And yet,” said Billy, “you dream bad dreams and upset the camp at night. Well, well! Before I’d lie down, not to speak of sitting down, and let a man fire acro…”
- `jungle-book/en/c13#024` ““What does Two Tails trumpet for?” said the young mule.  “To show that he is not going any nearer to the smoke on the other side. Two Tails is a great coward. T…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.44; first hit: en 1, ru 3, sv 2  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c17#002` ““Oh, yes; sit down in that chair, please,” replied Oz. “You must excuse me for taking your head off, but I shall have to do it in order to put your brains in th…”
- `oz/en/c17#005` “Then the Tin Woodman went back to his friends, who wished him every joy on account of his good fortune.  The Lion now walked to the Throne Room and knocked at t…”
- `oz/en/c17#003` “Dorothy looked at him curiously. His head was quite bulged out at the top with brains.  “How do you feel?” she asked.  “I feel wise indeed,” he answered earnest…”

**jungle-book-030** (multi-hop) Who told Rikki-tikki where Nagaina's eggs were, and where were they hidden?  
recall@10 0.50; first hit: en 1, ru 1, sv 1  
Evidence: “Darzee, the Tailorbird, helped him” · “In the melon bed, on the end nearest the wall”  
Top 3 (en):

- `jungle-book/en/c09#034` ““Bother my white teeth! Have you ever heard where she keeps her eggs?”  “In the melon bed, on the end nearest the wall, where the sun strikes nearly all day. Sh…”
- `jungle-book/en/c09#037` “Darzee’s wife knew better than to do that, for a bird who looks at a snake’s eyes gets so frightened that she cannot move. Darzee’s wife fluttered on, piping so…”
- `jungle-book/en/c09#033` ““Nagaina came to the bathroom sluice and called for Nag,” Darzee went on, “and Nag came out on the end of a stick--the sweeper picked him up on the end of a sti…”

**alice-036** (detail) How deep was the pool of tears?  
recall@10 0.67; first hit: en 1, ru 1, sv 54  
Evidence: “about four inches deep and reaching half down the hall”  
Top 3 (en):

- `alice/en/c02#002` “And she went on planning to herself how she would manage it. “They must go by the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s ow…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”

### Largest losses of `hyde+original` against `none`

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.00, baseline 0.44 (−0.44); first hit: en 24, ru 31, sv 28  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c13#023` ““And yet,” said Billy, “you dream bad dreams and upset the camp at night. Well, well! Before I’d lie down, not to speak of sitting down, and let a man fire acro…”
- `jungle-book/en/c13#021` ““Oh, no, you wouldn’t. You know that as soon as the guns are in position they’ll do all the charging. That’s scientific and neat. But knives--pah!”  The baggage…”
- `jungle-book/en/c13#025` ““Oh! And you choose that time for grazing?” said the young mule.  “That time or any other. Eating is always good. We eat till we are yoked up again and tug the …”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 28  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `oz/en/c08#009` ““That is a first-rate idea,” said the Lion. “One would almost suspect you had brains in your head, instead of straw.”  The Woodman set to work at once, and so s…”
- `oz/en/c08#008` ““What are the Kalidahs?” asked the girl.  “They are monstrous beasts with bodies like bears and heads like tigers,” replied the Lion, “and with claws so long an…”
- `oz/en/c08#010` “So Dorothy went first, holding Toto in her arms, the Tin Woodman followed, and the Scarecrow came next. The Lion, although he was certainly afraid, turned to fa…”

**oz-051** (detail) What was Quelala wearing when the Monkeys dropped him into the river?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 45, sv 1  
Evidence: “a rich costume of pink silk and purple velvet”  
Top 3 (en):

- `oz/en/c15#010` ““My grandfather was at that time the King of the Winged Monkeys which lived in the forest near Gayelette’s palace, and the old fellow loved a joke better than a…”
- `oz/en/c15#011` ““‘Swim out, my fine fellow,’ cried my grandfather, ‘and see if the water has spotted your clothes.’ Quelala was much too wise not to swim, and he was not in the…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.56, baseline 0.67 (−0.11); first hit: en 1, ru 1, sv 3  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#037` ““Go and find out,” said Sea Vitch, shutting his eyes. “Run away. We’re busy here.”  Kotick made his dolphin-jump in the air and shouted as loud as he could: “Cl…”
- `jungle-book/en/c07#038` ““Go and ask Sea Cow,” said Sea Vitch. “If he is living still, he’ll be able to tell you.”  “How shall I know Sea Cow when I meet him?” said Kotick, sheering off…”
- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”

### Largest losses of `multi-query-5` against `none`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 22, sv 1  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c05#055` “Ever since Akela had been deposed, the Pack had been without a leader, hunting and fighting at their own pleasure. But they answered the call from habit; and so…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.56, baseline 0.67 (−0.11); first hit: en 2, ru 1, sv 3  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”
- `jungle-book/en/c07#038` ““Go and ask Sea Cow,” said Sea Vitch. “If he is living still, he’ll be able to tell you.”  “How shall I know Sea Cow when I meet him?” said Kotick, sheering off…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

### Largest losses of `none-dense` against `none`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 15, sv 17  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 11, sv 20  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**alice-009** (fact) Who was on trial in the court of the King and Queen of Hearts, and for what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 11, sv 1  
Evidence: “The Knave of Hearts, he stole those tarts”  
Top 3 (en):

- `alice/en/c11#006` “On this the White Rabbit blew three blasts on the trumpet, and then unrolled the parchment scroll, and read as follows:—  “The Queen of Hearts, she made some ta…”
- `alice/en/c11#001` “Chapter XI. Who Stole the Tarts?  The King and Queen of Hearts were seated on their throne when they arrived, with a great crowd assembled about them—all sorts …”
- `alice/en/c11#013` “The King looked anxiously at the White Rabbit, who said in a low voice, “Your Majesty must cross-examine this witness.”  “Well, if I must, I must,” the King sai…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 7, sv 12  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#020` “Sick and giddy as Mowgli was he could not help enjoying the wild rush, though the glimpses of earth far down below frightened him, and the terrible check and je…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#016` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 16, sv 3  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#022` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”
- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 22, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.44, baseline 0.67 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#042` “If the beach was good and hard, with a slope behind it for seals to play on, there was always the smoke of a whaler on the horizon, boiling down blubber, and Ko…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 12, ru 10, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 9, ru 12, sv 5  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.17, baseline 0.33 (−0.17); first hit: en 25, ru 7, sv 12  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

### Largest losses of `hyde+original-dense` against `none`

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.00, baseline 0.44 (−0.44); first hit: en 24, ru 31, sv 28  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 14, sv 6  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#005` ““Shere Khan, the Big One, has shifted his hunting grounds. He will hunt among these hills for the next moon, so he has told me.”  Shere Khan was the tiger who l…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 5, sv 28  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `oz/en/c08#009` ““That is a first-rate idea,” said the Lion. “One would almost suspect you had brains in your head, instead of straw.”  The Woodman set to work at once, and so s…”
- `oz/en/c08#008` ““What are the Kalidahs?” asked the girl.  “They are monstrous beasts with bodies like bears and heads like tigers,” replied the Lion, “and with claws so long an…”
- `oz/en/c08#007` “Dorothy thought she would go next; so she took Toto in her arms and climbed on the Lion’s back, holding tightly to his mane with one hand. The next moment it se…”

**oz-051** (detail) What was Quelala wearing when the Monkeys dropped him into the river?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 45, sv 2  
Evidence: “a rich costume of pink silk and purple velvet”  
Top 3 (en):

- `oz/en/c15#010` ““My grandfather was at that time the King of the Winged Monkeys which lived in the forest near Gayelette’s palace, and the old fellow loved a joke better than a…”
- `oz/en/c15#011` ““‘Swim out, my fine fellow,’ cried my grandfather, ‘and see if the water has spotted your clothes.’ Quelala was much too wise not to swim, and he was not in the…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 10, sv 18  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.56, baseline 0.67 (−0.11); first hit: en 1, ru 13, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”
- `jungle-book/en/c07#033` “The Sea Lion turned his head inshore. “Nonsense!” he said. “Your friends are making as much noise as ever. You must have seen old Kerick polishing off a drove. …”

### Largest losses of `multi-query-5-dense` against `none`

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12, ru 11, sv 12  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c04#005` “By this time she had found her way into a tidy little room with a table in the window, and on it (as she had hoped) a fan and two or three pairs of tiny white k…”
- `alice/en/c04#007` “Alas! it was too late to wish that! She went on growing, and growing, and very soon had to kneel down on the floor: in another minute there was not even room fo…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 22, sv 14  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#041` ““Brothers, that was a dog’s death,” said Mowgli, feeling for the knife he always carried in a sheath round his neck now that he lived with men. “But he would ne…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 11, sv 11  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c09#011` “But the Tin Woodman would not let her do this.  “We must hurry and get back to the road of yellow brick before dark,” he said; and the Scarecrow agreed with him…”
- `oz/en/c09#010` ““I suppose so,” answered the Scarecrow. “When I have brains, I shall probably like them better.”  “If I only had a heart, I should love them,” added the Tin Woo…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 9, sv 13  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#005` ““Shere Khan, the Big One, has shifted his hunting grounds. He will hunt among these hills for the next moon, so he has told me.”  Shere Khan was the tiger who l…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 15, ru 12, sv 14  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 4, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#033` “The Sea Lion turned his head inshore. “Nonsense!” he said. “Your friends are making as much noise as ever. You must have seen old Kerick polishing off a drove. …”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 18, ru 2, sv 2  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c07#028` ““The white seal is coming after us,” cried Patalamon. “That’s the first time a seal has ever come to the killing-grounds alone.”  “Hsh! Don’t look behind you,” …”
- `jungle-book/en/c05#034` “The bulls were turned, to the right this time, and crashed into the standing thicket. The other herd children, watching with the cattle half a mile away, hurrie…”
- `jungle-book/en/c14#003` “COMMISSARIAT CAMELS  We haven’t a camelty tune of our own To help us trollop along, But every neck is a hair trombone (Rtt-ta-ta-ta! is a hair trombone!) And th…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 14, ru 9, sv 8  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”
- `oz/en/c16#018` ““But how about my courage?” asked the Lion anxiously.  “You have plenty of courage, I am sure,” answered Oz. “All you need is confidence in yourself. There is n…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 2, ru 4, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#059` “Two hours later, as Petersen Sahib was eating early breakfast, his elephants, who had been double chained that night, began to trumpet, and Pudmini, mired to th…”
- `jungle-book/en/c11#027` ““Must I never go there, Sahib?” asked Little Toomai with a big gasp.  “Yes.” Petersen Sahib smiled again. “When thou hast seen the elephants dance. That is the …”
- `jungle-book/en/c11#058` ““Wah!” said Little Toomai, and his eyes were very heavy. “Kala Nag, my lord, let us keep by Pudmini and go to Petersen Sahib’s camp, or I shall drop from thy ne…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

### Largest losses of `rewrite-dense` against `none`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 16, ru 16, sv 50  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#041` ““Brothers, that was a dog’s death,” said Mowgli, feeling for the knife he always carried in a sheath round his neck now that he lived with men. “But he would ne…”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 21, ru 21, sv 27  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.00, baseline 0.44 (−0.44); first hit: en 13, ru 11, sv 11  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 2, sv 2  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#033` “The Sea Lion turned his head inshore. “Nonsense!” he said. “Your friends are making as much noise as ever. You must have seen old Kerick polishing off a drove. …”
- `jungle-book/en/c07#058` “The first thing he did was to assure himself that the fishing was good, and then he swam along the beaches and counted up the delightful low sandy islands half …”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 5, sv 3  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#024` “Big Toomai went up to the clerk with Little Toomai behind him, and Machua Appa, the head tracker, said in an undertone to a friend of his, “There goes one piece…”
- `jungle-book/en/c11#026` ““Not green corn, Protector of the Poor,--melons,” said Little Toomai, and all the men sitting about broke into a roar of laughter. Most of them had taught their…”
- `jungle-book/en/c11#025` ““He throw a rope? He is smaller than a picket-pin. Little one, what is thy name?” said Petersen Sahib.  Little Toomai was too frightened to speak, but Kala Nag …”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 16, ru 9, sv 6  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#054` ““No man’s cub can run with the people of the jungle,” howled Shere Khan. “Give him to me!””
- `jungle-book/en/c01#005` ““Shere Khan, the Big One, has shifted his hunting grounds. He will hunt among these hills for the next moon, so he has told me.”  Shere Khan was the tiger who l…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 24, ru 10, sv 10  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c09#011` “But the Tin Woodman would not let her do this.  “We must hurry and get back to the road of yellow brick before dark,” he said; and the Scarecrow agreed with him…”
- `oz/en/c09#013` ““We can do nothing for him,” said the Tin Woodman, sadly; “for he is much too heavy to lift. We must leave him here to sleep on forever, and perhaps he will dre…”

**oz-013** (fact) Why could the Winged Monkeys not carry Dorothy home to Kansas?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 12, ru 1, sv 1  
Evidence: “We belong to this country alone, and cannot leave it”  
Top 3 (en):

- `oz/en/c13#016` “So, carefully and gently, they lifted Dorothy in their arms and carried her swiftly through the air until they came to the castle, where they set her down upon …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c15#014` “As the Monkey King finished his story Dorothy looked down and saw the green, shining walls of the Emerald City before them. She wondered at the rapid flight of …”

**oz-059** (cross-book) Who travels to a great wizard to ask for a heart?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 9, sv 6  
Evidence: “Do you suppose Oz could give me a heart?”  
Top 3 (en):

- `oz/en/c12#023` ““Why should I do this?” demanded the Beast.  “Because I ask it, and you alone can grant my request,” answered the Woodman.  Oz gave a low growl at this, but sai…”
- `oz/en/c12#022` “But when the Woodman entered the great Throne Room he saw neither the Head nor the Lady, for Oz had taken the shape of a most terrible Beast. It was nearly as b…”
- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”

**jungle-book-013** (fact) Where did the great review take place, and whom was the Viceroy receiving there?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 16, ru 12, sv 11  
Evidence: “at a place called Rawal Pindi, to be reviewed by the Viceroy of India” · “He was receiving a visit from the Amir of Afghanistan”  
Top 3 (en):

- `jungle-book/en/c13#044` “The big parade of all the thirty thousand men was held that afternoon, and Vixen and I had a good place close to the Viceroy and the Amir of Afghanistan, with h…”
- `jungle-book/en/c13#046` “The rain began to fall again, and for a while it was too misty to see what the troops were doing. They had made a big half circle across the plain, and were spr…”
- `oz/en/c16#002` ““Good gracious!” exclaimed the man, and he bowed very low indeed before her.  Then he led them into his little room and locked the spectacles from the great box…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `none` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 268 | 268 | 0 | 0 | 0 | local | 0.0 s |
| `hyde+original` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,464 | 1,197 | 267 | 31,657 | 0 | 0.004749 | 184.4 s |
| `hyde+original` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 535 | 0 | 535 | 1,378,739 (20,132 cached) | 52,142 | 0.075182 | 631.7 s |
| `multi-query-5` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,532 | 1,267 | 1,265 | 12,680 | 0 | 0.001902 | 611.7 s |
| `multi-query-5` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 534 | 0 | 534 | 1,369,669 (26,150 cached) | 35,143 | 0.0662 | 525.0 s |
| `none-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `hyde+original-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,464 | 1,464 | 0 | 0 | 0 | local | 0.0 s |
| `hyde+original-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 268 | 268 | 0 | 0 | 0 | local | 0.0 s |
| `multi-query-5-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,532 | 2,532 | 0 | 0 | 0 | local | 0.0 s |
| `multi-query-5-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 267 | 267 | 0 | 0 | 0 | local | 0.0 s |
| `rewrite-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 974 | 223 | 2,387 | 0 | 0.000358 | 115.6 s |
| `rewrite-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 267 | 0 | 267 | 72,784 (16,512 cached) | 5,034 | 0.004708 | 175.4 s |

## Effective configurations

<details><summary><code>none</code></summary>

```json
{
  "name": "none",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>hyde+original</code></summary>

```json
{
  "name": "hyde+original",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "hyde",
      "profile": "deepseek-flash",
      "prompt": "query-hyde.v1",
      "count": 1,
      "original": true,
      "fusionK": 60
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>multi-query-5</code></summary>

```json
{
  "name": "multi-query-5",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "multi-query",
      "profile": "deepseek-flash",
      "prompt": "query-multi.v1",
      "count": 5,
      "original": true,
      "fusionK": 60
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>none-dense</code></summary>

```json
{
  "name": "none-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>hyde+original-dense</code></summary>

```json
{
  "name": "hyde+original-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "hyde",
      "profile": "deepseek-flash",
      "prompt": "query-hyde.v1",
      "count": 1,
      "original": true,
      "fusionK": 60
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>multi-query-5-dense</code></summary>

```json
{
  "name": "multi-query-5-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "multi-query",
      "profile": "deepseek-flash",
      "prompt": "query-multi.v1",
      "count": 5,
      "original": true,
      "fusionK": 60
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>rewrite-dense</code></summary>

```json
{
  "name": "rewrite-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "query": {
      "method": "rewrite",
      "profile": "deepseek-flash",
      "prompt": "query-rewrite.v1",
      "count": 1,
      "original": false,
      "fusionK": 60
    },
    "seed": 1
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

## Conclusion

Test, for the dev-best candidates (chosen before this run).

- With the reranker, `multi-query` 5 + the question is better: recall@B2000 +0.04 [+0.01, +0.08] (0.95 vs 0.91), MRR
  +0.07 [+0.03, +0.11], Swedish +0.06; HyDE + the question MRR +0.04 [+0.01, +0.08]. Query time 2.6–3.0 s instead of
  0.75 s.
- Dense only, HyDE + the question is better (recall@B2000 +0.06 [+0.02, +0.11]); multi-query 5 and rewrite are not
  (rewrite: Swedish +0.06, English −0.06, MRR −0.04).
- Dev showed none of this, so no default changes (tune on dev); `multi-query` 5 is the candidate for the final
  combination (I13), to be re-checked there.
