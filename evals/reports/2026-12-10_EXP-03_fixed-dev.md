# EXP-03 — fixed-dev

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
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.5 s | embed 0.12 / 0.60 ms, search 0.43 / 0.76 ms |
| `fixed-128` | dense | fixed-128 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,181 | 1 / 125 / 130 | 1,181 / 147,967 | 17.3 s | embed 0.17 / 0.35 ms, search 1.50 / 2.01 ms |
| `fixed-256` | dense | fixed-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 601 | 8 / 246 / 258 | 601 / 147,909 | 0.2 s | embed 0.11 / 0.20 ms, search 0.57 / 0.76 ms |
| `fixed-1024` | dense | fixed-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 174 | 34 / 850 / 1025 | 174 / 147,856 | 6.0 s | embed 0.11 / 0.14 ms, search 0.03 / 0.04 ms |
| `fixed-256-o26` | dense | fixed-256-o26 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 662 | 30 / 247 / 258 | 662 / 163,795 | 10.9 s | embed 0.10 / 0.17 ms, search 0.10 / 0.12 ms |
| `fixed-256-o51` | dense | fixed-256-o51 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 731 | 52 / 250 / 258 | 731 / 182,595 | 11.9 s | embed 0.18 / 0.31 ms, search 0.17 / 0.24 ms |
| `fixed-512-o51` | dense | fixed-512-o51 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 341 | 62 / 477 / 514 | 341 / 162,666 | 6.8 s | embed 0.18 / 0.24 ms, search 0.09 / 0.12 ms |
| `fixed-512-o102` | dense | fixed-512-o102 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 375 | 101 / 483 / 514 | 375 / 180,923 | 7.2 s | embed 0.18 / 0.28 ms, search 0.10 / 0.14 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | 0.69 [0.58, 0.79] | 0.79 [0.69, 0.87] | 0.75 [0.65, 0.85] | 0.42 [0.32, 0.52] | 0.62 [0.50, 0.73] | 0.58 [0.48, 0.67] | 4,812 |
| `fixed-128` | 0.59 [0.47, 0.70] | 0.67 [0.56, 0.77] | 0.64 [0.52, 0.75] | **0.64 [0.53, 0.75]** | **0.71 [0.61, 0.81]** | 0.52 [0.42, 0.62] | 1,269 |
| `fixed-256` | 0.59 [0.48, 0.70] | 0.73 [0.63, 0.83] | 0.70 [0.59, 0.81] | 0.54 [0.43, 0.65] | 0.67 [0.56, 0.77] | 0.53 [0.44, 0.62] | 2,477 |
| `fixed-1024` | **0.74 [0.65, 0.83]** | **0.87 [0.79, 0.93]** | **0.84 [0.75, 0.91]** | 0.08 [0.02, 0.17] | 0.45 [0.35, 0.55] | **0.62 [0.54, 0.70]** | 8,680 |
| `fixed-256-o26` | 0.62 [0.52, 0.73] | 0.75 [0.64, 0.83] | 0.70 [0.59, 0.80] | 0.57 [0.46, 0.68] | 0.69 [0.58, 0.78] | 0.57 [0.46, 0.66] | 2,485 |
| `fixed-256-o51` | 0.62 [0.52, 0.72] | 0.77 [0.68, 0.85] | 0.73 [0.62, 0.82] | 0.57 [0.47, 0.67] | 0.70 [0.61, 0.80] | 0.59 [0.50, 0.68] | 2,503 |
| `fixed-512-o51` | 0.65 [0.55, 0.75] | 0.76 [0.67, 0.85] | 0.72 [0.61, 0.81] | 0.42 [0.32, 0.52] | 0.61 [0.50, 0.72] | 0.58 [0.48, 0.67] | 4,753 |
| `fixed-512-o102` | 0.70 [0.62, 0.79] | 0.83 [0.75, 0.90] | 0.78 [0.69, 0.87] | 0.42 [0.32, 0.52] | 0.62 [0.53, 0.72] | 0.60 [0.52, 0.69] | 4,862 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.39 | 0.59 | 0.69 | 0.79 | 0.87 | 0.35 | 0.55 | 0.62 | 0.75 | 0.84 | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | 0.58 | 470 | 1,430 | 2,389 | 4,812 | 9,574 | 0.006 |
| `fixed-128` | 0.39 | 0.52 | 0.59 | 0.67 | 0.74 | 0.36 | 0.47 | 0.55 | 0.64 | 0.70 | 0.52 | 0.64 | 0.68 | 0.71 | 0.75 | 0.78 | 0.52 | 127 | 381 | 635 | 1,269 | 2,535 | 0.006 |
| `fixed-256` | 0.36 | 0.54 | 0.59 | 0.73 | 0.81 | 0.32 | 0.50 | 0.55 | 0.70 | 0.78 | 0.37 | 0.54 | 0.61 | 0.67 | 0.75 | 0.79 | 0.53 | 246 | 741 | 1,234 | 2,477 | 4,978 | 0.006 |
| `fixed-1024` | 0.42 | 0.64 | 0.74 | 0.87 | 0.93 | 0.37 | 0.59 | 0.67 | 0.84 | 0.92 | 0.04 | 0.08 | 0.44 | 0.45 | 0.60 | 0.67 | 0.62 | 850 | 2,624 | 4,364 | 8,680 | 17,622 | 0.007 |
| `fixed-256-o26` | 0.39 | 0.56 | 0.62 | 0.75 | 0.83 | 0.34 | 0.50 | 0.56 | 0.70 | 0.79 | 0.40 | 0.57 | 0.63 | 0.69 | 0.78 | 0.80 | 0.57 | 243 | 741 | 1,240 | 2,485 | 4,978 | 0.006 |
| `fixed-256-o51` | 0.41 | 0.57 | 0.62 | 0.77 | 0.84 | 0.36 | 0.50 | 0.55 | 0.73 | 0.79 | 0.42 | 0.57 | 0.62 | 0.70 | 0.77 | 0.80 | 0.59 | 249 | 748 | 1,248 | 2,503 | 5,017 | 0.006 |
| `fixed-512-o51` | 0.40 | 0.58 | 0.65 | 0.76 | 0.87 | 0.36 | 0.53 | 0.59 | 0.72 | 0.84 | 0.07 | 0.42 | 0.56 | 0.61 | 0.67 | 0.72 | 0.58 | 461 | 1,415 | 2,359 | 4,753 | 9,598 | 0.006 |
| `fixed-512-o102` | 0.40 | 0.61 | 0.70 | 0.83 | 0.91 | 0.34 | 0.55 | 0.64 | 0.78 | 0.87 | 0.08 | 0.42 | 0.53 | 0.62 | 0.74 | 0.78 | 0.60 | 467 | 1,458 | 2,431 | 4,862 | 9,753 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | ≈ 4 |
| `fixed-128` | **0.52** | **0.64** | **0.68** | **0.71** | 0.75 | 0.78 | ≈ 16 |
| `fixed-256` | 0.37 | 0.54 | 0.61 | 0.67 | 0.75 | 0.79 | ≈ 8 |
| `fixed-1024` | 0.04 | 0.08 | 0.44 | 0.45 | 0.60 | 0.67 | ≈ 2 |
| `fixed-256-o26` | 0.40 | 0.57 | 0.63 | 0.69 | **0.78** | **0.80** | ≈ 8 |
| `fixed-256-o51` | 0.42 | 0.57 | 0.62 | 0.70 | 0.77 | 0.80 | ≈ 8 |
| `fixed-512-o51` | 0.07 | 0.42 | 0.56 | 0.61 | 0.67 | 0.72 | ≈ 4 |
| `fixed-512-o102` | 0.08 | 0.42 | 0.53 | 0.62 | 0.74 | 0.78 | ≈ 4 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `fixed-128` | -0.10 [-0.20, -0.01] worse | -0.12 [-0.22, -0.03] worse | -0.12 [-0.22, -0.01] worse | +0.22 [+0.12, +0.32] better | +0.09 [-0.01, +0.18] no difference | -0.06 [-0.15, +0.03] no difference |
| `fixed-256` | -0.09 [-0.19, -0.01] worse | -0.06 [-0.12, +0.01] no difference | -0.05 [-0.13, +0.02] no difference | +0.12 [+0.04, +0.20] better | +0.05 [-0.04, +0.14] no difference | -0.04 [-0.11, +0.02] no difference |
| `fixed-1024` | +0.05 [-0.05, +0.15] no difference | +0.08 [+0.02, +0.15] better | +0.08 [+0.02, +0.16] better | -0.34 [-0.45, -0.24] worse | -0.17 [-0.28, -0.08] worse | +0.04 [-0.02, +0.11] no difference |
| `fixed-256-o26` | -0.07 [-0.15, +0.01] no difference | -0.04 [-0.11, +0.03] no difference | -0.05 [-0.13, +0.02] no difference | +0.15 [+0.05, +0.24] better | +0.07 [-0.02, +0.16] no difference | -0.01 [-0.09, +0.07] no difference |
| `fixed-256-o51` | -0.07 [-0.15, +0.02] no difference | -0.02 [-0.09, +0.06] no difference | -0.02 [-0.10, +0.06] no difference | +0.15 [+0.06, +0.24] better | +0.08 [+0.01, +0.16] better | +0.01 [-0.06, +0.08] no difference |
| `fixed-512-o51` | -0.03 [-0.12, +0.05] no difference | -0.02 [-0.09, +0.04] no difference | -0.04 [-0.11, +0.04] no difference | -0.01 [-0.08, +0.07] no difference | -0.01 [-0.08, +0.06] no difference | 0.00 [-0.06, +0.07] no difference |
| `fixed-512-o102` | +0.02 [-0.06, +0.10] no difference | +0.04 [-0.01, +0.10] no difference | +0.03 [-0.02, +0.10] no difference | 0.00 [-0.07, +0.06] no difference | 0.00 [-0.08, +0.09] no difference | +0.03 [-0.04, +0.09] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.77 [0.66, 0.86] | 0.83 [0.72, 0.92] | 0.78 [0.65, 0.87] | 0.54 [0.40, 0.67] | 0.72 [0.60, 0.82] | 0.69 [0.59, 0.79] |
| `fixed-512` | ru | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.88] | 0.75 [0.62, 0.85] | 0.45 [0.32, 0.57] | 0.62 [0.50, 0.74] | 0.59 [0.47, 0.70] |
| `fixed-512` | sv | 0.62 [0.48, 0.74] | 0.75 [0.63, 0.87] | 0.73 [0.60, 0.85] | 0.28 [0.17, 0.40] | 0.52 [0.38, 0.64] | 0.45 [0.35, 0.55] |
| `fixed-128` | en | 0.63 [0.51, 0.74] | 0.72 [0.62, 0.82] | 0.69 [0.56, 0.80] | 0.69 [0.58, 0.80] | 0.73 [0.62, 0.83] | 0.58 [0.47, 0.68] |
| `fixed-128` | ru | 0.62 [0.50, 0.74] | 0.69 [0.57, 0.79] | 0.65 [0.53, 0.76] | 0.67 [0.55, 0.78] | 0.73 [0.62, 0.84] | 0.54 [0.42, 0.64] |
| `fixed-128` | sv | 0.52 [0.39, 0.64] | 0.59 [0.47, 0.72] | 0.56 [0.44, 0.69] | 0.57 [0.44, 0.70] | 0.67 [0.55, 0.78] | 0.45 [0.34, 0.56] |
| `fixed-256` | en | 0.66 [0.54, 0.77] | 0.77 [0.66, 0.87] | 0.73 [0.62, 0.84] | 0.65 [0.53, 0.77] | 0.70 [0.59, 0.81] | 0.61 [0.51, 0.71] |
| `fixed-256` | ru | 0.63 [0.49, 0.74] | 0.76 [0.65, 0.86] | 0.73 [0.62, 0.84] | 0.56 [0.42, 0.68] | 0.73 [0.61, 0.83] | 0.55 [0.43, 0.65] |
| `fixed-256` | sv | 0.50 [0.37, 0.62] | 0.67 [0.54, 0.78] | 0.64 [0.51, 0.76] | 0.42 [0.29, 0.54] | 0.58 [0.45, 0.70] | 0.44 [0.32, 0.54] |
| `fixed-1024` | en | 0.85 [0.75, 0.93] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.08 [0.02, 0.16] | 0.56 [0.45, 0.68] | 0.74 [0.65, 0.83] |
| `fixed-1024` | ru | 0.67 [0.55, 0.79] | 0.85 [0.75, 0.93] | 0.82 [0.71, 0.91] | 0.08 [0.02, 0.16] | 0.45 [0.33, 0.57] | 0.61 [0.50, 0.71] |
| `fixed-1024` | sv | 0.70 [0.58, 0.81] | 0.81 [0.71, 0.90] | 0.76 [0.65, 0.87] | 0.09 [0.02, 0.17] | 0.33 [0.22, 0.45] | 0.51 [0.42, 0.61] |
| `fixed-256-o26` | en | 0.66 [0.54, 0.77] | 0.82 [0.72, 0.91] | 0.78 [0.67, 0.89] | 0.60 [0.48, 0.71] | 0.76 [0.64, 0.85] | 0.62 [0.52, 0.72] |
| `fixed-256-o26` | ru | 0.67 [0.55, 0.79] | 0.74 [0.62, 0.85] | 0.69 [0.56, 0.82] | 0.58 [0.45, 0.70] | 0.72 [0.60, 0.84] | 0.58 [0.46, 0.67] |
| `fixed-256-o26` | sv | 0.53 [0.40, 0.66] | 0.68 [0.55, 0.79] | 0.62 [0.49, 0.75] | 0.53 [0.40, 0.66] | 0.58 [0.45, 0.70] | 0.50 [0.38, 0.62] |
| `fixed-256-o51` | en | 0.66 [0.55, 0.77] | 0.81 [0.71, 0.90] | 0.76 [0.65, 0.87] | 0.64 [0.53, 0.75] | 0.74 [0.64, 0.85] | 0.66 [0.56, 0.76] |
| `fixed-256-o51` | ru | 0.67 [0.55, 0.77] | 0.82 [0.72, 0.91] | 0.78 [0.67, 0.87] | 0.63 [0.51, 0.74] | 0.75 [0.64, 0.85] | 0.59 [0.49, 0.70] |
| `fixed-256-o51` | sv | 0.53 [0.41, 0.65] | 0.68 [0.55, 0.79] | 0.64 [0.51, 0.76] | 0.45 [0.32, 0.57] | 0.62 [0.49, 0.74] | 0.51 [0.41, 0.63] |
| `fixed-512-o51` | en | 0.70 [0.59, 0.81] | 0.78 [0.68, 0.88] | 0.73 [0.60, 0.84] | 0.49 [0.37, 0.62] | 0.68 [0.56, 0.79] | 0.65 [0.55, 0.75] |
| `fixed-512-o51` | ru | 0.66 [0.55, 0.78] | 0.80 [0.69, 0.89] | 0.75 [0.64, 0.85] | 0.45 [0.32, 0.57] | 0.61 [0.48, 0.73] | 0.60 [0.49, 0.70] |
| `fixed-512-o51` | sv | 0.60 [0.47, 0.72] | 0.72 [0.60, 0.83] | 0.67 [0.55, 0.80] | 0.32 [0.20, 0.43] | 0.54 [0.42, 0.66] | 0.49 [0.38, 0.60] |
| `fixed-512-o102` | en | 0.81 [0.71, 0.89] | 0.90 [0.83, 0.96] | 0.85 [0.75, 0.95] | 0.46 [0.34, 0.58] | 0.71 [0.58, 0.81] | 0.67 [0.57, 0.76] |
| `fixed-512-o102` | ru | 0.70 [0.59, 0.81] | 0.86 [0.77, 0.94] | 0.82 [0.71, 0.91] | 0.45 [0.33, 0.57] | 0.66 [0.54, 0.78] | 0.65 [0.54, 0.75] |
| `fixed-512-o102` | sv | 0.61 [0.49, 0.73] | 0.72 [0.61, 0.83] | 0.67 [0.55, 0.80] | 0.35 [0.23, 0.47] | 0.51 [0.39, 0.63] | 0.50 [0.40, 0.60] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.66 [0.46, 0.85] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-128` | 0.68 [0.48, 0.85] | 0.73 [0.47, 0.97] | 0.44 [0.20, 0.71] | 0.69 [0.44, 0.92] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `fixed-256` | 0.80 [0.63, 0.93] | 0.73 [0.47, 0.97] | 0.52 [0.30, 0.75] | 0.64 [0.31, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.00, 1.00] |
| `fixed-1024` | 0.90 [0.77, 0.98] | 0.80 [0.60, 0.97] | 0.74 [0.56, 0.91] | 0.94 [0.89, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `fixed-256-o26` | 0.73 [0.57, 0.88] | 0.83 [0.63, 0.97] | 0.59 [0.33, 0.81] | 0.72 [0.61, 0.86] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `fixed-256-o51` | 0.88 [0.76, 0.98] | 0.73 [0.47, 0.97] | 0.54 [0.29, 0.79] | 0.64 [0.47, 0.81] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `fixed-512-o51` | 0.80 [0.65, 0.93] | 0.87 [0.63, 1.00] | 0.59 [0.37, 0.79] | 0.64 [0.36, 0.92] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `fixed-512-o102` | 0.84 [0.72, 0.94] | 0.87 [0.63, 1.00] | 0.67 [0.46, 0.85] | 0.81 [0.64, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.53 [0.27, 0.80] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-128` | 0.67 [0.47, 0.85] | 0.73 [0.47, 0.97] | 0.40 [0.13, 0.67] | 0.61 [0.33, 0.89] | 1.00 [1.00, 1.00] | 0.22 [0.00, 0.67] |
| `fixed-256` | 0.80 [0.63, 0.93] | 0.73 [0.47, 0.97] | 0.40 [0.13, 0.67] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `fixed-1024` | 0.90 [0.77, 0.98] | 0.80 [0.60, 0.97] | 0.60 [0.37, 0.87] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `fixed-256-o26` | 0.73 [0.57, 0.88] | 0.83 [0.63, 0.97] | 0.47 [0.20, 0.73] | 0.56 [0.39, 0.78] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `fixed-256-o51` | 0.87 [0.75, 0.97] | 0.73 [0.47, 0.97] | 0.47 [0.20, 0.73] | 0.50 [0.28, 0.78] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `fixed-512-o51` | 0.80 [0.65, 0.93] | 0.87 [0.63, 1.00] | 0.43 [0.20, 0.67] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `fixed-512-o102` | 0.83 [0.70, 0.93] | 0.87 [0.63, 1.00] | 0.53 [0.30, 0.77] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.53, 0.93] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-128` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.53 [0.27, 0.80] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256` | 0.85 [0.70, 1.00] | 0.70 [0.40, 1.00] | 0.62 [0.37, 0.85] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-1024` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.91 [0.77, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `fixed-256-o26` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.68 [0.42, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `fixed-256-o51` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.63 [0.33, 0.90] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `fixed-512-o51` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.60 [0.33, 0.87] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-512-o102` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.54, 0.97] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.65 [0.38, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-128` | 0.63 [0.43, 0.83] | 0.80 [0.50, 1.00] | 0.43 [0.17, 0.70] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-1024` | 0.85 [0.65, 1.00] | 0.80 [0.50, 1.00] | 0.65 [0.38, 0.88] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `fixed-256-o26` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.56 [0.28, 0.80] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256-o51` | 0.90 [0.75, 1.00] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `fixed-512-o51` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.63 [0.41, 0.83] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-512-o102` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.68 [0.45, 0.89] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.55, 0.95] | 0.80 [0.50, 1.00] | 0.58 [0.33, 0.85] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-128` | 0.70 [0.50, 0.90] | 0.60 [0.30, 0.90] | 0.36 [0.13, 0.63] | 0.42 [0.08, 0.75] | 1.00 [1.00, 1.00] | 0.17 [0.00, 0.50] |
| `fixed-256` | 0.75 [0.55, 0.90] | 0.70 [0.40, 0.90] | 0.44 [0.22, 0.70] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-1024` | 0.90 [0.75, 1.00] | 0.70 [0.40, 0.90] | 0.65 [0.38, 0.88] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256-o26` | 0.70 [0.50, 0.90] | 0.70 [0.40, 0.90] | 0.52 [0.25, 0.78] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256-o51` | 0.83 [0.65, 0.95] | 0.70 [0.40, 0.90] | 0.48 [0.20, 0.75] | 0.25 [0.00, 0.58] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-512-o51` | 0.75 [0.55, 0.90] | 0.80 [0.50, 1.00] | 0.54 [0.28, 0.79] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-512-o102` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.55 [0.25, 0.80] | 0.67 [0.42, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.38 [0.22, 0.53] | 0.50 [0.27, 0.70] | 0.27 [0.09, 0.51] | 0.31 [0.08, 0.53] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.33] |
| `fixed-128` | 0.67 [0.47, 0.85] | 0.70 [0.43, 0.93] | 0.41 [0.18, 0.67] | 0.64 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `fixed-256` | 0.57 [0.38, 0.75] | 0.50 [0.23, 0.73] | 0.41 [0.18, 0.66] | 0.39 [0.11, 0.67] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `fixed-1024` | 0.05 [0.00, 0.15] | 0.10 [0.00, 0.30] | 0.15 [0.02, 0.37] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `fixed-256-o26` | 0.60 [0.43, 0.77] | 0.53 [0.30, 0.77] | 0.36 [0.14, 0.60] | 0.50 [0.25, 0.75] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256-o51` | 0.63 [0.45, 0.80] | 0.57 [0.33, 0.77] | 0.35 [0.15, 0.57] | 0.36 [0.17, 0.53] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-512-o51` | 0.38 [0.22, 0.57] | 0.43 [0.20, 0.67] | 0.23 [0.06, 0.46] | 0.36 [0.11, 0.61] | 0.89 [0.78, 1.00] | 0.39 [0.00, 0.67] |
| `fixed-512-o102` | 0.37 [0.18, 0.53] | 0.50 [0.27, 0.70] | 0.31 [0.12, 0.52] | 0.42 [0.17, 0.67] | 0.72 [0.44, 0.94] | 0.28 [0.00, 0.50] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.63 [0.45, 0.80] | 0.73 [0.50, 0.93] | 0.36 [0.16, 0.62] | 0.50 [0.22, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-128` | 0.73 [0.55, 0.90] | 0.80 [0.57, 0.97] | 0.46 [0.23, 0.72] | 0.69 [0.44, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256` | 0.75 [0.57, 0.90] | 0.70 [0.43, 0.93] | 0.47 [0.25, 0.72] | 0.44 [0.22, 0.72] | 1.00 [1.00, 1.00] | 0.44 [0.00, 0.67] |
| `fixed-1024` | 0.48 [0.30, 0.67] | 0.50 [0.27, 0.73] | 0.31 [0.17, 0.51] | 0.28 [0.11, 0.44] | 0.61 [0.28, 0.94] | 0.50 [0.00, 1.00] |
| `fixed-256-o26` | 0.67 [0.50, 0.82] | 0.83 [0.63, 0.97] | 0.49 [0.22, 0.74] | 0.56 [0.31, 0.81] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `fixed-256-o51` | 0.80 [0.63, 0.93] | 0.67 [0.40, 0.90] | 0.49 [0.26, 0.72] | 0.50 [0.36, 0.67] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `fixed-512-o51` | 0.70 [0.53, 0.87] | 0.60 [0.37, 0.83] | 0.31 [0.10, 0.56] | 0.50 [0.22, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-512-o102` | 0.65 [0.50, 0.78] | 0.73 [0.50, 0.90] | 0.39 [0.18, 0.64] | 0.47 [0.25, 0.72] | 0.83 [0.50, 1.00] | 0.72 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.69 [0.52, 0.83] | 0.87 [0.73, 0.98] | 0.83 [0.67, 0.97] |
| `fixed-128` | 0.66 [0.48, 0.83] | 0.85 [0.69, 0.98] | 0.50 [0.28, 0.72] |
| `fixed-256` | 0.69 [0.52, 0.84] | 0.91 [0.79, 1.00] | 0.61 [0.41, 0.80] |
| `fixed-1024` | 0.76 [0.61, 0.89] | 0.94 [0.88, 1.00] | 0.92 [0.82, 1.00] |
| `fixed-256-o26` | 0.69 [0.53, 0.83] | 0.91 [0.82, 0.99] | 0.65 [0.48, 0.83] |
| `fixed-256-o51` | 0.70 [0.55, 0.84] | 0.95 [0.89, 1.00] | 0.67 [0.48, 0.84] |
| `fixed-512-o51` | 0.69 [0.54, 0.83] | 0.85 [0.69, 0.98] | 0.77 [0.60, 0.92] |
| `fixed-512-o102` | 0.76 [0.62, 0.89] | 0.87 [0.77, 0.95] | 0.87 [0.73, 0.98] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.33 [0.17, 0.48] | 0.62 [0.47, 0.76] | 0.34 [0.18, 0.52] |
| `fixed-128` | 0.65 [0.46, 0.82] | 0.81 [0.64, 0.96] | 0.47 [0.25, 0.69] |
| `fixed-256` | 0.45 [0.28, 0.63] | 0.73 [0.55, 0.89] | 0.47 [0.28, 0.65] |
| `fixed-1024` | 0.11 [0.00, 0.24] | 0.13 [0.00, 0.30] | 0.00 [0.00, 0.00] |
| `fixed-256-o26` | 0.57 [0.40, 0.72] | 0.70 [0.52, 0.86] | 0.45 [0.25, 0.68] |
| `fixed-256-o51` | 0.57 [0.40, 0.72] | 0.67 [0.50, 0.83] | 0.48 [0.29, 0.67] |
| `fixed-512-o51` | 0.38 [0.23, 0.53] | 0.60 [0.41, 0.76] | 0.28 [0.10, 0.49] |
| `fixed-512-o102` | 0.39 [0.24, 0.54] | 0.63 [0.44, 0.80] | 0.25 [0.12, 0.40] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.51 [0.33, 0.67] | 0.80 [0.65, 0.94] | 0.57 [0.38, 0.76] |
| `fixed-128` | 0.71 [0.53, 0.85] | 0.85 [0.69, 0.98] | 0.57 [0.37, 0.77] |
| `fixed-256` | 0.63 [0.46, 0.79] | 0.86 [0.72, 0.98] | 0.52 [0.31, 0.72] |
| `fixed-1024` | 0.45 [0.30, 0.60] | 0.51 [0.31, 0.70] | 0.39 [0.20, 0.58] |
| `fixed-256-o26` | 0.64 [0.48, 0.79] | 0.81 [0.67, 0.93] | 0.61 [0.41, 0.80] |
| `fixed-256-o51` | 0.66 [0.50, 0.80] | 0.87 [0.76, 0.95] | 0.60 [0.39, 0.80] |
| `fixed-512-o51` | 0.59 [0.42, 0.75] | 0.75 [0.57, 0.88] | 0.51 [0.29, 0.72] |
| `fixed-512-o102` | 0.59 [0.43, 0.73] | 0.78 [0.62, 0.91] | 0.51 [0.33, 0.70] |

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

### Largest losses of `fixed-128` against `fixed-512`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 77, ru 43, sv —  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#014` “thoroughly enjoy The pepper when he pleases!”  CHORUS.  “Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the b…”
- `alice/en/c06#010` “,” said the Duchess; “and that’s a fact.”  Alice did not at all like the tone of this remark, and thought it would be as well to introduce some other subject of…”
- `alice/en/c06#015` “thought Alice. The poor little thing was snorting like a steam-engine when she caught it, and kept doubling itself up and straightening itself out again, so tha…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 28, ru 44, sv 34  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#037` “day, and at night see how Bagheera did his killing. Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was o…”
- `jungle-book/en/c01#062` “no word of the Law of the Jungle.”  “Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something tha…”
- `jungle-book/en/c03#013` “my own, and lead them through the branches all day long.”  “What is this new folly, little dreamer of dreams?” said Bagheera.  “Yes, and throw branches and dirt…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 36, sv 12  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#049` “only no creature in the jungle will call fire by its proper name. Every beast lives in deadly fear of it, and invents a hundred ways of describing it.  “The Red…”
- `oz/en/c12#029` “of Fire, so fierce and glowing he could scarcely bear to gaze upon it. His first thought was that Oz had by accident caught on fire and was burning up; but when…”
- `jungle-book/en/c01#055` “he met Bagheera with the morning dew shining like moonstones on his coat.  “Akela has missed,” said the Panther. “They would have killed him last night, but the…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 20, sv 17  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#009` “he reached the ground: “I come for Bagheera and not for thee, fat old Baloo!”  “That is all one to me,” said Baloo, though he was hurt and grieved. “Tell Baghee…”
- `jungle-book/en/c03#013` “my own, and lead them through the branches all day long.”  “What is this new folly, little dreamer of dreams?” said Bagheera.  “Yes, and throw branches and dirt…”
- `jungle-book/en/c03#012` “the jungle, because neither snake, bird, nor beast would hurt him.  “No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “E…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.78 (−0.78); first hit: en 13, ru 12, sv 17  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#018` “what it means to do next. Rikki-tikki did not care to follow them, for he did not feel sure that he could manage two snakes at once. So he trotted off to the gr…”
- `jungle-book/en/c09#020` “snakeling that lies for choice on the dusty earth; and his bite is as dangerous as the cobra’s. But he is so small that nobody thinks of him, and so he does the…”
- `jungle-book/en/c09#053` “still lay on the veranda, and Nagaina came nearer and nearer to it, till at last, while Rikki-tikki was drawing breath, she caught it in her mouth, turned to th…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 3, sv 56  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#015` “tin. After this the enchanted axe cut off my arms, one after the other; but, nothing daunted, I had them replaced with tin ones. The Wicked Witch then made the …”
- `oz/en/c06#014` “cut off my left leg.  “This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith an…”
- `oz/en/c17#005` “the Throne Room and knocked at the door.  “Come in,” called Oz, and the Woodman entered and said, “I have come for my heart.”  “Very well,” answered the little …”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#008` “.  The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds me…”
- `oz/en/c03#002` “of amazement and looked about her, her eyes growing bigger and bigger at the wonderful sights she saw.  The cyclone had set the house down very gently—for a cyc…”
- `oz/en/c02#006` “was washing the dishes.  From the far north they heard a low wail of the wind, and Uncle Henry and Dorothy could see where the long grass bowed in waves before …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 1, sv 11  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#005` “chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty or fifty thousand oth…”
- `jungle-book/en/c07#003` “come in the summer months by hundreds and hundreds of thousands out of the cold gray sea. For Novastoshnah Beach has the finest accommodation for seals of any p…”
- `jungle-book/en/c07#004` “on his front flippers he stood more than four feet clear of the ground, and his weight, if anyone had been bold enough to weigh him, was nearly seven hundred po…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 9, ru 3, sv 35  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#062` “Kotick could hardly believe that he had been under them.  He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea L…”
- `jungle-book/en/c07#069` “.”  “Hear you, fat pigs of the sea. Who comes with me to the Sea Cow’s tunnel? Answer, or I shall teach you again,” roared Kotick.  There was a murmur like the …”
- `jungle-book/en/c07#056` “ick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping to hold absurd …”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 17  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#011` “he sat sideways, drumming with his heels on the glossy skin and making the worst faces he could think of at Baloo.  “There--there! That was worth a little bruis…”
- `jungle-book/en/c03#010` “Baloo for his teachings. Say the word for the Hunting-People, then--great scholar.”  “We be of one blood, ye and I,” said Mowgli, giving the words the Bear acce…”
- `jungle-book/en/c03#032` “eat! Roll me into the hives of the wild bees that I may be stung to death, and bury me with the Hyaena, for I am most miserable of bears! Arulala! Wahooa! O Mow…”

### Largest losses of `fixed-256` against `fixed-512`

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 27, ru 25, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#025` “only no creature in the jungle will call fire by its proper name. Every beast lives in deadly fear of it, and invents a hundred ways of describing it.  “The Red…”
- `oz/en/c12#015` “of Fire, so fierce and glowing he could scarcely bear to gaze upon it. His first thought was that Oz had by accident caught on fire and was burning up; but when…”
- `jungle-book/en/c03#017` “ago,” said Bagheera impatiently. “Baloo, thou hast neither memory nor respect. What would the jungle think if I, the Black Panther, curled myself up like Ikki t…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 14, sv 14  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#019` “day, and at night see how Bagheera did his killing. Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was o…”
- `jungle-book/en/c01#020` “was always crossing his path in the jungle, for as Akela grew older and feebler the lame tiger had come to be great friends with the younger wolves of the Pack,…”
- `jungle-book/en/c01#022` “when he cannot kill his buck, and then he will be leader no more. Many of the wolves that looked thee over when thou wast brought to the Council first are old t…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 3, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “he reached the ground: “I come for Bagheera and not for thee, fat old Baloo!”  “That is all one to me,” said Baloo, though he was hurt and grieved. “Tell Baghee…”
- `jungle-book/en/c03#002` “as they can repeat the Hunting Verse--“Feet that make no noise; eyes that can see in the dark; ears that can hear the winds in their lairs, and sharp white teet…”
- `jungle-book/en/c03#003` “an intruder. Then, too, Mowgli was taught the Strangers’ Hunting Call, which must be repeated aloud till it is answered, whenever one of the Jungle-People hunts…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.00, baseline 0.50 (−0.50); first hit: en 25, ru 12, sv 15  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#007` “the Winkies, and gave them sharp spears, telling them to go to the strangers and destroy them.  The Winkies were not a brave people, but they had to do as they …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#003` “blew upon a silver whistle that hung around her neck.  At once there came running to her from all directions a pack of great wolves. They had long legs and fier…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.33, baseline 0.78 (−0.44); first hit: en 5, ru 4, sv 7  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#030` “ate all that was given him till he could eat no more, and went to bed on Teddy’s shoulder, where Teddy’s mother saw him when she came to look late at night.  “H…”
- `jungle-book/en/c09#009` “Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and it…”
- `jungle-book/en/c09#023` “ly hidden, he found twenty-five eggs, about the size of a bantam’s eggs, but with whitish skin instead of shell.  “I was not a day too soon,” he said, for he co…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 2, sv 8  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#002` “come in the summer months by hundreds and hundreds of thousands out of the cold gray sea. For Novastoshnah Beach has the finest accommodation for seals of any p…”
- `jungle-book/en/c07#034` “bachelors in all directions; and Sea Catch gave a roar and shouted: “He may be a fool, but he is the best fighter on the beaches! Don’t tackle your father, my s…”
- `jungle-book/en/c07#003` “chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty or fifty thousand oth…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 1, ru 1, sv 15  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#028` “and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; and the Sea People talk nearly as …”
- `jungle-book/en/c07#018` “year, of course the men get to know of it, and unless you can find an island where no men ever come you will always be driven.”  “Isn’t there any such island?” …”
- `jungle-book/en/c07#031` “men; and the shoals to seaward would knock a ship to splinters. If any place in the sea is safe, this is it.”  He began to think of the seal he had left behind …”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 40  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#008` “tin. After this the enchanted axe cut off my arms, one after the other; but, nothing daunted, I had them replaced with tin ones. The Wicked Witch then made the …”
- `oz/en/c06#009` “proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one danger—that my joints would rust; but I kept an oil-can in …”
- `oz/en/c06#007` “build a better house for her; so I set to work harder than ever. But the girl lived with an old woman who did not want her to marry anyone, for she was so lazy …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 19, sv 57  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#007` “my own, and lead them through the branches all day long.”  “What is this new folly, little dreamer of dreams?” said Bagheera.  “Yes, and throw branches and dirt…”
- `jungle-book/en/c03#010` “Forbidden,” said Bagheera, “but I still think Baloo should have warned thee against them.”  “I--I? How was I to guess he would play with such dirt. The Monkey P…”
- `jungle-book/en/c03#042` “too little,--but I drive goats toward such as can use them. When thou art empty come to me and see if I speak the truth. I have some skill in these [he held out…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.25 (−0.25); first hit: en 25, ru 30, sv 30  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#005` “inda is a Good Witch, isn’t she?” asked the child.  “The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda …”
- `oz/en/c23#005` “by the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red…”
- `oz/en/c23#004` “rose into the air and were out of sight in a twinkling.  The country of the Quadlings seemed rich and happy. There was field upon field of ripening grain, with …”

### Largest losses of `fixed-1024` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 12, sv 5  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#005` “,” he said to Father Wolf, “and train him as befits one of the Free People.”  And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a b…”
- `jungle-book/en/c01#006` “in the jungle, as the boy lay with his head on Bagheera’s beautiful black skin, “Little Brother, how often have I told thee that Shere Khan is thy enemy?”  “As …”
- `jungle-book/en/c01#004` “from behind the rocks--the voice of Shere Khan crying: “The cub is mine. Give him to me. What have the Free People to do with a man’s cub?” Akela never even twi…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 7, sv 26  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#007` “only no creature in the jungle will call fire by its proper name. Every beast lives in deadly fear of it, and invents a hundred ways of describing it.  “The Red…”
- `jungle-book/en/c03#005` “ago,” said Bagheera impatiently. “Baloo, thou hast neither memory nor respect. What would the jungle think if I, the Black Panther, curled myself up like Ikki t…”
- `jungle-book/en/c01#009` “the Pack. And most of the wolves began to gather round Shere Khan, whose tail was beginning to switch.  “Now the business is in thy hands,” said Bagheera to Mow…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 14, sv 8  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `jungle-book/en/c03#004` “Had they been alone they could have gone twice as fast, but the boy’s weight held them back. Sick and giddy as Mowgli was he could not help enjoying the wild ru…”
- `jungle-book/en/c03#008` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c03#003` “you must go to the City of Emeralds. Perhaps Oz will help you.”  “Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled…”

### Largest losses of `fixed-256-o26` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 25, ru 33, sv 28  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#018` “left. Shere Khan roared still in the night, for he was very angry that Mowgli had not been handed over to him.  “Ay, roar well,” said Bagheera, under his whiske…”
- `jungle-book/en/c01#035` “I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said Bagheera…”
- `jungle-book/en/c01#038` “the master,” said Bagheera in an undertone. “Save Akela from the death. He was ever thy friend.”  Akela, the grim old wolf who had never asked for mercy in his …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 12, sv 15  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#033` “Akela. Let us get Shere Khan’s skin and go away. No, we will not hurt the village, for Messua was kind to me.”  When the moon rose over the plain, making it loo…”
- `jungle-book/en/c05#035` “bad food, and many were missing. But they came to the Council Rock, all that were left of them, and saw Shere Khan’s striped hide on the rock, and the huge claw…”
- `jungle-book/en/c05#023` “not winded him yet. Let them breathe. I must tell Shere Khan who comes. We have him in the trap.”  He put his hands to his mouth and shouted down the ravine--it…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#004` “the south, and as they turned their eyes that way they saw ripples in the grass coming from that direction also.  Suddenly Uncle Henry stood up.  “There’s a cyc…”
- `oz/en/c02#005` “going up in a balloon.  The north and south winds met where the house stood, and made it the exact center of the cyclone. In the middle of a cyclone the air is …”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 6, ru 4, sv 9  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#010` “in the thorn-bush. But Darzee had built it out of reach of snakes, and it only swayed to and fro.  Rikki-tikki felt his eyes growing red and hot (when a mongoos…”
- `jungle-book/en/c09#033` “and the frogs croaking, for Nag and Nagaina used to eat frogs as well as little birds.  When Rikki got to the house, Teddy and Teddy’s mother (she looked very w…”
- `jungle-book/en/c09#012` “any angle you please, and in dealing with snakes this is an advantage. If Rikki-tikki had only known, he was doing a much more dangerous thing than fighting Nag…”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 11, sv 10  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#009` “on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asleep,” he said in a hoarse, feeble voice: “I heard every word you fellows were saying.”…”
- `alice/en/c07#010` “on: “But why did they live at the bottom of a well?”  “Take some more tea,” the March Hare said to Alice, very earnestly.  “I’ve had nothing yet,” Alice replied…”
- `alice/en/c06#014` “in the direction in which the March Hare was said to live. “I’ve seen hatters before,” she said to herself; “the March Hare will be much the most interesting, a…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 4, sv 11  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#016` “shadow dropped down into the circle. It was Bagheera the Black Panther, inky black all over, but with the panther markings showing up in certain lights like the…”
- `oz/en/c22#003` “The biggest of the tigers came up to the Lion and bowed, saying:  “Welcome, O King of Beasts! You have come in good time to fight our enemy and bring peace to a…”
- `oz/en/c12#017` “Terrible. Who are you, and why do you seek me?”  And the Lion answered, “I am a Cowardly Lion, afraid of everything. I came to you to beg that you give me coura…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 2, ru 2, sv 15  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#035` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#031` “Cow at last.  The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in h…”
- `jungle-book/en/c07#027` “north he hauled out on an island full of green trees, where he found an old, old seal who was dying, and Kotick caught fish for him and told him all his sorrows…”

**oz-005** (fact) How did the Tin Woodman save the Queen of the Field Mice?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 7, sv 11  
Evidence: “he gave it a quick blow that cut the beast’s head clean off from its body”  
Top 3 (en):

- `oz/en/c10#002` “rolled over at his feet in two pieces.  The field mouse, now that it was freed from its enemy, stopped short; and coming slowly up to the Woodman it said, in a …”
- `oz/en/c10#004` “he tried to get out of the Woodman’s arms, and would have bitten him had he not known very well he was made of tin. Finally one of the biggest mice spoke.  “Is …”
- `oz/en/c10#001` “Chapter IX. The Queen of the Field Mice  “We cannot be far from the road of yellow brick, now,” remarked the Scarecrow, as he stood beside the girl, “for we hav…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 43, ru 49, sv 87  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#011` “. Remember.”  “Forbidden,” said Bagheera, “but I still think Baloo should have warned thee against them.”  “I--I? How was I to guess he would play with such dir…”
- `jungle-book/en/c03#008` “era’s back, and as the boy lay between the big fore-paws he could see the Bear was angry.  “Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--th…”
- `jungle-book/en/c03#005` “Words? I am more likely to give help than to ask it”--Bagheera stretched out one paw and admired the steel-blue, ripping-chisel talons at the end of it--“still …”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 29, ru 19, sv 43  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “world that is ruled by a stuffed man.” And, so far as they knew, they were quite right.  The morning after the balloon had gone up with Oz, the four travelers m…”
- `oz/en/c15#005` “was now standing on both feet. This ended the saying of the charm, and they heard a great chattering and flapping of wings, as the band of Winged Monkeys flew u…”
- `oz/en/c11#007` “now called to them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a plate of …”

### Largest losses of `fixed-256-o51` against `fixed-512`

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 16, sv 40  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#034` “wicker pot plastered inside with earth, fill it with lumps of red-hot charcoal, put it under his blanket, and go out to tend the cows in the byre.  “Is that all…”
- `jungle-book/en/c01#031` “will call fire by its proper name. Every beast lives in deadly fear of it, and invents a hundred ways of describing it.  “The Red Flower?” said Mowgli. “That gr…”
- `oz/en/c12#018` “Head, he will be at my mercy; for I will roll this head all about the room until he promises to give us what we desire. So be of good cheer, my friends, for all…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#005` “badly frightened, threw open the trap door in the floor and climbed down the ladder into the small, dark hole. Dorothy caught Toto at last and started to follow…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#004` “grayer than usual. Dorothy stood in the door with Toto in her arms, and looked at the sky too. Aunt Em was washing the dishes.  From the far north they heard a …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.33, baseline 0.78 (−0.44); first hit: en 4, ru 2, sv 1  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#013` “that nobody thinks of him, and so he does the more harm to people.  Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swa…”
- `jungle-book/en/c09#019` “to bite. Then come out and tell me, and we will hunt for Rikki-tikki together.”  “But are you sure that there is anything to be gained by killing the people?” s…”
- `jungle-book/en/c09#011` “, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and it only …”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 7, sv 14  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#011` “such an extraordinary way of living would be like, but it puzzled her too much, so she went on: “But why did they live at the bottom of a well?”  “Take some mor…”
- `alice/en/c07#002` “’t any,” said the March Hare.  “Then it wasn’t very civil of you to offer it,” said Alice angrily.  “It wasn’t very civil of you to sit down without being invit…”
- `alice/en/c07#004` “about ravens and writing-desks, which wasn’t much.  The Hatter was the first to break the silence. “What day of the month is it?” he said, turning to Alice: he …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 1, sv 10  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#003` “to weigh him, was nearly seven hundred pounds. He was scarred all over with the marks of savage fights, but he was always ready for just one fight more. He woul…”
- `jungle-book/en/c07#042` “ed, and he was splendid to look at. Old Sea Catch, his father, saw him tearing past, hauling the grizzled old seals about as though they had been halibut, and u…”
- `jungle-book/en/c07#002` “to St. Paul’s again. Limmershin is a very quaint little bird, but he knows how to tell the truth.  Nobody comes to Novastoshnah except on business, and the only…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 4, ru 2, sv 12  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#039` “have dreamed of there being such a place, and when he looked back at the cliffs even Kotick could hardly believe that he had been under them.  He was six days g…”
- `jungle-book/en/c07#030` “on a rock and they told him that men came there too.  That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he…”
- `jungle-book/en/c07#040` “just married that year, and was making a great fuss about it.  “I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will …”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 24  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#007` “Snake-People,” said Bagheera.  The answer was a perfectly indescribable hiss, and Mowgli kicked up his feet behind, clapped his hands together to applaud himsel…”
- `jungle-book/en/c03#006` “reached the ground: “I come for Bagheera and not for thee, fat old Baloo!”  “That is all one to me,” said Baloo, though he was hurt and grieved. “Tell Bagheera,…”
- `jungle-book/en/c03#005` “estly. “I am now teaching him the Master Words of the Jungle that shall protect him with the birds and the Snake People, and all that hunt on four feet, except …”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.25 (−0.25); first hit: en 23, ru 28, sv 38  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` “is a Good Witch, isn’t she?” asked the child.  “The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a …”
- `oz/en/c23#006` “the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red un…”
- `oz/en/c23#005` “bridges across them. The fences and houses and bridges were all painted bright red, just as they had been painted yellow in the country of the Winkies and blue …”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.11, baseline 0.33 (−0.22); first hit: en 14, ru 8, sv 33  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#006` “word to say to me.”  “This is all true,” said Dorothy, “and I am glad I was of use to these good friends. But now that each of them has had what he most desired…”
- `oz/en/c23#006` “the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red un…”
- `oz/en/c15#006` “flew away with her. Others took the Scarecrow and the Woodman and the Lion, and one little Monkey seized Toto and flew after them, although the dog tried hard t…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 20, ru 17, sv 76  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#038` “owed as she saw the skin.  “I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that th…”
- `jungle-book/en/c05#039` “; and some of them were lame from the traps they had fallen into, and some limped from shot wounds, and some were mangy from eating bad food, and many were miss…”
- `jungle-book/en/c01#035` “. I am ready. See!” Mowgli held up the fire-pot.  “Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the…”

### Largest losses of `fixed-512-o51` against `fixed-512`

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12, ru 14, sv 23  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#003` “with mine,” said the Hatter.  Alice felt dreadfully puzzled, The Hatter’s remark seemed to have no sort of meaning in it, and yet it was certainly English. “I d…”
- `alice/en/c07#005` “once.  The Dormouse slowly opened his eyes. “I wasn’t asleep,” he said in a hoarse, feeble voice: “I heard every word you fellows were saying.”  “Tell us a stor…”
- `alice/en/c07#002` ““Not the same thing a bit!” said the Hatter. “You might just as well say that ‘I see what I eat’ is the same thing as ‘I eat what I see’!”  “You might just as w…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 15, sv 9  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#017` “, we will not hurt the village, for Messua was kind to me.”  When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, wi…”
- `jungle-book/en/c01#006` “of the ground, and would fight to the death. So he backed out of the cave mouth growling, and when he was clear he shouted:  “Each dog barks in his own yard! We…”
- `jungle-book/en/c05#012` “must tell Shere Khan who comes. We have him in the trap.”  He put his hands to his mouth and shouted down the ravine--it was almost like shouting down a tunnel-…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 6, sv 44  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#004` “will tell you my story, and then you will know.”  So, while they were walking through the forest, the Tin Woodman told the following story:  “I was born the son…”
- `oz/en/c06#005` “the end of me. But the tinsmith happened to come along, and he made me a new head out of tin.  “I thought I had beaten the Wicked Witch then, and I worked harde…”
- `oz/en/c06#003` “replied.  The Tin Woodman appeared to think deeply for a moment. Then he said:  “Do you suppose Oz could give me a heart?”  “Why, I guess so,” Dorothy answered.…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#003` “in a balloon.  The north and south winds met where the house stood, and made it the exact center of the cyclone. In the middle of a cyclone the air is generally…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#002` “that she could find anything to laugh at.  Uncle Henry never laughed. He worked hard from morning till night and did not know what joy was. He was gray also, fr…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 14, ru 12, sv 30  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#006` “,” said Bagheera, “but I still think Baloo should have warned thee against them.”  “I--I? How was I to guess he would play with such dirt. The Monkey People! Fa…”
- `jungle-book/en/c03#004` “water-snake, because Baloo could not pronounce it, and how Mowgli was now reasonably safe against all accidents in the jungle, because neither snake, bird, nor …”
- `jungle-book/en/c03#018` “are free. We are wonderful. We are the most wonderful people in all the jungle! We all say so, and so it must be true,” they shouted. “Now as you are a new list…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 25, sv 58  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#003` “of his Palace, and even those who wait upon him do not see him face to face.”  “What is he like?” asked the girl.  “That is hard to tell,” said the man thoughtf…”
- `oz/en/c16#002` “Monkeys to help them, and find out whether he kept his promises or not. When the Wizard was given this message he was so frightened that he sent word for them t…”
- `oz/en/c03#006` “you cannot miss it. When you get to Oz do not be afraid of him, but tell your story and ask him to help you. Good-bye, my dear.”  The three Munchkins bowed low …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.56, baseline 0.78 (−0.22); first hit: en 5, ru 2, sv 5  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#017` “well as little birds.  When Rikki got to the house, Teddy and Teddy’s mother (she looked very white still, for she had been fainting) and Teddy’s father came ou…”
- `jungle-book/en/c09#005` “ikki off his guard. So he dropped his head a little, and put it on one side.  “Let us talk,” he said. “You eat eggs. Why should not I eat birds?”  “Behind you! …”
- `jungle-book/en/c09#009` “first one to bite. Then come out and tell me, and we will hunt for Rikki-tikki together.”  “But are you sure that there is anything to be gained by killing the …”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c04#002` “. And so, with Toto trotting along soberly behind her, she started on her journey.  There were several roads nearby, but it did not take her long to find the on…”
- `oz/en/c11#004` “them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a plate of nice white bre…”
- `oz/en/c04#003` “Boq saw her silver shoes he said, “You must be a great sorceress.”  “Why?” asked the girl.  “Because you wear silver shoes and have killed the Wicked Witch. Bes…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 5, ru 6, sv 4  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#002` “say to Mang the Bat when he disturbed him in the branches at midday; and how to warn the water-snakes in the pools before he splashed down among them. None of t…”
- `jungle-book/en/c03#003` “I am more likely to give help than to ask it”--Bagheera stretched out one paw and admired the steel-blue, ripping-chisel talons at the end of it--“still I shoul…”
- `jungle-book/en/c03#004` “water-snake, because Baloo could not pronounce it, and how Mowgli was now reasonably safe against all accidents in the jungle, because neither snake, bird, nor …”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 0.33 (−0.11); first hit: en 12, ru 6, sv 23  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#003` “standing on both feet. This ended the saying of the charm, and they heard a great chattering and flapping of wings, as the band of Winged Monkeys flew up to the…”
- `oz/en/c11#004` “them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a plate of nice white bre…”
- `oz/en/c23#002` “had been struck by a cannon ball.  Dorothy ran down and helped the Scarecrow to his feet, and the Lion came up to her, feeling rather bruised and sore, and said…”

### Largest losses of `fixed-512-o102` against `fixed-512`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 2, sv 12  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#005` “hear the words:—  “I speak severely to my boy, I beat him when he sneezes; For he can thoroughly enjoy The pepper when he pleases!”  CHORUS.  “Wow! wow! wow!”  …”
- `alice/en/c06#004` “—the fire-irons came first; then followed a shower of saucepans, plates, and dishes. The Duchess took no notice of them even when they hit her; and the baby was…”
- `alice/en/c06#003` “went in.  The door led right into a large kitchen, which was full of smoke from one end to the other: the Duchess was sitting on a three-legged stool in the mid…”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 8, sv 20  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#002` “.  “Exactly so,” said Alice.  “Then you should say what you mean,” the March Hare went on.  “I do,” Alice hastily replied; “at least—at least I mean what I say—…”
- `alice/en/c07#006` “such an extraordinary way of living would be like, but it puzzled her too much, so she went on: “But why did they live at the bottom of a well?”  “Take some mor…”
- `alice/en/c07#004` “. Now, if you only kept on good terms with him, he’d do almost anything you liked with the clock. For instance, suppose it were nine o’clock in the morning, jus…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.56, baseline 0.78 (−0.22); first hit: en 1, ru 1, sv 5  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#006` “, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and it only …”
- `jungle-book/en/c09#005` “more than ever, and Rikki-tikki saw the spectacle-mark on the back of it that looks exactly like the eye part of a hook-and-eye fastening. He was afraid for the…”
- `jungle-book/en/c09#010` “to bite. Then come out and tell me, and we will hunt for Rikki-tikki together.”  “But are you sure that there is anything to be gained by killing the people?” s…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.08, baseline 0.25 (−0.17); first hit: en 11, ru 4, sv 11  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c23#003` “bridges across them. The fences and houses and bridges were all painted bright red, just as they had been painted yellow in the country of the Winkies and blue …”
- `oz/en/c19#003` “thinking again, and his head bulged out so horribly that Dorothy feared it would burst.  “Let us call in the soldier with the green whiskers,” he said, “and ask…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 3  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#005` “for I was anxious to get the new house and my wife as soon as possible, the axe slipped all at once and cut off my left leg.  “This at first seemed a great misf…”
- `oz/en/c06#004` “help him up again.  “Why didn’t you walk around the hole?” asked the Tin Woodman.  “I don’t know enough,” replied the Scarecrow cheerfully. “My head is stuffed …”
- `oz/en/c06#006` “it and it did not matter now if my axe slipped, for it could not cut me. There was only one danger—that my joints would rust; but I kept an oil-can in my cottag…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#003` “badly frightened, threw open the trap door in the floor and climbed down the ladder into the small, dark hole. Dorothy caught Toto at last and started to follow…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#002` “who was an orphan, first came to her, Aunt Em had been so startled by the child’s laughter that she would scream and press her hand upon her heart whenever Doro…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 495 | 495 | 0 | 0 | local | 0.0 s |
| `fixed-128` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,364 | 207 | 37 | 0 | local | 16.7 s |
| `fixed-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 784 | 784 | 0 | 0 | local | 0.0 s |
| `fixed-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 357 | 219 | 5 | 0 | local | 5.8 s |
| `fixed-256-o26` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 845 | 234 | 20 | 0 | local | 10.6 s |
| `fixed-256-o51` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 914 | 237 | 22 | 0 | local | 11.5 s |
| `fixed-512-o51` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 524 | 237 | 9 | 0 | local | 6.5 s |
| `fixed-512-o102` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 558 | 254 | 10 | 0 | local | 7.0 s |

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

<details><summary><code>fixed-128</code></summary>

```json
{
  "name": "fixed-128",
  "description": "Fixed windows of 128 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 128,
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

<details><summary><code>fixed-256</code></summary>

```json
{
  "name": "fixed-256",
  "description": "Fixed windows of 256 tokens, cut anywhere.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 256,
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

<details><summary><code>fixed-1024</code></summary>

```json
{
  "name": "fixed-1024",
  "description": "Fixed windows of 1024 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 1024,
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

<details><summary><code>fixed-256-o26</code></summary>

```json
{
  "name": "fixed-256-o26",
  "description": "Fixed windows of 256 tokens, 10% overlap.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 256,
      "overlap": 26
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

<details><summary><code>fixed-256-o51</code></summary>

```json
{
  "name": "fixed-256-o51",
  "description": "Fixed windows of 256 tokens, 20% overlap.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 256,
      "overlap": 51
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

<details><summary><code>fixed-512-o51</code></summary>

```json
{
  "name": "fixed-512-o51",
  "description": "Fixed windows of 512 tokens, 10% overlap.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 51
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

<details><summary><code>fixed-512-o102</code></summary>

```json
{
  "name": "fixed-512-o102",
  "description": "Fixed windows of 512 tokens, 20% overlap.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 102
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

Tuning run (dev). Size dominates: at B1000, `fixed-128` 0.64 and `fixed-256` 0.54 against 0.42 for `fixed-512` and
0.08 for `fixed-1024`, which does not fit twice into 2000 tokens. Overlap helps `fixed-256` a little (20%: B2000 +0.035
[−0.03, +0.10], recall@10 +0.04, both inside the interval) and does nothing for `fixed-512`.
