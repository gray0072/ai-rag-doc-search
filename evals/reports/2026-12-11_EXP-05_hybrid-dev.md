# EXP-05 — hybrid-dev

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
| `dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.0 s | 4.59 / 5.74 ms |
| `bm25` | bm25 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 0.10 / 0.16 ms |
| `hybrid` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 1.05 / 1.61 ms |
| `hybrid-rrf-k10` | hybrid rrf k10 w0.5 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.95 / 1.33 ms |
| `hybrid-rrf-n20` | hybrid rrf k60 w0.5 n20 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.79 / 1.16 ms |
| `hybrid-rrf-w0.8` | hybrid rrf k60 w0.8 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 0.94 / 1.37 ms |
| `hybrid-weighted` | hybrid weighted w0.5 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.91 / 1.34 ms |
| `hybrid-weighted-w0.7` | hybrid weighted w0.7 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.87 / 1.28 ms |
| `dense-embeddinggemma` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.33 / 0.59 ms |
| `hybrid-embeddinggemma` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.42 / 0.86 ms |
| `hybrid-weighted-embeddinggemma` | hybrid weighted w0.5 n50 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.44 / 0.72 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `dense` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,102 |
| `bm25` | 0.26 [0.20, 0.31] | 0.30 [0.25, 0.35] | 0.28 [0.22, 0.34] | 0.25 [0.20, 0.30] | 0.29 [0.24, 0.35] | 0.20 [0.16, 0.25] | 1,204 |
| `hybrid` | 0.73 [0.65, 0.81] | 0.83 [0.76, 0.89] | 0.78 [0.70, 0.86] | 0.68 [0.59, 0.77] | 0.82 [0.75, 0.88] | 0.62 [0.54, 0.71] | 2,112 |
| `hybrid-rrf-k10` | 0.78 [0.69, 0.86] | 0.85 [0.77, 0.91] | 0.81 [0.72, 0.89] | 0.74 [0.65, 0.83] | 0.84 [0.76, 0.91] | 0.66 [0.57, 0.74] | 2,098 |
| `hybrid-rrf-n20` | 0.75 [0.68, 0.83] | 0.84 [0.77, 0.91] | 0.80 [0.72, 0.88] | 0.72 [0.63, 0.80] | 0.83 [0.75, 0.90] | 0.65 [0.57, 0.74] | 2,098 |
| `hybrid-rrf-w0.8` | 0.78 [0.70, 0.86] | 0.87 [0.81, 0.93] | 0.84 [0.75, 0.92] | 0.77 [0.68, 0.85] | 0.86 [0.79, 0.92] | 0.68 [0.60, 0.77] | 2,105 |
| `hybrid-weighted` | 0.78 [0.69, 0.86] | 0.86 [0.79, 0.93] | 0.82 [0.73, 0.90] | 0.75 [0.66, 0.84] | 0.85 [0.77, 0.91] | 0.68 [0.60, 0.77] | 2,099 |
| `hybrid-weighted-w0.7` | 0.80 [0.72, 0.88] | 0.89 [0.82, 0.95] | 0.85 [0.76, 0.93] | 0.77 [0.68, 0.85] | 0.87 [0.80, 0.94] | 0.71 [0.63, 0.80] | 2,101 |
| `dense-embeddinggemma` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `hybrid-embeddinggemma` | 0.61 [0.52, 0.70] | 0.71 [0.63, 0.79] | 0.67 [0.58, 0.76] | 0.57 [0.47, 0.66] | 0.70 [0.61, 0.79] | 0.53 [0.44, 0.62] | 2,098 |
| `hybrid-weighted-embeddinggemma` | 0.65 [0.55, 0.74] | 0.74 [0.65, 0.82] | 0.69 [0.59, 0.79] | 0.62 [0.52, 0.71] | 0.73 [0.64, 0.82] | 0.55 [0.46, 0.64] | 2,087 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,102 | 4,224 | 0.008 |
| `bm25` | 0.13 | 0.22 | 0.26 | 0.30 | 0.32 | 0.12 | 0.20 | 0.24 | 0.28 | 0.30 | 0.18 | 0.25 | 0.27 | 0.29 | 0.30 | 0.32 | 0.20 | 127 | 370 | 605 | 1,204 | 2,358 | 0.003 |
| `hybrid` | 0.43 | 0.61 | 0.73 | 0.83 | 0.91 | 0.38 | 0.55 | 0.68 | 0.78 | 0.88 | 0.58 | 0.68 | 0.77 | 0.82 | 0.86 | 0.90 | 0.62 | 211 | 636 | 1,053 | 2,112 | 4,237 | 0.007 |
| `hybrid-rrf-k10` | 0.46 | 0.66 | 0.78 | 0.85 | 0.94 | 0.41 | 0.59 | 0.72 | 0.81 | 0.91 | 0.61 | 0.74 | 0.80 | 0.84 | 0.89 | 0.92 | 0.66 | 211 | 633 | 1,050 | 2,098 | 4,233 | 0.008 |
| `hybrid-rrf-n20` | 0.46 | 0.66 | 0.75 | 0.84 | 0.94 | 0.41 | 0.58 | 0.70 | 0.80 | 0.91 | 0.60 | 0.72 | 0.80 | 0.83 | 0.89 | 0.93 | 0.65 | 212 | 634 | 1,048 | 2,098 | 4,223 | 0.008 |
| `hybrid-rrf-w0.8` | 0.49 | 0.70 | 0.78 | 0.87 | 0.96 | 0.43 | 0.62 | 0.72 | 0.84 | 0.93 | 0.63 | 0.77 | 0.83 | 0.86 | 0.90 | 0.95 | 0.68 | 211 | 638 | 1,047 | 2,105 | 4,228 | 0.008 |
| `hybrid-weighted` | 0.49 | 0.69 | 0.78 | 0.86 | 0.94 | 0.44 | 0.61 | 0.72 | 0.82 | 0.90 | 0.62 | 0.75 | 0.80 | 0.85 | 0.89 | 0.93 | 0.68 | 211 | 632 | 1,051 | 2,099 | 4,236 | 0.008 |
| `hybrid-weighted-w0.7` | 0.52 | 0.71 | 0.80 | 0.89 | 0.96 | 0.45 | 0.64 | 0.73 | 0.85 | 0.94 | 0.66 | 0.77 | 0.83 | 0.87 | 0.92 | 0.96 | 0.71 | 211 | 638 | 1,050 | 2,101 | 4,226 | 0.008 |
| `dense-embeddinggemma` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `hybrid-embeddinggemma` | 0.36 | 0.51 | 0.61 | 0.71 | 0.79 | 0.32 | 0.46 | 0.56 | 0.67 | 0.76 | 0.47 | 0.57 | 0.64 | 0.70 | 0.75 | 0.79 | 0.53 | 207 | 624 | 1,051 | 2,098 | 4,169 | 0.006 |
| `hybrid-weighted-embeddinggemma` | 0.38 | 0.55 | 0.65 | 0.74 | 0.80 | 0.33 | 0.49 | 0.60 | 0.69 | 0.76 | 0.51 | 0.62 | 0.68 | 0.73 | 0.78 | 0.80 | 0.55 | 207 | 622 | 1,050 | 2,087 | 4,160 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `dense` | 0.65 | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `bm25` | 0.18 | 0.25 | 0.27 | 0.29 | 0.30 | 0.32 | ≈ 10 |
| `hybrid` | 0.58 | 0.68 | 0.77 | 0.82 | 0.86 | 0.90 | ≈ 10 |
| `hybrid-rrf-k10` | 0.61 | 0.74 | 0.80 | 0.84 | 0.89 | 0.92 | ≈ 10 |
| `hybrid-rrf-n20` | 0.60 | 0.72 | 0.80 | 0.83 | 0.89 | 0.93 | ≈ 10 |
| `hybrid-rrf-w0.8` | 0.63 | 0.77 | 0.83 | 0.86 | 0.90 | 0.95 | ≈ 10 |
| `hybrid-weighted` | 0.62 | 0.75 | 0.80 | 0.85 | 0.89 | 0.93 | ≈ 10 |
| `hybrid-weighted-w0.7` | **0.66** | 0.77 | 0.83 | 0.87 | 0.92 | 0.96 | ≈ 10 |
| `dense-embeddinggemma` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `hybrid-embeddinggemma` | 0.47 | 0.57 | 0.64 | 0.70 | 0.75 | 0.79 | ≈ 10 |
| `hybrid-weighted-embeddinggemma` | 0.51 | 0.62 | 0.68 | 0.73 | 0.78 | 0.80 | ≈ 10 |

## Paired comparison with `dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `bm25` | -0.55 [-0.63, -0.47] worse | -0.61 [-0.68, -0.54] worse | -0.59 [-0.67, -0.52] worse | -0.55 [-0.64, -0.47] worse | -0.60 [-0.67, -0.53] worse | -0.51 [-0.59, -0.42] worse |
| `hybrid` | -0.08 [-0.13, -0.03] worse | -0.08 [-0.13, -0.04] worse | -0.09 [-0.15, -0.04] worse | -0.12 [-0.18, -0.07] worse | -0.08 [-0.12, -0.03] worse | -0.09 [-0.13, -0.05] worse |
| `hybrid-rrf-k10` | -0.03 [-0.07, +0.01] no difference | -0.06 [-0.11, -0.02] worse | -0.07 [-0.12, -0.02] worse | -0.06 [-0.11, -0.02] worse | -0.06 [-0.10, -0.02] worse | -0.06 [-0.09, -0.02] worse |
| `hybrid-rrf-n20` | -0.05 [-0.10, -0.01] worse | -0.07 [-0.11, -0.03] worse | -0.07 [-0.12, -0.02] worse | -0.09 [-0.14, -0.04] worse | -0.07 [-0.11, -0.03] worse | -0.06 [-0.09, -0.03] worse |
| `hybrid-rrf-w0.8` | -0.02 [-0.06, 0.00] worse | -0.04 [-0.07, 0.00] worse | -0.04 [-0.07, 0.00] worse | -0.03 [-0.07, +0.01] no difference | -0.04 [-0.07, 0.00] worse | -0.03 [-0.06, -0.01] worse |
| `hybrid-weighted` | -0.03 [-0.07, 0.00] no difference | -0.05 [-0.09, -0.01] worse | -0.05 [-0.10, -0.01] worse | -0.05 [-0.10, -0.01] worse | -0.05 [-0.09, -0.01] worse | -0.03 [-0.06, 0.00] worse |
| `hybrid-weighted-w0.7` | -0.01 [-0.03, +0.01] no difference | -0.02 [-0.05, +0.01] no difference | -0.02 [-0.06, +0.01] no difference | -0.03 [-0.06, -0.01] worse | -0.02 [-0.05, +0.01] no difference | 0.00 [-0.02, +0.02] no difference |
| `dense-embeddinggemma` | -0.13 [-0.19, -0.06] worse | -0.18 [-0.26, -0.11] worse | -0.19 [-0.29, -0.10] worse | -0.15 [-0.23, -0.08] worse | -0.16 [-0.24, -0.09] worse | -0.14 [-0.21, -0.07] worse |
| `hybrid-embeddinggemma` | -0.19 [-0.26, -0.13] worse | -0.20 [-0.27, -0.12] worse | -0.21 [-0.29, -0.12] worse | -0.23 [-0.31, -0.16] worse | -0.20 [-0.28, -0.12] worse | -0.18 [-0.26, -0.12] worse |
| `hybrid-weighted-embeddinggemma` | -0.15 [-0.22, -0.09] worse | -0.17 [-0.25, -0.10] worse | -0.18 [-0.27, -0.10] worse | -0.19 [-0.26, -0.12] worse | -0.16 [-0.24, -0.09] worse | -0.16 [-0.24, -0.09] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `bm25` | en | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.74] | 0.73 [0.61, 0.82] | 0.53 [0.42, 0.64] |
| `bm25` | ru | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | sv | 0.13 [0.05, 0.22] | 0.15 [0.07, 0.25] | 0.15 [0.05, 0.24] | 0.13 [0.05, 0.22] | 0.15 [0.07, 0.25] | 0.08 [0.03, 0.14] |
| `hybrid` | en | 0.77 [0.66, 0.86] | 0.80 [0.70, 0.89] | 0.73 [0.60, 0.84] | 0.70 [0.58, 0.80] | 0.79 [0.70, 0.88] | 0.64 [0.54, 0.74] |
| `hybrid` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid` | sv | 0.61 [0.49, 0.73] | 0.76 [0.65, 0.86] | 0.73 [0.60, 0.84] | 0.54 [0.42, 0.67] | 0.75 [0.65, 0.85] | 0.49 [0.38, 0.60] |
| `hybrid-rrf-k10` | en | 0.78 [0.68, 0.88] | 0.81 [0.71, 0.90] | 0.76 [0.65, 0.87] | 0.75 [0.65, 0.85] | 0.81 [0.71, 0.90] | 0.66 [0.57, 0.75] |
| `hybrid-rrf-k10` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid-rrf-k10` | sv | 0.74 [0.63, 0.84] | 0.80 [0.70, 0.90] | 0.76 [0.64, 0.87] | 0.67 [0.56, 0.79] | 0.80 [0.70, 0.89] | 0.57 [0.47, 0.67] |
| `hybrid-rrf-n20` | en | 0.77 [0.66, 0.86] | 0.82 [0.73, 0.90] | 0.76 [0.65, 0.87] | 0.71 [0.60, 0.81] | 0.80 [0.71, 0.89] | 0.64 [0.55, 0.74] |
| `hybrid-rrf-n20` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid-rrf-n20` | sv | 0.68 [0.57, 0.79] | 0.78 [0.68, 0.88] | 0.75 [0.62, 0.85] | 0.63 [0.52, 0.75] | 0.78 [0.68, 0.88] | 0.58 [0.48, 0.68] |
| `hybrid-rrf-w0.8` | en | 0.77 [0.67, 0.87] | 0.83 [0.73, 0.92] | 0.80 [0.69, 0.89] | 0.79 [0.68, 0.88] | 0.83 [0.73, 0.91] | 0.70 [0.60, 0.80] |
| `hybrid-rrf-w0.8` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid-rrf-w0.8` | sv | 0.76 [0.65, 0.86] | 0.86 [0.77, 0.94] | 0.82 [0.71, 0.91] | 0.72 [0.61, 0.82] | 0.85 [0.76, 0.93] | 0.60 [0.51, 0.70] |
| `hybrid-weighted` | en | 0.77 [0.67, 0.87] | 0.86 [0.78, 0.93] | 0.80 [0.69, 0.89] | 0.74 [0.63, 0.84] | 0.84 [0.76, 0.92] | 0.68 [0.59, 0.77] |
| `hybrid-weighted` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid-weighted` | sv | 0.74 [0.63, 0.84] | 0.80 [0.69, 0.90] | 0.76 [0.64, 0.87] | 0.70 [0.59, 0.81] | 0.79 [0.69, 0.89] | 0.62 [0.52, 0.73] |
| `hybrid-weighted-w0.7` | en | 0.81 [0.71, 0.89] | 0.89 [0.81, 0.95] | 0.84 [0.75, 0.93] | 0.77 [0.67, 0.87] | 0.89 [0.81, 0.95] | 0.73 [0.64, 0.82] |
| `hybrid-weighted-w0.7` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.73 [0.64, 0.83] |
| `hybrid-weighted-w0.7` | sv | 0.77 [0.67, 0.87] | 0.86 [0.77, 0.94] | 0.82 [0.71, 0.91] | 0.73 [0.62, 0.84] | 0.83 [0.74, 0.92] | 0.66 [0.56, 0.76] |
| `dense-embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `dense-embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `dense-embeddinggemma` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `hybrid-embeddinggemma` | en | 0.68 [0.56, 0.78] | 0.80 [0.70, 0.89] | 0.76 [0.65, 0.87] | 0.64 [0.53, 0.75] | 0.78 [0.68, 0.88] | 0.63 [0.52, 0.74] |
| `hybrid-embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `hybrid-embeddinggemma` | sv | 0.46 [0.34, 0.58] | 0.56 [0.44, 0.67] | 0.51 [0.38, 0.64] | 0.40 [0.27, 0.53] | 0.53 [0.41, 0.65] | 0.35 [0.25, 0.46] |
| `hybrid-weighted-embeddinggemma` | en | 0.72 [0.61, 0.82] | 0.81 [0.71, 0.91] | 0.78 [0.67, 0.89] | 0.68 [0.57, 0.79] | 0.79 [0.68, 0.88] | 0.61 [0.51, 0.71] |
| `hybrid-weighted-embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `hybrid-weighted-embeddinggemma` | sv | 0.53 [0.40, 0.65] | 0.62 [0.50, 0.74] | 0.56 [0.44, 0.69] | 0.49 [0.36, 0.61] | 0.63 [0.51, 0.75] | 0.43 [0.33, 0.55] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.37 [0.28, 0.45] | 0.23 [0.13, 0.33] | 0.14 [0.06, 0.22] | 0.44 [0.25, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `hybrid` | 0.88 [0.77, 0.98] | 0.90 [0.80, 1.00] | 0.54 [0.37, 0.70] | 0.89 [0.72, 1.00] | 0.94 [0.83, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-rrf-k10` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.57 [0.35, 0.76] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-rrf-n20` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.57 [0.35, 0.76] | 0.89 [0.72, 1.00] | 0.94 [0.83, 1.00] | 0.89 [0.67, 1.00] |
| `hybrid-rrf-w0.8` | 0.92 [0.82, 1.00] | 0.90 [0.80, 1.00] | 0.64 [0.41, 0.83] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-weighted` | 0.92 [0.82, 1.00] | 0.90 [0.80, 1.00] | 0.59 [0.38, 0.78] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `hybrid-weighted-w0.7` | 0.92 [0.82, 1.00] | 0.93 [0.83, 1.00] | 0.69 [0.46, 0.89] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `dense-embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `hybrid-embeddinggemma` | 0.78 [0.67, 0.90] | 0.70 [0.50, 0.90] | 0.40 [0.19, 0.62] | 0.81 [0.64, 0.97] | 0.94 [0.83, 1.00] | 0.67 [0.33, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.83 [0.70, 0.95] | 0.70 [0.47, 0.90] | 0.41 [0.20, 0.66] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.33, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `bm25` | 0.37 [0.28, 0.45] | 0.23 [0.13, 0.33] | 0.07 [0.00, 0.17] | 0.39 [0.17, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `hybrid` | 0.88 [0.77, 0.98] | 0.90 [0.80, 1.00] | 0.37 [0.17, 0.57] | 0.83 [0.61, 1.00] | 0.94 [0.83, 1.00] | 0.67 [0.33, 1.00] |
| `hybrid-rrf-k10` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.40 [0.17, 0.63] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.33, 1.00] |
| `hybrid-rrf-n20` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.40 [0.17, 0.63] | 0.83 [0.61, 1.00] | 0.94 [0.83, 1.00] | 0.78 [0.33, 1.00] |
| `hybrid-rrf-w0.8` | 0.92 [0.82, 1.00] | 0.90 [0.80, 1.00] | 0.50 [0.27, 0.73] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.33, 1.00] |
| `hybrid-weighted` | 0.92 [0.82, 1.00] | 0.90 [0.80, 1.00] | 0.43 [0.20, 0.67] | 0.83 [0.61, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `hybrid-weighted-w0.7` | 0.92 [0.82, 1.00] | 0.93 [0.83, 1.00] | 0.50 [0.23, 0.77] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `dense-embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `hybrid-embeddinggemma` | 0.78 [0.67, 0.90] | 0.70 [0.50, 0.90] | 0.27 [0.07, 0.50] | 0.67 [0.33, 0.94] | 0.94 [0.83, 1.00] | 0.56 [0.33, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.83 [0.70, 0.95] | 0.70 [0.47, 0.90] | 0.30 [0.10, 0.50] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.56 [0.33, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `hybrid` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.49 [0.28, 0.71] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `hybrid-rrf-k10` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.53 [0.32, 0.76] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `hybrid-rrf-n20` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.53 [0.32, 0.76] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-rrf-w0.8` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.58 [0.34, 0.83] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `hybrid-weighted` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.63 [0.42, 0.83] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hybrid-weighted-w0.7` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.68 [0.47, 0.87] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `dense-embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `hybrid-embeddinggemma` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.47 [0.20, 0.72] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.45 [0.20, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `hybrid` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-k10` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-n20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-w0.8` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-weighted` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-weighted-w0.7` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.20 [0.05, 0.40] | 0.00 [0.00, 0.00] | 0.03 [0.00, 0.08] | 0.50 [0.17, 0.83] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `hybrid` | 0.75 [0.55, 0.95] | 1.00 [1.00, 1.00] | 0.42 [0.15, 0.68] | 0.83 [0.50, 1.00] | 0.83 [0.50, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-k10` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.47 [0.20, 0.72] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-n20` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.47 [0.20, 0.72] | 0.83 [0.50, 1.00] | 0.83 [0.50, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-rrf-w0.8` | 0.85 [0.70, 1.00] | 1.00 [1.00, 1.00] | 0.63 [0.35, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-weighted` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.44 [0.19, 0.70] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `hybrid-weighted-w0.7` | 0.85 [0.70, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `hybrid-embeddinggemma` | 0.60 [0.40, 0.85] | 0.60 [0.30, 0.90] | 0.22 [0.05, 0.43] | 0.67 [0.33, 0.92] | 0.83 [0.50, 1.00] | 0.50 [0.00, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.75 [0.55, 0.95] | 0.50 [0.20, 0.80] | 0.28 [0.09, 0.49] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.31 [0.21, 0.40] | 0.23 [0.13, 0.33] | 0.09 [0.02, 0.18] | 0.33 [0.22, 0.47] | 0.33 [0.17, 0.50] | 0.11 [0.00, 0.33] |
| `hybrid` | 0.75 [0.60, 0.87] | 0.67 [0.40, 0.93] | 0.33 [0.16, 0.48] | 0.83 [0.61, 0.97] | 0.94 [0.83, 1.00] | 0.56 [0.33, 0.67] |
| `hybrid-rrf-k10` | 0.87 [0.73, 0.97] | 0.67 [0.40, 0.93] | 0.38 [0.18, 0.58] | 0.83 [0.61, 0.97] | 0.94 [0.83, 1.00] | 0.72 [0.50, 1.00] |
| `hybrid-rrf-n20` | 0.80 [0.67, 0.92] | 0.67 [0.40, 0.93] | 0.38 [0.18, 0.58] | 0.83 [0.61, 0.97] | 0.94 [0.83, 1.00] | 0.72 [0.50, 1.00] |
| `hybrid-rrf-w0.8` | 0.88 [0.77, 0.98] | 0.70 [0.47, 0.93] | 0.46 [0.25, 0.68] | 0.81 [0.61, 0.97] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `hybrid-weighted` | 0.86 [0.73, 0.97] | 0.67 [0.40, 0.93] | 0.41 [0.20, 0.63] | 0.83 [0.61, 0.97] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `hybrid-weighted-w0.7` | 0.90 [0.78, 1.00] | 0.73 [0.50, 0.93] | 0.43 [0.22, 0.67] | 0.72 [0.56, 0.86] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `dense-embeddinggemma` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `hybrid-embeddinggemma` | 0.63 [0.47, 0.77] | 0.67 [0.43, 0.90] | 0.26 [0.09, 0.44] | 0.61 [0.44, 0.78] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.33] |
| `hybrid-weighted-embeddinggemma` | 0.68 [0.52, 0.83] | 0.67 [0.43, 0.90] | 0.28 [0.10, 0.48] | 0.61 [0.44, 0.78] | 0.94 [0.83, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.36 [0.28, 0.43] | 0.23 [0.13, 0.33] | 0.13 [0.06, 0.20] | 0.44 [0.25, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `hybrid` | 0.88 [0.77, 0.98] | 0.87 [0.70, 1.00] | 0.52 [0.35, 0.69] | 0.89 [0.72, 1.00] | 0.94 [0.83, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-rrf-k10` | 0.92 [0.82, 1.00] | 0.83 [0.63, 1.00] | 0.56 [0.35, 0.75] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-rrf-n20` | 0.92 [0.82, 1.00] | 0.83 [0.63, 1.00] | 0.56 [0.35, 0.75] | 0.89 [0.72, 1.00] | 0.94 [0.83, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-rrf-w0.8` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.61 [0.41, 0.80] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `hybrid-weighted` | 0.92 [0.82, 1.00] | 0.87 [0.70, 1.00] | 0.55 [0.34, 0.75] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `hybrid-weighted-w0.7` | 0.92 [0.82, 1.00] | 0.87 [0.63, 1.00] | 0.68 [0.44, 0.88] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `dense-embeddinggemma` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `hybrid-embeddinggemma` | 0.76 [0.63, 0.88] | 0.70 [0.50, 0.90] | 0.38 [0.18, 0.62] | 0.78 [0.56, 0.97] | 0.94 [0.83, 1.00] | 0.67 [0.33, 1.00] |
| `hybrid-weighted-embeddinggemma` | 0.84 [0.71, 0.95] | 0.67 [0.43, 0.90] | 0.41 [0.20, 0.66] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.33, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `bm25` | 0.29 [0.23, 0.34] | 0.36 [0.28, 0.44] | 0.25 [0.13, 0.38] |
| `hybrid` | 0.86 [0.76, 0.94] | 0.91 [0.83, 0.98] | 0.69 [0.54, 0.84] |
| `hybrid-rrf-k10` | 0.85 [0.71, 0.95] | 0.95 [0.87, 1.00] | 0.74 [0.58, 0.89] |
| `hybrid-rrf-n20` | 0.84 [0.71, 0.94] | 0.97 [0.91, 1.00] | 0.72 [0.57, 0.86] |
| `hybrid-rrf-w0.8` | 0.89 [0.78, 0.97] | 0.96 [0.90, 1.00] | 0.76 [0.60, 0.90] |
| `hybrid-weighted` | 0.87 [0.76, 0.95] | 0.97 [0.90, 1.00] | 0.74 [0.58, 0.89] |
| `hybrid-weighted-w0.7` | 0.89 [0.78, 0.97] | 0.98 [0.94, 1.00] | 0.79 [0.64, 0.92] |
| `dense-embeddinggemma` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `hybrid-embeddinggemma` | 0.75 [0.60, 0.88] | 0.86 [0.76, 0.94] | 0.53 [0.36, 0.70] |
| `hybrid-weighted-embeddinggemma` | 0.76 [0.59, 0.90] | 0.90 [0.81, 0.98] | 0.55 [0.37, 0.73] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `bm25` | 0.23 [0.16, 0.31] | 0.32 [0.24, 0.39] | 0.21 [0.09, 0.33] |
| `hybrid` | 0.70 [0.54, 0.85] | 0.84 [0.75, 0.94] | 0.48 [0.31, 0.67] |
| `hybrid-rrf-k10` | 0.75 [0.60, 0.89] | 0.90 [0.80, 0.98] | 0.56 [0.37, 0.75] |
| `hybrid-rrf-n20` | 0.74 [0.57, 0.87] | 0.90 [0.80, 0.98] | 0.50 [0.32, 0.69] |
| `hybrid-rrf-w0.8` | 0.79 [0.64, 0.92] | 0.93 [0.84, 1.00] | 0.58 [0.40, 0.76] |
| `hybrid-weighted` | 0.75 [0.58, 0.88] | 0.92 [0.82, 0.99] | 0.58 [0.38, 0.77] |
| `hybrid-weighted-w0.7` | 0.77 [0.60, 0.91] | 0.92 [0.82, 1.00] | 0.61 [0.44, 0.78] |
| `dense-embeddinggemma` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `hybrid-embeddinggemma` | 0.63 [0.48, 0.78] | 0.69 [0.57, 0.82] | 0.37 [0.22, 0.55] |
| `hybrid-weighted-embeddinggemma` | 0.68 [0.52, 0.82] | 0.74 [0.60, 0.87] | 0.41 [0.24, 0.61] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `bm25` | 0.28 [0.22, 0.34] | 0.36 [0.28, 0.44] | 0.25 [0.13, 0.38] |
| `hybrid` | 0.84 [0.73, 0.94] | 0.91 [0.82, 0.98] | 0.69 [0.54, 0.84] |
| `hybrid-rrf-k10` | 0.82 [0.68, 0.94] | 0.95 [0.87, 1.00] | 0.74 [0.58, 0.89] |
| `hybrid-rrf-n20` | 0.82 [0.67, 0.93] | 0.95 [0.87, 1.00] | 0.72 [0.57, 0.86] |
| `hybrid-rrf-w0.8` | 0.86 [0.74, 0.95] | 0.96 [0.90, 1.00] | 0.76 [0.60, 0.90] |
| `hybrid-weighted` | 0.83 [0.70, 0.93] | 0.97 [0.90, 1.00] | 0.74 [0.58, 0.89] |
| `hybrid-weighted-w0.7` | 0.86 [0.71, 0.97] | 0.98 [0.94, 1.00] | 0.79 [0.64, 0.92] |
| `dense-embeddinggemma` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `hybrid-embeddinggemma` | 0.75 [0.60, 0.89] | 0.82 [0.70, 0.92] | 0.51 [0.34, 0.69] |
| `hybrid-weighted-embeddinggemma` | 0.76 [0.60, 0.90] | 0.90 [0.81, 0.98] | 0.53 [0.36, 0.71] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | bm25 | fusion | total |
|---|---:|---:|---:|---:|---:|
| `dense` | 0.46 / 0.67 | 4.16 / 4.96 | — | — | 4.59 / 5.74 |
| `bm25` | — | 0.10 / 0.16 | — | — | 0.10 / 0.16 |
| `hybrid` | 0.29 / 0.54 | 0.55 / 0.76 | 0.11 / 0.20 | 0.09 / 0.15 | 1.05 / 1.61 |
| `hybrid-rrf-k10` | 0.28 / 0.42 | 0.55 / 0.65 | 0.06 / 0.11 | 0.06 / 0.15 | 0.95 / 1.33 |
| `hybrid-rrf-n20` | 0.24 / 0.46 | 0.47 / 0.62 | 0.05 / 0.09 | 0.02 / 0.04 | 0.79 / 1.16 |
| `hybrid-rrf-w0.8` | 0.29 / 0.53 | 0.54 / 0.73 | 0.06 / 0.11 | 0.05 / 0.07 | 0.94 / 1.37 |
| `hybrid-weighted` | 0.28 / 0.48 | 0.52 / 0.65 | 0.05 / 0.12 | 0.06 / 0.10 | 0.91 / 1.34 |
| `hybrid-weighted-w0.7` | 0.27 / 0.47 | 0.51 / 0.64 | 0.05 / 0.11 | 0.05 / 0.08 | 0.87 / 1.28 |
| `dense-embeddinggemma` | 0.17 / 0.30 | 0.16 / 0.28 | — | — | 0.33 / 0.59 |
| `hybrid-embeddinggemma` | 0.20 / 0.44 | 0.15 / 0.30 | 0.04 / 0.09 | 0.03 / 0.07 | 0.42 / 0.86 |
| `hybrid-weighted-embeddinggemma` | 0.20 / 0.35 | 0.15 / 0.28 | 0.04 / 0.09 | 0.04 / 0.06 | 0.44 / 0.72 |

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

### Largest losses of `bm25` against `dense`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru —, sv 49  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 87, ru —, sv —  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#004` “I knew who “they” were, so I put on my boots and waterproof and scuttled out into the slush. Little Vixen, my fox terrier, went out through the other side; and …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 35, ru —, sv —  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#040` ““What you must do,” said old Sea Catch, after he had heard his son’s adventures, “is to grow up and be a big seal like your father, and have a nursery on the be…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru —, sv —  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `oz/en/c01#001` “Introduction  Folklore, legends, myths and fairy tales have followed childhood through the ages, for every healthy youngster has a wholesome and instinctive lov…”
- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv 34  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 16, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#047` ““Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the end of it. Art thou not afraid?”  “No. Why should…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 1, ru —, sv 22  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#053` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 2, ru —, sv —  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 1.00 (−0.78); first hit: en 8, ru —, sv 95  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `jungle-book/en/c07#031` “Then ten or twelve men, each with an iron-bound club three or four feet long, came up, and Kerick pointed out one or two of the drove that were bitten by their …”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c24#006` ““But then I should not have had my wonderful brains!” cried the Scarecrow. “I might have passed my whole life in the farmer’s cornfield.”  “And I should not hav…”

### Largest losses of `hybrid` against `dense`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 13  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 4, sv 14  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#012` “As soon as she had made out the proper way of nursing it, (which was to twist it up into a sort of knot, and then keep tight hold of its right ear and left foot…”
- `alice/en/c06#007` ““They all can,” said the Duchess; “and most of ’em do.”  “I don’t know of any that do,” Alice said very politely, feeling quite pleased to have got into a conve…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 12  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#019` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”
- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 17, ru 1, sv 2  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 8, sv 42  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#025` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 2, sv 14  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 20, ru 4, sv 8  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 20, ru 9, sv 5  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 4, ru 2, sv 25  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c06#001` “Mowgli’s Song  THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE”

**jungle-book-037** (detail) How many eggs did Rikki-tikki find in the melon bed?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 1, sv 16  
Evidence: “he found twenty-five eggs”  
Top 3 (en):

- `jungle-book/en/c09#040` “Teddy’s eyes were fixed on his father, and all his father could do was to whisper, “Sit still, Teddy. You mustn’t move. Teddy, keep still.”  Then Rikki-tikki ca…”
- `jungle-book/en/c09#034` ““Bother my white teeth! Have you ever heard where she keeps her eggs?”  “In the melon bed, on the end nearest the wall, where the sun strikes nearly all day. Sh…”
- `jungle-book/en/c09#037` “Darzee’s wife knew better than to do that, for a bird who looks at a snake’s eyes gets so frightened that she cannot move. Darzee’s wife fluttered on, piping so…”

### Largest losses of `hybrid-rrf-k10` against `dense`

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 20, ru 5, sv 11  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 13  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 12, ru 1, sv 2  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 8, sv 24  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#025` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 13, ru 4, sv 8  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 19, ru 9, sv 5  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 1, sv 18  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#011` ““Of course,” answered the girl, “if he will see me.”  “Oh, he will see you,” said the soldier who had taken her message to the Wizard, “although he does not lik…”
- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 2, sv 18  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 26, ru 10, sv 11  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 4, ru 2, sv 9  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c06#001` “Mowgli’s Song  THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE”

### Largest losses of `hybrid-rrf-n20` against `dense`

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 5, sv 18  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 15  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 8, sv 14  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#025` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 12, ru 4, sv 8  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 18, ru 9, sv 5  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**jungle-book-037** (detail) How many eggs did Rikki-tikki find in the melon bed?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 1, sv 11  
Evidence: “he found twenty-five eggs”  
Top 3 (en):

- `jungle-book/en/c09#040` “Teddy’s eyes were fixed on his father, and all his father could do was to whisper, “Sit still, Teddy. You mustn’t move. Teddy, keep still.”  Then Rikki-tikki ca…”
- `jungle-book/en/c09#034` ““Bother my white teeth! Have you ever heard where she keeps her eggs?”  “In the melon bed, on the end nearest the wall, where the sun strikes nearly all day. Sh…”
- `jungle-book/en/c09#037` “Darzee’s wife knew better than to do that, for a bird who looks at a snake’s eyes gets so frightened that she cannot move. Darzee’s wife fluttered on, piping so…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 1, sv 17  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#011` ““Of course,” answered the girl, “if he will see me.”  “Oh, he will see you,” said the soldier who had taken her message to the Wizard, “although he does not lik…”
- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 11, ru 2, sv 14  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 23, ru 10, sv 17  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 4, ru 2, sv 7  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c06#001` “Mowgli’s Song  THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE”

### Largest losses of `hybrid-rrf-w0.8` against `dense`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 13, ru 1, sv 1  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 8, sv 20  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 14, ru 4, sv 5  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 14, ru 9, sv 3  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 1, sv 14  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#011` ““Of course,” answered the girl, “if he will see me.”  “Oh, he will see you,” said the soldier who had taken her message to the Wizard, “although he does not lik…”
- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 15, ru 5, sv 3  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 14, ru 2, sv 17  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 3, ru 2, sv 7  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 6  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

### Largest losses of `hybrid-weighted` against `dense`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 8, sv 34  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#025` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 4, sv 11  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 19, ru 9, sv 5  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 1, sv 15  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#011` ““Of course,” answered the girl, “if he will see me.”  “Oh, he will see you,” said the soldier who had taken her message to the Wizard, “although he does not lik…”
- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 5, sv 11  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 11, ru 2, sv 17  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.42, baseline 0.67 (−0.25); first hit: en 1, ru 2, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 3, ru 2, sv 9  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”

### Largest losses of `hybrid-weighted-w0.7` against `dense`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 8, sv 13  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 16, ru 9, sv 3  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 12  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 1, sv 12  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#011` ““Of course,” answered the girl, “if he will see me.”  “Oh, he will see you,” said the soldier who had taken her message to the Wizard, “although he does not lik…”
- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 2, sv 2  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 0.89 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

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

### Largest losses of `hybrid-embeddinggemma` against `dense`

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 24, ru —, sv 60  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 40, ru 8, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru 40, sv 52  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 25, sv 39  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#054` “Bagheera heard, and the cry that told him Mowgli was safe gave him new courage. He worked his way desperately, inch by inch, straight for the reservoirs, haltin…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 14, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c03#025` “Baloo clasped his paws over his ears and rolled to and fro moaning.  “At least he gave me all the Words correctly a little time ago,” said Bagheera impatiently.…”
- `jungle-book/en/c01#041` ““I did not know these things,” said Mowgli sullenly, and he frowned under his heavy black eyebrows.  “What is the Law of the Jungle? Strike first and then give …”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 18, ru 4, sv 21  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 30, ru 1, sv 19  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 10, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 9, sv 17  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#006` ““But then I should not have had my wonderful brains!” cried the Scarecrow. “I might have passed my whole life in the farmer’s cornfield.”  “And I should not hav…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c15#003` “Then Dorothy lost heart. She sat down on the grass and looked at her companions, and they sat down and looked at her, and Toto found that for the first time in …”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.17, baseline 0.67 (−0.50); first hit: en 37, ru 8, sv 35  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

### Largest losses of `hybrid-weighted-embeddinggemma` against `dense`

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru —, sv 60  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 11, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 33, ru 8, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 40, sv 54  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 5, ru 25, sv 26  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#062` ““Others also,” said Bagheera, licking his lips and looking at the monkey-dead on the terrace and round the tank.  “It is nothing, it is nothing, if thou art saf…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 14, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c01#041` ““I did not know these things,” said Mowgli sullenly, and he frowned under his heavy black eyebrows.  “What is the Law of the Jungle? Strike first and then give …”
- `jungle-book/en/c03#025` “Baloo clasped his paws over his ears and rolled to and fro moaning.  “At least he gave me all the Words correctly a little time ago,” said Bagheera impatiently.…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 28, ru 1, sv 12  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#009` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 1, sv 17  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 42, ru —, sv 13  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.17, baseline 0.67 (−0.50); first hit: en 17, ru 8, sv 24  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-rrf-k10` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-rrf-n20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-rrf-w0.8` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-weighted` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-weighted-w0.7` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `dense-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hybrid-weighted-embeddinggemma` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>bm25</code></summary>

```json
{
  "name": "bm25",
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
    "mode": "bm25",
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

<details><summary><code>hybrid</code></summary>

```json
{
  "name": "hybrid",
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
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.5,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-rrf-k10</code></summary>

```json
{
  "name": "hybrid-rrf-k10",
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
      "method": "rrf",
      "k": 10,
      "denseWeight": 0.5,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-rrf-n20</code></summary>

```json
{
  "name": "hybrid-rrf-n20",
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
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.5,
      "candidates": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-rrf-w0.8</code></summary>

```json
{
  "name": "hybrid-rrf-w0.8",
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
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.8,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-weighted</code></summary>

```json
{
  "name": "hybrid-weighted",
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
      "denseWeight": 0.5,
      "candidates": 50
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

<details><summary><code>hybrid-embeddinggemma</code></summary>

```json
{
  "name": "hybrid-embeddinggemma",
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
    "embedding": "embeddinggemma",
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
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.5,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>hybrid-weighted-embeddinggemma</code></summary>

```json
{
  "name": "hybrid-weighted-embeddinggemma",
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
    "embedding": "embeddinggemma",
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
      "denseWeight": 0.5,
      "candidates": 50
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

All languages, dev.

- **Hybrid search is worse than dense Gemini retrieval** in every variant: plain RRF (k 60) −0.08 recall@B2000
  [−0.12, −0.03], MRR −0.09; a smaller `k`, fewer candidates, a dense weight of 0.8 or weighted fusion shrink the loss;
  the best, weighted fusion with dense weight 0.7, is equal (−0.02 [−0.05, +0.01], MRR 0.00).
- The loss is largest for Swedish (BM25 matches shared names and pulls in passages of the wrong scene) and absent for
  Russian (BM25 finds nothing). Even English alone loses (RRF −0.12 recall@B2000): Gemini (0.91) is far ahead of BM25
  (0.72), so the weaker list only adds noise.
- Hypothesis "hybrid helps `detail` questions by a few points": not on dev, where dense already scores 1.00 on them.
- With EmbeddingGemma hybrid is also no better (weighted: equal; RRF −0.03 recall@B2000). Fusion costs ~0.1 ms.
- Decision: no hybrid in the baseline.
