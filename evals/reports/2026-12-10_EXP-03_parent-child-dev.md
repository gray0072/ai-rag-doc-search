# EXP-03 — parent-child-dev

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `35f7a14+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `fixed-512` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.5 s | embed 0.12 / 0.23 ms, search 0.36 / 0.48 ms |
| `parent-child-64-256` | dense | parent-child-64-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 3,127 / 147,755 | 28.6 s | embed 0.32 / 0.57 ms, search 1.96 / 8.72 ms |
| `parent-child-64-512` | dense | parent-child-64-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 3,027 / 147,742 | 9.8 s | embed 0.31 / 0.51 ms, search 1.72 / 2.45 ms |
| `parent-child-128-256` | dense | parent-child-128-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 1,621 / 147,807 | 6.2 s | embed 0.17 / 0.31 ms, search 0.72 / 1.07 ms |
| `parent-child-128-384` | dense | parent-child-128-384 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 471 | 24 / 314 / 383 | 1,556 / 147,789 | 5.9 s | embed 0.23 / 0.41 ms, search 0.94 / 1.33 ms |
| `parent-child-128-512` | dense | parent-child-128-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 1,509 / 147,797 | 0.4 s | embed 0.22 / 0.43 ms, search 0.90 / 1.35 ms |
| `parent-child-128-1024` | dense | parent-child-128-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 180 | 86 / 821 / 1017 | 1,422 / 147,792 | 0.6 s | embed 0.24 / 0.43 ms, search 1.12 / 1.61 ms |
| `parent-child-256-512` | dense | parent-child-256-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 802 / 147,827 | 5.5 s | embed 0.16 / 0.29 ms, search 0.57 / 0.84 ms |
| `parent-child-256-1024` | dense | parent-child-256-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 180 | 86 / 821 / 1017 | 740 / 147,826 | 4.8 s | embed 0.17 / 0.36 ms, search 0.58 / 0.92 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | 0.69 [0.58, 0.79] | 0.79 [0.69, 0.87] | 0.75 [0.65, 0.85] | 0.42 [0.32, 0.52] | 0.62 [0.50, 0.73] | 0.58 [0.48, 0.67] | 4,812 |
| `parent-child-64-256` | 0.59 [0.49, 0.69] | 0.69 [0.59, 0.78] | 0.62 [0.50, 0.72] | 0.57 [0.47, 0.67] | 0.67 [0.57, 0.76] | 0.54 [0.45, 0.63] | 2,170 |
| `parent-child-64-512` | 0.71 [0.60, 0.80] | 0.79 [0.70, 0.86] | 0.72 [0.61, 0.81] | 0.58 [0.47, 0.67] | 0.70 [0.60, 0.79] | 0.61 [0.53, 0.69] | 4,478 |
| `parent-child-128-256` | 0.67 [0.57, 0.76] | 0.74 [0.64, 0.83] | 0.69 [0.59, 0.79] | **0.64 [0.55, 0.73]** | **0.73 [0.63, 0.82]** | 0.57 [0.48, 0.66] | 2,142 |
| `parent-child-128-384` | 0.72 [0.62, 0.81] | 0.78 [0.68, 0.86] | 0.72 [0.61, 0.82] | 0.61 [0.51, 0.70] | 0.72 [0.62, 0.81] | 0.64 [0.56, 0.73] | 3,321 |
| `parent-child-128-512` | 0.75 [0.67, 0.84] | 0.80 [0.71, 0.88] | 0.75 [0.65, 0.84] | 0.61 [0.51, 0.70] | 0.72 [0.63, 0.81] | 0.67 [0.59, 0.75] | 4,457 |
| `parent-child-128-1024` | **0.82 [0.74, 0.89]** | 0.88 [0.82, 0.95] | 0.86 [0.78, 0.93] | 0.51 [0.41, 0.62] | 0.71 [0.62, 0.80] | **0.74 [0.66, 0.81]** | 8,826 |
| `parent-child-256-512` | 0.67 [0.57, 0.76] | 0.78 [0.69, 0.86] | 0.72 [0.62, 0.81] | 0.56 [0.46, 0.66] | 0.65 [0.55, 0.75] | 0.59 [0.51, 0.68] | 4,401 |
| `parent-child-256-1024` | 0.80 [0.71, 0.89] | **0.89 [0.82, 0.96]** | **0.88 [0.79, 0.95]** | 0.48 [0.37, 0.59] | 0.67 [0.57, 0.77] | 0.70 [0.61, 0.78] | 8,791 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.39 | 0.59 | 0.69 | 0.79 | 0.87 | 0.35 | 0.55 | 0.62 | 0.75 | 0.84 | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | 0.58 | 470 | 1,430 | 2,389 | 4,812 | 9,574 | 0.006 |
| `parent-child-64-256` | 0.39 | 0.53 | 0.59 | 0.69 | 0.79 | 0.36 | 0.47 | 0.53 | 0.62 | 0.73 | 0.47 | 0.57 | 0.63 | 0.67 | 0.73 | 0.78 | 0.54 | 215 | 647 | 1,088 | 2,170 | 4,285 | 0.006 |
| `parent-child-64-512` | 0.45 | 0.65 | 0.71 | 0.79 | 0.87 | 0.42 | 0.59 | 0.65 | 0.72 | 0.84 | 0.42 | 0.58 | 0.65 | 0.70 | 0.73 | 0.76 | 0.61 | 443 | 1,342 | 2,227 | 4,478 | 8,903 | 0.006 |
| `parent-child-128-256` | 0.42 | 0.57 | 0.67 | 0.74 | 0.82 | 0.38 | 0.50 | 0.61 | 0.69 | 0.76 | 0.50 | 0.64 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 637 | 1,068 | 2,142 | 4,260 | 0.007 |
| `parent-child-128-384` | 0.46 | 0.65 | 0.72 | 0.78 | 0.84 | 0.41 | 0.58 | 0.64 | 0.72 | 0.81 | 0.46 | 0.61 | 0.70 | 0.72 | 0.76 | 0.78 | 0.64 | 335 | 1,004 | 1,673 | 3,321 | 6,617 | 0.007 |
| `parent-child-128-512` | 0.52 | 0.69 | 0.75 | 0.80 | 0.88 | 0.48 | 0.62 | 0.69 | 0.75 | 0.85 | 0.48 | 0.61 | 0.69 | 0.72 | 0.77 | 0.79 | 0.67 | 433 | 1,326 | 2,224 | 4,457 | 8,873 | 0.007 |
| `parent-child-128-1024` | 0.56 | 0.77 | 0.82 | 0.88 | 0.94 | 0.50 | 0.72 | 0.77 | 0.86 | 0.93 | 0.05 | 0.51 | 0.58 | 0.71 | 0.77 | 0.80 | 0.74 | 893 | 2,698 | 4,485 | 8,826 | 17,522 | 0.007 |
| `parent-child-256-512` | 0.40 | 0.62 | 0.67 | 0.78 | 0.89 | 0.36 | 0.55 | 0.59 | 0.72 | 0.86 | 0.37 | 0.56 | 0.62 | 0.65 | 0.71 | 0.74 | 0.59 | 437 | 1,326 | 2,212 | 4,401 | 8,842 | 0.006 |
| `parent-child-256-1024` | 0.52 | 0.71 | 0.80 | 0.89 | 0.92 | 0.46 | 0.65 | 0.78 | 0.88 | 0.90 | 0.07 | 0.48 | 0.52 | 0.67 | 0.71 | 0.76 | 0.70 | 877 | 2,658 | 4,431 | 8,791 | 17,578 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | ≈ 4 |
| `parent-child-64-256` | 0.47 | 0.57 | 0.63 | 0.67 | 0.73 | 0.78 | ≈ 10 |
| `parent-child-64-512` | 0.42 | 0.58 | 0.65 | 0.70 | 0.73 | 0.76 | ≈ 5 |
| `parent-child-128-256` | **0.50** | **0.64** | 0.69 | **0.73** | 0.77 | **0.81** | ≈ 10 |
| `parent-child-128-384` | 0.46 | 0.61 | **0.70** | 0.72 | 0.76 | 0.78 | ≈ 6 |
| `parent-child-128-512` | 0.48 | 0.61 | 0.69 | 0.72 | **0.77** | 0.79 | ≈ 5 |
| `parent-child-128-1024` | 0.05 | 0.51 | 0.58 | 0.71 | 0.77 | 0.80 | ≈ 2 |
| `parent-child-256-512` | 0.37 | 0.56 | 0.62 | 0.65 | 0.71 | 0.74 | ≈ 5 |
| `parent-child-256-1024` | 0.07 | 0.48 | 0.52 | 0.67 | 0.71 | 0.76 | ≈ 2 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `parent-child-64-256` | -0.10 [-0.18, -0.02] worse | -0.10 [-0.18, -0.02] worse | -0.13 [-0.23, -0.04] worse | +0.15 [+0.04, +0.26] better | +0.05 [-0.03, +0.14] no difference | -0.04 [-0.14, +0.05] no difference |
| `parent-child-64-512` | +0.02 [-0.06, +0.10] no difference | 0.00 [-0.07, +0.08] no difference | -0.04 [-0.13, +0.05] no difference | +0.16 [+0.06, +0.25] better | +0.08 [-0.01, +0.16] no difference | +0.03 [-0.05, +0.12] no difference |
| `parent-child-128-256` | -0.02 [-0.11, +0.07] no difference | -0.05 [-0.13, +0.04] no difference | -0.06 [-0.16, +0.03] no difference | +0.22 [+0.13, +0.31] better | +0.11 [+0.02, +0.20] better | -0.01 [-0.09, +0.07] no difference |
| `parent-child-128-384` | +0.03 [-0.06, +0.11] no difference | -0.01 [-0.09, +0.07] no difference | -0.03 [-0.13, +0.07] no difference | +0.19 [+0.08, +0.28] better | +0.10 [+0.01, +0.19] better | +0.07 [-0.03, +0.15] no difference |
| `parent-child-128-512` | +0.07 [-0.01, +0.15] no difference | +0.01 [-0.06, +0.09] no difference | -0.01 [-0.08, +0.08] no difference | +0.19 [+0.09, +0.28] better | +0.10 [+0.01, +0.19] better | +0.10 [+0.01, +0.17] better |
| `parent-child-128-1024` | +0.13 [+0.06, +0.21] better | +0.09 [+0.03, +0.16] better | +0.11 [+0.04, +0.19] better | +0.09 [0.00, +0.18] no difference | +0.09 [0.00, +0.18] better | +0.16 [+0.08, +0.23] better |
| `parent-child-256-512` | -0.02 [-0.10, +0.07] no difference | -0.01 [-0.08, +0.07] no difference | -0.03 [-0.11, +0.06] no difference | +0.14 [+0.02, +0.25] better | +0.03 [-0.07, +0.12] no difference | +0.01 [-0.08, +0.10] no difference |
| `parent-child-256-1024` | +0.11 [+0.04, +0.20] better | +0.11 [+0.05, +0.18] better | +0.13 [+0.07, +0.20] better | +0.06 [-0.04, +0.15] no difference | +0.05 [-0.02, +0.13] no difference | +0.12 [+0.05, +0.20] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.77 [0.66, 0.86] | 0.83 [0.72, 0.92] | 0.78 [0.65, 0.87] | 0.54 [0.40, 0.67] | 0.72 [0.60, 0.82] | 0.69 [0.59, 0.79] |
| `fixed-512` | ru | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.88] | 0.75 [0.62, 0.85] | 0.45 [0.32, 0.57] | 0.62 [0.50, 0.74] | 0.59 [0.47, 0.70] |
| `fixed-512` | sv | 0.62 [0.48, 0.74] | 0.75 [0.63, 0.87] | 0.73 [0.60, 0.85] | 0.28 [0.17, 0.40] | 0.52 [0.38, 0.64] | 0.45 [0.35, 0.55] |
| `parent-child-64-256` | en | 0.67 [0.55, 0.77] | 0.77 [0.68, 0.86] | 0.69 [0.56, 0.80] | 0.66 [0.54, 0.77] | 0.73 [0.63, 0.83] | 0.63 [0.53, 0.73] |
| `parent-child-64-256` | ru | 0.61 [0.48, 0.72] | 0.69 [0.58, 0.80] | 0.64 [0.51, 0.76] | 0.58 [0.45, 0.70] | 0.69 [0.57, 0.79] | 0.55 [0.44, 0.66] |
| `parent-child-64-256` | sv | 0.49 [0.37, 0.62] | 0.60 [0.47, 0.71] | 0.53 [0.38, 0.65] | 0.48 [0.36, 0.59] | 0.60 [0.47, 0.71] | 0.43 [0.33, 0.54] |
| `parent-child-64-512` | en | 0.75 [0.65, 0.86] | 0.85 [0.76, 0.92] | 0.78 [0.67, 0.87] | 0.66 [0.55, 0.77] | 0.75 [0.65, 0.86] | 0.69 [0.60, 0.79] |
| `parent-child-64-512` | ru | 0.75 [0.64, 0.85] | 0.81 [0.71, 0.89] | 0.75 [0.62, 0.85] | 0.63 [0.51, 0.74] | 0.73 [0.60, 0.84] | 0.64 [0.54, 0.75] |
| `parent-child-64-512` | sv | 0.61 [0.48, 0.73] | 0.70 [0.59, 0.80] | 0.62 [0.47, 0.75] | 0.44 [0.31, 0.57] | 0.61 [0.48, 0.73] | 0.49 [0.39, 0.59] |
| `parent-child-128-256` | en | 0.71 [0.60, 0.81] | 0.78 [0.68, 0.88] | 0.73 [0.60, 0.84] | 0.71 [0.60, 0.81] | 0.76 [0.65, 0.85] | 0.62 [0.52, 0.72] |
| `parent-child-128-256` | ru | 0.67 [0.54, 0.78] | 0.77 [0.67, 0.87] | 0.73 [0.60, 0.85] | 0.66 [0.53, 0.78] | 0.77 [0.66, 0.87] | 0.58 [0.47, 0.69] |
| `parent-child-128-256` | sv | 0.63 [0.50, 0.75] | 0.67 [0.55, 0.78] | 0.62 [0.49, 0.75] | 0.55 [0.43, 0.67] | 0.67 [0.55, 0.78] | 0.51 [0.41, 0.61] |
| `parent-child-128-384` | en | 0.77 [0.68, 0.86] | 0.83 [0.74, 0.92] | 0.78 [0.67, 0.89] | 0.67 [0.55, 0.78] | 0.77 [0.68, 0.86] | 0.69 [0.60, 0.79] |
| `parent-child-128-384` | ru | 0.74 [0.63, 0.85] | 0.78 [0.67, 0.88] | 0.73 [0.60, 0.84] | 0.62 [0.50, 0.75] | 0.74 [0.63, 0.85] | 0.66 [0.56, 0.76] |
| `parent-child-128-384` | sv | 0.64 [0.52, 0.75] | 0.72 [0.61, 0.83] | 0.65 [0.53, 0.78] | 0.54 [0.42, 0.66] | 0.64 [0.52, 0.76] | 0.58 [0.47, 0.69] |
| `parent-child-128-512` | en | 0.81 [0.72, 0.90] | 0.84 [0.75, 0.92] | 0.80 [0.69, 0.89] | 0.71 [0.60, 0.82] | 0.78 [0.68, 0.88] | 0.75 [0.65, 0.84] |
| `parent-child-128-512` | ru | 0.77 [0.67, 0.87] | 0.82 [0.72, 0.90] | 0.76 [0.64, 0.87] | 0.65 [0.53, 0.76] | 0.75 [0.64, 0.85] | 0.70 [0.61, 0.80] |
| `parent-child-128-512` | sv | 0.68 [0.56, 0.78] | 0.74 [0.63, 0.84] | 0.67 [0.55, 0.80] | 0.47 [0.35, 0.59] | 0.63 [0.50, 0.74] | 0.57 [0.46, 0.68] |
| `parent-child-128-1024` | en | 0.90 [0.82, 0.96] | 0.95 [0.90, 0.99] | 0.93 [0.85, 0.98] | 0.56 [0.45, 0.68] | 0.84 [0.75, 0.92] | 0.81 [0.73, 0.88] |
| `parent-child-128-1024` | ru | 0.83 [0.74, 0.92] | 0.89 [0.81, 0.96] | 0.87 [0.78, 0.96] | 0.54 [0.42, 0.66] | 0.70 [0.60, 0.82] | 0.76 [0.66, 0.85] |
| `parent-child-128-1024` | sv | 0.72 [0.61, 0.83] | 0.80 [0.70, 0.90] | 0.78 [0.65, 0.89] | 0.43 [0.31, 0.56] | 0.59 [0.47, 0.71] | 0.64 [0.54, 0.74] |
| `parent-child-256-512` | en | 0.73 [0.62, 0.83] | 0.85 [0.75, 0.93] | 0.80 [0.69, 0.91] | 0.63 [0.52, 0.74] | 0.73 [0.62, 0.83] | 0.67 [0.58, 0.76] |
| `parent-child-256-512` | ru | 0.71 [0.60, 0.82] | 0.81 [0.70, 0.91] | 0.78 [0.67, 0.89] | 0.57 [0.45, 0.70] | 0.68 [0.56, 0.79] | 0.62 [0.52, 0.72] |
| `parent-child-256-512` | sv | 0.56 [0.44, 0.68] | 0.67 [0.56, 0.78] | 0.58 [0.45, 0.71] | 0.47 [0.35, 0.59] | 0.54 [0.41, 0.66] | 0.49 [0.39, 0.60] |
| `parent-child-256-1024` | en | 0.85 [0.75, 0.94] | 0.94 [0.87, 0.99] | 0.93 [0.85, 0.98] | 0.58 [0.46, 0.70] | 0.76 [0.65, 0.86] | 0.78 [0.69, 0.86] |
| `parent-child-256-1024` | ru | 0.82 [0.71, 0.91] | 0.90 [0.82, 0.97] | 0.89 [0.80, 0.96] | 0.48 [0.35, 0.60] | 0.70 [0.58, 0.82] | 0.72 [0.62, 0.81] |
| `parent-child-256-1024` | sv | 0.73 [0.61, 0.84] | 0.83 [0.73, 0.93] | 0.82 [0.71, 0.93] | 0.38 [0.25, 0.50] | 0.54 [0.41, 0.66] | 0.60 [0.49, 0.71] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.66 [0.46, 0.85] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-64-256` | 0.73 [0.58, 0.88] | 0.77 [0.57, 0.93] | 0.38 [0.18, 0.62] | 0.69 [0.50, 0.89] | 0.94 [0.83, 1.00] | 0.61 [0.50, 0.67] |
| `parent-child-64-512` | 0.80 [0.65, 0.93] | 0.83 [0.63, 0.97] | 0.51 [0.32, 0.71] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `parent-child-128-256` | 0.78 [0.60, 0.92] | 0.73 [0.50, 0.93] | 0.46 [0.23, 0.70] | 0.86 [0.75, 0.97] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `parent-child-128-384` | 0.77 [0.60, 0.90] | 0.83 [0.63, 0.97] | 0.54 [0.32, 0.74] | 0.86 [0.75, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.83 [0.65, 0.97] | 0.80 [0.60, 0.97] | 0.58 [0.37, 0.78] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `parent-child-128-1024` | 0.90 [0.80, 0.98] | 0.87 [0.63, 1.00] | 0.77 [0.57, 0.93] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `parent-child-256-512` | 0.80 [0.65, 0.92] | 0.80 [0.60, 0.97] | 0.53 [0.32, 0.73] | 0.86 [0.75, 0.97] | 1.00 [1.00, 1.00] | 0.72 [0.33, 1.00] |
| `parent-child-256-1024` | 0.95 [0.87, 1.00] | 0.87 [0.63, 1.00] | 0.69 [0.43, 0.93] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.53 [0.27, 0.80] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-64-256` | 0.72 [0.57, 0.87] | 0.77 [0.57, 0.93] | 0.20 [0.00, 0.50] | 0.50 [0.17, 0.83] | 0.94 [0.83, 1.00] | 0.44 [0.00, 0.67] |
| `parent-child-64-512` | 0.80 [0.65, 0.93] | 0.83 [0.63, 0.97] | 0.23 [0.00, 0.50] | 0.67 [0.44, 0.89] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `parent-child-128-256` | 0.77 [0.58, 0.92] | 0.73 [0.50, 0.93] | 0.33 [0.07, 0.60] | 0.72 [0.50, 0.94] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `parent-child-128-384` | 0.75 [0.58, 0.90] | 0.83 [0.63, 0.97] | 0.40 [0.17, 0.63] | 0.72 [0.50, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-128-512` | 0.83 [0.65, 0.97] | 0.80 [0.60, 0.97] | 0.40 [0.17, 0.63] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `parent-child-128-1024` | 0.90 [0.80, 0.98] | 0.87 [0.63, 1.00] | 0.70 [0.43, 0.93] | 0.83 [0.61, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `parent-child-256-512` | 0.80 [0.65, 0.92] | 0.80 [0.60, 0.97] | 0.33 [0.13, 0.57] | 0.72 [0.50, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.33, 1.00] |
| `parent-child-256-1024` | 0.95 [0.87, 1.00] | 0.87 [0.63, 1.00] | 0.63 [0.33, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.53, 0.93] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-64-256` | 0.83 [0.65, 0.98] | 0.80 [0.50, 1.00] | 0.46 [0.24, 0.68] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-64-512` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.57 [0.34, 0.78] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.78 [0.58, 0.93] | 0.80 [0.50, 1.00] | 0.54 [0.30, 0.81] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-384` | 0.83 [0.65, 0.95] | 0.90 [0.70, 1.00] | 0.62 [0.37, 0.85] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.64 [0.41, 0.86] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.88 [0.70, 1.00] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-256-512` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.65 [0.40, 0.87] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-256-1024` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.65 [0.38, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-64-256` | 0.65 [0.45, 0.85] | 0.90 [0.70, 1.00] | 0.36 [0.15, 0.61] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-64-512` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.49 [0.28, 0.71] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.44 [0.21, 0.68] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-384` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.47 [0.23, 0.70] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.49 [0.27, 0.72] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-1024` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.80 [0.60, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-256-512` | 0.80 [0.65, 0.95] | 0.90 [0.70, 1.00] | 0.46 [0.22, 0.71] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-256-1024` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.68 [0.38, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.55, 0.95] | 0.80 [0.50, 1.00] | 0.58 [0.33, 0.85] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-64-256` | 0.73 [0.53, 0.90] | 0.60 [0.30, 0.90] | 0.33 [0.13, 0.58] | 0.58 [0.33, 0.83] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `parent-child-64-512` | 0.70 [0.50, 0.90] | 0.70 [0.40, 0.90] | 0.48 [0.28, 0.69] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-256` | 0.80 [0.60, 0.95] | 0.50 [0.20, 0.80] | 0.38 [0.13, 0.67] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `parent-child-128-384` | 0.73 [0.53, 0.90] | 0.70 [0.40, 0.90] | 0.53 [0.27, 0.80] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.80 [0.60, 0.95] | 0.60 [0.30, 0.90] | 0.60 [0.34, 0.84] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-128-1024` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.63 [0.33, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-256-512` | 0.70 [0.50, 0.90] | 0.60 [0.30, 0.90] | 0.48 [0.25, 0.72] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `parent-child-256-1024` | 0.90 [0.75, 1.00] | 0.80 [0.50, 1.00] | 0.63 [0.33, 0.90] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.38 [0.22, 0.53] | 0.50 [0.27, 0.70] | 0.27 [0.09, 0.51] | 0.31 [0.08, 0.53] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.33] |
| `parent-child-64-256` | 0.59 [0.43, 0.77] | 0.63 [0.40, 0.87] | 0.28 [0.10, 0.50] | 0.67 [0.47, 0.86] | 0.89 [0.78, 1.00] | 0.39 [0.00, 0.67] |
| `parent-child-64-512` | 0.62 [0.45, 0.78] | 0.70 [0.47, 0.90] | 0.16 [0.07, 0.25] | 0.61 [0.36, 0.86] | 0.94 [0.83, 1.00] | 0.50 [0.17, 0.67] |
| `parent-child-128-256` | 0.69 [0.53, 0.83] | 0.70 [0.47, 0.90] | 0.34 [0.15, 0.57] | 0.64 [0.42, 0.86] | 0.94 [0.83, 1.00] | 0.50 [0.33, 0.67] |
| `parent-child-128-384` | 0.60 [0.42, 0.75] | 0.70 [0.47, 0.87] | 0.33 [0.16, 0.53] | 0.61 [0.39, 0.83] | 0.94 [0.83, 1.00] | 0.61 [0.50, 0.67] |
| `parent-child-128-512` | 0.68 [0.50, 0.83] | 0.73 [0.53, 0.93] | 0.27 [0.13, 0.41] | 0.50 [0.31, 0.72] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `parent-child-128-1024` | 0.47 [0.28, 0.65] | 0.63 [0.40, 0.87] | 0.28 [0.15, 0.42] | 0.56 [0.25, 0.86] | 0.83 [0.50, 1.00] | 0.44 [0.00, 1.00] |
| `parent-child-256-512` | 0.67 [0.48, 0.85] | 0.50 [0.27, 0.77] | 0.28 [0.10, 0.49] | 0.50 [0.28, 0.75] | 0.83 [0.50, 1.00] | 0.50 [0.00, 1.00] |
| `parent-child-256-1024` | 0.57 [0.38, 0.73] | 0.43 [0.23, 0.63] | 0.24 [0.10, 0.39] | 0.44 [0.19, 0.69] | 0.83 [0.50, 1.00] | 0.22 [0.00, 0.67] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.63 [0.45, 0.80] | 0.73 [0.50, 0.93] | 0.36 [0.16, 0.62] | 0.50 [0.22, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `parent-child-64-256` | 0.70 [0.53, 0.87] | 0.77 [0.57, 0.93] | 0.37 [0.17, 0.60] | 0.69 [0.50, 0.89] | 0.94 [0.83, 1.00] | 0.61 [0.50, 0.67] |
| `parent-child-64-512` | 0.70 [0.52, 0.87] | 0.77 [0.53, 0.97] | 0.37 [0.18, 0.60] | 0.72 [0.56, 0.89] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `parent-child-128-256` | 0.76 [0.58, 0.91] | 0.73 [0.50, 0.93] | 0.44 [0.21, 0.69] | 0.86 [0.75, 0.97] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `parent-child-128-384` | 0.72 [0.53, 0.87] | 0.80 [0.60, 0.97] | 0.42 [0.24, 0.62] | 0.81 [0.64, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `parent-child-128-512` | 0.80 [0.63, 0.93] | 0.80 [0.60, 0.97] | 0.42 [0.22, 0.65] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `parent-child-128-1024` | 0.75 [0.60, 0.90] | 0.73 [0.53, 0.90] | 0.42 [0.23, 0.62] | 0.72 [0.47, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `parent-child-256-512` | 0.67 [0.48, 0.85] | 0.67 [0.40, 0.90] | 0.39 [0.19, 0.62] | 0.69 [0.56, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `parent-child-256-1024` | 0.77 [0.60, 0.92] | 0.63 [0.40, 0.83] | 0.34 [0.16, 0.57] | 0.61 [0.42, 0.81] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.69 [0.52, 0.83] | 0.87 [0.73, 0.98] | 0.83 [0.67, 0.97] |
| `parent-child-64-256` | 0.63 [0.49, 0.79] | 0.90 [0.80, 0.98] | 0.54 [0.36, 0.72] |
| `parent-child-64-512` | 0.73 [0.60, 0.86] | 0.96 [0.90, 1.00] | 0.68 [0.51, 0.85] |
| `parent-child-128-256` | 0.72 [0.56, 0.86] | 0.94 [0.88, 0.99] | 0.56 [0.36, 0.76] |
| `parent-child-128-384` | 0.73 [0.58, 0.87] | 0.94 [0.88, 0.99] | 0.67 [0.48, 0.85] |
| `parent-child-128-512` | 0.78 [0.64, 0.90] | 0.97 [0.92, 1.00] | 0.65 [0.46, 0.83] |
| `parent-child-128-1024` | 0.83 [0.70, 0.94] | 0.97 [0.91, 1.00] | 0.86 [0.73, 0.98] |
| `parent-child-256-512` | 0.74 [0.59, 0.87] | 0.93 [0.84, 1.00] | 0.66 [0.50, 0.83] |
| `parent-child-256-1024` | 0.81 [0.65, 0.95] | 0.98 [0.94, 1.00] | 0.90 [0.78, 1.00] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.33 [0.17, 0.48] | 0.62 [0.47, 0.76] | 0.34 [0.18, 0.52] |
| `parent-child-64-256` | 0.55 [0.39, 0.71] | 0.77 [0.61, 0.92] | 0.40 [0.23, 0.60] |
| `parent-child-64-512` | 0.50 [0.35, 0.66] | 0.80 [0.66, 0.92] | 0.45 [0.25, 0.65] |
| `parent-child-128-256` | 0.62 [0.46, 0.76] | 0.90 [0.82, 0.96] | 0.41 [0.24, 0.59] |
| `parent-child-128-384` | 0.57 [0.42, 0.70] | 0.73 [0.57, 0.87] | 0.53 [0.35, 0.72] |
| `parent-child-128-512` | 0.57 [0.43, 0.71] | 0.77 [0.62, 0.92] | 0.49 [0.31, 0.68] |
| `parent-child-128-1024` | 0.49 [0.33, 0.64] | 0.79 [0.64, 0.93] | 0.26 [0.11, 0.42] |
| `parent-child-256-512` | 0.55 [0.39, 0.71] | 0.76 [0.58, 0.92] | 0.36 [0.17, 0.58] |
| `parent-child-256-1024` | 0.50 [0.33, 0.67] | 0.65 [0.47, 0.80] | 0.29 [0.13, 0.44] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.51 [0.33, 0.67] | 0.80 [0.65, 0.94] | 0.57 [0.38, 0.76] |
| `parent-child-64-256` | 0.62 [0.47, 0.77] | 0.87 [0.76, 0.96] | 0.54 [0.36, 0.72] |
| `parent-child-64-512` | 0.66 [0.52, 0.82] | 0.91 [0.80, 1.00] | 0.52 [0.33, 0.72] |
| `parent-child-128-256` | 0.72 [0.56, 0.86] | 0.92 [0.85, 0.98] | 0.56 [0.35, 0.76] |
| `parent-child-128-384` | 0.71 [0.56, 0.85] | 0.84 [0.68, 0.96] | 0.61 [0.43, 0.79] |
| `parent-child-128-512` | 0.71 [0.56, 0.84] | 0.91 [0.78, 1.00] | 0.54 [0.35, 0.73] |
| `parent-child-128-1024` | 0.64 [0.47, 0.78] | 0.86 [0.75, 0.98] | 0.65 [0.49, 0.81] |
| `parent-child-256-512` | 0.63 [0.47, 0.77] | 0.82 [0.68, 0.94] | 0.50 [0.29, 0.71] |
| `parent-child-256-1024` | 0.62 [0.44, 0.78] | 0.79 [0.63, 0.93] | 0.60 [0.43, 0.76] |

## Failures

### Worst questions of `fixed-512`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00; first hit: en —, ru 85, sv 88  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#006` “’ll fetch the executioner myself,” said the King eagerly, and he hurried off.  Alice thought she might as well go back, and see how the game was going on, as sh…”
- `alice/en/c08#007` “: you’d better ask her about it.”  “She’s in prison,” the Queen said to the executioner: “fetch her here.” And the executioner went off like an arrow.  The Cat’…”
- `alice/en/c08#003` “Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowing to the King, the Queen, the royal children, and everybody else.  “…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00; first hit: en 70, ru 92, sv 64  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#003` “but Dorothy found she was riding quite easily. After the first few whirls around, and one other time when the house tipped badly, she felt as if she were being …”
- `oz/en/c02#002` “and rarely spoke.  It was Toto that made Dorothy laugh, and saved her from growing as gray as her other surroundings. Toto was not gray; he was a little black d…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00; first hit: en 17, ru 19, sv 23  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c03#005` “you must go to the City of Emeralds. Perhaps Oz will help you.”  “Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled…”
- `oz/en/c18#003` “I command you to obey him as you would me.”  The balloon was by this time tugging hard at the rope that held it to the ground, for the air within it was hot, an…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 12, ru 98, sv 16  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#013` “more.”  And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, …”
- `jungle-book/en/c07#003` “Beach, house hunting. Why can’t people stay where they belong?”  “I’ve often thought we should be much happier if we hauled out at Otter Island instead of this …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17; first hit: en 4, ru 37, sv 40  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#016` “ed up the Council Rock together, and Mowgli spread the skin out on the flat stone where Akela used to sit, and pegged it down with four slivers of bamboo, and A…”
- `jungle-book/en/c01#006` “said Father Wolf.  The Law of the Jungle lays down very clearly that any wolf may, when he marries, withdraw from the Pack he belongs to. But as soon as his cub…”
- `jungle-book/en/c01#019` “cried as though his heart would break; and he had never cried in all his life before.  “Now,” he said, “I will go to men. But first I must say farewell to my mo…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.25; first hit: en 15, ru 5, sv 10  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#003` “inda is a Good Witch, isn’t she?” asked the child.  “The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda …”
- `oz/en/c23#003` “by the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33; first hit: en 1, ru 4, sv 2  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c22#003` “him and said proudly:  “You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over t…”
- `oz/en/c14#003` “as good as ever, thanking them over and over again for saving him.  Now that they were reunited, Dorothy and her friends spent a few happy days at the Yellow Ca…”
- `oz/en/c24#003` “good word to say to me.”  “This is all true,” said Dorothy, “and I am glad I was of use to these good friends. But now that each of them has had what he most de…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33; first hit: en 23, ru 22, sv 10  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c12#004` “. In the center of the chair was an enormous Head, without a body to support it or any arms or legs whatever. There was no hair upon this head, but it had eyes …”
- `oz/en/c03#005` “you must go to the City of Emeralds. Perhaps Oz will help you.”  “Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled…”
- `oz/en/c11#002` “something to eat besides fruit,” said the girl, “and I’m sure Toto is nearly starved. Let us stop at the next house and talk to the people.”  So, when they came…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.33; first hit: en 10, ru 16, sv 32  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#004` “my own, and lead them through the branches all day long.”  “What is this new folly, little dreamer of dreams?” said Bagheera.  “Yes, and throw branches and dirt…”
- `jungle-book/en/c03#005` “leaders. They have no remembrance. They boast and chatter and pretend that they are a great people about to do great affairs in the jungle, but the falling of a…”
- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33; first hit: en 4, ru 48, sv 86  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#003` “other form that pleases him. But who the real Oz is, when he is in his own form, no living person can tell.”  “That is very strange,” said Dorothy, “but we must…”
- `oz/en/c16#002` “. He had once met the Winged Monkeys in the Land of the West, and he did not wish to meet them again.  The four travelers passed a sleepless night, each thinkin…”
- `oz/en/c11#002` “something to eat besides fruit,” said the girl, “and I’m sure Toto is nearly starved. Let us stop at the next house and talk to the people.”  So, when they came…”

### Largest losses of `parent-child-64-256` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 24, ru 27, sv 24  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#024.01` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#040.01` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#032.03` ““There speaks the man’s cub,” said Bagheera proudly. “Remember that it grows in little pots. Get one swiftly, and keep it by thee for time of need.”  “Good!” sa…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 16, sv 17  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004.02` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#006.02` ““My head is ringing like a bee tree,” said a sullen little voice over their heads, and Mowgli slid down a tree trunk very angry and indignant, adding as he reac…”
- `jungle-book/en/c03#057.04` ““True, but he has cost us heavily in time which might have been spent in good hunting, in wounds, in hair--I am half plucked along my back--and last of all, in …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.78 (−0.78); first hit: en 19, ru 14, sv 16  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#011.02` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014.02` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#016.04` “Teddy carried him off to bed, and insisted on Rikki-tikki sleeping under his chin. Rikki-tikki was too well bred to bite or scratch, but as soon as Teddy was as…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 7, ru 2, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#008.03` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#012.04` ““I won’t indeed!” said Alice, in a great hurry to change the subject of conversation. “Are you—are you fond—of—of dogs?” The Mouse did not answer, so Alice went…”
- `alice/en/c02#001.01` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#002.01` “The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty. There were lovely patches of greensward all about, w…”
- `oz/en/c02#005.03` “Toto jumped out of Dorothy’s arms and hid under the bed, and the girl started to get him. Aunt Em, badly frightened, threw open the trap door in the floor and c…”
- `oz/en/c02#001.01` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 11, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#004.03` ““In that case,” said the Dodo solemnly, rising to its feet, “I move that the meeting adjourn, for the immediate adoption of more energetic remedies—”  “Speak En…”
- `alice/en/c03#001.01` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `jungle-book/en/c01#018.01` ““The man’s cub--the man’s cub?” he said. “I speak for the man’s cub. There is no harm in a man’s cub. I have no gift of words, but I speak the truth. Let him ru…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 14, sv 8  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#027.03` ““Let them breathe, Akela,” he said, holding up his hand. “They have not winded him yet. Let them breathe. I must tell Shere Khan who comes. We have him in the t…”
- `jungle-book/en/c01#014.01` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#020.03` “There was a clamor of scores of voices, saying: “What matter? He will die in the winter rains. He will scorch in the sun. What harm can a naked frog do us? Let …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 39  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#031.05` ““What is the Law of the Jungle? Strike first and then give tongue. By thy very carelessness they know that thou art a man. But be wise. It is in my heart that w…”
- `oz/en/c12#018.04` ““If he is a Beast when I go to see him, I shall roar my loudest, and so frighten him that he will grant all I ask. And if he is the lovely Lady, I shall pretend…”
- `jungle-book/en/c01#029.05` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 6, sv 34  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#002.05` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#006.04` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#005.04` “He must have been the one that flopped into my tent, for he called to the mule, “What shall I do? Where shall I go? I have fought with a white thing that waved,…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 31, ru 1, sv 6  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#046.02` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#017.05` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”
- `jungle-book/en/c07#045.05` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”

### Largest losses of `parent-child-64-512` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 24, sv 24  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#010.01` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#012.01` “As soon as he was old enough to understand things, Bagheera told him that he must never touch cattle because he had been bought into the Pack at the price of a …”
- `jungle-book/en/c01#018.03` “Akela the Lone Wolf lay by the side of his rock as a sign that the leadership of the Pack was open, and Shere Khan with his following of scrap-fed wolves walked…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 6, ru 8, sv 3  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003.02` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#004.07` ““Master Words for which people?” said Mowgli, delighted to show off. “The jungle has many tongues. I know them all.”  “A little thou knowest, but not much. See,…”
- `jungle-book/en/c03#028.04` ““True, but he has cost us heavily in time which might have been spent in good hunting, in wounds, in hair--I am half plucked along my back--and last of all, in …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 8, ru 9, sv 3  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#005.09` “Nag was thinking to himself, and watching the least little movement in the grass behind Rikki-tikki. He knew that mongooses in the garden meant death sooner or …”
- `jungle-book/en/c09#007.02` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#008.04` “Teddy carried him off to bed, and insisted on Rikki-tikki sleeping under his chin. Rikki-tikki was too well bred to bite or scratch, but as soon as Teddy was as…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 2, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#004.07` “As she said this she looked down at her hands, and was surprised to see that she had put on one of the Rabbit’s little white kid gloves while she was talking. “…”
- `alice/en/c02#006.07` ““Well, perhaps not,” said Alice in a soothing tone: “don’t be angry about it. And yet I wish I could show you our cat Dinah: I think you’d take a fancy to cats …”
- `alice/en/c02#001.01` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 13, sv 9  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#012.08` “But Mowgli’s plan was simple enough. All he wanted to do was to make a big circle uphill and get at the head of the ravine, and then take the bulls down it and …”
- `jungle-book/en/c01#007.01` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#009.06` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 39  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#015.09` ““Yes,” said Mowgli, “all the jungle fear Bagheera--all except Mowgli.”  “Oh, thou art a man’s cub,” said the Black Panther very tenderly. “And even as I returne…”
- `oz/en/c12#008.08` ““I am Oz, the Great and Terrible,” spoke the Beast, in a voice that was one great roar. “Who are you, and why do you seek me?”  “I am a Woodman, and made of tin…”
- `jungle-book/en/c03#028.02` ““True, but he has cost us heavily in time which might have been spent in good hunting, in wounds, in hair--I am half plucked along my back--and last of all, in …”

**oz-019** (fact) What protection did the Witch of the North give Dorothy for her journey?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 1, sv 47  
Evidence: “no one will dare injure a person who has been kissed by the Witch of the North”  
Top 3 (en):

- `oz/en/c13#006.09` ““Your commands shall be obeyed,” said the leader. Then, with a great deal of chattering and noise, the Winged Monkeys flew away to the place where Dorothy and h…”
- `oz/en/c03#006.03` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c03#003.04` ““Oh, dear! Oh, dear!” cried Dorothy, clasping her hands together in dismay. “The house must have fallen on her. Whatever shall we do?”  “There is nothing to be …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 4  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#018.02` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#015.10` ““Ahem!” said Kotick. “Good sport, gentlemen?” The big things answered by bowing and waving their flippers like the Frog Footman. When they began feeding again K…”
- `jungle-book/en/c07#013.07` “He picked up with an old stumpy-tailed albatross, who told him that Kerguelen Island was the very place for peace and quiet, and when Kotick went down there he …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 28, ru 29, sv 55  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#018.03` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c01#017.09` “Then he pressed his face close to the window and watched the fire on the hearth. He saw the husbandman’s wife get up and feed it in the night with black lumps. …”
- `jungle-book/en/c05#001.03` ““Tiger! Tiger!”  What of the hunting, hunter bold? Brother, the watch was long and cold. What of the quarry ye went to kill? Brother, he crops in the jungle sti…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 2, ru 3, sv 3  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#001.04` “Chapter II. The Council with the Munchkins  She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have …”
- `oz/en/c02#003.01` “The north and south winds met where the house stood, and made it the exact center of the cyclone. In the middle of a cyclone the air is generally still, but the…”
- `oz/en/c02#002.08` “Uncle Henry never laughed. He worked hard from morning till night and did not know what joy was. He was gray also, from his long beard to his rough boots, and h…”

### Largest losses of `parent-child-128-256` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 41, sv 20  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#024.01` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#040.01` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#021.02` ““Truly, a help in time of need; for none can hope to lead the Pack forever,” said Bagheera.  Akela said nothing. He was thinking of the time that comes to every…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 16, sv 17  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004.01` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002.03` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#008.02` ““Except his own tribe,” said Bagheera, under his breath; and then aloud to Mowgli, “Have a care for my ribs, Little Brother! What is all this dancing up and dow…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 23, ru 1, sv 12  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#046.01` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#045.03` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#008.01` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.22, baseline 0.78 (−0.56); first hit: en 10, ru 8, sv 12  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#011.01` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014.01` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#036.02` “When Rikki got to the house, Teddy and Teddy’s mother (she looked very white still, for she had been fainting) and Teddy’s father came out and almost cried over…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3, ru 3, sv 29  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#004.01` ““This is my fight,” said the Woodman, “so get behind me and I will meet them as they come.”  He seized his axe, which he had made very sharp, and as the leader …”
- `oz/en/c06#004.01` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c06#009.02` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 2, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#002.01` “The cyclone had set the house down very gently—for a cyclone—in the midst of a country of marvelous beauty. There were lovely patches of greensward all about, w…”
- `oz/en/c02#005.02` “Toto jumped out of Dorothy’s arms and hid under the bed, and the girl started to get him. Aunt Em, badly frightened, threw open the trap door in the floor and c…”
- `oz/en/c02#004.02` “Today, however, they were not playing. Uncle Henry sat upon the doorstep and looked anxiously at the sky, which was even grayer than usual. Dorothy stood in the…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 8, sv 59  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#018.02` ““The man’s cub--the man’s cub?” he said. “I speak for the man’s cub. There is no harm in a man’s cub. I have no gift of words, but I speak the truth. Let him ru…”
- `jungle-book/en/c01#035.02` ““They are very like me,” said Mowgli, blowing into the pot as he had seen the woman do. “This thing will die if I do not give it things to eat”; and he dropped …”
- `jungle-book/en/c01#029.02` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 4, sv 15  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#002.02` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#006.02` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#005.02` “He must have been the one that flopped into my tent, for he called to the mule, “What shall I do? Where shall I go? I have fought with a white thing that waved,…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 62, ru 86, sv 94  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#008.02` ““Except his own tribe,” said Bagheera, under his breath; and then aloud to Mowgli, “Have a care for my ribs, Little Brother! What is all this dancing up and dow…”
- `jungle-book/en/c03#013.01` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”
- `jungle-book/en/c03#050.02` ““Get the man-cub out of that trap; I can do no more,” Bagheera gasped. “Let us take the man-cub and go. They may attack again.”  “They will not move till I orde…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 5  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#039.02` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034.01` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#044.02` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”

### Largest losses of `parent-child-128-384` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 36, ru 28, sv 33  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#015.02` “He would go down the hillside into the cultivated lands by night, and look very curiously at the villagers in their huts, but he had a mistrust of men because B…”
- `jungle-book/en/c01#025.01` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#013.01` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 1, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#001.02` “Chapter II. The Council with the Munchkins  She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have …”
- `oz/en/c02#003.03` “Suddenly Uncle Henry stood up.  “There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the co…”
- `oz/en/c02#001.01` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 1, ru 3, sv 6  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#008.01` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#024.02` “When Rikki got to the house, Teddy and Teddy’s mother (she looked very white still, for she had been fainting) and Teddy’s father came out and almost cried over…”
- `jungle-book/en/c09#009.04` “Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swaying motion that he had inherited from his family. It looks very fun…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 10, sv 22  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#007.03` “The first thing she heard was a general chorus of “There goes Bill!” then the Rabbit’s voice along—“Catch him, you by the hedge!” then silence, and then another…”
- `alice/en/c04#004.03` ““Oh, you foolish Alice!” she answered herself. “How can you learn lessons in here? Why, there’s hardly room for you, and no room at all for any lesson-books!”  …”
- `alice/en/c04#005.01` ““Digging for apples, indeed!” said the Rabbit angrily. “Here! Come and help me out of this!” (Sounds of more broken glass.)  “Now tell me, Pat, what’s that in t…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 17  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#019.04` ““But why--but why should any wish to kill me?” said Mowgli.  “Look at me,” said Bagheera. And Mowgli looked at him steadily between the eyes. The big panther tu…”
- `oz/en/c12#011.03` “So the Tin Woodman was forced to return sorrowfully to his friends and tell them of the terrible Beast he had seen. They all wondered greatly at the many forms …”
- `jungle-book/en/c01#022.02` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004.01` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002.03` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#006.03` ““There--there! That was worth a little bruise,” said the brown bear tenderly. “Some day thou wilt remember me.” Then he turned aside to tell Bagheera how he had…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#006.03` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c13#003.01` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c12#004.02` “She left Dorothy alone and went back to the others. These she also led to rooms, and each one of them found himself lodged in a very pleasant part of the Palace…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 16, ru 29, sv 50  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#009.01` ““Forbidden,” said Bagheera, “but I still think Baloo should have warned thee against them.”  “I--I? How was I to guess he would play with such dirt. The Monkey …”
- `jungle-book/en/c03#036.02` ““Get the man-cub out of that trap; I can do no more,” Bagheera gasped. “Let us take the man-cub and go. They may attack again.”  “They will not move till I orde…”
- `jungle-book/en/c03#006.04` ““There--there! That was worth a little bruise,” said the brown bear tenderly. “Some day thou wilt remember me.” Then he turned aside to tell Bagheera how he had…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.25 (−0.25); first hit: en 34, ru 15, sv 22  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#004.01` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#003.03` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c15#001.01` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 4  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#023.02` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#026.02` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#028.02` “At night, just as the Northern Lights were winking and flashing through the fog, Kotick climbed a bare rock and looked down on the scattered nurseries and the t…”

### Largest losses of `parent-child-128-512` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 25, ru 31, sv 30  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#019.03` “There was a long hush, for no single wolf cared to fight Akela to the death. Then Shere Khan roared: “Bah! What have we to do with this toothless fool? He is do…”
- `jungle-book/en/c01#012.01` “As soon as he was old enough to understand things, Bagheera told him that he must never touch cattle because he had been bought into the Pack at the price of a …”
- `jungle-book/en/c01#010.01` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 8, ru 9, sv 5  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#005.04` “Nag was thinking to himself, and watching the least little movement in the grass behind Rikki-tikki. He knew that mongooses in the garden meant death sooner or …”
- `jungle-book/en/c09#007.01` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#018.01` ““Oh, it’s you,” said he. “What are you bothering for? All the cobras are dead. And if they weren’t, I’m here.”  Rikki-tikki had a right to be proud of himself. …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 3, sv 16  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#015.04` ““Yes,” said Mowgli, “all the jungle fear Bagheera--all except Mowgli.”  “Oh, thou art a man’s cub,” said the Black Panther very tenderly. “And even as I returne…”
- `jungle-book/en/c01#003.03` ““H’sh. It is neither bullock nor buck he hunts to-night,” said Mother Wolf. “It is Man.”  The whine had changed to a sort of humming purr that seemed to come fr…”
- `oz/en/c22#002.01` ““Welcome, O King of Beasts! You have come in good time to fight our enemy and bring peace to all the animals of the forest once more.”  “What is your trouble?” …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 11  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#018.05` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#002.01` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#001.04` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003.01` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002.03` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#005.01` ““Yes, and throw branches and dirt at old Baloo,” Mowgli went on. “They have promised me this. Ah!”  “Whoof!” Baloo’s big paw scooped Mowgli off Bagheera’s back,…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 16  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#002.03` “Now the Wicked Witch of the West had but one eye, yet that was as powerful as a telescope, and could see everywhere. So, as she sat in the door of her castle, s…”
- `oz/en/c06#004.04` ““I was born the son of a woodman who chopped down trees in the forest and sold the wood for a living. When I grew up, I too became a wood-chopper, and after my …”
- `oz/en/c06#005.01` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 12, ru 24, sv 43  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#005.01` ““Yes, and throw branches and dirt at old Baloo,” Mowgli went on. “They have promised me this. Ah!”  “Whoof!” Baloo’s big paw scooped Mowgli off Bagheera’s back,…”
- `jungle-book/en/c03#007.01` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”
- `jungle-book/en/c03#025.01` ““I am not sure that they did not pull me into a hundred little bearlings,” said Baloo, gravely shaking one leg after the other. “Wow! I am sore. Kaa, we owe the…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 3, ru 2, sv 5  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#018.01` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#019.02` “At night, just as the Northern Lights were winking and flashing through the fog, Kotick climbed a bare rock and looked down on the scattered nurseries and the t…”
- `jungle-book/en/c07#015.05` ““Ahem!” said Kotick. “Good sport, gentlemen?” The big things answered by bowing and waving their flippers like the Frog Footman. When they began feeding again K…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 24, ru 15, sv 56  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023.01` ““Come soon,” said Mother Wolf, “little naked son of mine. For, listen, child of man, I loved thee more than ever I loved my cubs.”  “I will surely come,” said M…”
- `jungle-book/en/c05#012.04` “But Mowgli’s plan was simple enough. All he wanted to do was to make a big circle uphill and get at the head of the ravine, and then take the bulls down it and …”
- `jungle-book/en/c05#018.02` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 3, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#004.04` “As she said this she looked down at her hands, and was surprised to see that she had put on one of the Rabbit’s little white kid gloves while she was talking. “…”
- `alice/en/c02#001.04` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#007.02` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”

### Largest losses of `parent-child-128-1024` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 16, sv 7  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#006.06` “Now you must be content to skip ten or eleven whole years, and only guess at all the wonderful life that Mowgli led among the wolves, because if it were written…”
- `jungle-book/en/c01#005.04` ““To kill a naked cub is shame. Besides, he may make better sport for you when he is grown. Baloo has spoken in his behalf. Now to Baloo’s word I will add one bu…”
- `jungle-book/en/c01#008.02` “By Red Flower Bagheera meant fire, only no creature in the jungle will call fire by its proper name. Every beast lives in deadly fear of it, and invents a hundr…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 12  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#001.07` “Chapter XII. The Search for the Wicked Witch  The soldier with the green whiskers led them through the streets of the Emerald City until they reached the room w…”
- `oz/en/c06#002.08` ““True,” the Tin Woodman returned. “So, if you will allow me to join your party, I will also go to the Emerald City and ask Oz to help me.”  “Come along,” said t…”
- `oz/en/c06#003.01` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”

### Largest losses of `parent-child-256-512` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 23, sv 19  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#019.02` “There was a long hush, for no single wolf cared to fight Akela to the death. Then Shere Khan roared: “Bah! What have we to do with this toothless fool? He is do…”
- `jungle-book/en/c01#012.01` “As soon as he was old enough to understand things, Bagheera told him that he must never touch cattle because he had been bought into the Pack at the price of a …”
- `jungle-book/en/c01#010.01` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 7, ru 6, sv 4  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#005.02` “Nag was thinking to himself, and watching the least little movement in the grass behind Rikki-tikki. He knew that mongooses in the garden meant death sooner or …”
- `jungle-book/en/c09#018.01` ““Oh, it’s you,” said he. “What are you bothering for? All the cobras are dead. And if they weren’t, I’m here.”  Rikki-tikki had a right to be proud of himself. …”
- `jungle-book/en/c09#014.01` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 6, sv 15  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#017.02` “Mowgli laughed a little short ugly laugh, for a stone had hit him in the mouth. “Run back, Messua. This is one of the foolish tales they tell under the big tree…”
- `jungle-book/en/c05#018.02` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c01#022.01` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 5, sv 20  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `oz/en/c12#008.02` ““I am Oz, the Great and Terrible,” spoke the Beast, in a voice that was one great roar. “Who are you, and why do you seek me?”  “I am a Woodman, and made of tin…”
- `jungle-book/en/c01#017.01` “Then he pressed his face close to the window and watched the fire on the hearth. He saw the husbandman’s wife get up and feed it in the night with black lumps. …”
- `jungle-book/en/c01#003.02` ““H’sh. It is neither bullock nor buck he hunts to-night,” said Mother Wolf. “It is Man.”  The whine had changed to a sort of humming purr that seemed to come fr…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 13  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#018.03` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#001.02` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#002.01` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003.01` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002.01` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004.02` ““Master Words for which people?” said Mowgli, delighted to show off. “The jungle has many tongues. I know them all.”  “A little thou knowest, but not much. See,…”

**oz-019** (fact) What protection did the Witch of the North give Dorothy for her journey?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 1, sv 14  
Evidence: “no one will dare injure a person who has been kissed by the Witch of the North”  
Top 3 (en):

- `oz/en/c03#006.01` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c13#006.02` ““Your commands shall be obeyed,” said the leader. Then, with a great deal of chattering and noise, the Winged Monkeys flew away to the place where Dorothy and h…”
- `oz/en/c13#008.01` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 20, ru 20, sv 31  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#001.02` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c15#003.01` ““We will carry you,” replied the King, and no sooner had he spoken than two of the Monkeys caught Dorothy in their arms and flew away with her. Others took the …”
- `oz/en/c11#004.01` “The woman now called to them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c04#002.01` “There were several roads nearby, but it did not take her long to find the one paved with yellow bricks. Within a short time she was walking briskly toward the E…”
- `oz/en/c23#002.02` “Dorothy ran down and helped the Scarecrow to his feet, and the Lion came up to her, feeling rather bruised and sore, and said, “It is useless to fight people wi…”
- `oz/en/c11#004.02` “The woman now called to them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 4  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#015.02` ““Ahem!” said Kotick. “Good sport, gentlemen?” The big things answered by bowing and waving their flippers like the Frog Footman. When they began feeding again K…”
- `jungle-book/en/c07#017.01` ““It’s Novastoshnah over again, but ten times better,” said Kotick. “Sea Cow must be wiser than I thought. Men can’t come down the cliffs, even if there were any…”
- `jungle-book/en/c07#019.01` “At night, just as the Northern Lights were winking and flashing through the fog, Kotick climbed a bare rock and looked down on the scattered nurseries and the t…”

### Largest losses of `parent-child-256-1024` against `fixed-512`

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 14, ru 19, sv 26  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#001.02` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c24#002.01` ““And I should have lived a coward forever,” declared the Lion, “and no beast in all the forest would have had a good word to say to me.”  “This is all true,” sa…”
- `oz/en/c15#002.01` ““We will carry you,” replied the King, and no sooner had he spoken than two of the Monkeys caught Dorothy in their arms and flew away with her. Others took the …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 495 | 495 | 0 | 0 | local | 0.0 s |
| `parent-child-64-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 3,310 | 1,502 | 57 | 0 | local | 27.1 s |
| `parent-child-64-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 3,210 | 2,601 | 20 | 0 | local | 8.8 s |
| `parent-child-128-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,804 | 1,426 | 12 | 0 | local | 5.7 s |
| `parent-child-128-384` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,739 | 1,385 | 12 | 0 | local | 5.2 s |
| `parent-child-128-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,692 | 1,692 | 0 | 0 | local | 0.0 s |
| `parent-child-128-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,605 | 1,605 | 0 | 0 | local | 0.0 s |
| `parent-child-256-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 985 | 671 | 10 | 0 | local | 5.0 s |
| `parent-child-256-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 923 | 651 | 9 | 0 | local | 4.4 s |

## Effective configurations

<details><summary><code>fixed-512</code></summary>

```json
{
  "name": "fixed-512",
  "description": "Fixed windows of 512 tokens, cut anywhere: the baseline.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 0
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-64-256</code></summary>

```json
{
  "name": "parent-child-64-256",
  "description": "Children of 64 tokens indexed; parents of 256 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 64,
      "parentTokens": 256
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-64-512</code></summary>

```json
{
  "name": "parent-child-64-512",
  "description": "Children of 64 tokens indexed; parents of 512 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 64,
      "parentTokens": 512
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-128-256</code></summary>

```json
{
  "name": "parent-child-128-256",
  "description": "Children of 128 tokens indexed; parents of 256 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 128,
      "parentTokens": 256
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-128-384</code></summary>

```json
{
  "name": "parent-child-128-384",
  "description": "Children of 128 tokens indexed; parents of 384 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 128,
      "parentTokens": 384
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-128-512</code></summary>

```json
{
  "name": "parent-child-128-512",
  "description": "Children of 128 tokens indexed; a hit returns its paragraph-pack parent of 512.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 128,
      "parentTokens": 512
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-128-1024</code></summary>

```json
{
  "name": "parent-child-128-1024",
  "description": "Children of 128 tokens indexed; a hit returns its paragraph-pack parent of 1024.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 128,
      "parentTokens": 1024
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-256-512</code></summary>

```json
{
  "name": "parent-child-256-512",
  "description": "Children of 256 tokens indexed; parents of 512 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 256,
      "parentTokens": 512
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

<details><summary><code>parent-child-256-1024</code></summary>

```json
{
  "name": "parent-child-256-1024",
  "description": "Children of 256 tokens indexed; parents of 1024 returned.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "parent-child",
      "childTokens": 256,
      "parentTokens": 1024
    },
    "headers": "none",
    "embedding": "embeddinggemma"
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

## Conclusion

Tuning run (dev). Children of 128 tokens are the best match unit (64 is too small, 256 too big); parents of 256–512
give the best budget recall (`parent-child-128-256` B1000 0.64, B2000 0.73), parents of 1024 the best recall@k.
Against `paragraph-pack-256-o1`, `parent-child-128-256` shows no difference on any metric (B2000 −0.004 [−0.06, +0.04]),
so the extra machinery is not worth it for the default.
