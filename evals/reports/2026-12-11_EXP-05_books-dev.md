# EXP-05 — books-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `7488af1+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.1 s | 4.33 / 5.68 ms |
| `books-oracle` | dense; books oracle | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 1.53 / 7.05 ms |
| `books-vote` | dense; books vote 5 @0.6 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 2.15 / 2.87 ms |
| `books-vote-10-0.8` | dense; books vote 10 @0.8 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.80 / 2.63 ms |
| `books-router-deepseek` | dense; books router deepseek-flash book-router.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.60 / 2.67 ms |
| `dense-embeddinggemma` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.35 / 0.68 ms |
| `books-oracle-embeddinggemma` | dense; books oracle | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.60 / 1.02 ms |
| `books-vote-embeddinggemma` | dense; books vote 5 @0.6 | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.02 / 1.67 ms |
| `books-router-deepseek-embeddinggemma` | dense; books router deepseek-flash book-router.v1 | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.03 / 1.85 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `dense` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,102 |
| `books-oracle` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,122 |
| `books-vote` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,122 |
| `books-vote-10-0.8` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,109 |
| `books-router-deepseek` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,120 |
| `dense-embeddinggemma` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `books-oracle-embeddinggemma` | 0.70 [0.59, 0.80] | 0.74 [0.66, 0.83] | 0.69 [0.58, 0.79] | 0.67 [0.57, 0.77] | 0.75 [0.66, 0.83] | 0.59 [0.50, 0.69] | 2,099 |
| `books-vote-embeddinggemma` | 0.63 [0.53, 0.72] | 0.67 [0.58, 0.75] | 0.62 [0.52, 0.72] | 0.60 [0.51, 0.69] | 0.68 [0.59, 0.76] | 0.54 [0.45, 0.63] | 2,082 |
| `books-router-deepseek-embeddinggemma` | 0.70 [0.59, 0.80] | 0.74 [0.66, 0.83] | 0.69 [0.58, 0.79] | 0.67 [0.57, 0.77] | 0.75 [0.66, 0.83] | 0.59 [0.50, 0.69] | 2,098 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,102 | 4,224 | 0.008 |
| `books-oracle` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 638 | 1,056 | 2,122 | 4,261 | 0.008 |
| `books-vote` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 638 | 1,056 | 2,122 | 4,261 | 0.008 |
| `books-vote-10-0.8` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 638 | 1,054 | 2,109 | 4,245 | 0.008 |
| `books-router-deepseek` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 638 | 1,057 | 2,120 | 4,254 | 0.008 |
| `dense-embeddinggemma` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `books-oracle-embeddinggemma` | 0.42 | 0.60 | 0.70 | 0.74 | 0.84 | 0.37 | 0.55 | 0.64 | 0.69 | 0.80 | 0.56 | 0.67 | 0.70 | 0.75 | 0.80 | 0.83 | 0.59 | 208 | 623 | 1,046 | 2,099 | 4,199 | 0.007 |
| `books-vote-embeddinggemma` | 0.38 | 0.53 | 0.63 | 0.67 | 0.76 | 0.33 | 0.48 | 0.58 | 0.62 | 0.73 | 0.49 | 0.60 | 0.63 | 0.68 | 0.72 | 0.76 | 0.54 | 203 | 612 | 1,032 | 2,082 | 4,163 | 0.006 |
| `books-router-deepseek-embeddinggemma` | 0.42 | 0.60 | 0.70 | 0.74 | 0.84 | 0.37 | 0.55 | 0.64 | 0.69 | 0.80 | 0.56 | 0.67 | 0.70 | 0.75 | 0.80 | 0.83 | 0.59 | 208 | 625 | 1,047 | 2,098 | 4,197 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `dense` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `books-oracle` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `books-vote` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `books-vote-10-0.8` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `books-router-deepseek` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `dense-embeddinggemma` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `books-oracle-embeddinggemma` | 0.56 | 0.67 | 0.70 | 0.75 | 0.80 | 0.83 | ≈ 10 |
| `books-vote-embeddinggemma` | 0.49 | 0.60 | 0.63 | 0.68 | 0.72 | 0.76 | ≈ 10 |
| `books-router-deepseek-embeddinggemma` | 0.56 | 0.67 | 0.70 | 0.75 | 0.80 | 0.83 | ≈ 10 |

## Paired comparison with `dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `books-oracle` | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `books-vote` | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `books-vote-10-0.8` | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `books-router-deepseek` | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `dense-embeddinggemma` | -0.13 [-0.19, -0.06] worse | -0.18 [-0.26, -0.11] worse | -0.19 [-0.29, -0.10] worse | -0.15 [-0.23, -0.08] worse | -0.16 [-0.24, -0.09] worse | -0.14 [-0.21, -0.07] worse |
| `books-oracle-embeddinggemma` | -0.11 [-0.18, -0.05] worse | -0.17 [-0.24, -0.10] worse | -0.18 [-0.27, -0.09] worse | -0.13 [-0.21, -0.06] worse | -0.15 [-0.22, -0.08] worse | -0.12 [-0.19, -0.05] worse |
| `books-vote-embeddinggemma` | -0.18 [-0.26, -0.11] worse | -0.24 [-0.31, -0.16] worse | -0.25 [-0.34, -0.16] worse | -0.20 [-0.28, -0.12] worse | -0.22 [-0.30, -0.15] worse | -0.17 [-0.26, -0.10] worse |
| `books-router-deepseek-embeddinggemma` | -0.11 [-0.18, -0.05] worse | -0.17 [-0.24, -0.10] worse | -0.18 [-0.27, -0.09] worse | -0.13 [-0.21, -0.06] worse | -0.15 [-0.22, -0.08] worse | -0.12 [-0.19, -0.05] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `books-oracle` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `books-oracle` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `books-oracle` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `books-vote` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `books-vote` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `books-vote` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `books-vote-10-0.8` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `books-vote-10-0.8` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `books-vote-10-0.8` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `books-router-deepseek` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `books-router-deepseek` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `books-router-deepseek` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `dense-embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `dense-embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `dense-embeddinggemma` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `books-oracle-embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `books-oracle-embeddinggemma` | ru | 0.74 [0.64, 0.84] | 0.81 [0.72, 0.90] | 0.76 [0.65, 0.87] | 0.72 [0.61, 0.83] | 0.81 [0.72, 0.90] | 0.63 [0.52, 0.73] |
| `books-oracle-embeddinggemma` | sv | 0.63 [0.51, 0.75] | 0.66 [0.54, 0.77] | 0.60 [0.47, 0.73] | 0.62 [0.51, 0.74] | 0.66 [0.54, 0.77] | 0.51 [0.40, 0.62] |
| `books-vote-embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `books-vote-embeddinggemma` | ru | 0.67 [0.55, 0.78] | 0.74 [0.63, 0.85] | 0.69 [0.56, 0.80] | 0.65 [0.53, 0.76] | 0.74 [0.63, 0.85] | 0.57 [0.47, 0.69] |
| `books-vote-embeddinggemma` | sv | 0.50 [0.37, 0.62] | 0.52 [0.39, 0.65] | 0.47 [0.33, 0.60] | 0.49 [0.36, 0.61] | 0.52 [0.39, 0.65] | 0.40 [0.29, 0.51] |
| `books-router-deepseek-embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `books-router-deepseek-embeddinggemma` | ru | 0.74 [0.64, 0.84] | 0.81 [0.72, 0.90] | 0.76 [0.65, 0.87] | 0.72 [0.61, 0.83] | 0.81 [0.72, 0.90] | 0.63 [0.52, 0.73] |
| `books-router-deepseek-embeddinggemma` | sv | 0.63 [0.51, 0.75] | 0.66 [0.54, 0.77] | 0.60 [0.47, 0.73] | 0.62 [0.51, 0.74] | 0.66 [0.54, 0.77] | 0.51 [0.40, 0.62] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `books-oracle-embeddinggemma` | 0.81 [0.64, 0.94] | 0.73 [0.53, 0.93] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `books-vote-embeddinggemma` | 0.72 [0.57, 0.85] | 0.60 [0.40, 0.80] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 0.89 [0.78, 1.00] | 0.61 [0.33, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.81 [0.64, 0.94] | 0.73 [0.53, 0.93] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `dense-embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `books-oracle-embeddinggemma` | 0.80 [0.63, 0.93] | 0.73 [0.53, 0.93] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `books-vote-embeddinggemma` | 0.72 [0.57, 0.85] | 0.60 [0.40, 0.80] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 0.89 [0.78, 1.00] | 0.44 [0.00, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.80 [0.63, 0.93] | 0.73 [0.53, 0.93] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-oracle-embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-vote-embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle-embeddinggemma` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-embeddinggemma` | 0.75 [0.55, 0.90] | 0.70 [0.40, 0.90] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-oracle-embeddinggemma` | 0.78 [0.58, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-vote-embeddinggemma` | 0.60 [0.40, 0.80] | 0.40 [0.10, 0.70] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 0.67 [0.33, 1.00] | 0.50 [0.00, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.78 [0.58, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-oracle-embeddinggemma` | 0.77 [0.60, 0.92] | 0.63 [0.37, 0.87] | 0.36 [0.12, 0.63] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `books-vote-embeddinggemma` | 0.68 [0.53, 0.82] | 0.50 [0.30, 0.73] | 0.36 [0.12, 0.63] | 0.69 [0.50, 0.89] | 0.89 [0.78, 1.00] | 0.50 [0.00, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.77 [0.60, 0.92] | 0.63 [0.37, 0.87] | 0.36 [0.12, 0.63] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-oracle` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-vote-10-0.8` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `books-router-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `books-oracle-embeddinggemma` | 0.81 [0.64, 0.94] | 0.73 [0.53, 0.93] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `books-vote-embeddinggemma` | 0.72 [0.57, 0.85] | 0.60 [0.40, 0.80] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 0.89 [0.78, 1.00] | 0.61 [0.33, 1.00] |
| `books-router-deepseek-embeddinggemma` | 0.81 [0.64, 0.94] | 0.73 [0.53, 0.93] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-oracle` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-vote` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-vote-10-0.8` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-router-deepseek` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `dense-embeddinggemma` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `books-oracle-embeddinggemma` | 0.75 [0.59, 0.88] | 0.95 [0.85, 1.00] | 0.54 [0.36, 0.71] |
| `books-vote-embeddinggemma` | 0.64 [0.50, 0.77] | 0.85 [0.75, 0.93] | 0.54 [0.36, 0.71] |
| `books-router-deepseek-embeddinggemma` | 0.75 [0.59, 0.88] | 0.95 [0.85, 1.00] | 0.54 [0.36, 0.71] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `books-oracle` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `books-vote` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `books-vote-10-0.8` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `books-router-deepseek` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `dense-embeddinggemma` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `books-oracle-embeddinggemma` | 0.71 [0.54, 0.85] | 0.88 [0.75, 1.00] | 0.41 [0.22, 0.63] |
| `books-vote-embeddinggemma` | 0.61 [0.46, 0.75] | 0.78 [0.65, 0.90] | 0.41 [0.22, 0.63] |
| `books-router-deepseek-embeddinggemma` | 0.71 [0.54, 0.85] | 0.88 [0.75, 1.00] | 0.41 [0.22, 0.63] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-oracle` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-vote` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-vote-10-0.8` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `books-router-deepseek` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `dense-embeddinggemma` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `books-oracle-embeddinggemma` | 0.76 [0.60, 0.88] | 0.95 [0.85, 1.00] | 0.54 [0.36, 0.71] |
| `books-vote-embeddinggemma` | 0.65 [0.51, 0.78] | 0.85 [0.75, 0.93] | 0.54 [0.36, 0.71] |
| `books-router-deepseek-embeddinggemma` | 0.76 [0.60, 0.88] | 0.95 [0.85, 1.00] | 0.54 [0.36, 0.71] |

## Book routing

Answerable queries. Right: searched exactly the book(s) of the evidence; all: searched all books (fallback); wrong: an evidence book was excluded, so its evidence cannot be found.

| Run | Language | Queries | Right | All books | Wrong |
|---|---|---:|---:|---:|---:|
| `books-oracle` | all | 165 | 100 % | 0 % | 0 % |
| `books-oracle` | en | 55 | 100 % | 0 % | 0 % |
| `books-oracle` | ru | 55 | 100 % | 0 % | 0 % |
| `books-oracle` | sv | 55 | 100 % | 0 % | 0 % |
| `books-vote` | all | 165 | 100 % | 0 % | 0 % |
| `books-vote` | en | 55 | 100 % | 0 % | 0 % |
| `books-vote` | ru | 55 | 100 % | 0 % | 0 % |
| `books-vote` | sv | 55 | 100 % | 0 % | 0 % |
| `books-vote-10-0.8` | all | 165 | 93 % | 7 % | 0 % |
| `books-vote-10-0.8` | en | 55 | 98 % | 2 % | 0 % |
| `books-vote-10-0.8` | ru | 55 | 91 % | 9 % | 0 % |
| `books-vote-10-0.8` | sv | 55 | 91 % | 9 % | 0 % |
| `books-router-deepseek` | all | 165 | 96 % | 4 % | 0 % |
| `books-router-deepseek` | en | 55 | 98 % | 2 % | 0 % |
| `books-router-deepseek` | ru | 55 | 96 % | 4 % | 0 % |
| `books-router-deepseek` | sv | 55 | 95 % | 5 % | 0 % |
| `books-oracle-embeddinggemma` | all | 165 | 100 % | 0 % | 0 % |
| `books-oracle-embeddinggemma` | en | 55 | 100 % | 0 % | 0 % |
| `books-oracle-embeddinggemma` | ru | 55 | 100 % | 0 % | 0 % |
| `books-oracle-embeddinggemma` | sv | 55 | 100 % | 0 % | 0 % |
| `books-vote-embeddinggemma` | all | 165 | 92 % | 0 % | 8 % |
| `books-vote-embeddinggemma` | en | 55 | 100 % | 0 % | 0 % |
| `books-vote-embeddinggemma` | ru | 55 | 93 % | 0 % | 7 % |
| `books-vote-embeddinggemma` | sv | 55 | 82 % | 0 % | 18 % |
| `books-router-deepseek-embeddinggemma` | all | 165 | 96 % | 4 % | 0 % |
| `books-router-deepseek-embeddinggemma` | en | 55 | 98 % | 2 % | 0 % |
| `books-router-deepseek-embeddinggemma` | ru | 55 | 96 % | 4 % | 0 % |
| `books-router-deepseek-embeddinggemma` | sv | 55 | 95 % | 5 % | 0 % |

Wrong routes (first 20):

- `books-vote-embeddinggemma` oz-002/sv (fact) → jungle-book, evidence in oz: Varför fortsatte Plåtmannens egen yxa att hugga av honom kroppsdelar?
- `books-vote-embeddinggemma` oz-005/sv (fact) → jungle-book, evidence in oz: Hur räddade Plåtmannen fältmössens drottning?
- `books-vote-embeddinggemma` oz-015/ru (fact) → jungle-book, evidence in oz: Как путешественникам в итоге удалось преодолеть холм Молотоголовых?
- `books-vote-embeddinggemma` oz-026/ru (paraphrase) → jungle-book, evidence in oz: Что сбило спутников с пути, когда они возвращались с запада?
- `books-vote-embeddinggemma` oz-026/sv (paraphrase) → jungle-book, evidence in oz: Vad fick följeslagarna att gå vilse när de gick tillbaka från väster?
- `books-vote-embeddinggemma` oz-027/sv (paraphrase) → jungle-book, evidence in oz: Varför kunde den goda gamla häxan inte befria de små blå människorna själv?
- `books-vote-embeddinggemma` oz-028/ru (paraphrase) → jungle-book, evidence in oz: Чего, по словам соломенного чучела, оно единственно боится?
- `books-vote-embeddinggemma` oz-028/sv (paraphrase) → jungle-book, evidence in oz: Vad är det enda som halmmannen säger att han är rädd för?
- `books-vote-embeddinggemma` alice-012/ru (fact) → jungle-book, evidence in alice: Что сделали с морской свинкой, которая ликовала во время процесса?
- `books-vote-embeddinggemma` alice-013/sv (fact) → jungle-book, evidence in alice: Vilket budskap kom fiskbetjänten med till Hertiginnan?
- `books-vote-embeddinggemma` alice-016/sv (fact) → jungle-book, evidence in alice: Vem föreslog Caucus-racet och varför?
- `books-vote-embeddinggemma` alice-038/sv (detail) → jungle-book, evidence in alice: Hur många timmar av lektioner hade Falska sköldpaddan den första dagen?
- `books-vote-embeddinggemma` alice-039/sv (detail) → oz, evidence in alice: Vad hette de tre systrarna i Sjusovarens berättelse?
- `books-vote-embeddinggemma` alice-044/sv (cross-book) → jungle-book, evidence in alice: Vem beordrar avrättningar i berättelsen?

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | route | embed | search | total |
|---|---:|---:|---:|---:|
| `dense` | — | 0.47 / 0.68 | 3.91 / 5.05 | 4.33 / 5.68 |
| `books-oracle` | 0.01 / 0.02 | 0.44 / 0.62 | 1.02 / 6.38 | 1.53 / 7.05 |
| `books-vote` | 1.06 / 1.42 | 0.26 / 0.48 | 0.83 / 1.04 | 2.15 / 2.87 |
| `books-vote-10-0.8` | 0.86 / 1.29 | 0.21 / 0.41 | 0.71 / 0.99 | 1.80 / 2.63 |
| `books-router-deepseek` | 0.58 / 1.32 | 0.27 / 0.48 | 0.72 / 0.97 | 1.60 / 2.67 |
| `dense-embeddinggemma` | — | 0.19 / 0.37 | 0.17 / 0.32 | 0.35 / 0.68 |
| `books-oracle-embeddinggemma` | 0.00 / 0.01 | 0.23 / 0.47 | 0.36 / 0.54 | 0.60 / 1.02 |
| `books-vote-embeddinggemma` | 0.48 / 0.82 | 0.14 / 0.31 | 0.39 / 0.53 | 1.02 / 1.67 |
| `books-router-deepseek-embeddinggemma` | 0.42 / 0.95 | 0.22 / 0.43 | 0.40 / 0.57 | 1.03 / 1.85 |

## Failures

### Worst questions of `dense`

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

### Largest losses of `books-oracle` against `dense`

None: no question has a lower recall@10.

### Largest losses of `books-vote` against `dense`

None: no question has a lower recall@10.

### Largest losses of `books-vote-10-0.8` against `dense`

None: no question has a lower recall@10.

### Largest losses of `books-router-deepseek` against `dense`

None: no question has a lower recall@10.

### Largest losses of `dense-embeddinggemma` against `dense`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 25, sv 55  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 14, sv 58  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `oz/en/c12#025` “The next morning the soldier with the green whiskers led the Lion to the great Throne Room and bade him enter the presence of Oz.  The Lion at once passed throu…”
- `oz/en/c22#003` “As he spoke several of the beasts caught sight of him, and at once the great assemblage hushed as if by magic. The biggest of the tigers came up to the Lion and…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 9, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 22, ru 8, sv 95  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 9, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 22, ru 62, sv 20  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#002` “Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. Their house was small, for …”
- `oz/en/c02#009` “Hour after hour passed away, and slowly Dorothy got over her fright; but she felt quite lonely, and the wind shrieked so loudly all about her that she nearly be…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

### Largest losses of `books-oracle-embeddinggemma` against `dense`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 25, sv 55  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 9, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 8, sv 44  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 9, sv 50  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c01#039` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”
- `jungle-book/en/c03#025` “Baloo clasped his paws over his ears and rolled to and fro moaning.  “At least he gave me all the Words correctly a little time ago,” said Bagheera impatiently.…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 9, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 22, ru 62, sv 20  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#002` “Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. Their house was small, for …”
- `oz/en/c02#009` “Hour after hour passed away, and slowly Dorothy got over her fright; but she felt quite lonely, and the wind shrieked so loudly all about her that she nearly be…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

### Largest losses of `books-vote-embeddinggemma` against `dense`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 25, sv 55  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 9, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 8, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 9, sv 50  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c01#039` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”
- `jungle-book/en/c03#025` “Baloo clasped his paws over his ears and rolled to and fro moaning.  “At least he gave me all the Words correctly a little time ago,” said Bagheera impatiently.…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 9, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c13#002` ““Oh, that is different,” said the Guardian of the Gates. “No one has ever destroyed her before, so I naturally thought she would make slaves of you, as she has …”
- `oz/en/c14#008` ““And I shall get back to Kansas,” cried Dorothy, clapping her hands. “Oh, let us start for the Emerald City tomorrow!”  This they decided to do. The next day th…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c08#008` ““What are the Kalidahs?” asked the girl.  “They are monstrous beasts with bodies like bears and heads like tigers,” replied the Lion, “and with claws so long an…”
- `oz/en/c16#017` ““Can’t you give me brains?” asked the Scarecrow.  “You don’t need them. You are learning something every day. A baby has brains, but it doesn’t know much. Exper…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

### Largest losses of `books-router-deepseek-embeddinggemma` against `dense`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 25, sv 55  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 9, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 8, sv 44  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 9, sv 50  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c01#039` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”
- `jungle-book/en/c03#025` “Baloo clasped his paws over his ears and rolled to and fro moaning.  “At least he gave me all the Words correctly a little time ago,” said Bagheera impatiently.…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 9, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 22, ru 62, sv 20  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#002` “Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. Their house was small, for …”
- `oz/en/c02#009` “Hour after hour passed away, and slowly Dorothy got over her fright; but she felt quite lonely, and the wind shrieked so loudly all about her that she nearly be…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-oracle` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-vote` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `books-vote-10-0.8` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |
| `dense-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-oracle-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-vote-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `books-router-deepseek-embeddinggemma` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |

## Effective configurations

<details><summary><code>dense</code></summary>

```json
{
  "name": "dense",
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

<details><summary><code>books-oracle</code></summary>

```json
{
  "name": "books-oracle",
  "description": "Upper bound: search only the book(s) of the evidence.",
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
      "filter": "oracle"
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>books-vote</code></summary>

```json
{
  "name": "books-vote",
  "description": "Search only the book of the top 5 hits when it has at least 60% of them.",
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
      "filter": "vote",
      "votes": 5,
      "share": 0.6
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>books-vote-10-0.8</code></summary>

```json
{
  "name": "books-vote-10-0.8",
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
    "books": {
      "filter": "vote",
      "votes": 10,
      "share": 0.8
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

<details><summary><code>dense-embeddinggemma</code></summary>

```json
{
  "name": "dense-embeddinggemma",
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
    "embedding": "embeddinggemma",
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

<details><summary><code>books-oracle-embeddinggemma</code></summary>

```json
{
  "name": "books-oracle-embeddinggemma",
  "description": "Upper bound: search only the book(s) of the evidence.",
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
    "embedding": "embeddinggemma",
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
      "filter": "oracle"
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>books-vote-embeddinggemma</code></summary>

```json
{
  "name": "books-vote-embeddinggemma",
  "description": "Search only the book of the top 5 hits when it has at least 60% of them.",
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
    "embedding": "embeddinggemma",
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
      "filter": "vote",
      "votes": 5,
      "share": 0.6
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>books-router-deepseek-embeddinggemma</code></summary>

```json
{
  "name": "books-router-deepseek-embeddinggemma",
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
    "embedding": "embeddinggemma",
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

All languages, dev; dense retrieval with Gemini and with EmbeddingGemma.

- **Book routing adds nothing with Gemini**: the oracle filter (the evidence's book) gives identical metrics; Gemini never
  ranks another book's passages above the evidence here. With EmbeddingGemma the oracle gains +0.02 recall@B2000, inside
  the CI.
- The **LLM router** (DeepSeek V4.1 Flash, `book-router.v1`) routes 96% of answerable queries to the right book, 4% to
  all books, none to a wrong book; it costs one chat call (~0.4 s, ~270 input tokens: $0.014 per 1000 queries).
- **Voting** by the top 5 hits is 100% right with Gemini (it only repeats what the retriever already ranks first) but
  routes 8% of EmbeddingGemma's queries to a wrong book (18% of Swedish ones) and loses 0.05 recall@B2000.
- Hypothesis "routing gains little on English but matters for `cross-book`": gains nothing at all, also on `cross-book`
  questions (they name no book, but their content identifies it).
- Decision: no book filter in the baseline.
