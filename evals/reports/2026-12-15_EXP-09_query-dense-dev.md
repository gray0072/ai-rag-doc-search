# EXP-09 — query-dense-dev

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none-dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | 3.31 / 5.27 ms |
| `rewrite-dense` | dense; query rewrite deepseek-flash query-rewrite.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1111 / 1949 ms |
| `multi-query-3-dense` | dense; query multi-query 3 deepseek-flash query-multi.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1596 / 2264 ms |
| `multi-query-5-dense` | dense; query multi-query 5 deepseek-flash query-multi.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1679 / 2303 ms |
| `hyde-dense` | dense; query hyde deepseek-flash query-hyde.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 2139 / 3048 ms |
| `hyde+original-dense` | dense; query hyde deepseek-flash query-hyde.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 1.31 / 2.28 ms |
| `step-back-dense` | dense; query step-back deepseek-flash query-step-back.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1257 / 1879 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none-dense` | 0.81 [0.72, 0.89] | 0.91 [0.84, 0.96] | 0.87 [0.79, 0.95] | 0.80 [0.72, 0.88] | 0.89 [0.82, 0.96] | 0.71 [0.63, 0.80] | 2,101 |
| `rewrite-dense` | 0.81 [0.73, 0.89] | 0.90 [0.83, 0.96] | 0.86 [0.76, 0.93] | 0.79 [0.71, 0.87] | 0.90 [0.83, 0.96] | 0.71 [0.62, 0.79] | 2,098 |
| `multi-query-3-dense` | 0.82 [0.74, 0.90] | 0.90 [0.84, 0.96] | 0.87 [0.79, 0.94] | 0.82 [0.73, 0.89] | 0.89 [0.82, 0.95] | 0.71 [0.63, 0.78] | 2,117 |
| `multi-query-5-dense` | 0.84 [0.75, 0.91] | 0.91 [0.84, 0.96] | 0.87 [0.79, 0.95] | 0.82 [0.74, 0.90] | 0.90 [0.83, 0.96] | 0.70 [0.62, 0.79] | 2,117 |
| `hyde-dense` | 0.81 [0.73, 0.88] | 0.88 [0.82, 0.93] | 0.84 [0.75, 0.91] | 0.76 [0.68, 0.84] | 0.87 [0.80, 0.92] | 0.68 [0.60, 0.76] | 2,135 |
| `hyde+original-dense` | **0.86 [0.79, 0.92]** | **0.92 [0.85, 0.96]** | **0.88 [0.79, 0.95]** | **0.82 [0.75, 0.89]** | **0.91 [0.85, 0.96]** | **0.74 [0.66, 0.81]** | 2,150 |
| `step-back-dense` | 0.74 [0.65, 0.82] | 0.84 [0.76, 0.91] | 0.78 [0.68, 0.88] | 0.71 [0.61, 0.79] | 0.82 [0.74, 0.90] | 0.60 [0.52, 0.68] | 2,142 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |
| `rewrite-dense` | 0.51 | 0.72 | 0.81 | 0.90 | 0.94 | 0.44 | 0.64 | 0.76 | 0.86 | 0.90 | 0.64 | 0.79 | 0.87 | 0.90 | 0.92 | 0.94 | 0.71 | 206 | 632 | 1,035 | 2,098 | 4,197 | 0.008 |
| `multi-query-3-dense` | 0.49 | 0.76 | 0.82 | 0.90 | 0.95 | 0.44 | 0.69 | 0.76 | 0.87 | 0.93 | 0.68 | 0.82 | 0.87 | 0.89 | 0.93 | 0.94 | 0.71 | 207 | 637 | 1,061 | 2,117 | 4,229 | 0.008 |
| `multi-query-5-dense` | 0.50 | 0.76 | 0.84 | 0.91 | 0.95 | 0.45 | 0.69 | 0.78 | 0.87 | 0.94 | 0.65 | 0.82 | 0.89 | 0.90 | 0.93 | 0.95 | 0.70 | 208 | 636 | 1,055 | 2,117 | 4,239 | 0.008 |
| `hyde-dense` | 0.46 | 0.72 | 0.81 | 0.88 | 0.93 | 0.39 | 0.65 | 0.74 | 0.84 | 0.91 | 0.65 | 0.76 | 0.84 | 0.87 | 0.91 | 0.92 | 0.68 | 216 | 642 | 1,077 | 2,135 | 4,278 | 0.008 |
| `hyde+original-dense` | 0.56 | 0.77 | 0.86 | 0.92 | 0.96 | 0.49 | 0.70 | 0.81 | 0.88 | 0.94 | 0.67 | 0.82 | 0.88 | 0.91 | 0.93 | 0.95 | 0.74 | 212 | 646 | 1,068 | 2,150 | 4,288 | 0.009 |
| `step-back-dense` | 0.41 | 0.64 | 0.74 | 0.84 | 0.93 | 0.38 | 0.58 | 0.67 | 0.78 | 0.92 | 0.54 | 0.71 | 0.79 | 0.82 | 0.90 | 0.92 | 0.60 | 215 | 646 | 1,077 | 2,142 | 4,266 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.65 | 0.80 | 0.84 | 0.89 | **0.94** | **0.96** | ≈ 10 |
| `rewrite-dense` | 0.64 | 0.79 | 0.87 | 0.90 | 0.92 | 0.94 | ≈ 10 |
| `multi-query-3-dense` | **0.68** | 0.82 | 0.87 | 0.89 | 0.93 | 0.94 | ≈ 10 |
| `multi-query-5-dense` | 0.65 | 0.82 | **0.89** | 0.90 | 0.93 | 0.95 | ≈ 10 |
| `hyde-dense` | 0.65 | 0.76 | 0.84 | 0.87 | 0.91 | 0.92 | ≈ 10 |
| `hyde+original-dense` | 0.67 | **0.82** | 0.88 | **0.91** | 0.93 | 0.95 | ≈ 10 |
| `step-back-dense` | 0.54 | 0.71 | 0.79 | 0.82 | 0.90 | 0.92 | ≈ 10 |

## Paired comparison with `none-dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `rewrite-dense` | +0.01 [-0.04, +0.04] no difference | -0.01 [-0.04, +0.02] no difference | -0.01 [-0.05, +0.02] no difference | -0.01 [-0.05, +0.03] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.05, +0.04] no difference |
| `multi-query-3-dense` | +0.02 [-0.02, +0.06] no difference | -0.01 [-0.03, +0.02] no difference | 0.00 [-0.04, +0.04] no difference | +0.02 [-0.04, +0.09] no difference | 0.00 [-0.03, +0.02] no difference | 0.00 [-0.04, +0.03] no difference |
| `multi-query-5-dense` | +0.03 [-0.03, +0.09] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.04, +0.04] no difference | +0.02 [-0.04, +0.08] no difference | 0.00 [-0.02, +0.03] no difference | -0.01 [-0.06, +0.05] no difference |
| `hyde-dense` | 0.00 [-0.07, +0.07] no difference | -0.03 [-0.08, +0.02] no difference | -0.04 [-0.10, +0.03] no difference | -0.04 [-0.11, +0.03] no difference | -0.03 [-0.09, +0.04] no difference | -0.03 [-0.11, +0.06] no difference |
| `hyde+original-dense` | +0.05 [-0.01, +0.12] no difference | +0.01 [-0.04, +0.05] no difference | +0.01 [-0.05, +0.07] no difference | +0.02 [-0.04, +0.09] no difference | +0.01 [-0.04, +0.07] no difference | +0.03 [-0.02, +0.08] no difference |
| `step-back-dense` | -0.07 [-0.13, 0.00] no difference | -0.07 [-0.12, -0.02] worse | -0.09 [-0.16, -0.02] worse | -0.10 [-0.16, -0.02] worse | -0.07 [-0.14, 0.00] no difference | -0.11 [-0.17, -0.06] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `none-dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `none-dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `rewrite-dense` | en | 0.79 [0.69, 0.88] | 0.90 [0.83, 0.96] | 0.85 [0.75, 0.95] | 0.75 [0.65, 0.85] | 0.90 [0.83, 0.96] | 0.69 [0.59, 0.78] |
| `rewrite-dense` | ru | 0.85 [0.76, 0.93] | 0.88 [0.79, 0.95] | 0.84 [0.73, 0.93] | 0.84 [0.75, 0.92] | 0.87 [0.78, 0.95] | 0.71 [0.63, 0.80] |
| `rewrite-dense` | sv | 0.80 [0.70, 0.89] | 0.92 [0.86, 0.98] | 0.89 [0.80, 0.96] | 0.79 [0.69, 0.88] | 0.92 [0.85, 0.98] | 0.72 [0.63, 0.82] |
| `multi-query-3-dense` | en | 0.82 [0.73, 0.91] | 0.91 [0.84, 0.97] | 0.89 [0.82, 0.96] | 0.83 [0.74, 0.90] | 0.89 [0.82, 0.95] | 0.72 [0.63, 0.81] |
| `multi-query-3-dense` | ru | 0.83 [0.74, 0.92] | 0.91 [0.83, 0.98] | 0.89 [0.80, 0.96] | 0.84 [0.75, 0.92] | 0.91 [0.83, 0.97] | 0.71 [0.62, 0.80] |
| `multi-query-3-dense` | sv | 0.81 [0.72, 0.89] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.93] | 0.79 [0.69, 0.88] | 0.88 [0.81, 0.95] | 0.69 [0.60, 0.78] |
| `multi-query-5-dense` | en | 0.84 [0.75, 0.92] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.82 [0.73, 0.90] | 0.90 [0.83, 0.96] | 0.71 [0.62, 0.79] |
| `multi-query-5-dense` | ru | 0.83 [0.74, 0.92] | 0.90 [0.82, 0.97] | 0.87 [0.78, 0.95] | 0.82 [0.73, 0.91] | 0.90 [0.82, 0.97] | 0.68 [0.58, 0.77] |
| `multi-query-5-dense` | sv | 0.84 [0.74, 0.92] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.82 [0.72, 0.90] | 0.89 [0.82, 0.95] | 0.73 [0.64, 0.82] |
| `hyde-dense` | en | 0.83 [0.74, 0.92] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.96] | 0.77 [0.66, 0.86] | 0.89 [0.82, 0.96] | 0.69 [0.60, 0.78] |
| `hyde-dense` | ru | 0.77 [0.67, 0.87] | 0.86 [0.76, 0.94] | 0.82 [0.71, 0.91] | 0.72 [0.60, 0.82] | 0.84 [0.74, 0.93] | 0.66 [0.56, 0.76] |
| `hyde-dense` | sv | 0.81 [0.73, 0.90] | 0.87 [0.78, 0.94] | 0.82 [0.71, 0.91] | 0.80 [0.71, 0.88] | 0.86 [0.78, 0.93] | 0.70 [0.59, 0.79] |
| `hyde+original-dense` | en | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.89 [0.80, 0.96] | 0.85 [0.75, 0.93] | 0.91 [0.85, 0.97] | 0.77 [0.68, 0.85] |
| `hyde+original-dense` | ru | 0.85 [0.76, 0.93] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.81 [0.70, 0.89] | 0.92 [0.85, 0.98] | 0.71 [0.61, 0.80] |
| `hyde+original-dense` | sv | 0.85 [0.76, 0.92] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.82 [0.72, 0.90] | 0.88 [0.80, 0.95] | 0.73 [0.63, 0.82] |
| `step-back-dense` | en | 0.73 [0.63, 0.84] | 0.83 [0.73, 0.92] | 0.78 [0.65, 0.89] | 0.66 [0.53, 0.77] | 0.83 [0.72, 0.92] | 0.57 [0.47, 0.67] |
| `step-back-dense` | ru | 0.72 [0.61, 0.83] | 0.86 [0.78, 0.93] | 0.80 [0.69, 0.89] | 0.72 [0.60, 0.83] | 0.84 [0.75, 0.92] | 0.60 [0.50, 0.70] |
| `step-back-dense` | sv | 0.77 [0.65, 0.86] | 0.83 [0.74, 0.91] | 0.76 [0.64, 0.87] | 0.74 [0.63, 0.85] | 0.80 [0.70, 0.89] | 0.62 [0.52, 0.72] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.50, 0.88] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.74 [0.48, 0.95] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.71 [0.46, 0.93] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `hyde-dense` | 0.88 [0.77, 0.97] | 0.93 [0.83, 1.00] | 0.79 [0.61, 0.94] | 0.81 [0.61, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.82 [0.60, 0.97] | 0.75 [0.53, 0.94] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `step-back-dense` | 0.90 [0.78, 1.00] | 0.90 [0.77, 1.00] | 0.68 [0.46, 0.86] | 0.67 [0.39, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.53 [0.27, 0.77] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `multi-query-3-dense` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.63 [0.37, 0.90] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.60 [0.33, 0.87] | 0.83 [0.61, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `hyde-dense` | 0.88 [0.77, 0.97] | 0.93 [0.83, 1.00] | 0.57 [0.27, 0.87] | 0.78 [0.56, 0.94] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.67 [0.37, 0.90] | 0.67 [0.33, 0.94] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `step-back-dense` | 0.90 [0.78, 1.00] | 0.90 [0.77, 1.00] | 0.47 [0.20, 0.73] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.50, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.75 [0.50, 0.95] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hyde-dense` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.65, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `step-back-dense` | 0.90 [0.75, 1.00] | 0.80 [0.60, 1.00] | 0.78 [0.54, 0.97] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.58 [0.30, 0.83] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.50, 0.98] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.67 [0.42, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde-dense` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.72 [0.49, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.80 [0.58, 0.98] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `step-back-dense` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.68 [0.42, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.83 [0.63, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.69 [0.44, 0.92] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hyde-dense` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.69, 0.98] | 0.58 [0.25, 0.92] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.60, 0.98] | 0.58 [0.25, 0.92] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] |
| `step-back-dense` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.57 [0.32, 0.80] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.90 [0.78, 1.00] | 0.73 [0.50, 0.93] | 0.50 [0.28, 0.72] | 0.81 [0.67, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.90 [0.80, 0.98] | 0.83 [0.60, 1.00] | 0.61 [0.36, 0.83] | 0.75 [0.47, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `multi-query-5-dense` | 0.90 [0.78, 0.98] | 0.90 [0.77, 1.00] | 0.55 [0.31, 0.77] | 0.72 [0.47, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `hyde-dense` | 0.85 [0.73, 0.95] | 0.70 [0.47, 0.90] | 0.68 [0.48, 0.87] | 0.56 [0.36, 0.78] | 0.94 [0.83, 1.00] | 0.72 [0.50, 1.00] |
| `hyde+original-dense` | 0.90 [0.80, 0.98] | 0.83 [0.70, 0.97] | 0.68 [0.44, 0.89] | 0.69 [0.50, 0.86] | 0.94 [0.83, 1.00] | 0.78 [0.33, 1.00] |
| `step-back-dense` | 0.77 [0.63, 0.88] | 0.80 [0.63, 0.93] | 0.41 [0.20, 0.63] | 0.58 [0.28, 0.86] | 0.89 [0.78, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.49, 0.88] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3-dense` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.70 [0.43, 0.93] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `multi-query-5-dense` | 0.95 [0.85, 1.00] | 0.93 [0.80, 1.00] | 0.69 [0.44, 0.92] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `hyde-dense` | 0.88 [0.77, 0.97] | 0.93 [0.83, 1.00] | 0.77 [0.59, 0.93] | 0.75 [0.56, 0.92] | 0.94 [0.83, 1.00] | 0.94 [0.83, 1.00] |
| `hyde+original-dense` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.78 [0.57, 0.94] | 0.75 [0.53, 0.94] | 0.94 [0.83, 1.00] | 0.94 [0.83, 1.00] |
| `step-back-dense` | 0.88 [0.77, 0.98] | 0.90 [0.77, 1.00] | 0.63 [0.40, 0.82] | 0.64 [0.39, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `rewrite-dense` | 0.87 [0.73, 0.98] | 0.99 [0.96, 1.00] | 0.86 [0.71, 0.98] |
| `multi-query-3-dense` | 0.88 [0.76, 0.98] | 0.97 [0.92, 1.00] | 0.86 [0.69, 1.00] |
| `multi-query-5-dense` | 0.89 [0.77, 0.97] | 0.99 [0.97, 1.00] | 0.84 [0.68, 0.99] |
| `hyde-dense` | 0.92 [0.85, 0.98] | 0.91 [0.81, 0.98] | 0.81 [0.66, 0.94] |
| `hyde+original-dense` | 0.98 [0.94, 1.00] | 0.93 [0.83, 1.00] | 0.82 [0.68, 0.95] |
| `step-back-dense` | 0.85 [0.72, 0.94] | 0.98 [0.93, 1.00] | 0.70 [0.53, 0.86] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `rewrite-dense` | 0.79 [0.62, 0.93] | 0.93 [0.84, 1.00] | 0.66 [0.50, 0.82] |
| `multi-query-3-dense` | 0.78 [0.62, 0.92] | 0.94 [0.84, 1.00] | 0.75 [0.59, 0.91] |
| `multi-query-5-dense` | 0.78 [0.64, 0.91] | 0.94 [0.83, 1.00] | 0.75 [0.59, 0.91] |
| `hyde-dense` | 0.73 [0.61, 0.84] | 0.88 [0.76, 0.98] | 0.68 [0.52, 0.84] |
| `hyde+original-dense` | 0.83 [0.73, 0.92] | 0.89 [0.77, 0.98] | 0.75 [0.57, 0.90] |
| `step-back-dense` | 0.70 [0.56, 0.82] | 0.86 [0.73, 0.96] | 0.56 [0.39, 0.73] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `rewrite-dense` | 0.86 [0.73, 0.97] | 0.98 [0.93, 1.00] | 0.87 [0.72, 0.99] |
| `multi-query-3-dense` | 0.87 [0.75, 0.97] | 0.96 [0.90, 1.00] | 0.85 [0.69, 0.99] |
| `multi-query-5-dense` | 0.87 [0.75, 0.97] | 0.99 [0.96, 1.00] | 0.84 [0.68, 0.99] |
| `hyde-dense` | 0.90 [0.83, 0.96] | 0.91 [0.81, 0.98] | 0.79 [0.63, 0.92] |
| `hyde+original-dense` | 0.96 [0.90, 1.00] | 0.93 [0.83, 1.00] | 0.81 [0.68, 0.94] |
| `step-back-dense` | 0.84 [0.71, 0.93] | 0.95 [0.86, 1.00] | 0.68 [0.51, 0.84] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | transform | total |
|---|---:|---:|---:|---:|
| `none-dense` | 0.29 / 0.63 | 2.99 / 4.85 | — | 3.31 / 5.27 |
| `rewrite-dense` | 365 / 1016 | 0.64 / 1.19 | 558 / 1136 | 1111 / 1949 |
| `multi-query-3-dense` | 956 / 1121 | 0.70 / 1.27 | 709 / 1196 | 1596 / 2264 |
| `multi-query-5-dense` | 943 / 1101 | 0.83 / 4.00 | 850 / 1313 | 1679 / 2303 |
| `hyde-dense` | 580 / 1029 | 0.67 / 0.91 | 1443 / 2246 | 2139 / 3048 |
| `hyde+original-dense` | 0.27 / 0.80 | 0.48 / 0.63 | 0.52 / 0.99 | 1.31 / 2.28 |
| `step-back-dense` | 442 / 1008 | 0.75 / 1.07 | 640 / 1108 | 1257 / 1879 |

## Failures

### Worst questions of `none-dense`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 39, ru 63, sv 17  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00; first hit: en 18, ru 14, sv 13  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11; first hit: en 9, ru 13, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#039` ““Rikki-tikki, I led Nagaina toward the house, and she has gone into the veranda, and--oh, come quickly--she means killing!”  Rikki-tikki smashed two eggs, and t…”
- `jungle-book/en/c09#038` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50; first hit: en 3, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.67; first hit: en 12, ru 10, sv 10  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67; first hit: en 2, ru 2, sv 4  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67; first hit: en 1, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67; first hit: en 1, ru 1, sv 12  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.83; first hit: en 1, ru 2, sv 2  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89; first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

### Largest losses of `rewrite-dense` against `none-dense`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 20, ru 35, sv 35  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 17, sv 6  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#007` ““Dear me,” said the Voice, “how sudden! Well, come to me tomorrow, for I must have time to think it over.”  “You’ve had plenty of time already,” said the Tin Wo…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 3, ru 4, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c06#002` “THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE”
- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”

### Largest losses of `multi-query-3-dense` against `none-dense`

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 82, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 2, sv 5  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#004` ““What can I do for you?” she inquired softly, for she was moved by the sad voice in which the man spoke.  “Get an oil-can and oil my joints,” he answered. “They…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 13, ru 7, sv 11  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c04#004` “She closed the door, locked it, and put the key carefully in the pocket of her dress. And so, with Toto trotting along soberly behind her, she started on her jo…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 16, ru 17, sv 20  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

### Largest losses of `multi-query-5-dense` against `none-dense`

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 4, sv 7  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#004` ““What can I do for you?” she inquired softly, for she was moved by the sad voice in which the man spoke.  “Get an oil-can and oil my joints,” he answered. “They…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 3, ru 3, sv 3  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 2, ru 1, sv 3  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 13, ru 15, sv 21  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 0.89 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c04#006` “She was surprised, as she walked along, to see how pretty the country was about her. There were neat fences at the sides of the road, painted a dainty blue colo…”

### Largest losses of `hyde-dense` against `none-dense`

**alice-033** (multi-hop) Which juror ended up writing with a finger instead of a pencil, and why?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en —, ru 2, sv —  
Evidence: “(it was Bill, the Lizard)” · “he was obliged to write with one finger for the rest of the day”  
Top 3 (en):

- `oz/en/c11#012` ““Why?” asked Dorothy.  “Because if you did not wear spectacles the brightness and glory of the Emerald City would blind you. Even those who live in the City mus…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c11#013` “Then the green man fitted spectacles for the Scarecrow and the Tin Woodman and the Lion, and even on little Toto; and all were locked fast with the key.  Then t…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 2  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”
- `alice/en/c03#008` ““Only a thimble,” said Alice sadly.  “Hand it over here,” said the Dodo.  Then they all crowded round her once more, while the Dodo solemnly presented the thimb…”

**alice-039** (detail) What were the names of the three sisters in the Dormouse's story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 3, sv —  
Evidence: “their names were Elsie, Lacie, and Tillie”  
Top 3 (en):

- `alice/en/c07#010` ““Then the Dormouse shall!” they both cried. “Wake up, Dormouse!” And they pinched it on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asle…”
- `alice/en/c07#012` “The Dormouse again took a minute or two to think about it, and then said, “It was a treacle-well.”  “There’s no such thing!” Alice was beginning very angrily, b…”
- `alice/en/c07#014` “This answer so confused poor Alice, that she let the Dormouse go on for some time without interrupting it.  “They were learning to draw,” the Dormouse went on, …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 18, sv 2  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#036` ““What is it?” said Baloo.  “I have seen Mowgli among the Bandar-log. He bade me tell you. I watched. The Bandar-log have taken him beyond the river to the monke…”
- `jungle-book/en/c03#021` “For a time he was afraid of being dropped. Then he grew angry but knew better than to struggle, and then he began to think. The first thing was to send back wor…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru —, sv 2  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#063` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 4, sv 16  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#003` “A chorus of boisterous laughter came from the other rocks, and Dorothy saw hundreds of the armless Hammer-Heads upon the hillside, one behind every rock.  The L…”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 6, sv 2  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c12#013` “It was not such an awful voice as she had expected to come from the big Head; so she took courage and answered:  “I am Dorothy, the Small and Meek. I have come …”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru —, sv 3  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c09#010` ““I suppose so,” answered the Scarecrow. “When I have brains, I shall probably like them better.”  “If I only had a heart, I should love them,” added the Tin Woo…”
- `oz/en/c09#011` “But the Tin Woodman would not let her do this.  “We must hurry and get back to the road of yellow brick before dark,” he said; and the Scarecrow agreed with him…”
- `oz/en/c09#001` “Chapter VIII. The Deadly Poppy Field  Our little party of travelers awakened the next morning refreshed and full of hope, and Dorothy breakfasted like a princes…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 4, ru 4, sv 5  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#025` ““You are a wicked creature!” cried Dorothy. “You have no right to take my shoe from me.”  “I shall keep it, just the same,” said the Witch, laughing at her, “an…”
- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”

### Largest losses of `hyde+original-dense` against `none-dense`

**alice-033** (multi-hop) Which juror ended up writing with a finger instead of a pencil, and why?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 17, ru 1, sv 19  
Evidence: “(it was Bill, the Lizard)” · “he was obliged to write with one finger for the rest of the day”  
Top 3 (en):

- `oz/en/c11#012` ““Why?” asked Dorothy.  “Because if you did not wear spectacles the brightness and glory of the Emerald City would blind you. Even those who live in the City mus…”
- `oz/en/c11#013` “Then the green man fitted spectacles for the Scarecrow and the Tin Woodman and the Lion, and even on little Toto; and all were locked fast with the key.  Then t…”
- `oz/en/c03#012` ““The North is my home,” said the old lady, “and at its edge is the same great desert that surrounds this Land of Oz. I’m afraid, my dear, you will have to live …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”

**alice-039** (detail) What were the names of the three sisters in the Dormouse's story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 24  
Evidence: “their names were Elsie, Lacie, and Tillie”  
Top 3 (en):

- `alice/en/c07#010` ““Then the Dormouse shall!” they both cried. “Wake up, Dormouse!” And they pinched it on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asle…”
- `alice/en/c07#012` “The Dormouse again took a minute or two to think about it, and then said, “It was a treacle-well.”  “There’s no such thing!” Alice was beginning very angrily, b…”
- `alice/en/c07#014` “This answer so confused poor Alice, that she let the Dormouse go on for some time without interrupting it.  “They were learning to draw,” the Dormouse went on, …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 28, sv 2  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 16, ru 11, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#001` ““Rikki-Tikki-Tavi”  At the hole where he went in Red-Eye called to Wrinkle-Skin. Hear what little Red-Eye saith: “Nag, come up and dance with death!”  Eye to ey…”

### Largest losses of `step-back-dense` against `none-dense`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 14, ru 6, sv 16  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 1, sv 12  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#036` ““What is it?” said Baloo.  “I have seen Mowgli among the Bandar-log. He bade me tell you. I watched. The Bandar-log have taken him beyond the river to the monke…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 21, ru 34, sv 3  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 5, ru 2, sv 2  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#004` ““What can I do for you?” she inquired softly, for she was moved by the sad voice in which the man spoke.  “Get an oil-can and oil my joints,” he answered. “They…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 20, ru 4, sv 5  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c01#007` “The whine had changed to a sort of humming purr that seemed to come from every quarter of the compass. It was the noise that bewilders woodcutters and gypsies s…”
- `jungle-book/en/c06#004` “Little bamboos that creak together, tell me where he ran? Ow! He is there. Ahoo! He is there. Under the feet of Rama lies the Lame One! Up, Shere Khan! Up and k…”
- `jungle-book/en/c13#037` ““Not alarmed, exactly,” said the troop-horse, “but it made me feel as though I had hornets where my saddle ought to be. Don’t begin again.”  “I’m frightened of …”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 54, sv 2  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#005` “When it was all ready, Oz sent word to his people that he was going to make a visit to a great brother Wizard who lived in the clouds. The news spread rapidly t…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c16#013` ““Oh,” she said, “I know.”  “Well, one day I went up in a balloon and the ropes got twisted, so that I couldn’t come down again. It went way up above the clouds,…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 6, sv 12  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c16#007` ““Dear me,” said the Voice, “how sudden! Well, come to me tomorrow, for I must have time to think it over.”  “You’ve had plenty of time already,” said the Tin Wo…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 1, sv 62  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#026` ““Unless and until they drop him from the branches in sport, or kill him out of idleness, I have no fear for the man-cub. He is wise and well taught, and above a…”
- `jungle-book/en/c03#032` ““It--it is the Bandar-log that we follow now,” said Baloo, but the words stuck in his throat, for that was the first time in his memory that one of the Jungle-P…”
- `jungle-book/en/c03#036` ““What is it?” said Baloo.  “I have seen Mowgli among the Bandar-log. He bade me tell you. I watched. The Bandar-log have taken him beyond the river to the monke…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.67, baseline 0.89 (−0.22); first hit: en 1, ru 3, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `rewrite-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 949 | 164 | 1,790 | 0 | 0.000269 | 102.0 s |
| `rewrite-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 49,705 (9,728 cached) | 3,450 | 0.003261 | 113.6 s |
| `multi-query-3-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,662 | 1,155 | 507 | 5,627 | 0 | 0.000844 | 300.1 s |
| `multi-query-3-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 53,379 (11,396 cached) | 8,343 | 0.005797 | 139.1 s |
| `multi-query-5-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,027 | 1,249 | 778 | 8,039 | 0 | 0.001206 | 383.4 s |
| `multi-query-5-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 53,886 (10,688 cached) | 12,523 | 0.007924 | 164.2 s |
| `hyde-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 21,297 | 0 | 0.003195 | 123.5 s |
| `hyde-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 51,616 (10,122 cached) | 23,575 | 0.013383 | 273.7 s |
| `hyde+original-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `hyde+original-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |
| `step-back-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,127 | 169 | 3,611 | 0 | 0.000542 | 103.8 s |
| `step-back-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 54,463 (11,136 cached) | 5,190 | 0.004266 | 125.3 s |

## Effective configurations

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

<details><summary><code>multi-query-3-dense</code></summary>

```json
{
  "name": "multi-query-3-dense",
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
      "count": 3,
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

<details><summary><code>hyde-dense</code></summary>

```json
{
  "name": "hyde-dense",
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

<details><summary><code>step-back-dense</code></summary>

```json
{
  "name": "step-back-dense",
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
      "method": "step-back",
      "profile": "deepseek-flash",
      "prompt": "query-step-back.v1",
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

## Conclusion

Dev, dense only (no reranker). Every transformation writes English search texts with DeepSeek V4.1 Flash.

- No transformation is better inside the CI. HyDE + the question is the best (recall@5 +0.05 [−0.01, +0.12], MRR
  +0.03); HyDE, alone or with the question, loses multi-hop questions (0.94 → 0.75 at B2000) and gains on aggregation and cross-book; step-back is clearly worse (recall@10 −0.07
  [−0.12, −0.02], MRR −0.11): the general question finds the episode, not the asked detail.
- `rewrite` helps Swedish (+0.05 [+0.01, +0.10]) and nothing else: the translation into English, not the rewriting.
- Latency: 1.1 s (rewrite) to 2.1 s (HyDE) per query added; `hyde+original` shows ~1 ms because it reused the cached
  HyDE passages of the run before it. USD per 1000 queries: rewrite 0.02, multi-query 0.03–0.04, HyDE 0.07.
