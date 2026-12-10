# EXP-02 — strategies-dev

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
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.6 s | embed 0.10 / 0.22 ms, search 0.35 / 0.45 ms |
| `fixed-256` | dense | fixed-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 601 | 8 / 246 / 258 | 601 / 147,909 | 13.8 s | embed 0.24 / 0.52 ms, search 1.24 / 1.70 ms |
| `sentence-pack-256` | dense | sentence-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 665 | 13 / 222 / 253 | 665 / 147,809 | 14.8 s | embed 0.22 / 0.45 ms, search 0.27 / 0.38 ms |
| `sentence-pack-512` | dense | sentence-pack-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 331 | 16 / 447 / 502 | 331 / 147,822 | 7.7 s | embed 0.15 / 0.26 ms, search 0.09 / 0.12 ms |
| `paragraph-pack-256` | dense | paragraph-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 734 / 147,840 | 11.9 s | embed 0.18 / 0.38 ms, search 0.17 / 0.26 ms |
| `paragraph-pack-512` | dense | paragraph-pack-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 349 / 147,840 | 6.5 s | embed 0.15 / 0.21 ms, search 0.09 / 0.11 ms |
| `paragraph-64-512` | dense | paragraph-64-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,385 | 2 / 107 / 499 | 1,385 / 147,837 | 20.5 s | embed 0.13 / 0.27 ms, search 0.29 / 0.45 ms |
| `sentence-window-1` | dense | sentence-window-1 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 6,645 | 6 / 66 / 402 | 6,645 / 147,423 | 66.5 s | embed 0.27 / 0.42 ms, search 2.64 / 3.46 ms |
| `sentence-window-2` | dense | sentence-window-2 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 6,645 | 13 / 110 / 546 | 6,645 / 147,423 | 0.6 s | embed 0.21 / 0.46 ms, search 2.25 / 2.98 ms |
| `parent-child-128-512` | dense | parent-child-128-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 1,509 / 147,797 | 19.7 s | embed 0.09 / 0.16 ms, search 0.49 / 0.67 ms |
| `parent-child-128-1024` | dense | parent-child-128-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 180 | 86 / 821 / 1017 | 1,422 / 147,792 | 10.7 s | embed 0.11 / 0.21 ms, search 0.70 / 1.00 ms |
| `semantic-p95` | dense | semantic-p95-64-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 511 | 2 / 289 / 511 | 511 / 147,817 | 8.0 s | embed 0.12 / 0.17 ms, search 0.09 / 0.14 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | 0.69 [0.58, 0.79] | 0.79 [0.69, 0.87] | 0.75 [0.65, 0.85] | 0.42 [0.32, 0.52] | 0.62 [0.50, 0.73] | 0.58 [0.48, 0.67] | 4,812 |
| `fixed-256` | 0.59 [0.48, 0.70] | 0.73 [0.63, 0.83] | 0.70 [0.59, 0.81] | 0.54 [0.43, 0.65] | 0.67 [0.56, 0.77] | 0.53 [0.44, 0.62] | 2,477 |
| `sentence-pack-256` | 0.61 [0.51, 0.71] | 0.73 [0.64, 0.82] | 0.67 [0.55, 0.78] | 0.58 [0.48, 0.68] | 0.69 [0.60, 0.78] | 0.55 [0.46, 0.64] | 2,252 |
| `sentence-pack-512` | 0.67 [0.55, 0.76] | 0.79 [0.70, 0.87] | 0.75 [0.65, 0.84] | 0.52 [0.42, 0.63] | 0.64 [0.53, 0.74] | 0.56 [0.47, 0.64] | 4,513 |
| `paragraph-pack-256` | 0.62 [0.51, 0.72] | 0.73 [0.64, 0.82] | 0.68 [0.58, 0.78] | 0.58 [0.47, 0.68] | **0.72 [0.63, 0.81]** | 0.55 [0.45, 0.64] | 2,087 |
| `paragraph-pack-512` | 0.69 [0.59, 0.78] | 0.78 [0.69, 0.86] | 0.73 [0.63, 0.82] | 0.58 [0.48, 0.68] | 0.65 [0.56, 0.75] | 0.60 [0.52, 0.69] | 4,339 |
| `paragraph-64-512` | 0.58 [0.47, 0.68] | 0.65 [0.55, 0.74] | 0.60 [0.49, 0.71] | **0.63 [0.54, 0.73]** | 0.71 [0.61, 0.80] | 0.50 [0.41, 0.60] | 1,114 |
| `sentence-window-1` | 0.40 [0.31, 0.50] | 0.51 [0.41, 0.61] | 0.45 [0.35, 0.56] | 0.54 [0.43, 0.63] | 0.60 [0.50, 0.70] | 0.35 [0.27, 0.44] | 837 |
| `sentence-window-2` | 0.49 [0.38, 0.58] | 0.63 [0.53, 0.72] | 0.55 [0.43, 0.66] | 0.56 [0.46, 0.65] | 0.66 [0.56, 0.76] | 0.44 [0.35, 0.53] | 1,304 |
| `parent-child-128-512` | 0.75 [0.67, 0.84] | 0.80 [0.71, 0.88] | 0.75 [0.65, 0.84] | 0.61 [0.51, 0.70] | 0.72 [0.63, 0.81] | 0.67 [0.59, 0.75] | 4,457 |
| `parent-child-128-1024` | **0.82 [0.74, 0.89]** | **0.88 [0.82, 0.95]** | **0.86 [0.78, 0.93]** | 0.51 [0.41, 0.62] | 0.71 [0.62, 0.80] | **0.74 [0.66, 0.81]** | 8,826 |
| `semantic-p95` | 0.61 [0.51, 0.72] | 0.77 [0.68, 0.86] | 0.73 [0.63, 0.82] | 0.51 [0.40, 0.62] | 0.63 [0.52, 0.73] | 0.54 [0.44, 0.63] | 3,314 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.39 | 0.59 | 0.69 | 0.79 | 0.87 | 0.35 | 0.55 | 0.62 | 0.75 | 0.84 | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | 0.58 | 470 | 1,430 | 2,389 | 4,812 | 9,574 | 0.006 |
| `fixed-256` | 0.36 | 0.54 | 0.59 | 0.73 | 0.81 | 0.32 | 0.50 | 0.55 | 0.70 | 0.78 | 0.37 | 0.54 | 0.61 | 0.67 | 0.75 | 0.79 | 0.53 | 246 | 741 | 1,234 | 2,477 | 4,978 | 0.006 |
| `sentence-pack-256` | 0.40 | 0.54 | 0.61 | 0.73 | 0.81 | 0.36 | 0.48 | 0.55 | 0.67 | 0.76 | 0.50 | 0.58 | 0.63 | 0.69 | 0.77 | 0.79 | 0.55 | 223 | 677 | 1,132 | 2,252 | 4,509 | 0.006 |
| `sentence-pack-512` | 0.37 | 0.60 | 0.67 | 0.79 | 0.87 | 0.35 | 0.54 | 0.61 | 0.75 | 0.85 | 0.37 | 0.52 | 0.60 | 0.64 | 0.70 | 0.75 | 0.56 | 442 | 1,340 | 2,244 | 4,513 | 9,100 | 0.006 |
| `paragraph-pack-256` | 0.38 | 0.57 | 0.62 | 0.73 | 0.83 | 0.34 | 0.50 | 0.56 | 0.68 | 0.79 | 0.48 | 0.58 | 0.67 | 0.72 | 0.78 | 0.82 | 0.55 | 203 | 618 | 1,035 | 2,087 | 4,170 | 0.006 |
| `paragraph-pack-512` | 0.42 | 0.62 | 0.69 | 0.78 | 0.90 | 0.38 | 0.55 | 0.62 | 0.73 | 0.88 | 0.42 | 0.58 | 0.63 | 0.65 | 0.72 | 0.77 | 0.60 | 423 | 1,288 | 2,147 | 4,339 | 8,687 | 0.006 |
| `paragraph-64-512` | 0.35 | 0.51 | 0.58 | 0.65 | 0.74 | 0.33 | 0.47 | 0.52 | 0.60 | 0.70 | 0.55 | 0.63 | 0.68 | 0.71 | 0.79 | 0.82 | 0.50 | 116 | 337 | 551 | 1,114 | 2,236 | 0.006 |
| `sentence-window-1` | 0.23 | 0.33 | 0.40 | 0.51 | 0.58 | 0.21 | 0.28 | 0.36 | 0.45 | 0.52 | 0.43 | 0.54 | 0.58 | 0.60 | 0.64 | 0.64 | 0.35 | 88 | 253 | 416 | 837 | 1,668 | 0.005 |
| `sentence-window-2` | 0.30 | 0.43 | 0.49 | 0.63 | 0.68 | 0.27 | 0.36 | 0.42 | 0.55 | 0.61 | 0.42 | 0.56 | 0.63 | 0.66 | 0.70 | 0.72 | 0.44 | 133 | 393 | 644 | 1,304 | 2,615 | 0.006 |
| `parent-child-128-512` | 0.52 | 0.69 | 0.75 | 0.80 | 0.88 | 0.48 | 0.62 | 0.69 | 0.75 | 0.85 | 0.48 | 0.61 | 0.69 | 0.72 | 0.77 | 0.79 | 0.67 | 433 | 1,326 | 2,224 | 4,457 | 8,873 | 0.007 |
| `parent-child-128-1024` | 0.56 | 0.77 | 0.82 | 0.88 | 0.94 | 0.50 | 0.72 | 0.77 | 0.86 | 0.93 | 0.05 | 0.51 | 0.58 | 0.71 | 0.77 | 0.80 | 0.74 | 893 | 2,698 | 4,485 | 8,826 | 17,522 | 0.007 |
| `semantic-p95` | 0.36 | 0.54 | 0.61 | 0.77 | 0.85 | 0.32 | 0.47 | 0.55 | 0.73 | 0.82 | 0.34 | 0.51 | 0.58 | 0.63 | 0.74 | 0.80 | 0.54 | 324 | 981 | 1,656 | 3,314 | 6,644 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | ≈ 4 |
| `fixed-256` | 0.37 | 0.54 | 0.61 | 0.67 | 0.75 | 0.79 | ≈ 8 |
| `sentence-pack-256` | 0.50 | 0.58 | 0.63 | 0.69 | 0.77 | 0.79 | ≈ 9 |
| `sentence-pack-512` | 0.37 | 0.52 | 0.60 | 0.64 | 0.70 | 0.75 | ≈ 4 |
| `paragraph-pack-256` | 0.48 | 0.58 | 0.67 | **0.72** | 0.78 | 0.82 | ≈ 10 |
| `paragraph-pack-512` | 0.42 | 0.58 | 0.63 | 0.65 | 0.72 | 0.77 | ≈ 5 |
| `paragraph-64-512` | **0.55** | **0.63** | 0.68 | 0.71 | **0.79** | **0.82** | ≈ 19 |
| `sentence-window-1` | 0.43 | 0.54 | 0.58 | 0.60 | 0.64 | 0.64 | ≈ 30 |
| `sentence-window-2` | 0.42 | 0.56 | 0.63 | 0.66 | 0.70 | 0.72 | ≈ 18 |
| `parent-child-128-512` | 0.48 | 0.61 | **0.69** | 0.72 | 0.77 | 0.79 | ≈ 5 |
| `parent-child-128-1024` | 0.05 | 0.51 | 0.58 | 0.71 | 0.77 | 0.80 | ≈ 2 |
| `semantic-p95` | 0.34 | 0.51 | 0.58 | 0.63 | 0.74 | 0.80 | ≈ 7 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `fixed-256` | -0.09 [-0.19, -0.01] worse | -0.06 [-0.12, +0.01] no difference | -0.05 [-0.13, +0.02] no difference | +0.12 [+0.04, +0.20] better | +0.05 [-0.04, +0.14] no difference | -0.04 [-0.11, +0.02] no difference |
| `sentence-pack-256` | -0.08 [-0.17, 0.00] no difference | -0.05 [-0.13, +0.03] no difference | -0.08 [-0.18, +0.02] no difference | +0.16 [+0.06, +0.26] better | +0.07 [0.00, +0.14] better | -0.03 [-0.11, +0.06] no difference |
| `sentence-pack-512` | -0.02 [-0.12, +0.07] no difference | 0.00 [-0.07, +0.08] no difference | 0.00 [-0.07, +0.08] no difference | +0.10 [-0.01, +0.21] no difference | +0.02 [-0.07, +0.11] no difference | -0.02 [-0.11, +0.06] no difference |
| `paragraph-pack-256` | -0.07 [-0.14, +0.01] no difference | -0.05 [-0.13, +0.02] no difference | -0.07 [-0.15, +0.02] no difference | +0.16 [+0.06, +0.26] better | +0.10 [+0.02, +0.18] better | -0.03 [-0.11, +0.04] no difference |
| `paragraph-pack-512` | 0.00 [-0.08, +0.09] no difference | -0.01 [-0.08, +0.06] no difference | -0.02 [-0.08, +0.06] no difference | +0.16 [+0.06, +0.26] better | +0.03 [-0.04, +0.11] no difference | +0.03 [-0.05, +0.11] no difference |
| `paragraph-64-512` | -0.11 [-0.21, -0.02] worse | -0.14 [-0.23, -0.04] worse | -0.15 [-0.25, -0.04] worse | +0.21 [+0.10, +0.32] better | +0.09 [-0.01, +0.20] no difference | -0.07 [-0.17, +0.02] no difference |
| `sentence-window-1` | -0.28 [-0.39, -0.19] worse | -0.28 [-0.37, -0.18] worse | -0.30 [-0.40, -0.19] worse | +0.11 [+0.01, +0.22] better | -0.02 [-0.11, +0.08] no difference | -0.23 [-0.33, -0.13] worse |
| `sentence-window-2` | -0.20 [-0.29, -0.11] worse | -0.16 [-0.25, -0.06] worse | -0.20 [-0.31, -0.08] worse | +0.14 [+0.05, +0.24] better | +0.04 [-0.04, +0.13] no difference | -0.14 [-0.23, -0.05] worse |
| `parent-child-128-512` | +0.07 [-0.01, +0.15] no difference | +0.01 [-0.06, +0.09] no difference | -0.01 [-0.08, +0.08] no difference | +0.19 [+0.09, +0.28] better | +0.10 [+0.01, +0.19] better | +0.10 [+0.01, +0.17] better |
| `parent-child-128-1024` | +0.13 [+0.06, +0.21] better | +0.09 [+0.03, +0.16] better | +0.11 [+0.04, +0.19] better | +0.09 [0.00, +0.18] no difference | +0.09 [0.00, +0.18] better | +0.16 [+0.08, +0.23] better |
| `semantic-p95` | -0.07 [-0.16, +0.02] no difference | -0.01 [-0.07, +0.05] no difference | -0.02 [-0.09, +0.05] no difference | +0.09 [0.00, +0.17] better | +0.01 [-0.07, +0.09] no difference | -0.04 [-0.11, +0.04] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.77 [0.66, 0.86] | 0.83 [0.72, 0.92] | 0.78 [0.65, 0.87] | 0.54 [0.40, 0.67] | 0.72 [0.60, 0.82] | 0.69 [0.59, 0.79] |
| `fixed-512` | ru | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.88] | 0.75 [0.62, 0.85] | 0.45 [0.32, 0.57] | 0.62 [0.50, 0.74] | 0.59 [0.47, 0.70] |
| `fixed-512` | sv | 0.62 [0.48, 0.74] | 0.75 [0.63, 0.87] | 0.73 [0.60, 0.85] | 0.28 [0.17, 0.40] | 0.52 [0.38, 0.64] | 0.45 [0.35, 0.55] |
| `fixed-256` | en | 0.66 [0.54, 0.77] | 0.77 [0.66, 0.87] | 0.73 [0.62, 0.84] | 0.65 [0.53, 0.77] | 0.70 [0.59, 0.81] | 0.61 [0.51, 0.71] |
| `fixed-256` | ru | 0.63 [0.49, 0.74] | 0.76 [0.65, 0.86] | 0.73 [0.62, 0.84] | 0.56 [0.42, 0.68] | 0.73 [0.61, 0.83] | 0.55 [0.43, 0.65] |
| `fixed-256` | sv | 0.50 [0.37, 0.62] | 0.67 [0.54, 0.78] | 0.64 [0.51, 0.76] | 0.42 [0.29, 0.54] | 0.58 [0.45, 0.70] | 0.44 [0.32, 0.54] |
| `sentence-pack-256` | en | 0.64 [0.53, 0.74] | 0.80 [0.70, 0.89] | 0.73 [0.60, 0.84] | 0.64 [0.53, 0.74] | 0.75 [0.65, 0.84] | 0.61 [0.51, 0.70] |
| `sentence-pack-256` | ru | 0.63 [0.51, 0.75] | 0.73 [0.62, 0.84] | 0.65 [0.53, 0.76] | 0.58 [0.46, 0.71] | 0.71 [0.59, 0.82] | 0.56 [0.45, 0.67] |
| `sentence-pack-256` | sv | 0.55 [0.44, 0.67] | 0.67 [0.55, 0.78] | 0.62 [0.49, 0.75] | 0.53 [0.41, 0.65] | 0.62 [0.51, 0.74] | 0.49 [0.38, 0.59] |
| `sentence-pack-512` | en | 0.72 [0.61, 0.83] | 0.87 [0.78, 0.95] | 0.84 [0.73, 0.93] | 0.59 [0.47, 0.71] | 0.70 [0.58, 0.80] | 0.59 [0.50, 0.69] |
| `sentence-pack-512` | ru | 0.68 [0.56, 0.78] | 0.82 [0.72, 0.91] | 0.78 [0.67, 0.89] | 0.54 [0.42, 0.66] | 0.65 [0.54, 0.76] | 0.59 [0.49, 0.70] |
| `sentence-pack-512` | sv | 0.59 [0.47, 0.71] | 0.68 [0.56, 0.79] | 0.64 [0.51, 0.76] | 0.43 [0.32, 0.56] | 0.57 [0.44, 0.69] | 0.49 [0.38, 0.59] |
| `paragraph-pack-256` | en | 0.68 [0.57, 0.79] | 0.79 [0.68, 0.88] | 0.75 [0.62, 0.85] | 0.64 [0.52, 0.75] | 0.78 [0.68, 0.88] | 0.61 [0.50, 0.70] |
| `paragraph-pack-256` | ru | 0.65 [0.53, 0.77] | 0.77 [0.66, 0.88] | 0.73 [0.60, 0.84] | 0.62 [0.49, 0.74] | 0.77 [0.66, 0.87] | 0.57 [0.45, 0.67] |
| `paragraph-pack-256` | sv | 0.53 [0.40, 0.65] | 0.64 [0.52, 0.76] | 0.58 [0.45, 0.71] | 0.48 [0.36, 0.60] | 0.62 [0.50, 0.73] | 0.47 [0.36, 0.57] |
| `paragraph-pack-512` | en | 0.76 [0.65, 0.85] | 0.82 [0.72, 0.90] | 0.78 [0.65, 0.89] | 0.68 [0.56, 0.79] | 0.75 [0.64, 0.84] | 0.68 [0.58, 0.77] |
| `paragraph-pack-512` | ru | 0.70 [0.59, 0.82] | 0.83 [0.73, 0.92] | 0.78 [0.65, 0.89] | 0.58 [0.46, 0.70] | 0.68 [0.56, 0.79] | 0.63 [0.53, 0.73] |
| `paragraph-pack-512` | sv | 0.60 [0.48, 0.72] | 0.68 [0.57, 0.80] | 0.64 [0.51, 0.76] | 0.47 [0.36, 0.59] | 0.54 [0.41, 0.66] | 0.50 [0.41, 0.61] |
| `paragraph-64-512` | en | 0.66 [0.55, 0.77] | 0.72 [0.61, 0.83] | 0.67 [0.55, 0.78] | 0.71 [0.61, 0.82] | 0.73 [0.62, 0.84] | 0.56 [0.46, 0.66] |
| `paragraph-64-512` | ru | 0.59 [0.47, 0.72] | 0.68 [0.56, 0.79] | 0.64 [0.51, 0.76] | 0.65 [0.53, 0.77] | 0.75 [0.65, 0.85] | 0.51 [0.40, 0.62] |
| `paragraph-64-512` | sv | 0.47 [0.35, 0.61] | 0.55 [0.42, 0.67] | 0.49 [0.36, 0.62] | 0.54 [0.41, 0.66] | 0.65 [0.53, 0.77] | 0.44 [0.33, 0.55] |
| `sentence-window-1` | en | 0.50 [0.38, 0.62] | 0.57 [0.46, 0.70] | 0.51 [0.38, 0.64] | 0.58 [0.46, 0.70] | 0.68 [0.57, 0.79] | 0.43 [0.32, 0.53] |
| `sentence-window-1` | ru | 0.42 [0.29, 0.54] | 0.55 [0.43, 0.67] | 0.51 [0.36, 0.64] | 0.58 [0.46, 0.70] | 0.64 [0.53, 0.75] | 0.34 [0.24, 0.45] |
| `sentence-window-1` | sv | 0.30 [0.19, 0.42] | 0.40 [0.29, 0.52] | 0.35 [0.22, 0.47] | 0.44 [0.32, 0.56] | 0.49 [0.36, 0.61] | 0.29 [0.19, 0.39] |
| `sentence-window-2` | en | 0.58 [0.45, 0.69] | 0.67 [0.56, 0.78] | 0.58 [0.45, 0.71] | 0.63 [0.52, 0.74] | 0.72 [0.61, 0.82] | 0.54 [0.43, 0.64] |
| `sentence-window-2` | ru | 0.48 [0.35, 0.60] | 0.65 [0.54, 0.75] | 0.56 [0.44, 0.69] | 0.58 [0.46, 0.69] | 0.69 [0.59, 0.80] | 0.41 [0.30, 0.52] |
| `sentence-window-2` | sv | 0.40 [0.28, 0.52] | 0.57 [0.44, 0.68] | 0.51 [0.38, 0.64] | 0.48 [0.35, 0.60] | 0.57 [0.44, 0.69] | 0.37 [0.26, 0.48] |
| `parent-child-128-512` | en | 0.81 [0.72, 0.90] | 0.84 [0.75, 0.92] | 0.80 [0.69, 0.89] | 0.71 [0.60, 0.82] | 0.78 [0.68, 0.88] | 0.75 [0.65, 0.84] |
| `parent-child-128-512` | ru | 0.77 [0.67, 0.87] | 0.82 [0.72, 0.90] | 0.76 [0.64, 0.87] | 0.65 [0.53, 0.76] | 0.75 [0.64, 0.85] | 0.70 [0.61, 0.80] |
| `parent-child-128-512` | sv | 0.68 [0.56, 0.78] | 0.74 [0.63, 0.84] | 0.67 [0.55, 0.80] | 0.47 [0.35, 0.59] | 0.63 [0.50, 0.74] | 0.57 [0.46, 0.68] |
| `parent-child-128-1024` | en | 0.90 [0.82, 0.96] | 0.95 [0.90, 0.99] | 0.93 [0.85, 0.98] | 0.56 [0.45, 0.68] | 0.84 [0.75, 0.92] | 0.81 [0.73, 0.88] |
| `parent-child-128-1024` | ru | 0.83 [0.74, 0.92] | 0.89 [0.81, 0.96] | 0.87 [0.78, 0.96] | 0.54 [0.42, 0.66] | 0.70 [0.60, 0.82] | 0.76 [0.66, 0.85] |
| `parent-child-128-1024` | sv | 0.72 [0.61, 0.83] | 0.80 [0.70, 0.90] | 0.78 [0.65, 0.89] | 0.43 [0.31, 0.56] | 0.59 [0.47, 0.71] | 0.64 [0.54, 0.74] |
| `semantic-p95` | en | 0.69 [0.58, 0.80] | 0.87 [0.77, 0.95] | 0.84 [0.73, 0.93] | 0.58 [0.47, 0.70] | 0.68 [0.58, 0.79] | 0.59 [0.50, 0.70] |
| `semantic-p95` | ru | 0.65 [0.52, 0.76] | 0.76 [0.64, 0.86] | 0.73 [0.60, 0.84] | 0.50 [0.37, 0.62] | 0.66 [0.53, 0.77] | 0.55 [0.44, 0.66] |
| `semantic-p95` | sv | 0.50 [0.39, 0.63] | 0.70 [0.58, 0.81] | 0.64 [0.51, 0.76] | 0.45 [0.33, 0.58] | 0.54 [0.42, 0.66] | 0.47 [0.36, 0.58] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.66 [0.46, 0.85] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256` | 0.80 [0.63, 0.93] | 0.73 [0.47, 0.97] | 0.52 [0.30, 0.75] | 0.64 [0.31, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.00, 1.00] |
| `sentence-pack-256` | 0.77 [0.58, 0.92] | 0.77 [0.57, 0.93] | 0.51 [0.29, 0.72] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `sentence-pack-512` | 0.77 [0.62, 0.90] | 0.87 [0.63, 1.00] | 0.61 [0.38, 0.83] | 0.81 [0.58, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `paragraph-pack-256` | 0.76 [0.58, 0.90] | 0.80 [0.60, 0.97] | 0.44 [0.21, 0.68] | 0.72 [0.61, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `paragraph-pack-512` | 0.78 [0.62, 0.92] | 0.87 [0.63, 1.00] | 0.57 [0.35, 0.78] | 0.72 [0.56, 0.86] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `paragraph-64-512` | 0.64 [0.45, 0.81] | 0.73 [0.53, 0.93] | 0.41 [0.19, 0.62] | 0.67 [0.42, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.57 [0.40, 0.75] | 0.40 [0.20, 0.57] | 0.25 [0.11, 0.42] | 0.61 [0.28, 0.89] | 0.94 [0.83, 1.00] | 0.28 [0.00, 0.50] |
| `sentence-window-2` | 0.61 [0.43, 0.79] | 0.63 [0.40, 0.83] | 0.34 [0.16, 0.52] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.83 [0.65, 0.97] | 0.80 [0.60, 0.97] | 0.58 [0.37, 0.78] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `parent-child-128-1024` | 0.90 [0.80, 0.98] | 0.87 [0.63, 1.00] | 0.77 [0.57, 0.93] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `semantic-p95` | 0.78 [0.61, 0.90] | 0.77 [0.53, 0.93] | 0.53 [0.31, 0.74] | 0.94 [0.89, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.53 [0.27, 0.80] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256` | 0.80 [0.63, 0.93] | 0.73 [0.47, 0.97] | 0.40 [0.13, 0.67] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `sentence-pack-256` | 0.77 [0.58, 0.92] | 0.77 [0.57, 0.93] | 0.30 [0.07, 0.57] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `sentence-pack-512` | 0.77 [0.62, 0.90] | 0.87 [0.63, 1.00] | 0.47 [0.20, 0.73] | 0.72 [0.39, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `paragraph-pack-256` | 0.75 [0.58, 0.88] | 0.80 [0.60, 0.97] | 0.27 [0.07, 0.53] | 0.61 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `paragraph-pack-512` | 0.78 [0.62, 0.92] | 0.87 [0.63, 1.00] | 0.40 [0.13, 0.67] | 0.61 [0.44, 0.78] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `paragraph-64-512` | 0.63 [0.45, 0.80] | 0.73 [0.53, 0.93] | 0.27 [0.07, 0.50] | 0.56 [0.28, 0.83] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `sentence-window-1` | 0.57 [0.40, 0.75] | 0.40 [0.20, 0.57] | 0.07 [0.00, 0.20] | 0.50 [0.17, 0.83] | 0.94 [0.83, 1.00] | 0.11 [0.00, 0.33] |
| `sentence-window-2` | 0.58 [0.40, 0.78] | 0.63 [0.40, 0.83] | 0.13 [0.00, 0.27] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-128-512` | 0.83 [0.65, 0.97] | 0.80 [0.60, 0.97] | 0.40 [0.17, 0.63] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `parent-child-128-1024` | 0.90 [0.80, 0.98] | 0.87 [0.63, 1.00] | 0.70 [0.43, 0.93] | 0.83 [0.61, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `semantic-p95` | 0.77 [0.60, 0.90] | 0.77 [0.53, 0.93] | 0.37 [0.13, 0.60] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.53, 0.93] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256` | 0.85 [0.70, 1.00] | 0.70 [0.40, 1.00] | 0.62 [0.37, 0.85] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `sentence-pack-256` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.63 [0.38, 0.84] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `sentence-pack-512` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.64 [0.37, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.49 [0.24, 0.75] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.66 [0.40, 0.88] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-64-512` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.50 [0.20, 0.75] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.60 [0.40, 0.80] | 0.50 [0.20, 0.80] | 0.26 [0.12, 0.40] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-2` | 0.63 [0.43, 0.80] | 0.80 [0.50, 1.00] | 0.28 [0.13, 0.43] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.64 [0.41, 0.86] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.88 [0.70, 1.00] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.66 [0.39, 0.88] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.65 [0.38, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `sentence-pack-256` | 0.70 [0.50, 0.90] | 0.80 [0.50, 1.00] | 0.48 [0.23, 0.72] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `sentence-pack-512` | 0.75 [0.55, 0.95] | 0.90 [0.70, 1.00] | 0.66 [0.38, 0.89] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.40 [0.17, 0.63] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.80 [0.65, 0.95] | 0.90 [0.70, 1.00] | 0.54 [0.29, 0.77] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-64-512` | 0.65 [0.45, 0.85] | 0.90 [0.70, 1.00] | 0.35 [0.15, 0.60] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.60 [0.40, 0.80] | 0.60 [0.30, 0.90] | 0.24 [0.07, 0.45] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.17 [0.00, 0.50] |
| `sentence-window-2` | 0.60 [0.40, 0.80] | 0.80 [0.50, 1.00] | 0.32 [0.15, 0.50] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.49 [0.27, 0.72] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-1024` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.80 [0.60, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.70 [0.50, 0.90] | 0.80 [0.50, 1.00] | 0.46 [0.22, 0.71] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.55, 0.95] | 0.80 [0.50, 1.00] | 0.58 [0.33, 0.85] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `fixed-256` | 0.75 [0.55, 0.90] | 0.70 [0.40, 0.90] | 0.44 [0.22, 0.70] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-pack-256` | 0.80 [0.60, 0.95] | 0.60 [0.30, 0.90] | 0.42 [0.15, 0.70] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-pack-512` | 0.65 [0.45, 0.85] | 0.80 [0.50, 1.00] | 0.54 [0.28, 0.80] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256` | 0.73 [0.53, 0.90] | 0.70 [0.40, 0.90] | 0.43 [0.18, 0.70] | 0.33 [0.08, 0.67] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.70 [0.50, 0.90] | 0.80 [0.50, 1.00] | 0.52 [0.25, 0.78] | 0.42 [0.17, 0.67] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-64-512` | 0.55 [0.35, 0.75] | 0.50 [0.20, 0.80] | 0.37 [0.15, 0.60] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.50 [0.30, 0.75] | 0.10 [0.00, 0.30] | 0.26 [0.08, 0.46] | 0.50 [0.17, 0.83] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `sentence-window-2` | 0.60 [0.40, 0.80] | 0.30 [0.00, 0.60] | 0.41 [0.17, 0.67] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.80 [0.60, 0.95] | 0.60 [0.30, 0.90] | 0.60 [0.34, 0.84] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `parent-child-128-1024` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.63 [0.33, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `semantic-p95` | 0.78 [0.58, 0.93] | 0.60 [0.30, 0.90] | 0.47 [0.20, 0.72] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.38 [0.22, 0.53] | 0.50 [0.27, 0.70] | 0.27 [0.09, 0.51] | 0.31 [0.08, 0.53] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.33] |
| `fixed-256` | 0.57 [0.38, 0.75] | 0.50 [0.23, 0.73] | 0.41 [0.18, 0.66] | 0.39 [0.11, 0.67] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `sentence-pack-256` | 0.60 [0.42, 0.77] | 0.70 [0.47, 0.90] | 0.32 [0.10, 0.58] | 0.50 [0.28, 0.75] | 0.89 [0.67, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-pack-512` | 0.57 [0.38, 0.75] | 0.60 [0.37, 0.83] | 0.29 [0.10, 0.52] | 0.42 [0.17, 0.69] | 0.78 [0.44, 1.00] | 0.44 [0.00, 1.00] |
| `paragraph-pack-256` | 0.62 [0.43, 0.78] | 0.67 [0.40, 0.90] | 0.27 [0.09, 0.47] | 0.50 [0.31, 0.72] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `paragraph-pack-512` | 0.68 [0.53, 0.83] | 0.60 [0.37, 0.80] | 0.27 [0.09, 0.48] | 0.47 [0.25, 0.72] | 0.83 [0.50, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-64-512` | 0.62 [0.43, 0.78] | 0.73 [0.53, 0.93] | 0.37 [0.18, 0.58] | 0.67 [0.42, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.58 [0.42, 0.77] | 0.40 [0.20, 0.57] | 0.28 [0.13, 0.44] | 0.64 [0.33, 0.89] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `sentence-window-2` | 0.59 [0.41, 0.78] | 0.50 [0.30, 0.70] | 0.27 [0.13, 0.44] | 0.69 [0.50, 0.89] | 0.94 [0.83, 1.00] | 0.50 [0.33, 0.67] |
| `parent-child-128-512` | 0.68 [0.50, 0.83] | 0.73 [0.53, 0.93] | 0.27 [0.13, 0.41] | 0.50 [0.31, 0.72] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `parent-child-128-1024` | 0.47 [0.28, 0.65] | 0.63 [0.40, 0.87] | 0.28 [0.15, 0.42] | 0.56 [0.25, 0.86] | 0.83 [0.50, 1.00] | 0.44 [0.00, 1.00] |
| `semantic-p95` | 0.55 [0.38, 0.72] | 0.53 [0.27, 0.77] | 0.28 [0.11, 0.49] | 0.47 [0.22, 0.72] | 0.83 [0.50, 1.00] | 0.39 [0.00, 0.67] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.63 [0.45, 0.80] | 0.73 [0.50, 0.93] | 0.36 [0.16, 0.62] | 0.50 [0.22, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `fixed-256` | 0.75 [0.57, 0.90] | 0.70 [0.43, 0.93] | 0.47 [0.25, 0.72] | 0.44 [0.22, 0.72] | 1.00 [1.00, 1.00] | 0.44 [0.00, 0.67] |
| `sentence-pack-256` | 0.72 [0.55, 0.87] | 0.73 [0.50, 0.93] | 0.44 [0.24, 0.67] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `sentence-pack-512` | 0.63 [0.47, 0.80] | 0.77 [0.53, 1.00] | 0.44 [0.20, 0.71] | 0.50 [0.28, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256` | 0.74 [0.58, 0.88] | 0.80 [0.60, 0.97] | 0.41 [0.20, 0.64] | 0.72 [0.61, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `paragraph-pack-512` | 0.73 [0.58, 0.88] | 0.70 [0.50, 0.87] | 0.40 [0.21, 0.60] | 0.53 [0.28, 0.78] | 0.94 [0.83, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-64-512` | 0.70 [0.52, 0.87] | 0.80 [0.57, 1.00] | 0.45 [0.22, 0.68] | 0.75 [0.56, 0.92] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `sentence-window-1` | 0.64 [0.44, 0.83] | 0.50 [0.27, 0.70] | 0.39 [0.20, 0.59] | 0.72 [0.39, 0.94] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `sentence-window-2` | 0.66 [0.46, 0.85] | 0.63 [0.40, 0.83] | 0.39 [0.21, 0.59] | 0.75 [0.61, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `parent-child-128-512` | 0.80 [0.63, 0.93] | 0.80 [0.60, 0.97] | 0.42 [0.22, 0.65] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `parent-child-128-1024` | 0.75 [0.60, 0.90] | 0.73 [0.53, 0.90] | 0.42 [0.23, 0.62] | 0.72 [0.47, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `semantic-p95` | 0.63 [0.44, 0.80] | 0.67 [0.40, 0.90] | 0.40 [0.19, 0.62] | 0.64 [0.47, 0.81] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.69 [0.52, 0.83] | 0.87 [0.73, 0.98] | 0.83 [0.67, 0.97] |
| `fixed-256` | 0.69 [0.52, 0.84] | 0.91 [0.79, 1.00] | 0.61 [0.41, 0.80] |
| `sentence-pack-256` | 0.67 [0.51, 0.82] | 0.90 [0.80, 0.98] | 0.64 [0.46, 0.82] |
| `sentence-pack-512` | 0.75 [0.61, 0.88] | 0.85 [0.69, 0.96] | 0.78 [0.63, 0.94] |
| `paragraph-pack-256` | 0.72 [0.54, 0.86] | 0.90 [0.83, 0.96] | 0.59 [0.40, 0.77] |
| `paragraph-pack-512` | 0.76 [0.61, 0.89] | 0.86 [0.75, 0.96] | 0.71 [0.51, 0.89] |
| `paragraph-64-512` | 0.61 [0.45, 0.77] | 0.81 [0.65, 0.96] | 0.54 [0.34, 0.74] |
| `sentence-window-1` | 0.49 [0.34, 0.64] | 0.63 [0.48, 0.77] | 0.41 [0.20, 0.63] |
| `sentence-window-2` | 0.56 [0.40, 0.72] | 0.83 [0.72, 0.92] | 0.51 [0.30, 0.73] |
| `parent-child-128-512` | 0.78 [0.64, 0.90] | 0.97 [0.92, 1.00] | 0.65 [0.46, 0.83] |
| `parent-child-128-1024` | 0.83 [0.70, 0.94] | 0.97 [0.91, 1.00] | 0.86 [0.73, 0.98] |
| `semantic-p95` | 0.70 [0.52, 0.85] | 0.90 [0.81, 0.98] | 0.74 [0.59, 0.88] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.33 [0.17, 0.48] | 0.62 [0.47, 0.76] | 0.34 [0.18, 0.52] |
| `fixed-256` | 0.45 [0.28, 0.63] | 0.73 [0.55, 0.89] | 0.47 [0.28, 0.65] |
| `sentence-pack-256` | 0.57 [0.42, 0.73] | 0.74 [0.54, 0.90] | 0.44 [0.25, 0.64] |
| `sentence-pack-512` | 0.48 [0.33, 0.64] | 0.71 [0.50, 0.89] | 0.38 [0.20, 0.59] |
| `paragraph-pack-256` | 0.59 [0.41, 0.76] | 0.73 [0.58, 0.88] | 0.41 [0.22, 0.61] |
| `paragraph-pack-512` | 0.56 [0.40, 0.71] | 0.72 [0.54, 0.87] | 0.46 [0.26, 0.67] |
| `paragraph-64-512` | 0.60 [0.44, 0.76] | 0.79 [0.62, 0.94] | 0.52 [0.32, 0.71] |
| `sentence-window-1` | 0.52 [0.36, 0.68] | 0.66 [0.51, 0.79] | 0.43 [0.22, 0.65] |
| `sentence-window-2` | 0.53 [0.38, 0.69] | 0.69 [0.55, 0.83] | 0.47 [0.27, 0.69] |
| `parent-child-128-512` | 0.57 [0.43, 0.71] | 0.77 [0.62, 0.92] | 0.49 [0.31, 0.68] |
| `parent-child-128-1024` | 0.49 [0.33, 0.64] | 0.79 [0.64, 0.93] | 0.26 [0.11, 0.42] |
| `semantic-p95` | 0.50 [0.34, 0.65] | 0.67 [0.49, 0.84] | 0.36 [0.17, 0.55] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.51 [0.33, 0.67] | 0.80 [0.65, 0.94] | 0.57 [0.38, 0.76] |
| `fixed-256` | 0.63 [0.46, 0.79] | 0.86 [0.72, 0.98] | 0.52 [0.31, 0.72] |
| `sentence-pack-256` | 0.66 [0.50, 0.79] | 0.85 [0.74, 0.95] | 0.58 [0.39, 0.77] |
| `sentence-pack-512` | 0.62 [0.46, 0.79] | 0.74 [0.53, 0.90] | 0.57 [0.37, 0.76] |
| `paragraph-pack-256` | 0.69 [0.53, 0.84] | 0.89 [0.82, 0.96] | 0.59 [0.40, 0.77] |
| `paragraph-pack-512` | 0.63 [0.47, 0.77] | 0.78 [0.61, 0.93] | 0.56 [0.37, 0.74] |
| `paragraph-64-512` | 0.69 [0.52, 0.84] | 0.87 [0.72, 0.98] | 0.58 [0.38, 0.78] |
| `sentence-window-1` | 0.57 [0.42, 0.72] | 0.77 [0.63, 0.89] | 0.48 [0.25, 0.72] |
| `sentence-window-2` | 0.60 [0.43, 0.76] | 0.88 [0.77, 0.97] | 0.52 [0.33, 0.73] |
| `parent-child-128-512` | 0.71 [0.56, 0.84] | 0.91 [0.78, 1.00] | 0.54 [0.35, 0.73] |
| `parent-child-128-1024` | 0.64 [0.47, 0.78] | 0.86 [0.75, 0.98] | 0.65 [0.49, 0.81] |
| `semantic-p95` | 0.63 [0.46, 0.77] | 0.75 [0.59, 0.89] | 0.51 [0.29, 0.73] |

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

### Largest losses of `sentence-pack-256` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 24, ru 31, sv 32  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#021` “He loved better than anything else to go with Bagheera into the dark warm heart of the forest, to sleep all through the drowsy day, and at night see how Bagheer…”
- `jungle-book/en/c01#025` “Bagheera stretched himself at full length and half shut his eyes. “Little Brother,” said he, “feel under my jaw.”  Mowgli put up his strong brown hand, and just…”
- `jungle-book/en/c01#027` “By thy very carelessness they know that thou art a man. But be wise. It is in my heart that when Akela misses his next kill--and at each hunt it costs him more …”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru 5, sv 12  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#009` ““Tell us a story!” said the March Hare.  “Yes, please do!” pleaded Alice.  “And be quick about it,” added the Hatter, “or you’ll be asleep again before it’s don…”
- `alice/en/c07#002` ““It wasn’t very civil of you to sit down without being invited,” said the March Hare.  “I didn’t know it was your table,” said Alice; “it’s laid for a great man…”
- `alice/en/c07#010` ““You mean you can’t take less,” said the Hatter: “it’s very easy to take more than nothing.”  “Nobody asked your opinion,” said Alice.  “Who’s making personal r…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.22, baseline 0.78 (−0.56); first hit: en 9, ru 7, sv 11  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#010` “But Nag and Nagaina had disappeared into the grass. When a snake misses its stroke, it never says anything or gives any sign of what it means to do next. Rikki-…”
- `jungle-book/en/c09#017` “I will kill the big man and his wife, and the child if I can, and come away quietly. Then the bungalow will be empty, and Rikki-tikki will go.”  Rikki-tikki tin…”
- `jungle-book/en/c09#012` “Rikki jumped sideways and tried to run in, but the wicked little dusty gray head lashed within a fraction of his shoulder, and he had to jump over the body, and…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#004` “Suddenly Uncle Henry stood up.  “There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the co…”
- `oz/en/c02#005` “In the middle of a cyclone the air is generally still, but the great pressure of the wind on every side of the house raised it up higher and higher, until it wa…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 8, sv 17  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#035` “But they came to the Council Rock, all that were left of them, and saw Shere Khan’s striped hide on the rock, and the huge claws dangling at the end of the empt…”
- `jungle-book/en/c01#039` “Thus and thus, then, do we beat dogs when we are men. Stir a whisker, Lungri, and I ram the Red Flower down thy gullet!” He beat Shere Khan over the head with t…”
- `jungle-book/en/c05#033` “No, we will not hurt the village, for Messua was kind to me.”  When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 4, sv 16  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `oz/en/c12#016` “The next morning the soldier with the green whiskers led the Lion to the great Throne Room and bade him enter the presence of Oz.  The Lion at once passed throu…”
- `jungle-book/en/c01#030` “Then he pressed his face close to the window and watched the fire on the hearth. He saw the husbandman’s wife get up and feed it in the night with black lumps. …”
- `oz/en/c22#003` ““Welcome, O King of Beasts! You have come in good time to fight our enemy and bring peace to all the animals of the forest once more.”  “What is your trouble?” …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 1, sv 19  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#002` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#039` “It was a gorgeous fight, for the two fought as long as there was a seal that dared lift up his head, and when there were none they paraded grandly up and down t…”
- `jungle-book/en/c07#003` “He would put his head on one side, as though he were afraid to look his enemy in the face; then he would shoot it out like lightning, and when the big teeth wer…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 1, ru 1, sv 22  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#031` “The split lips moved and twitched; and the glassy green eyes stared, but they did not speak.  “Well!” said Kotick. “You’re the only people I’ve ever met uglier …”
- `jungle-book/en/c07#027` “Seals had come to those islands once upon a time, but men had killed them all off. Even when he swam thousands of miles out of the Pacific and got to a place ca…”
- `jungle-book/en/c07#020` ““I suppose it is rather awful from your way of looking at it, but if you seals will come here year after year, of course the men get to know of it, and unless y…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 15, sv 1  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#010` ““I understand how you feel,” said the little girl, who was truly sorry for him. “If you will come with me I’ll ask Oz to do all he can for you.”  “Thank you,” h…”
- `oz/en/c16#013` “Experience is the only thing that brings knowledge, and the longer you are on earth the more experience you are sure to get.”  “That may all be true,” said the …”
- `oz/en/c05#003` ““If your heads were stuffed with straw, like mine, you would probably all live in the beautiful places, and then Kansas would have no people at all. It is fortu…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 34, ru 39, sv 86  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#008` ““Yes, and throw branches and dirt at old Baloo,” Mowgli went on. “They have promised me this. Ah!”  “Whoof!” Baloo’s big paw scooped Mowgli off Bagheera’s back,…”
- `jungle-book/en/c03#011` ““The Monkey-People are forbidden,” said Baloo, “forbidden to the Jungle-People. Remember.”  “Forbidden,” said Bagheera, “but I still think Baloo should have war…”
- `jungle-book/en/c03#043` “The monkeys on the walls and the empty houses stopped their cries, and in the stillness that fell upon the city Mowgli heard Bagheera shaking his wet sides as h…”

### Largest losses of `sentence-pack-512` against `fixed-512`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 11, sv 24  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#004` ““Digging for apples, indeed!” said the Rabbit angrily. “Here! Come and help me out of this!” (Sounds of more broken glass.)  “Now tell me, Pat, what’s that in t…”
- `alice/en/c04#005` “So Bill’s got to come down the chimney, has he?” said Alice to herself. “Shy, they seem to put everything upon Bill! I wouldn’t be in Bill’s place for a good de…”
- `alice/en/c04#001` “Chapter IV. The Rabbit Sends in a Little Bill  It was the White Rabbit, trotting slowly back again, and looking anxiously about as it went, as if it had lost so…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 33, sv 13  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#009` “There was a clamor of scores of voices, saying: “What matter? He will die in the winter rains. He will scorch in the sun. What harm can a naked frog do us? Let …”
- `jungle-book/en/c03#004` ““Except his own tribe,” said Bagheera, under his breath; and then aloud to Mowgli, “Have a care for my ribs, Little Brother! What is all this dancing up and dow…”
- `jungle-book/en/c01#010` “And Father Wolf taught him his business, and the meaning of things in the jungle, till every rustle in the grass, every breath of the warm night air, every note…”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 9, sv 21  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#005` ““Tell us a story!” said the March Hare.  “Yes, please do!” pleaded Alice.  “And be quick about it,” added the Hatter, “or you’ll be asleep again before it’s don…”
- `alice/en/c07#003` ““I don’t quite understand you,” she said, as politely as she could.  “The Dormouse is asleep again,” said the Hatter, and he poured a little hot tea upon its no…”
- `alice/en/c07#002` ““You might just as well say that ‘I see what I eat’ is the same thing as ‘I eat what I see’!”  “You might just as well say,” added the March Hare, “that ‘I like…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 7, sv 12  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#016` “He found a branch that satisfied him, and in the evening when Tabaqui came to the cave and told him rudely enough that he was wanted at the Council Rock, he lau…”
- `jungle-book/en/c05#016` ““Come back, or we will stone thee.”  Mowgli laughed a little short ugly laugh, for a stone had hit him in the mouth. “Run back, Messua. This is one of the fooli…”
- `jungle-book/en/c01#006` “The cub is mine, and to my teeth he will come in the end, O bush-tailed thieves!”  Mother Wolf threw herself down panting among the cubs, and Father Wolf said t…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 15  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#005` “She thought of a new way to kill my love for the beautiful Munchkin maiden, and made my axe slip again, so that it cut right through my body, splitting me into …”
- `oz/en/c06#004` “When I grew up, I too became a wood-chopper, and after my father died I took care of my old mother as long as she lived. Then I made up my mind that instead of …”
- `oz/en/c06#003` ““It would be as easy as to give the Scarecrow brains.”  “True,” the Tin Woodman returned. “So, if you will allow me to join your party, I will also go to the Em…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 11, ru 51, sv 53  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#016` “He found a branch that satisfied him, and in the evening when Tabaqui came to the cave and told him rudely enough that he was wanted at the Council Rock, he lau…”
- `jungle-book/en/c05#017` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c01#006` “The cub is mine, and to my teeth he will come in the end, O bush-tailed thieves!”  Mother Wolf threw herself down panting among the cubs, and Father Wolf said t…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 3, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#003` “In the middle of a cyclone the air is generally still, but the great pressure of the wind on every side of the house raised it up higher and higher, until it wa…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#002` “He was gray also, from his long beard to his rough boots, and he looked stern and solemn, and rarely spoke.  It was Toto that made Dorothy laugh, and saved her …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.67, baseline 0.78 (−0.11); first hit: en 3, ru 5, sv 3  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#005` “He jumped up in the air as high as he could go, and just under him whizzed by the head of Nagaina, Nag’s wicked wife. She had crept up behind him as he was talk…”
- `jungle-book/en/c09#009` “Then the bungalow will be empty, and Rikki-tikki will go.”  Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the slui…”
- `jungle-book/en/c09#006` “But just as Teddy was stooping, something wriggled a little in the dust, and a tiny voice said: “Be careful. I am Death!” It was Karait, the dusty brown snakeli…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 0.33 (−0.11); first hit: en 16, ru 8, sv 26  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#003` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c24#003` ““I might have passed my whole life in the farmer’s cornfield.”  “And I should not have had my lovely heart,” said the Tin Woodman. “I might have stood and ruste…”
- `oz/en/c10#004` “At first the little creatures, many though they were, could hardly stir the heavily loaded truck; but the Woodman and the Scarecrow both pushed from behind, and…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.17, baseline 0.25 (−0.08); first hit: en 14, ru 3, sv 9  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#003` ““The Witch of the South. She is the most powerful of all the Witches, and rules over the Quadlings. Besides, her castle stands on the edge of the desert, so she…”
- `oz/en/c23#003` “It was opened by the farmer’s wife, and when Dorothy asked for something to eat the woman gave them all a good dinner, with three kinds of cake and four kinds o…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

### Largest losses of `paragraph-pack-256` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 33, ru 40, sv 29  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#021` ““Truly, a help in time of need; for none can hope to lead the Pack forever,” said Bagheera.  Akela said nothing. He was thinking of the time that comes to every…”
- `jungle-book/en/c01#040` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#024` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.22, baseline 0.78 (−0.56); first hit: en 11, ru 8, sv 9  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#011` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#036` “When Rikki got to the house, Teddy and Teddy’s mother (she looked very white still, for she had been fainting) and Teddy’s father came out and almost cried over…”
- `jungle-book/en/c09#006` “Early in the morning Rikki-tikki came to early breakfast in the veranda riding on Teddy’s shoulder, and they gave him banana and some boiled egg. He sat on all …”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 5, ru 8, sv 6  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#005` ““Better he should be bruised from head to foot by me who love him than that he should come to harm through ignorance,” Baloo answered very earnestly. “I am now …”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 3, sv 11  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#002` ““I didn’t know it was your table,” said Alice; “it’s laid for a great many more than three.”  “Your hair wants cutting,” said the Hatter. He had been looking at…”
- `alice/en/c07#004` ““Two days wrong!” sighed the Hatter. “I told you butter wouldn’t suit the works!” he added looking angrily at the March Hare.  “It was the best butter,” the Mar…”
- `alice/en/c07#010` ““Take some more tea,” the March Hare said to Alice, very earnestly.  “I’ve had nothing yet,” Alice replied in an offended tone, “so I can’t take more.”  “You me…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 5, sv 12  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#039` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c01#036` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#042` ““He is a man--a man--a man!” snarled the Pack. And most of the wolves began to gather round Shere Khan, whose tail was beginning to switch.  “Now the business i…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 6, sv 17  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#035` ““They are very like me,” said Mowgli, blowing into the pot as he had seen the woman do. “This thing will die if I do not give it things to eat”; and he dropped …”
- `oz/en/c12#018` ““If he is a Beast when I go to see him, I shall roar my loudest, and so frighten him that he will grant all I ask. And if he is the lovely Lady, I shall pretend…”
- `oz/en/c12#019` ““I am Oz, the Great and Terrible. Who are you, and why do you seek me?”  And the Lion answered, “I am a Cowardly Lion, afraid of everything. I came to you to be…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 19, ru 1, sv 8  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#046` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#003` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#034` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 16  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#007` ““Now for the Snake-People,” said Bagheera.  The answer was a perfectly indescribable hiss, and Mowgli kicked up his feet behind, clapped his hands together to a…”
- `jungle-book/en/c03#056` ““Whoof!” said Baloo, when he stood under the still trees again. “Never more will I make an ally of Kaa,” and he shook himself all over.  “He knows more than we,…”
- `jungle-book/en/c03#005` ““Better he should be bruised from head to foot by me who love him than that he should come to harm through ignorance,” Baloo answered very earnestly. “I am now …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 19, sv 45  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#055` “Baloo and Bagheera stood still as stone, growling in their throats, their neck hair bristling, and Mowgli watched and wondered.  “Bandar-log,” said the voice of…”
- `jungle-book/en/c03#009` ““Thou hast been with the Monkey People--the gray apes--the people without a law--the eaters of everything. That is great shame.”  “When Baloo hurt my head,” sai…”
- `jungle-book/en/c03#008` ““Except his own tribe,” said Bagheera, under his breath; and then aloud to Mowgli, “Have a care for my ribs, Little Brother! What is all this dancing up and dow…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 51, ru 28, sv —  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “The morning after the balloon had gone up with Oz, the four travelers met in the Throne Room and talked matters over. The Scarecrow sat in the big throne and th…”
- `oz/en/c23#004` ““It shall be done,” said the King, and at once the Winged Monkeys caught the four travelers and Toto up in their arms and flew away with them. As they passed ov…”
- `oz/en/c14#006` “Now that they were reunited, Dorothy and her friends spent a few happy days at the Yellow Castle, where they found everything they needed to make them comfortab…”

### Largest losses of `paragraph-pack-512` against `fixed-512`

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 12, sv 14  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#017` “Mowgli laughed a little short ugly laugh, for a stone had hit him in the mouth. “Run back, Messua. This is one of the foolish tales they tell under the big tree…”
- `jungle-book/en/c01#007` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c05#012` “But Mowgli’s plan was simple enough. All he wanted to do was to make a big circle uphill and get at the head of the ravine, and then take the bulls down it and …”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 8, sv 21  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#003` “Alice felt dreadfully puzzled, The Hatter’s remark seemed to have no sort of meaning in it, and yet it was certainly English. “I don’t quite understand you,” sh…”
- `alice/en/c07#005` ““Tell us a story!” said the March Hare.  “Yes, please do!” pleaded Alice.  “And be quick about it,” added the Hatter, “or you’ll be asleep again before it’s don…”
- `alice/en/c07#002` ““Not the same thing a bit!” said the Hatter. “You might just as well say that ‘I see what I eat’ is the same thing as ‘I eat what I see’!”  “You might just as w…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 6, ru 4, sv 3  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#018` ““Oh, it’s you,” said he. “What are you bothering for? All the cobras are dead. And if they weren’t, I’m here.”  Rikki-tikki had a right to be proud of himself. …”
- `jungle-book/en/c09#014` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”
- `jungle-book/en/c09#005` “Nag was thinking to himself, and watching the least little movement in the grass behind Rikki-tikki. He knew that mongooses in the garden meant death sooner or …”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 14  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#004` ““Master Words for which people?” said Mowgli, delighted to show off. “The jungle has many tongues. I know them all.”  “A little thou knowest, but not much. See,…”
- `jungle-book/en/c03#003` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#027` “Baloo and Bagheera stood still as stone, growling in their throats, their neck hair bristling, and Mowgli watched and wondered.  “Bandar-log,” said the voice of…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 12  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#005` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#004` ““I was born the son of a woodman who chopped down trees in the forest and sold the wood for a living. When I grew up, I too became a wood-chopper, and after my …”
- `oz/en/c14#002` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 12, ru 17, sv 26  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#005` ““Yes, and throw branches and dirt at old Baloo,” Mowgli went on. “They have promised me this. Ah!”  “Whoof!” Baloo’s big paw scooped Mowgli off Bagheera’s back,…”
- `jungle-book/en/c03#027` “Baloo and Bagheera stood still as stone, growling in their throats, their neck hair bristling, and Mowgli watched and wondered.  “Bandar-log,” said the voice of…”
- `jungle-book/en/c03#007` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.08, baseline 0.25 (−0.17); first hit: en 12, ru 3, sv 13  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c23#003` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#003` ““The Witch of the South. She is the most powerful of all the Witches, and rules over the Quadlings. Besides, her castle stands on the edge of the desert, so she…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 2, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#007` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”
- `alice/en/c02#004` “As she said this she looked down at her hands, and was surprised to see that she had put on one of the Rabbit’s little white kid gloves while she was talking. “…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c04#002` “There were several roads nearby, but it did not take her long to find the one paved with yellow bricks. Within a short time she was walking briskly toward the E…”
- `oz/en/c11#004` “The woman now called to them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a…”
- `oz/en/c04#003` ““My dress is blue and white checked,” said Dorothy, smoothing out the wrinkles in it.  “It is kind of you to wear that,” said Boq. “Blue is the color of the Mun…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 0.33 (−0.11); first hit: en 15, ru 7, sv 29  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#003` ““We will carry you,” replied the King, and no sooner had he spoken than two of the Monkeys caught Dorothy in their arms and flew away with her. Others took the …”
- `oz/en/c23#002` “Dorothy ran down and helped the Scarecrow to his feet, and the Lion came up to her, feeling rather bruised and sore, and said, “It is useless to fight people wi…”
- `oz/en/c10#004` “At first the little creatures, many though they were, could hardly stir the heavily loaded truck; but the Woodman and the Scarecrow both pushed from behind, and…”

### Largest losses of `paragraph-64-512` against `fixed-512`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 21, ru 29, sv 29  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#013` “Alice did not at all like the tone of this remark, and thought it would be as well to introduce some other subject of conversation. While she was trying to fix …”
- `alice/en/c06#018` ““I speak severely to my boy, I beat him when he sneezes; For he can thoroughly enjoy The pepper when he pleases!”  CHORUS.  “Wow! wow! wow!”  “Here! you may nur…”
- `alice/en/c06#011` ““Please would you tell me,” said Alice, a little timidly, for she was not quite sure whether it was good manners for her to speak first, “why your cat grins lik…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 43, ru 48, sv 48  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#039` “As soon as he was old enough to understand things, Bagheera told him that he must never touch cattle because he had been bought into the Pack at the price of a …”
- `jungle-book/en/c01#037` ““Take him away,” he said to Father Wolf, “and train him as befits one of the Free People.”  And that is how Mowgli was entered into the Seeonee Wolf Pack for th…”
- `jungle-book/en/c01#048` “Mowgli put up his strong brown hand, and just under Bagheera’s silky chin, where the giant rolling muscles were all hid by the glossy hair, he came upon a littl…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 47, ru —, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#024` ““Oh, I’m not afraid,” replied the Scarecrow. “He can’t hurt the straw. Do let me carry that basket for you. I shall not mind it, for I can’t get tired. I’ll tel…”
- `oz/en/c21#019` ““They are, indeed,” said the Scarecrow, “and I am thankful I am made of straw and cannot be easily damaged. There are worse things in the world than being a Sca…”
- `oz/en/c04#021` ““That is true,” said the Scarecrow. “You see,” he continued confidentially, “I don’t mind my legs and arms and body being stuffed, because I cannot get hurt. If…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11, baseline 0.78 (−0.67); first hit: en 18, ru 32, sv 8  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#066` “Rikki-tikki had a right to be proud of himself. But he did not grow too proud, and he kept that garden as a mongoose should keep it, with tooth and jump and spr…”
- `jungle-book/en/c09#018` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#055` ““Look at your eggs,” said Rikki-tikki, “in the melon bed near the wall. Go and look, Nagaina!”  The big snake turned half around, and saw the egg on the veranda…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 78, ru 4, sv —  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#003` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#070` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#010` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 20, ru 8, sv 26  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#065` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#068` ““Very good,” said the young seal carelessly. “If you win, I’ll come.”  He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the bl…”
- `jungle-book/en/c07#058` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#004` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”
- `alice/en/c02#019` “It was high time to go, for the pool was getting quite crowded with the birds and animals that had fallen into it: there were a Duck and a Dodo, a Lory and an E…”
- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 2, sv 23  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#020` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#009` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c13#009` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#008` “Then a strange thing happened.  The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon. …”
- `oz/en/c03#002` “The little girl gave a cry of amazement and looked about her, her eyes growing bigger and bigger at the wonderful sights she saw.  The cyclone had set the house…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 6, sv 15  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#062` “The moon was just going down when Mowgli and the two wolves came to the hill of the Council Rock, and they stopped at Mother Wolf’s cave.  “They have cast me ou…”
- `jungle-book/en/c01#034` “Mowgli was still deeply interested in the pebbles, and he did not notice when the wolves came and looked at him one by one. At last they all went down the hill …”
- `jungle-book/en/c01#076` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”

### Largest losses of `sentence-window-1` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#218` ““Take him away,” he said to Father Wolf, “and train him as befits one of the Free People.”  And that is how Mowgli was entered into the Seeonee Wolf Pack for th…”
- `jungle-book/en/c01#230` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#419` “And most of the wolves began to gather round Shere Khan, whose tail was beginning to switch.  “Now the business is in thy hands,” said Bagheera to Mowgli. “We c…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 53, ru 50, sv 77  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#146` “The punishment is death where the murderer can be found; and if you think for a minute you will see that this must be so.  Father Wolf waited till his cubs coul…”
- `jungle-book/en/c05#369` ““We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare feet. They clambered up the Council Rock together, and Mowgli spread the…”
- `jungle-book/en/c05#011` “Now we must go back to the first tale. When Mowgli left the wolf’s cave after the fight with the Pack at the Council Rock, he went down to the plowed lands wher…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru 44, sv —  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#317` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#100` “My bones are aching for the land.” And so they all came to the beaches where they had been born, and heard the old seals, their fathers, fighting in the rolling…”
- `jungle-book/en/c07#313` “His curly white mane stood up with rage, and his eyes flamed, and his big dog teeth glistened, and he was splendid to look at. Old Sea Catch, his father, saw hi…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 86, ru —, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#113` “I’ll tell you a secret,” he continued, as he walked along. “There is only one thing in the world I am afraid of.”  “What is that?” asked Dorothy; “the Munchkin …”
- `jungle-book/en/c13#176` ““There are plenty of men and plenty of other camels close by, and a great many clouds of smoke. I am not frightened then. I sit still and wait.””
- `jungle-book/en/c09#285` “They are still and white. They are afraid. They dare not move, and if you come a step nearer I strike.””

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 43, ru 61, sv 60  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#266` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#227` “Even when he swam thousands of miles out of the Pacific and got to a place called Cape Corrientes (that was when he was coming back from Gough’s Island), he fou…”
- `jungle-book/en/c07#290` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.78 (−0.78); first hit: en 68, ru 79, sv 52  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#098` “When a snake misses its stroke, it never says anything or gives any sign of what it means to do next. Rikki-tikki did not care to follow them, for he did not fe…”
- `jungle-book/en/c09#120` “And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stick, but by the time he came up, Karait had lunged out once too far, and Rikki-t…”
- `jungle-book/en/c09#076` “He spread out his hood more than ever, and Rikki-tikki saw the spectacle-mark on the back of it that looks exactly like the eye part of a hook-and-eye fastening…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 3, sv 8  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#090` “Alice was very nearly getting up and saying, “Thank you, sir, for your interesting story,” but she could not help thinking there must be more to come, so she sa…”
- `alice/en/c10#021` ““Swim after them!” screamed the Gryphon.  “Turn a somersault in the sea!” cried the Mock Turtle, capering wildly about.  “Change lobsters again!” yelled the Gry…”
- `alice/en/c09#131` “He was an old crab, he was.”  “I never went to him,” the Mock Turtle said with a sigh: “he taught Laughing and Grief, they used to say.”  “So he did, so he did,…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 10, sv 24  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#002` “Chapter VIII. The Queen’s Croquet-Ground  A large rose-tree stood near the entrance of the garden: the roses growing on it were white, but there were three gard…”
- `oz/en/c09#060` ““Thank you,” replied Dorothy, and then the kind Stork flew into the air and was soon out of sight.  They walked along listening to the singing of the brightly c…”
- `oz/en/c09#081` “It was true; Toto had fallen down beside his little mistress. But the Scarecrow and the Tin Woodman, not being made of flesh, were not troubled by the scent of …”

**alice-022** (paraphrase) Why did the twelve creatures in the jury box write down who they were?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 5, sv 25  
Evidence: “for fear they should forget them before the end of the trial”  
Top 3 (en):

- `alice/en/c11#008` “The judge, by the way, was the King; and as he wore his crown over the wig, (look at the frontispiece if you want to see how he did it,) he did not look at all …”
- `alice/en/c11#011` “However, “jury-men” would have done just as well.  The twelve jurors were all writing very busily on slates. “What are they doing?””
- `alice/en/c12#062` “I don’t believe there’s an atom of meaning in it.”  The jury all wrote down on their slates, “She doesn’t believe there’s an atom of meaning in it,” but none of…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 12, sv 10  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#021` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#072` ““Whoof!” Baloo’s big paw scooped Mowgli off Bagheera’s back, and as the boy lay between the big fore-paws he could see the Bear was angry.  “Mowgli,” said Baloo…”
- `jungle-book/en/c03#013` “But Mowgli, as a man-cub, had to learn a great deal more than this. Sometimes Bagheera the Black Panther would come lounging through the jungle to see how his p…”

### Largest losses of `sentence-window-2` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#218` “He was thinking of the time that comes to every leader of every pack when his strength goes from him and he gets feebler and feebler, till at last he is killed …”
- `jungle-book/en/c01#230` “He loved better than anything else to go with Bagheera into the dark warm heart of the forest, to sleep all through the drowsy day, and at night see how Bagheer…”
- `jungle-book/en/c01#419` ““He is a man--a man--a man!” snarled the Pack. And most of the wolves began to gather round Shere Khan, whose tail was beginning to switch.  “Now the business i…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 49, ru 49, sv 73  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#146` “After that inspection the cubs are free to run where they please, and until they have killed their first buck no excuse is accepted if a grown wolf of the Pack …”
- `jungle-book/en/c05#369` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#011` “Brother, I go to my lair--to die.  Now we must go back to the first tale. When Mowgli left the wolf’s cave after the fight with the Pack at the Council Rock, he…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru 44, sv —  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#317` “He’s with you!”  Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was g…”
- `jungle-book/en/c07#100` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#313` “You see, Kotick had never fasted for four months as the big seals did every year, and his deep-sea swimming trips kept him in perfect condition, and, best of al…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 28, ru 3, sv —  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c12#042` “Of course this politeness was wasted on the Scarecrow; for when he found himself alone in his room he stood stupidly in one spot, just within the doorway, to wa…”
- `oz/en/c06#055` ““For,” he said, “if I should get caught in the rain, and rust again, I would need the oil-can badly.”  It was a bit of good luck to have their new comrade join …”
- `oz/en/c13#032` “It was lucky the Scarecrow and the Woodman were wide awake and heard the wolves coming.  “This is my fight,” said the Woodman, “so get behind me and I will meet…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11, baseline 0.78 (−0.67); first hit: en 14, ru 15, sv 7  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#098` “But Nag and Nagaina had disappeared into the grass. When a snake misses its stroke, it never says anything or gives any sign of what it means to do next. Rikki-…”
- `jungle-book/en/c09#120` “Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stick, but by the time he came up, Karait had lu…”
- `jungle-book/en/c09#076` “Look, and be afraid!”  He spread out his hood more than ever, and Rikki-tikki saw the spectacle-mark on the back of it that looks exactly like the eye part of a…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 6, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#059` “(Alice had been to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathi…”
- `alice/en/c02#080` ““Well, perhaps not,” said Alice in a soothing tone: “don’t be angry about it. And yet I wish I could show you our cat Dinah: I think you’d take a fancy to cats …”
- `alice/en/c10#023` ““Turn a somersault in the sea!” cried the Mock Turtle, capering wildly about.  “Change lobsters again!” yelled the Gryphon at the top of its voice.  “Back to la…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 2, sv 3  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#007` “She sprang from her bed and with Toto at her heels ran and opened the door.  The little girl gave a cry of amazement and looked about her, her eyes growing bigg…”
- `oz/en/c02#045` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c24#058` “At length, however, she sat up and looked about her.  “Good gracious!” she cried.  For she was sitting on the broad Kansas prairie, and just before her was the …”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 6, ru 3, sv 3  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#090` “These words were followed by a very long silence, broken only by an occasional exclamation of “Hjckrrh!” from the Gryphon, and the constant heavy sobbing of the…”
- `alice/en/c10#021` ““—as far out to sea as you can—”  “Swim after them!” screamed the Gryphon.  “Turn a somersault in the sea!” cried the Mock Turtle, capering wildly about.  “Chan…”
- `alice/en/c09#131` ““Hadn’t time,” said the Gryphon: “I went to the Classics master, though. He was an old crab, he was.”  “I never went to him,” the Mock Turtle said with a sigh: …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.33, baseline 0.75 (−0.42); first hit: en 1, ru 10, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#047` ““I see!” said the Queen, who had meanwhile been examining the roses. “Off with their heads!” and the procession moved on, three of the soldiers remaining behind…”
- `alice/en/c08#026` “Alice was rather doubtful whether she ought not to lie down on her face like the three gardeners, but she could not remember ever having heard of such a rule at…”
- `alice/en/c08#009` “Always lay the blame on others!”  “You’d better not talk!” said Five. “I heard the Queen say only yesterday you deserved to be beheaded!”  “What for?” said the …”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 13, ru 8, sv 1  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#068` “(In which the cook and the baby joined):  “Wow! wow! wow!”  While the Duchess sang the second verse of the song, she kept tossing the baby violently up and down…”
- `alice/en/c06#072` “CHORUS.  “Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get rea…”
- `alice/en/c06#075` ““I must go and get ready to play croquet with the Queen,” and she hurried out of the room. The cook threw a frying-pan after her as she went out, but it just mi…”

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

### Largest losses of `semantic-p95` against `fixed-512`

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 15, sv 11  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c13#002` ““Which road leads to the Wicked Witch of the West?” asked Dorothy.  “There is no road,” answered the Guardian of the Gates. “No one ever wishes to go that way.”…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c14#005` “The Winkies were sorry to have them go, and they had grown so fond of the Tin Woodman that they begged him to stay and rule over them and the Yellow Land of the…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 2, sv 2  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “That is why I teach him these things, and that is why I hit him, very softly, when he forgets.”  “Softly! What dost thou know of softness, old Iron-feet?” Baghe…”
- `jungle-book/en/c03#002` “The boy could climb almost as well as he could swim, and swim almost as well as he could run. So Baloo, the Teacher of the Law, taught him the Wood and Water La…”
- `jungle-book/en/c03#005` “Then he turned aside to tell Bagheera how he had begged the Master Words from Hathi the Wild Elephant, who knows all about these things, and how Hathi had taken…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.44, baseline 0.78 (−0.33); first hit: en 10, ru 9, sv 2  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#004` “If a snake came into the nursery now--”  But Teddy’s mother wouldn’t think of anything so awful.  Early in the morning Rikki-tikki came to early breakfast in th…”
- `jungle-book/en/c09#010` “But Nag and Nagaina had disappeared into the grass. When a snake misses its stroke, it never says anything or gives any sign of what it means to do next. Rikki-…”
- `jungle-book/en/c09#029` “Nagaina is dead! Ding-dong-tock!” That set all the birds in the garden singing, and the frogs croaking, for Nag and Nagaina used to eat frogs as well as little …”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 11, sv 7  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#017` “Bagheera, who had eyes and ears everywhere, knew something of this, and once or twice he told Mowgli in so many words that Shere Khan would kill him some day. M…”
- `jungle-book/en/c01#022` “It is in my heart that when Akela misses his next kill--and at each hunt it costs him more to pin the buck--the Pack will turn against him and against thee. The…”
- `jungle-book/en/c01#016` “He would go down the hillside into the cultivated lands by night, and look very curiously at the villagers in their huts, but he had a mistrust of men because B…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 11, sv 8  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#026` “No, we will not hurt the village, for Messua was kind to me.”  When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, …”
- `jungle-book/en/c01#031` “But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the rest, Akela goes free to live as …”
- `jungle-book/en/c05#019` “Akela and Gray Brother ran to and fro nipping the buffaloes’ legs, and though the herd wheeled once to charge up the ravine again, Mowgli managed to turn Rama, …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 10, sv 14  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `oz/en/c12#013` “The next morning the soldier with the green whiskers led the Lion to the great Throne Room and bade him enter the presence of Oz.  The Lion at once passed throu…”
- `jungle-book/en/c01#030` “He flung the fire pot on the ground, and some of the red coals lit a tuft of dried moss that flared up, as all the Council drew back in terror before the leapin…”
- `oz/en/c22#002` “Surely no wild beast could wish a pleasanter home.”  “Perhaps there are wild beasts in the forest now,” said Dorothy.  “I suppose there are,” returned the Lion,…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 13, ru 21, sv 42  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#007` “Mowgli had been trying to make himself heard by pulling at Bagheera’s shoulder fur and kicking hard. When the two listened to him he was shouting at the top of …”
- `jungle-book/en/c03#008` ““I have taught thee all the Law of the Jungle for all the peoples of the jungle--except the Monkey-Folk who live in the trees. They have no law. They are outcas…”
- `jungle-book/en/c03#026` “Then all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been tr…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 24, ru 15, sv 41  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#003` “The morning after the balloon had gone up with Oz, the four travelers met in the Throne Room and talked matters over. The Scarecrow sat in the big throne and th…”
- `oz/en/c15#003` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c20#002` “The next morning Dorothy kissed the pretty green girl good-bye, and they all shook hands with the soldier with the green whiskers, who had walked with them as f…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.08, baseline 0.25 (−0.17); first hit: en 13, ru 2, sv 12  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c23#005` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` “Dorothy was ready to cry with disappointment. “I have wasted the charm of the Golden Cap to no purpose,” she said, “for the Winged Monkeys cannot help me.”  “It…”
- `oz/en/c11#002` “How strange it all is! But, comrades, what shall we do now?”  “We must journey on until we find the road of yellow brick again,” said Dorothy, “and then we can …”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 2, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#008` “It was high time to go, for the pool was getting quite crowded with the birds and animals that had fallen into it: there were a Duck and a Dodo, a Lory and an E…”
- `alice/en/c02#005` “(Alice had been to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathi…”
- `alice/en/c02#002` “Oh dear, what nonsense I’m talking!”  Just then her head struck against the roof of the hall: in fact she was now more than nine feet high, and she at once took…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 495 | 495 | 0 | 0 | local | 0.0 s |
| `fixed-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 784 | 206 | 19 | 0 | local | 13.5 s |
| `sentence-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 848 | 191 | 21 | 0 | local | 14.1 s |
| `sentence-pack-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 514 | 194 | 10 | 0 | local | 7.4 s |
| `paragraph-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 917 | 262 | 21 | 0 | local | 11.4 s |
| `paragraph-pack-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 532 | 241 | 10 | 0 | local | 6.2 s |
| `paragraph-64-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,568 | 294 | 40 | 0 | local | 19.8 s |
| `sentence-window-1` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 6,828 | 2,432 | 138 | 0 | local | 64.6 s |
| `sentence-window-2` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 6,828 | 6,828 | 0 | 0 | local | 0.0 s |
| `parent-child-128-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,692 | 454 | 39 | 0 | local | 19.1 s |
| `parent-child-128-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,605 | 955 | 21 | 0 | local | 10.2 s |
| `semantic-p95` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 7,269 | 6,874 | 13 | 0 | local | 7.2 s |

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

<details><summary><code>sentence-pack-256</code></summary>

```json
{
  "name": "sentence-pack-256",
  "description": "Whole sentences packed up to 256 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "sentence-pack",
      "maxTokens": 256,
      "overlapSentences": 0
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

<details><summary><code>sentence-pack-512</code></summary>

```json
{
  "name": "sentence-pack-512",
  "description": "Whole sentences packed up to 512 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "sentence-pack",
      "maxTokens": 512,
      "overlapSentences": 0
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

<details><summary><code>paragraph-pack-256</code></summary>

```json
{
  "name": "paragraph-pack-256",
  "description": "Whole paragraphs packed up to 256 tokens; long paragraphs split by sentences.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 0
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

<details><summary><code>paragraph-pack-512</code></summary>

```json
{
  "name": "paragraph-pack-512",
  "description": "Whole paragraphs packed up to 512 tokens; long paragraphs split by sentences.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 512,
      "overlapParagraphs": 0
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

<details><summary><code>paragraph-64-512</code></summary>

```json
{
  "name": "paragraph-64-512",
  "description": "One paragraph per chunk; paragraphs under 64 tokens merged with the next, over 512 split by sentences.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph",
      "maxTokens": 512,
      "minTokens": 64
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

<details><summary><code>sentence-window-1</code></summary>

```json
{
  "name": "sentence-window-1",
  "description": "One sentence indexed; a hit returns it with one sentence on each side.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "sentence-window",
      "window": 1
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

<details><summary><code>sentence-window-2</code></summary>

```json
{
  "name": "sentence-window-2",
  "description": "One sentence indexed; a hit returns it with two sentences on each side.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "sentence-window",
      "window": 2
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

<details><summary><code>semantic-p95</code></summary>

```json
{
  "name": "semantic-p95",
  "description": "Split where neighboring sentences differ most (95th percentile of the chapter), fitted to 64..512 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "semantic",
      "maxTokens": 512,
      "minTokens": 64,
      "breakpointPercentile": 95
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

Tuning run (dev, 55 answerable questions × en/ru/sv). Main metrics: recall@B1000 and recall@B2000.

- **Small, structure-aware chunks win at a fixed budget.** Against `fixed-512`, recall@B2000 is higher for
  `paragraph-pack-256` (+0.10 [+0.02, +0.18]), `parent-child-128-512` (+0.10 [+0.01, +0.19]) and `sentence-pack-256`
  (+0.07); at B1000 almost every strategy with chunks ≤ 256 tokens is better by 0.12–0.21. At recall@k, which favors
  big chunks, `parent-child-128-1024` is best (recall@10 0.88) but sends 8.8k tokens.
- **`sentence-window` fails**: a single sentence is a poor embedding unit (recall@10 0.51 / 0.63, MRR −0.23 / −0.14
  against the baseline). The evidence sentence often lacks the names the question uses ("I will add one bull" for
  "What price did Bagheera pay…"). An enrichment question for I09.
- **`semantic`** is no better than `fixed-512` at B2000 (+0.01) and costs one embedding per sentence.
- **`paragraph`** (64–512) is strong at small budgets (B1000 0.63, the best) and weak at recall@k (its chunks are
  small); Alice is not its worst book (hypothesis refuted).
- Chosen for EXP-03: `paragraph-pack` and `parent-child` (sizes and overlap), with a `fixed` sweep for the overlap
  hypothesis.
