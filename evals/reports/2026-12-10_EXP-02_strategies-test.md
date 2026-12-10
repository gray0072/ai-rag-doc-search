# EXP-02 — strategies-test

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `35f7a14+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `fixed-512` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.5 s | embed 0.10 / 0.30 ms, search 0.39 / 0.49 ms |
| `fixed-256` | dense | fixed-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 601 | 8 / 246 / 258 | 601 / 147,909 | 0.2 s | embed 0.18 / 0.28 ms, search 0.70 / 0.90 ms |
| `sentence-pack-256` | dense | sentence-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 665 | 13 / 222 / 253 | 665 / 147,809 | 0.3 s | embed 0.20 / 0.37 ms, search 0.93 / 1.42 ms |
| `sentence-pack-512` | dense | sentence-pack-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 331 | 16 / 447 / 502 | 331 / 147,822 | 0.5 s | embed 0.20 / 0.34 ms, search 0.76 / 0.96 ms |
| `paragraph-pack-256` | dense | paragraph-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 734 / 147,840 | 0.3 s | embed 0.22 / 0.39 ms, search 1.17 / 1.54 ms |
| `paragraph-pack-512` | dense | paragraph-pack-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 349 / 147,840 | 0.2 s | embed 0.16 / 0.23 ms, search 0.09 / 0.10 ms |
| `paragraph-64-512` | dense | paragraph-64-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,385 | 2 / 107 / 499 | 1,385 / 147,837 | 0.3 s | embed 0.21 / 0.35 ms, search 0.33 / 0.41 ms |
| `sentence-window-1` | dense | sentence-window-1 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 6,645 | 6 / 66 / 402 | 6,645 / 147,423 | 0.9 s | embed 0.33 / 0.49 ms, search 3.22 / 4.08 ms |
| `sentence-window-2` | dense | sentence-window-2 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 6,645 | 13 / 110 / 546 | 6,645 / 147,423 | 1.0 s | embed 0.32 / 0.50 ms, search 3.15 / 3.97 ms |
| `parent-child-128-512` | dense | parent-child-128-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 1,509 / 147,797 | 0.5 s | embed 0.23 / 0.40 ms, search 1.01 / 1.42 ms |
| `parent-child-128-1024` | dense | parent-child-128-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 180 | 86 / 821 / 1017 | 1,422 / 147,792 | 0.6 s | embed 0.22 / 0.33 ms, search 1.10 / 1.62 ms |
| `semantic-p95` | dense | semantic-p95-64-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 511 | 2 / 289 / 511 | 511 / 147,817 | 1.1 s | embed 0.17 / 0.25 ms, search 0.12 / 0.14 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | 0.67 [0.59, 0.75] | 0.76 [0.68, 0.83] | 0.71 [0.62, 0.79] | 0.41 [0.33, 0.51] | 0.59 [0.50, 0.67] | 0.53 [0.46, 0.61] | 4,757 |
| `fixed-256` | 0.58 [0.50, 0.67] | 0.70 [0.61, 0.77] | 0.64 [0.55, 0.73] | 0.53 [0.45, 0.61] | 0.64 [0.55, 0.72] | 0.48 [0.42, 0.56] | 2,479 |
| `sentence-pack-256` | 0.61 [0.52, 0.69] | 0.71 [0.63, 0.77] | 0.65 [0.55, 0.73] | 0.57 [0.47, 0.65] | 0.68 [0.60, 0.75] | 0.50 [0.43, 0.58] | 2,247 |
| `sentence-pack-512` | 0.70 [0.61, 0.78] | 0.79 [0.71, 0.87] | 0.75 [0.65, 0.83] | 0.55 [0.46, 0.64] | 0.67 [0.58, 0.76] | 0.55 [0.48, 0.63] | 4,506 |
| `paragraph-pack-256` | 0.62 [0.53, 0.70] | 0.70 [0.61, 0.78] | 0.65 [0.55, 0.74] | 0.61 [0.52, 0.69] | 0.68 [0.60, 0.76] | 0.50 [0.42, 0.58] | 2,060 |
| `paragraph-pack-512` | 0.68 [0.60, 0.76] | 0.77 [0.70, 0.85] | 0.73 [0.64, 0.82] | 0.53 [0.44, 0.63] | 0.66 [0.57, 0.74] | 0.57 [0.50, 0.64] | 4,294 |
| `paragraph-64-512` | 0.58 [0.49, 0.66] | 0.66 [0.58, 0.74] | 0.60 [0.50, 0.69] | **0.63 [0.55, 0.71]** | **0.73 [0.65, 0.80]** | 0.49 [0.42, 0.56] | 1,181 |
| `sentence-window-1` | 0.42 [0.34, 0.51] | 0.50 [0.41, 0.59] | 0.44 [0.35, 0.53] | 0.52 [0.43, 0.61] | 0.59 [0.51, 0.68] | 0.35 [0.28, 0.43] | 869 |
| `sentence-window-2` | 0.46 [0.37, 0.54] | 0.52 [0.43, 0.61] | 0.45 [0.35, 0.55] | 0.48 [0.40, 0.57] | 0.57 [0.48, 0.66] | 0.39 [0.31, 0.46] | 1,355 |
| `parent-child-128-512` | 0.69 [0.61, 0.77] | 0.80 [0.73, 0.87] | 0.75 [0.67, 0.84] | 0.62 [0.54, 0.70] | 0.68 [0.60, 0.76] | 0.64 [0.57, 0.71] | 4,448 |
| `parent-child-128-1024` | **0.76 [0.69, 0.83]** | **0.88 [0.83, 0.93]** | **0.86 [0.80, 0.93]** | 0.48 [0.40, 0.57] | 0.66 [0.58, 0.73] | **0.70 [0.63, 0.76]** | 8,855 |
| `semantic-p95` | 0.64 [0.55, 0.72] | 0.75 [0.68, 0.83] | 0.71 [0.62, 0.79] | 0.50 [0.42, 0.60] | 0.66 [0.58, 0.74] | 0.51 [0.44, 0.59] | 3,277 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.38 | 0.56 | 0.67 | 0.76 | 0.84 | 0.36 | 0.54 | 0.63 | 0.71 | 0.81 | 0.05 | 0.41 | 0.52 | 0.59 | 0.69 | 0.74 | 0.53 | 468 | 1,419 | 2,375 | 4,757 | 9,525 | 0.006 |
| `fixed-256` | 0.31 | 0.51 | 0.58 | 0.70 | 0.78 | 0.28 | 0.48 | 0.54 | 0.64 | 0.73 | 0.32 | 0.53 | 0.60 | 0.64 | 0.72 | 0.76 | 0.48 | 247 | 738 | 1,237 | 2,479 | 4,972 | 0.006 |
| `sentence-pack-256` | 0.33 | 0.51 | 0.61 | 0.71 | 0.80 | 0.30 | 0.47 | 0.56 | 0.65 | 0.74 | 0.45 | 0.57 | 0.63 | 0.68 | 0.72 | 0.77 | 0.50 | 230 | 675 | 1,119 | 2,247 | 4,493 | 0.006 |
| `sentence-pack-512` | 0.38 | 0.63 | 0.70 | 0.79 | 0.86 | 0.36 | 0.60 | 0.65 | 0.75 | 0.83 | 0.38 | 0.55 | 0.64 | 0.67 | 0.71 | 0.77 | 0.55 | 431 | 1,325 | 2,225 | 4,506 | 9,021 | 0.007 |
| `paragraph-pack-256` | 0.33 | 0.51 | 0.62 | 0.70 | 0.76 | 0.29 | 0.46 | 0.57 | 0.65 | 0.70 | 0.46 | 0.61 | 0.65 | 0.68 | 0.72 | 0.76 | 0.50 | 211 | 618 | 1,028 | 2,060 | 4,110 | 0.006 |
| `paragraph-pack-512` | 0.40 | 0.59 | 0.68 | 0.77 | 0.83 | 0.37 | 0.55 | 0.62 | 0.73 | 0.80 | 0.38 | 0.53 | 0.60 | 0.66 | 0.73 | 0.75 | 0.57 | 416 | 1,260 | 2,133 | 4,294 | 8,556 | 0.006 |
| `paragraph-64-512` | 0.32 | 0.50 | 0.58 | 0.66 | 0.75 | 0.29 | 0.45 | 0.52 | 0.60 | 0.70 | 0.53 | 0.63 | 0.70 | 0.73 | 0.77 | 0.80 | 0.49 | 116 | 361 | 596 | 1,181 | 2,339 | 0.007 |
| `sentence-window-1` | 0.22 | 0.36 | 0.42 | 0.50 | 0.59 | 0.21 | 0.33 | 0.38 | 0.44 | 0.53 | 0.44 | 0.52 | 0.56 | 0.59 | 0.64 | 0.69 | 0.35 | 89 | 264 | 440 | 869 | 1,720 | 0.005 |
| `sentence-window-2` | 0.24 | 0.38 | 0.46 | 0.52 | 0.60 | 0.22 | 0.34 | 0.40 | 0.45 | 0.53 | 0.41 | 0.48 | 0.54 | 0.57 | 0.61 | 0.65 | 0.39 | 144 | 419 | 687 | 1,355 | 2,692 | 0.005 |
| `parent-child-128-512` | 0.50 | 0.66 | 0.69 | 0.80 | 0.88 | 0.46 | 0.61 | 0.64 | 0.75 | 0.83 | 0.46 | 0.62 | 0.66 | 0.68 | 0.75 | 0.77 | 0.64 | 448 | 1,337 | 2,219 | 4,448 | 8,848 | 0.006 |
| `parent-child-128-1024` | 0.56 | 0.72 | 0.76 | 0.88 | 0.93 | 0.53 | 0.68 | 0.72 | 0.86 | 0.90 | 0.08 | 0.48 | 0.58 | 0.66 | 0.72 | 0.74 | 0.70 | 875 | 2,648 | 4,448 | 8,855 | 17,567 | 0.007 |
| `semantic-p95` | 0.35 | 0.52 | 0.64 | 0.75 | 0.83 | 0.33 | 0.48 | 0.59 | 0.71 | 0.79 | 0.37 | 0.50 | 0.61 | 0.66 | 0.73 | 0.77 | 0.51 | 298 | 972 | 1,627 | 3,277 | 6,486 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.05 | 0.41 | 0.52 | 0.59 | 0.69 | 0.74 | ≈ 4 |
| `fixed-256` | 0.32 | 0.53 | 0.60 | 0.64 | 0.72 | 0.76 | ≈ 8 |
| `sentence-pack-256` | 0.45 | 0.57 | 0.63 | 0.68 | 0.72 | 0.77 | ≈ 9 |
| `sentence-pack-512` | 0.38 | 0.55 | 0.64 | 0.67 | 0.71 | 0.77 | ≈ 4 |
| `paragraph-pack-256` | 0.46 | 0.61 | 0.65 | 0.68 | 0.72 | 0.76 | ≈ 10 |
| `paragraph-pack-512` | 0.38 | 0.53 | 0.60 | 0.66 | 0.73 | 0.75 | ≈ 5 |
| `paragraph-64-512` | **0.53** | **0.63** | **0.70** | **0.73** | **0.77** | **0.80** | ≈ 19 |
| `sentence-window-1` | 0.44 | 0.52 | 0.56 | 0.59 | 0.64 | 0.69 | ≈ 30 |
| `sentence-window-2` | 0.41 | 0.48 | 0.54 | 0.57 | 0.61 | 0.65 | ≈ 18 |
| `parent-child-128-512` | 0.46 | 0.62 | 0.66 | 0.68 | 0.75 | 0.77 | ≈ 5 |
| `parent-child-128-1024` | 0.08 | 0.48 | 0.58 | 0.66 | 0.72 | 0.74 | ≈ 2 |
| `semantic-p95` | 0.37 | 0.50 | 0.61 | 0.66 | 0.73 | 0.77 | ≈ 7 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `fixed-256` | -0.09 [-0.16, -0.03] worse | -0.06 [-0.12, -0.01] worse | -0.07 [-0.13, -0.02] worse | +0.11 [+0.04, +0.20] better | +0.05 [-0.01, +0.11] no difference | -0.05 [-0.10, +0.01] no difference |
| `sentence-pack-256` | -0.06 [-0.12, 0.00] worse | -0.05 [-0.12, 0.00] no difference | -0.06 [-0.13, 0.00] no difference | +0.15 [+0.07, +0.24] better | +0.09 [+0.03, +0.15] better | -0.03 [-0.09, +0.03] no difference |
| `sentence-pack-512` | +0.03 [-0.03, +0.08] no difference | +0.03 [-0.01, +0.08] no difference | +0.04 [-0.01, +0.10] no difference | +0.14 [+0.06, +0.22] better | +0.08 [+0.03, +0.14] better | +0.02 [-0.04, +0.08] no difference |
| `paragraph-pack-256` | -0.05 [-0.13, +0.02] no difference | -0.06 [-0.13, 0.00] no difference | -0.06 [-0.14, +0.01] no difference | +0.19 [+0.11, +0.27] better | +0.10 [+0.04, +0.16] better | -0.03 [-0.10, +0.04] no difference |
| `paragraph-pack-512` | +0.01 [-0.04, +0.07] no difference | +0.02 [-0.03, +0.07] no difference | +0.03 [-0.04, +0.09] no difference | +0.12 [+0.04, +0.20] better | +0.07 [+0.01, +0.13] better | +0.04 [-0.02, +0.09] no difference |
| `paragraph-64-512` | -0.09 [-0.18, -0.01] worse | -0.09 [-0.17, -0.02] worse | -0.11 [-0.19, -0.02] worse | +0.22 [+0.13, +0.31] better | +0.14 [+0.06, +0.22] better | -0.04 [-0.12, +0.03] no difference |
| `sentence-window-1` | -0.25 [-0.34, -0.15] worse | -0.26 [-0.36, -0.17] worse | -0.27 [-0.38, -0.16] worse | +0.11 [+0.01, +0.21] better | 0.00 [-0.09, +0.09] no difference | -0.18 [-0.27, -0.10] worse |
| `sentence-window-2` | -0.21 [-0.30, -0.12] worse | -0.24 [-0.33, -0.15] worse | -0.25 [-0.36, -0.16] worse | +0.07 [-0.03, +0.16] no difference | -0.02 [-0.10, +0.07] no difference | -0.15 [-0.23, -0.07] worse |
| `parent-child-128-512` | +0.02 [-0.05, +0.08] no difference | +0.04 [-0.02, +0.12] no difference | +0.05 [-0.03, +0.12] no difference | +0.21 [+0.13, +0.30] better | +0.09 [+0.03, +0.17] better | +0.11 [+0.04, +0.18] better |
| `parent-child-128-1024` | +0.09 [+0.04, +0.15] better | +0.12 [+0.06, +0.19] better | +0.15 [+0.08, +0.23] better | +0.07 [-0.02, +0.16] no difference | +0.07 [0.00, +0.14] no difference | +0.16 [+0.10, +0.23] better |
| `semantic-p95` | -0.04 [-0.11, +0.04] no difference | 0.00 [-0.07, +0.06] no difference | 0.00 [-0.08, +0.08] no difference | +0.09 [+0.01, +0.18] better | +0.07 [0.00, +0.14] better | -0.02 [-0.09, +0.06] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.73 [0.64, 0.82] | 0.82 [0.74, 0.89] | 0.76 [0.66, 0.85] | 0.48 [0.37, 0.58] | 0.71 [0.61, 0.81] | 0.60 [0.52, 0.68] |
| `fixed-512` | ru | 0.76 [0.66, 0.84] | 0.79 [0.70, 0.87] | 0.75 [0.65, 0.84] | 0.47 [0.36, 0.58] | 0.64 [0.53, 0.74] | 0.58 [0.49, 0.68] |
| `fixed-512` | sv | 0.52 [0.41, 0.63] | 0.67 [0.56, 0.77] | 0.61 [0.50, 0.73] | 0.30 [0.21, 0.40] | 0.42 [0.32, 0.53] | 0.41 [0.33, 0.51] |
| `fixed-256` | en | 0.69 [0.61, 0.79] | 0.76 [0.68, 0.84] | 0.69 [0.59, 0.78] | 0.65 [0.56, 0.75] | 0.72 [0.63, 0.81] | 0.55 [0.47, 0.64] |
| `fixed-256` | ru | 0.60 [0.50, 0.70] | 0.74 [0.65, 0.83] | 0.69 [0.58, 0.79] | 0.54 [0.44, 0.64] | 0.69 [0.59, 0.77] | 0.53 [0.44, 0.62] |
| `fixed-256` | sv | 0.46 [0.36, 0.56] | 0.59 [0.48, 0.69] | 0.54 [0.43, 0.64] | 0.39 [0.29, 0.49] | 0.50 [0.40, 0.61] | 0.37 [0.29, 0.46] |
| `sentence-pack-256` | en | 0.70 [0.61, 0.79] | 0.81 [0.73, 0.88] | 0.75 [0.65, 0.84] | 0.65 [0.55, 0.75] | 0.76 [0.68, 0.85] | 0.57 [0.49, 0.65] |
| `sentence-pack-256` | ru | 0.64 [0.53, 0.73] | 0.74 [0.65, 0.83] | 0.69 [0.59, 0.79] | 0.60 [0.49, 0.70] | 0.73 [0.63, 0.82] | 0.53 [0.44, 0.62] |
| `sentence-pack-256` | sv | 0.49 [0.39, 0.59] | 0.57 [0.46, 0.66] | 0.50 [0.39, 0.60] | 0.45 [0.35, 0.55] | 0.54 [0.44, 0.64] | 0.41 [0.32, 0.50] |
| `sentence-pack-512` | en | 0.77 [0.67, 0.86] | 0.86 [0.79, 0.93] | 0.81 [0.71, 0.90] | 0.64 [0.54, 0.74] | 0.76 [0.67, 0.85] | 0.65 [0.56, 0.73] |
| `sentence-pack-512` | ru | 0.74 [0.65, 0.84] | 0.81 [0.72, 0.89] | 0.76 [0.65, 0.85] | 0.62 [0.50, 0.72] | 0.70 [0.59, 0.80] | 0.58 [0.50, 0.67] |
| `sentence-pack-512` | sv | 0.58 [0.48, 0.69] | 0.70 [0.59, 0.80] | 0.66 [0.55, 0.76] | 0.41 [0.30, 0.52] | 0.54 [0.43, 0.65] | 0.43 [0.35, 0.53] |
| `paragraph-pack-256` | en | 0.71 [0.61, 0.80] | 0.79 [0.71, 0.88] | 0.75 [0.65, 0.84] | 0.69 [0.59, 0.78] | 0.77 [0.68, 0.85] | 0.59 [0.50, 0.68] |
| `paragraph-pack-256` | ru | 0.68 [0.58, 0.78] | 0.75 [0.66, 0.84] | 0.70 [0.60, 0.80] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.52 [0.44, 0.62] |
| `paragraph-pack-256` | sv | 0.48 [0.38, 0.58] | 0.55 [0.44, 0.65] | 0.49 [0.38, 0.60] | 0.48 [0.37, 0.58] | 0.55 [0.44, 0.65] | 0.39 [0.30, 0.48] |
| `paragraph-pack-512` | en | 0.78 [0.68, 0.87] | 0.84 [0.76, 0.91] | 0.80 [0.70, 0.89] | 0.62 [0.52, 0.73] | 0.76 [0.66, 0.85] | 0.66 [0.58, 0.75] |
| `paragraph-pack-512` | ru | 0.74 [0.64, 0.83] | 0.83 [0.74, 0.90] | 0.79 [0.69, 0.88] | 0.57 [0.46, 0.68] | 0.70 [0.60, 0.79] | 0.60 [0.51, 0.68] |
| `paragraph-pack-512` | sv | 0.53 [0.42, 0.64] | 0.65 [0.55, 0.75] | 0.61 [0.50, 0.73] | 0.40 [0.30, 0.51] | 0.50 [0.40, 0.61] | 0.45 [0.36, 0.54] |
| `paragraph-64-512` | en | 0.66 [0.56, 0.75] | 0.72 [0.62, 0.81] | 0.65 [0.54, 0.75] | 0.70 [0.61, 0.79] | 0.82 [0.74, 0.89] | 0.58 [0.49, 0.67] |
| `paragraph-64-512` | ru | 0.60 [0.49, 0.69] | 0.72 [0.62, 0.80] | 0.66 [0.56, 0.76] | 0.68 [0.58, 0.77] | 0.76 [0.66, 0.85] | 0.52 [0.42, 0.61] |
| `paragraph-64-512` | sv | 0.48 [0.38, 0.58] | 0.56 [0.46, 0.66] | 0.49 [0.38, 0.59] | 0.53 [0.43, 0.63] | 0.61 [0.51, 0.70] | 0.37 [0.29, 0.46] |
| `sentence-window-1` | en | 0.46 [0.36, 0.57] | 0.57 [0.47, 0.67] | 0.51 [0.41, 0.63] | 0.61 [0.51, 0.71] | 0.66 [0.57, 0.75] | 0.40 [0.31, 0.49] |
| `sentence-window-1` | ru | 0.46 [0.36, 0.56] | 0.52 [0.43, 0.62] | 0.45 [0.34, 0.56] | 0.54 [0.44, 0.64] | 0.64 [0.54, 0.74] | 0.39 [0.31, 0.48] |
| `sentence-window-1` | sv | 0.34 [0.25, 0.44] | 0.40 [0.31, 0.50] | 0.36 [0.26, 0.46] | 0.42 [0.32, 0.51] | 0.48 [0.38, 0.57] | 0.26 [0.19, 0.35] |
| `sentence-window-2` | en | 0.52 [0.42, 0.61] | 0.59 [0.49, 0.69] | 0.51 [0.40, 0.61] | 0.55 [0.45, 0.65] | 0.66 [0.56, 0.75] | 0.44 [0.35, 0.53] |
| `sentence-window-2` | ru | 0.51 [0.41, 0.60] | 0.57 [0.47, 0.66] | 0.49 [0.38, 0.60] | 0.55 [0.45, 0.64] | 0.61 [0.50, 0.70] | 0.43 [0.35, 0.52] |
| `sentence-window-2` | sv | 0.36 [0.26, 0.45] | 0.41 [0.31, 0.50] | 0.36 [0.26, 0.46] | 0.36 [0.26, 0.45] | 0.45 [0.36, 0.55] | 0.28 [0.21, 0.37] |
| `parent-child-128-512` | en | 0.78 [0.69, 0.86] | 0.86 [0.78, 0.93] | 0.81 [0.73, 0.90] | 0.74 [0.65, 0.83] | 0.77 [0.69, 0.85] | 0.75 [0.67, 0.83] |
| `parent-child-128-512` | ru | 0.72 [0.63, 0.81] | 0.84 [0.76, 0.91] | 0.79 [0.69, 0.88] | 0.66 [0.56, 0.75] | 0.71 [0.62, 0.81] | 0.66 [0.58, 0.75] |
| `parent-child-128-512` | sv | 0.57 [0.47, 0.68] | 0.71 [0.61, 0.81] | 0.66 [0.55, 0.76] | 0.46 [0.36, 0.57] | 0.55 [0.45, 0.66] | 0.51 [0.42, 0.60] |
| `parent-child-128-1024` | en | 0.86 [0.77, 0.93] | 0.93 [0.88, 0.98] | 0.91 [0.85, 0.98] | 0.55 [0.45, 0.66] | 0.74 [0.66, 0.83] | 0.78 [0.70, 0.85] |
| `parent-child-128-1024` | ru | 0.82 [0.74, 0.90] | 0.92 [0.86, 0.98] | 0.90 [0.83, 0.96] | 0.54 [0.43, 0.64] | 0.70 [0.60, 0.79] | 0.76 [0.67, 0.83] |
| `parent-child-128-1024` | sv | 0.61 [0.51, 0.72] | 0.79 [0.70, 0.88] | 0.78 [0.69, 0.86] | 0.35 [0.26, 0.45] | 0.53 [0.43, 0.64] | 0.56 [0.47, 0.65] |
| `semantic-p95` | en | 0.77 [0.68, 0.85] | 0.85 [0.77, 0.91] | 0.80 [0.71, 0.89] | 0.63 [0.54, 0.74] | 0.77 [0.68, 0.85] | 0.59 [0.50, 0.67] |
| `semantic-p95` | ru | 0.64 [0.53, 0.74] | 0.78 [0.69, 0.87] | 0.74 [0.64, 0.84] | 0.49 [0.38, 0.60] | 0.67 [0.57, 0.76] | 0.53 [0.44, 0.63] |
| `semantic-p95` | sv | 0.50 [0.41, 0.61] | 0.64 [0.54, 0.74] | 0.59 [0.48, 0.70] | 0.39 [0.29, 0.50] | 0.54 [0.44, 0.64] | 0.42 [0.33, 0.51] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.61, 0.88] | 0.77 [0.62, 0.90] | 0.65 [0.46, 0.83] | 0.83 [0.67, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `fixed-256` | 0.70 [0.56, 0.82] | 0.67 [0.49, 0.85] | 0.52 [0.34, 0.71] | 0.76 [0.63, 0.91] | 0.78 [0.52, 0.96] | 1.00 [1.00, 1.00] |
| `sentence-pack-256` | 0.75 [0.63, 0.85] | 0.72 [0.51, 0.90] | 0.55 [0.38, 0.71] | 0.63 [0.39, 0.85] | 0.81 [0.59, 0.96] | 0.75 [0.50, 1.00] |
| `sentence-pack-512` | 0.84 [0.72, 0.93] | 0.74 [0.54, 0.92] | 0.69 [0.52, 0.85] | 0.78 [0.59, 0.94] | 0.85 [0.63, 1.00] | 0.75 [0.50, 1.00] |
| `paragraph-pack-256` | 0.72 [0.59, 0.85] | 0.64 [0.46, 0.82] | 0.56 [0.37, 0.74] | 0.63 [0.39, 0.85] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.83 [0.72, 0.92] | 0.72 [0.51, 0.90] | 0.68 [0.48, 0.87] | 0.70 [0.52, 0.89] | 0.85 [0.63, 1.00] | 0.75 [0.50, 1.00] |
| `paragraph-64-512` | 0.66 [0.52, 0.79] | 0.74 [0.56, 0.90] | 0.56 [0.37, 0.74] | 0.57 [0.35, 0.78] | 0.74 [0.44, 0.96] | 0.83 [0.67, 1.00] |
| `sentence-window-1` | 0.45 [0.33, 0.59] | 0.59 [0.36, 0.79] | 0.29 [0.12, 0.49] | 0.46 [0.22, 0.70] | 0.74 [0.48, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.45 [0.32, 0.58] | 0.64 [0.41, 0.82] | 0.37 [0.19, 0.56] | 0.44 [0.22, 0.69] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.85 [0.74, 0.93] | 0.79 [0.62, 0.92] | 0.73 [0.52, 0.90] | 0.61 [0.37, 0.83] | 0.85 [0.63, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 0.93 [0.86, 0.99] | 0.85 [0.72, 0.95] | 0.84 [0.68, 0.97] | 0.83 [0.65, 0.96] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.76 [0.64, 0.88] | 0.74 [0.62, 0.87] | 0.66 [0.49, 0.81] | 0.80 [0.59, 1.00] | 0.78 [0.52, 0.96] | 0.92 [0.75, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.73 [0.59, 0.86] | 0.77 [0.62, 0.90] | 0.46 [0.21, 0.72] | 0.74 [0.48, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `fixed-256` | 0.68 [0.53, 0.80] | 0.67 [0.49, 0.85] | 0.33 [0.13, 0.56] | 0.59 [0.30, 0.85] | 0.78 [0.52, 0.96] | 1.00 [1.00, 1.00] |
| `sentence-pack-256` | 0.74 [0.61, 0.85] | 0.72 [0.51, 0.90] | 0.31 [0.10, 0.54] | 0.48 [0.22, 0.78] | 0.81 [0.59, 0.96] | 0.75 [0.50, 1.00] |
| `sentence-pack-512` | 0.83 [0.71, 0.93] | 0.74 [0.54, 0.92] | 0.51 [0.26, 0.77] | 0.67 [0.41, 0.89] | 0.85 [0.63, 1.00] | 0.75 [0.50, 1.00] |
| `paragraph-pack-256` | 0.72 [0.58, 0.84] | 0.64 [0.46, 0.82] | 0.36 [0.15, 0.59] | 0.48 [0.19, 0.78] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.83 [0.72, 0.92] | 0.72 [0.51, 0.90] | 0.56 [0.33, 0.79] | 0.52 [0.22, 0.85] | 0.85 [0.63, 1.00] | 0.75 [0.50, 1.00] |
| `paragraph-64-512` | 0.64 [0.49, 0.77] | 0.74 [0.56, 0.90] | 0.33 [0.13, 0.56] | 0.41 [0.15, 0.63] | 0.74 [0.44, 0.96] | 0.83 [0.67, 1.00] |
| `sentence-window-1` | 0.41 [0.27, 0.54] | 0.59 [0.36, 0.79] | 0.15 [0.00, 0.38] | 0.33 [0.07, 0.59] | 0.74 [0.48, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.41 [0.27, 0.54] | 0.64 [0.41, 0.82] | 0.21 [0.00, 0.44] | 0.26 [0.04, 0.56] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.84 [0.74, 0.93] | 0.79 [0.62, 0.92] | 0.56 [0.31, 0.79] | 0.44 [0.19, 0.74] | 0.85 [0.63, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 0.93 [0.85, 0.98] | 0.85 [0.72, 0.95] | 0.74 [0.51, 0.95] | 0.81 [0.63, 0.96] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.76 [0.64, 0.88] | 0.74 [0.62, 0.87] | 0.44 [0.21, 0.67] | 0.70 [0.41, 1.00] | 0.78 [0.52, 0.96] | 0.92 [0.75, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.78 [0.64, 0.92] | 0.92 [0.77, 1.00] | 0.74 [0.56, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `fixed-256` | 0.75 [0.61, 0.88] | 0.77 [0.54, 1.00] | 0.63 [0.44, 0.82] | 0.72 [0.50, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `sentence-pack-256` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.66 [0.46, 0.84] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-pack-512` | 0.91 [0.78, 1.00] | 0.85 [0.62, 1.00] | 0.77 [0.59, 0.92] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-pack-256` | 0.81 [0.69, 0.94] | 0.85 [0.62, 1.00] | 0.65 [0.44, 0.85] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.91 [0.78, 1.00] | 0.85 [0.62, 1.00] | 0.72 [0.51, 0.92] | 0.78 [0.61, 0.94] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-64-512` | 0.67 [0.52, 0.83] | 0.92 [0.77, 1.00] | 0.61 [0.41, 0.81] | 0.56 [0.33, 0.78] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `sentence-window-1` | 0.59 [0.44, 0.75] | 0.62 [0.31, 0.85] | 0.31 [0.13, 0.51] | 0.50 [0.28, 0.78] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.58 [0.42, 0.73] | 0.69 [0.46, 0.92] | 0.44 [0.23, 0.65] | 0.44 [0.22, 0.67] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.91 [0.81, 1.00] | 0.92 [0.77, 1.00] | 0.77 [0.59, 0.92] | 0.61 [0.33, 0.83] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 0.97 [0.91, 1.00] | 1.00 [1.00, 1.00] | 0.87 [0.72, 1.00] | 0.78 [0.44, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.74 [0.56, 0.90] | 0.78 [0.56, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.80 [0.66, 0.94] | 0.85 [0.62, 1.00] | 0.62 [0.40, 0.85] | 0.83 [0.61, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `fixed-256` | 0.77 [0.61, 0.91] | 0.69 [0.46, 0.92] | 0.55 [0.34, 0.77] | 0.83 [0.67, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `sentence-pack-256` | 0.80 [0.66, 0.94] | 0.77 [0.54, 1.00] | 0.57 [0.35, 0.78] | 0.61 [0.33, 0.83] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-pack-512` | 0.86 [0.73, 0.95] | 0.77 [0.54, 1.00] | 0.72 [0.51, 0.90] | 0.78 [0.56, 0.94] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-pack-256` | 0.78 [0.63, 0.91] | 0.69 [0.46, 0.92] | 0.62 [0.41, 0.81] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.91 [0.78, 1.00] | 0.77 [0.54, 1.00] | 0.74 [0.54, 0.92] | 0.72 [0.50, 0.94] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-64-512` | 0.77 [0.61, 0.91] | 0.77 [0.54, 1.00] | 0.60 [0.40, 0.79] | 0.67 [0.39, 0.89] | 0.78 [0.44, 1.00] | 0.50 [0.00, 1.00] |
| `sentence-window-1` | 0.52 [0.36, 0.67] | 0.62 [0.38, 0.85] | 0.28 [0.10, 0.48] | 0.50 [0.28, 0.78] | 0.67 [0.33, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.53 [0.38, 0.69] | 0.69 [0.46, 0.92] | 0.41 [0.21, 0.61] | 0.44 [0.22, 0.67] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.89 [0.77, 0.98] | 0.85 [0.62, 1.00] | 0.72 [0.51, 0.90] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 0.97 [0.91, 1.00] | 0.85 [0.62, 1.00] | 0.87 [0.72, 1.00] | 0.94 [0.83, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.78 [0.63, 0.91] | 0.77 [0.54, 1.00] | 0.70 [0.52, 0.87] | 0.83 [0.61, 1.00] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.67 [0.52, 0.83] | 0.54 [0.31, 0.77] | 0.60 [0.37, 0.80] | 0.78 [0.56, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `fixed-256` | 0.58 [0.41, 0.73] | 0.54 [0.31, 0.77] | 0.38 [0.16, 0.60] | 0.72 [0.50, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `sentence-pack-256` | 0.58 [0.41, 0.75] | 0.54 [0.31, 0.77] | 0.41 [0.22, 0.61] | 0.61 [0.39, 0.89] | 0.67 [0.33, 0.89] | 0.75 [0.25, 1.00] |
| `sentence-pack-512` | 0.75 [0.59, 0.88] | 0.62 [0.38, 0.85] | 0.59 [0.36, 0.82] | 0.67 [0.39, 0.94] | 0.78 [0.44, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-pack-256` | 0.58 [0.41, 0.75] | 0.38 [0.15, 0.62] | 0.41 [0.19, 0.65] | 0.56 [0.33, 0.78] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `paragraph-pack-512` | 0.69 [0.53, 0.81] | 0.54 [0.31, 0.77] | 0.59 [0.36, 0.82] | 0.61 [0.39, 0.83] | 0.78 [0.44, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-64-512` | 0.53 [0.36, 0.69] | 0.54 [0.31, 0.77] | 0.48 [0.30, 0.67] | 0.50 [0.28, 0.78] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `sentence-window-1` | 0.25 [0.11, 0.41] | 0.54 [0.31, 0.77] | 0.29 [0.12, 0.49] | 0.39 [0.11, 0.72] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.25 [0.11, 0.41] | 0.54 [0.31, 0.77] | 0.26 [0.08, 0.47] | 0.44 [0.17, 0.72] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.75 [0.59, 0.88] | 0.62 [0.38, 0.85] | 0.69 [0.46, 0.87] | 0.56 [0.33, 0.78] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-1024` | 0.86 [0.73, 0.97] | 0.69 [0.38, 0.92] | 0.77 [0.56, 0.95] | 0.78 [0.56, 1.00] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `semantic-p95` | 0.66 [0.50, 0.81] | 0.54 [0.31, 0.77] | 0.52 [0.31, 0.74] | 0.78 [0.56, 1.00] | 0.67 [0.33, 0.89] | 0.75 [0.25, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.45 [0.29, 0.60] | 0.36 [0.15, 0.59] | 0.35 [0.14, 0.56] | 0.28 [0.06, 0.56] | 0.48 [0.22, 0.78] | 0.67 [0.25, 1.00] |
| `fixed-256` | 0.52 [0.38, 0.66] | 0.46 [0.28, 0.64] | 0.39 [0.21, 0.57] | 0.52 [0.26, 0.78] | 0.78 [0.52, 0.96] | 0.75 [0.50, 1.00] |
| `sentence-pack-256` | 0.60 [0.46, 0.74] | 0.59 [0.38, 0.79] | 0.42 [0.25, 0.61] | 0.43 [0.20, 0.67] | 0.74 [0.44, 0.96] | 0.58 [0.17, 0.92] |
| `sentence-pack-512` | 0.66 [0.52, 0.77] | 0.54 [0.33, 0.74] | 0.41 [0.22, 0.61] | 0.41 [0.15, 0.67] | 0.59 [0.33, 0.85] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256` | 0.66 [0.53, 0.80] | 0.54 [0.33, 0.74] | 0.45 [0.25, 0.64] | 0.52 [0.31, 0.72] | 0.74 [0.48, 0.93] | 0.83 [0.50, 1.00] |
| `paragraph-pack-512` | 0.58 [0.44, 0.73] | 0.56 [0.33, 0.77] | 0.40 [0.21, 0.61] | 0.37 [0.13, 0.67] | 0.63 [0.37, 0.89] | 0.58 [0.17, 1.00] |
| `paragraph-64-512` | 0.61 [0.46, 0.74] | 0.72 [0.54, 0.87] | 0.54 [0.35, 0.72] | 0.54 [0.33, 0.72] | 0.74 [0.44, 0.96] | 0.83 [0.67, 1.00] |
| `sentence-window-1` | 0.47 [0.34, 0.60] | 0.64 [0.41, 0.85] | 0.29 [0.12, 0.48] | 0.52 [0.28, 0.78] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `sentence-window-2` | 0.42 [0.28, 0.56] | 0.62 [0.38, 0.82] | 0.31 [0.15, 0.48] | 0.44 [0.22, 0.69] | 0.78 [0.56, 1.00] | 0.58 [0.25, 0.92] |
| `parent-child-128-512` | 0.68 [0.54, 0.80] | 0.64 [0.46, 0.82] | 0.45 [0.26, 0.66] | 0.46 [0.28, 0.65] | 0.74 [0.48, 0.93] | 0.75 [0.67, 0.92] |
| `parent-child-128-1024` | 0.58 [0.45, 0.72] | 0.56 [0.36, 0.77] | 0.38 [0.23, 0.56] | 0.35 [0.11, 0.65] | 0.22 [0.00, 0.48] | 0.58 [0.17, 0.92] |
| `semantic-p95` | 0.52 [0.38, 0.65] | 0.51 [0.33, 0.69] | 0.43 [0.22, 0.64] | 0.54 [0.30, 0.74] | 0.52 [0.22, 0.81] | 0.50 [0.17, 0.83] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.64 [0.49, 0.76] | 0.51 [0.33, 0.69] | 0.42 [0.21, 0.64] | 0.57 [0.33, 0.78] | 0.74 [0.48, 0.93] | 0.67 [0.25, 1.00] |
| `fixed-256` | 0.64 [0.50, 0.77] | 0.59 [0.38, 0.79] | 0.47 [0.29, 0.66] | 0.69 [0.52, 0.87] | 0.78 [0.52, 0.96] | 0.83 [0.67, 1.00] |
| `sentence-pack-256` | 0.73 [0.59, 0.84] | 0.69 [0.49, 0.87] | 0.51 [0.34, 0.70] | 0.56 [0.33, 0.78] | 0.81 [0.59, 0.96] | 0.75 [0.50, 1.00] |
| `sentence-pack-512` | 0.77 [0.64, 0.88] | 0.56 [0.33, 0.77] | 0.55 [0.35, 0.76] | 0.59 [0.39, 0.78] | 0.70 [0.41, 0.93] | 0.67 [0.25, 1.00] |
| `paragraph-pack-256` | 0.72 [0.59, 0.85] | 0.62 [0.44, 0.79] | 0.54 [0.34, 0.73] | 0.61 [0.37, 0.83] | 0.81 [0.59, 0.96] | 0.92 [0.75, 1.00] |
| `paragraph-pack-512` | 0.73 [0.61, 0.84] | 0.62 [0.41, 0.79] | 0.54 [0.36, 0.72] | 0.48 [0.28, 0.70] | 0.78 [0.56, 0.96] | 0.67 [0.25, 1.00] |
| `paragraph-64-512` | 0.74 [0.61, 0.85] | 0.77 [0.59, 0.92] | 0.59 [0.41, 0.77] | 0.61 [0.39, 0.85] | 0.81 [0.56, 1.00] | 1.00 [1.00, 1.00] |
| `sentence-window-1` | 0.57 [0.45, 0.70] | 0.64 [0.41, 0.85] | 0.38 [0.21, 0.56] | 0.57 [0.33, 0.81] | 0.81 [0.59, 1.00] | 0.83 [0.50, 1.00] |
| `sentence-window-2` | 0.53 [0.40, 0.66] | 0.69 [0.46, 0.87] | 0.40 [0.21, 0.60] | 0.50 [0.30, 0.72] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `parent-child-128-512` | 0.71 [0.57, 0.84] | 0.69 [0.51, 0.85] | 0.55 [0.35, 0.74] | 0.56 [0.33, 0.78] | 0.74 [0.48, 0.93] | 0.92 [0.75, 1.00] |
| `parent-child-128-1024` | 0.73 [0.60, 0.83] | 0.69 [0.51, 0.85] | 0.52 [0.34, 0.70] | 0.54 [0.30, 0.80] | 0.67 [0.37, 0.93] | 0.67 [0.25, 1.00] |
| `semantic-p95` | 0.70 [0.56, 0.82] | 0.62 [0.41, 0.79] | 0.54 [0.37, 0.72] | 0.61 [0.39, 0.81] | 0.70 [0.44, 0.93] | 0.83 [0.67, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.77 [0.66, 0.88] | 0.83 [0.71, 0.91] | 0.67 [0.51, 0.83] |
| `fixed-256` | 0.71 [0.58, 0.84] | 0.79 [0.67, 0.88] | 0.57 [0.42, 0.72] |
| `sentence-pack-256` | 0.69 [0.56, 0.80] | 0.82 [0.73, 0.88] | 0.62 [0.47, 0.76] |
| `sentence-pack-512` | 0.80 [0.69, 0.91] | 0.88 [0.81, 0.94] | 0.68 [0.52, 0.83] |
| `paragraph-pack-256` | 0.69 [0.55, 0.82] | 0.80 [0.69, 0.88] | 0.59 [0.45, 0.74] |
| `paragraph-pack-512` | 0.75 [0.64, 0.87] | 0.89 [0.82, 0.94] | 0.68 [0.53, 0.82] |
| `paragraph-64-512` | 0.71 [0.60, 0.82] | 0.69 [0.56, 0.81] | 0.57 [0.38, 0.73] |
| `sentence-window-1` | 0.51 [0.37, 0.65] | 0.63 [0.47, 0.77] | 0.34 [0.18, 0.53] |
| `sentence-window-2` | 0.55 [0.40, 0.68] | 0.58 [0.42, 0.73] | 0.43 [0.27, 0.60] |
| `parent-child-128-512` | 0.79 [0.67, 0.89] | 0.88 [0.81, 0.94] | 0.74 [0.57, 0.88] |
| `parent-child-128-1024` | 0.88 [0.79, 0.96] | 0.90 [0.83, 0.95] | 0.86 [0.73, 0.97] |
| `semantic-p95` | 0.80 [0.70, 0.89] | 0.82 [0.72, 0.90] | 0.63 [0.47, 0.79] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.43 [0.28, 0.59] | 0.54 [0.40, 0.67] | 0.27 [0.12, 0.42] |
| `fixed-256` | 0.53 [0.39, 0.67] | 0.72 [0.58, 0.83] | 0.33 [0.18, 0.48] |
| `sentence-pack-256` | 0.56 [0.41, 0.70] | 0.71 [0.58, 0.82] | 0.43 [0.27, 0.59] |
| `sentence-pack-512` | 0.54 [0.40, 0.69] | 0.70 [0.57, 0.81] | 0.42 [0.25, 0.60] |
| `paragraph-pack-256` | 0.62 [0.48, 0.75] | 0.72 [0.61, 0.82] | 0.47 [0.30, 0.64] |
| `paragraph-pack-512` | 0.52 [0.38, 0.66] | 0.67 [0.53, 0.81] | 0.40 [0.23, 0.58] |
| `paragraph-64-512` | 0.71 [0.59, 0.82] | 0.67 [0.53, 0.78] | 0.49 [0.32, 0.66] |
| `sentence-window-1` | 0.56 [0.42, 0.70] | 0.64 [0.48, 0.78] | 0.35 [0.18, 0.53] |
| `sentence-window-2` | 0.52 [0.38, 0.65] | 0.51 [0.36, 0.67] | 0.40 [0.25, 0.57] |
| `parent-child-128-512` | 0.62 [0.49, 0.75] | 0.72 [0.60, 0.81] | 0.52 [0.36, 0.69] |
| `parent-child-128-1024` | 0.47 [0.33, 0.62] | 0.62 [0.49, 0.74] | 0.36 [0.20, 0.52] |
| `semantic-p95` | 0.56 [0.43, 0.69] | 0.59 [0.45, 0.72] | 0.33 [0.18, 0.51] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.56 [0.43, 0.70] | 0.72 [0.60, 0.82] | 0.49 [0.33, 0.64] |
| `fixed-256` | 0.66 [0.53, 0.79] | 0.76 [0.64, 0.86] | 0.46 [0.30, 0.62] |
| `sentence-pack-256` | 0.67 [0.54, 0.79] | 0.80 [0.68, 0.88] | 0.57 [0.43, 0.72] |
| `sentence-pack-512` | 0.65 [0.51, 0.79] | 0.80 [0.68, 0.88] | 0.55 [0.39, 0.71] |
| `paragraph-pack-256` | 0.68 [0.54, 0.81] | 0.80 [0.69, 0.88] | 0.57 [0.42, 0.72] |
| `paragraph-pack-512` | 0.64 [0.51, 0.78] | 0.78 [0.67, 0.88] | 0.54 [0.40, 0.68] |
| `paragraph-64-512` | 0.74 [0.63, 0.85] | 0.79 [0.67, 0.88] | 0.64 [0.47, 0.80] |
| `sentence-window-1` | 0.58 [0.44, 0.72] | 0.69 [0.56, 0.82] | 0.51 [0.35, 0.67] |
| `sentence-window-2` | 0.59 [0.44, 0.71] | 0.59 [0.44, 0.74] | 0.53 [0.35, 0.71] |
| `parent-child-128-512` | 0.68 [0.55, 0.80] | 0.78 [0.68, 0.86] | 0.57 [0.41, 0.74] |
| `parent-child-128-1024` | 0.64 [0.51, 0.77] | 0.75 [0.67, 0.83] | 0.59 [0.41, 0.75] |
| `semantic-p95` | 0.70 [0.58, 0.82] | 0.72 [0.61, 0.82] | 0.53 [0.37, 0.69] |

## Failures

### Worst questions of `fixed-512`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-010** (fact) Where was Alice when she woke up from her dream?  
recall@10 0.00; first hit: en 55, ru 53, sv 55  
Evidence: “found herself lying on the bank, with her head in the lap of her sister”  
Top 3 (en):

- `alice/en/c12#005` “from the trees upon her face.  “Wake up, Alice dear!” said her sister; “Why, what a long sleep you’ve had!”  “Oh, I’ve had such a curious dream!” said Alice, an…”
- `alice/en/c01#003` “, you know. But do cats eat bats, I wonder?” And here Alice began to get rather sleepy, and went on saying to herself, in a dreamy sort of way, “Do cats eat bat…”
- `alice/en/c02#004` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.00; first hit: en 45, ru 87, sv 44  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c01#015` “Shere Khan with his following of scrap-fed wolves walked to and fro openly being flattered. Bagheera lay close to Mowgli, and the fire pot was between Mowgli’s …”
- `jungle-book/en/c01#016` “bone. He is a man, a man’s child, and from the marrow of my bones I hate him!”  Then more than half the Pack yelled: “A man! A man! What has a man to do with us…”
- `jungle-book/en/c05#012` “will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, softly! It is all over.”  Akela and Gray Brother ran to…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.00; first hit: en 32, ru 32, sv 50  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”
- `jungle-book/en/c03#015` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”
- `jungle-book/en/c03#007` “Had they been alone they could have gone twice as fast, but the boy’s weight held them back. Sick and giddy as Mowgli was he could not help enjoying the wild ru…”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.00; first hit: en 25, ru 24, sv 33  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c16#007` “.  “Why, as for that,” answered Oz, “I think you are wrong to want a heart. It makes most people unhappy. If you only knew it, you are in luck not to have a hea…”
- `oz/en/c24#003` “good word to say to me.”  “This is all true,” said Dorothy, “and I am glad I was of use to these good friends. But now that each of them has had what he most de…”

**oz-008** (fact) What did the Wizard demand from Dorothy before he would send her back to Kansas?  
recall@10 0.00; first hit: en 20, ru 30, sv 16  
Evidence: “Kill the Wicked Witch of the West,” answered Oz”  
Top 3 (en):

- `oz/en/c12#004` “. In the center of the chair was an enormous Head, without a body to support it or any arms or legs whatever. There was no hair upon this head, but it had eyes …”
- `oz/en/c16#007` “.  “Why, as for that,” answered Oz, “I think you are wrong to want a heart. It makes most people unhappy. If you only knew it, you are in luck not to have a hea…”
- `oz/en/c11#003` “other form that pleases him. But who the real Oz is, when he is in his own form, no living person can tell.”  “That is very strange,” said Dorothy, “but we must…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00; first hit: en 19, ru 16, sv 19  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#012` “will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, softly! It is all over.”  Akela and Gray Brother ran to…”
- `jungle-book/en/c01#018` “. “There shall be no war between any of us in the Pack. But here is a debt to pay before I go.” He strode forward to where Shere Khan sat blinking stupidly at t…”
- `jungle-book/en/c01#015` “Shere Khan with his following of scrap-fed wolves walked to and fro openly being flattered. Bagheera lay close to Mowgli, and the fire pot was between Mowgli’s …”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.00; first hit: en 11, ru 12, sv 35  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c20#002` “and very good brains, too,” said the Scarecrow.  “If Oz had taken a dose of the same courage he gave me,” added the Lion, “he would have been a brave man.”  Dor…”
- `oz/en/c14#002` “soldering and polishing and pounding at the legs and body and head of the Tin Woodman, until at last he was straightened out into his old form, and his joints w…”
- `oz/en/c16#003` “The Lion thought it might be as well to frighten the Wizard, so he gave a large, loud roar, which was so fierce and dreadful that Toto jumped away from him in a…”

**jungle-book-010** (fact) Who gave Rikki-tikki advice in the house before his fight with Nag?  
recall@10 0.00; first hit: en 14, ru 12, sv 14  
Evidence: “Chuchundra, the muskrat, who never comes out into the middle of the floor”  
Top 3 (en):

- `jungle-book/en/c09#008` “bottom of the smooth plaster wall there was a brick pulled out to make a sluice for the bath water, and as Rikki-tikki stole in by the masonry curb where the ba…”
- `jungle-book/en/c09#004` “the ground, he stayed balancing to and fro exactly as a dandelion tuft balances in the wind, and he looked at Rikki-tikki with the wicked snake’s eyes that neve…”
- `jungle-book/en/c09#009` “cool till daytime.”  There was no answer from outside, so Rikki-tikki knew Nagaina had gone away. Nag coiled himself down, coil by coil, round the bulge at the …”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.22; first hit: en 7, ru 11, sv 10  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c14#003` “as good as ever, thanking them over and over again for saving him.  Now that they were reunited, Dorothy and her friends spent a few happy days at the Yellow Ca…”
- `oz/en/c23#003` “by the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red…”
- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.33; first hit: en 5, ru 4, sv 4  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#013` “of pride. “To think of one so young remembering the Master Word for the birds too while he was being pulled across trees!”  “It was most firmly driven into him,…”
- `jungle-book/en/c03#015` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”
- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”

### Largest losses of `fixed-256` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 20, ru 24, sv 11  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#006` “man now began to fasten the mice to the truck, using the strings they had brought. One end of a string was tied around the neck of each mouse and the other end …”
- `oz/en/c09#009` “Toto and put the dog in Dorothy’s lap, and then they made a chair with their hands for the seat and their arms for the arms and carried the sleeping girl betwee…”
- `oz/en/c09#008` “let her do this.  “We must hurry and get back to the road of yellow brick before dark,” he said; and the Scarecrow agreed with him. So they kept walking until D…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 26, sv 12  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#003` “chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty or fifty thousand oth…”
- `jungle-book/en/c07#002` “come in the summer months by hundreds and hundreds of thousands out of the cold gray sea. For Novastoshnah Beach has the finest accommodation for seals of any p…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 7, sv 22  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#016` “I can, and come away quietly. Then the bungalow will be empty, and Rikki-tikki will go.”  Rikki-tikki tingled all over with rage and hatred at this, and then Na…”
- `jungle-book/en/c09#019` “very white face, and saw what was left of Nag, and Rikki-tikki dragged himself to Teddy’s bedroom and spent half the rest of the night shaking himself tenderly …”
- `jungle-book/en/c09#015` “bottom of the smooth plaster wall there was a brick pulled out to make a sluice for the bath water, and as Rikki-tikki stole in by the masonry curb where the ba…”

**jungle-book-018** (paraphrase) What lesson did the old elephant's mother teach him while he was still a calf?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 14, sv 6  
Evidence: “elephants who were afraid always got hurt”  
Top 3 (en):

- `jungle-book/en/c11#006` “big elephant,” and he wagged his fluffy head, quoting his father. “The Government may pay for elephants, but they belong to us mahouts. When thou art old, Kala …”
- `jungle-book/en/c11#015` “Must I never go there, Sahib?” asked Little Toomai with a big gasp.  “Yes.” Petersen Sahib smiled again. “When thou hast seen the elephants dance. That is the p…”
- `jungle-book/en/c11#014` “mustache, “and why didst thou teach thy elephant that trick? Was it to help thee steal green corn from the roofs of the houses when the ears are put out to dry?…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 16, ru 14, sv 66  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c01#005` “the compass. It was the noise that bewilders woodcutters and gypsies sleeping in the open, and makes them run sometimes into the very mouth of the tiger.  “Man!…”
- `oz/en/c22#002` “about.”  They walked through the forest until it became too dark to go any farther. Dorothy and Toto and the Lion lay down to sleep, while the Woodman and the S…”
- `jungle-book/en/c05#021` “long time there came back the drawling, sleepy snarl of a full-fed tiger just wakened.  “Who calls?” said Shere Khan, and a splendid peacock fluttered up out of…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 1, sv 6  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#018` “year, of course the men get to know of it, and unless you can find an island where no men ever come you will always be driven.”  “Isn’t there any such island?” …”
- `jungle-book/en/c07#024` “islands once upon a time, but men had killed them all off. Even when he swam thousands of miles out of the Pacific and got to a place called Cape Corrientes (th…”
- `jungle-book/en/c07#031` “men; and the shoals to seaward would knock a ship to splinters. If any place in the sea is safe, this is it.”  He began to think of the seal he had left behind …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 3, sv 39  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#007` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#002` “Oh dear, what nonsense I’m talking!”  Just then her head struck against the roof of the hall: in fact she was now more than nine feet high, and she at once took…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 18  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#028` “monkeys called the place their city, and pretended to despise the Jungle-People because they lived in the forest. And yet they never knew what the buildings wer…”
- `jungle-book/en/c03#029` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”
- `jungle-book/en/c03#027` “time. Mowgli had never seen an Indian city before, and though this was almost a heap of ruins it seemed very wonderful and splendid. Some king had built it long…”

**oz-032** (aggregation) What did the Wicked Witch of the West send against the travellers, one after another?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 5, sv 1  
Evidence: “there came running to her from all directions a pack of great wolves” · “a great flock of wild crows came flying toward her” · “a swarm of black bees came flying toward her” · “gave them sharp spears, telling them to go to the strangers and destroy them” · “So the Wicked Witch took the Golden Cap from her cupboard”  
Top 3 (en):

- `oz/en/c13#007` “the Winkies, and gave them sharp spears, telling them to go to the strangers and destroy them.  The Winkies were not a brave people, but they had to do as they …”
- `oz/en/c13#009` “sun came out of the dark sky to show the Wicked Witch surrounded by a crowd of monkeys, each with a pair of immense and powerful wings on his shoulders.  One, m…”
- `oz/en/c16#002` “to the Palace of Oz.  The soldier with the green whiskers was still on guard before the door, but he let them in at once, and they were again met by the beautif…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 6, sv 15  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c13#015` “to see if she ever took off her shoes, thinking she might steal them. But the child was so proud of her pretty shoes that she never took them off except at nigh…”
- `oz/en/c13#016` “their charm, and Dorothy could not use it against her, even had she known how to do so.  The little girl, seeing she had lost one of her pretty shoes, grew angr…”
- `oz/en/c03#007` “nothing was left but the silver shoes.  “She was so old,” explained the Witch of the North, “that she dried up quickly in the sun. That is the end of her. But t…”

### Largest losses of `sentence-pack-256` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 39, ru 52, sv 13  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#007` “Even the Scarecrow and the Tin Woodman could sit on it, and were drawn swiftly by their queer little horses to the place where the Lion lay asleep.  After a gre…”
- `oz/en/c09#010` “The flowers had been too strong for the huge beast and he had given up at last, and fallen only a short distance from the end of the poppy bed, where the sweet …”
- `oz/en/c09#009` “I myself can scarcely keep my eyes open, and the dog is asleep already.”  It was true; Toto had fallen down beside his little mistress. But the Scarecrow and th…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 18, sv 39  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c16#006` “The Tin Woodman, raising his axe, rushed toward the little man and cried out, “Who are you?”  “I am Oz, the Great and Terrible,” said the little man, in a tremb…”
- `oz/en/c11#005` “He sits day after day in the great Throne Room of his Palace, and even those who wait upon him do not see him face to face.”  “What is he like?” asked the girl.…”
- `oz/en/c03#007` “In the civilized countries I believe there are no witches left, nor wizards, nor sorceresses, nor magicians. But, you see, the Land of Oz has never been civiliz…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 31, sv 30  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#002` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#039` “It was a gorgeous fight, for the two fought as long as there was a seal that dared lift up his head, and when there were none they paraded grandly up and down t…”
- `jungle-book/en/c07#003` “He would put his head on one side, as though he were afraid to look his enemy in the face; then he would shoot it out like lightning, and when the big teeth wer…”

**oz-009** (fact) How did Dorothy destroy the Wicked Witch of the West?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 8, sv 13  
Evidence: “she picked up the bucket of water that stood near and dashed it over the Witch”  
Top 3 (en):

- `oz/en/c12#009` “The eyes winked three times, and then they turned up to the ceiling and down to the floor and rolled around so queerly that they seemed to see every part of the…”
- `oz/en/c13#018` “Instantly the wicked woman gave a loud cry of fear, and then, as Dorothy looked at her in wonder, the Witch began to shrink and fall away.  “See what you have d…”
- `oz/en/c13#009` “But now that her fierce wolves and her wild crows and her stinging bees were gone, and her slaves had been scared away by the Cowardly Lion, she saw there was o…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 15, ru 30, sv 65  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c01#005` “Father Wolf listened, and below in the valley that ran down to a little river he heard the dry, angry, snarly, singsong whine of a tiger who has caught nothing …”
- `oz/en/c08#007` “Then the Lion put his strong front legs against the tree and pushed with all his might, and slowly the big tree tipped and fell with a crash across the ditch, w…”
- `jungle-book/en/c03#028` “Besides, the monkeys lived there as much as they could be said to live anywhere, and no self-respecting animal would come within eyeshot of it except in times o…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 1, sv 7  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#020` ““I suppose it is rather awful from your way of looking at it, but if you seals will come here year after year, of course the men get to know of it, and unless y…”
- `jungle-book/en/c07#025` “He was going to find Sea Cow, if there was such a person in the sea, and he was going to find a quiet island with good firm beaches for seals to live on, where …”
- `jungle-book/en/c07#027` “Seals had come to those islands once upon a time, but men had killed them all off. Even when he swam thousands of miles out of the Pacific and got to a place ca…”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 15  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#002` “Alice’s Right Foot, Esq., Hearthrug, near the Fender, (with Alice’s love).  Oh dear, what nonsense I’m talking!”  Just then her head struck against the roof of …”
- `alice/en/c02#008` “However, she soon made out that she was in the pool of tears which she had wept when she was nine feet high.  “I wish I hadn’t cried so much!” said Alice, as sh…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 4, sv 75  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#030` “You could still trace the stone causeways that led up to the ruined gates where the last splinters of wood hung to the worn, rusted hinges. Trees had grown into…”
- `jungle-book/en/c03#043` “The monkeys on the walls and the empty houses stopped their cries, and in the stillness that fell upon the city Mowgli heard Bagheera shaking his wet sides as h…”
- `jungle-book/en/c03#033` “Twenty or thirty monkeys bounded away to bring him nuts and wild pawpaws. But they fell to fighting on the road, and it was too much trouble to go back with wha…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#017` “See, little one, here are four annas to spend in sweetmeats because thou hast a little head under that great thatch of hair. In time thou mayest become a hunter…”
- `jungle-book/en/c11#016` “Then Little Toomai covered his face with his hands, for he was only a child, and except where elephants were concerned, he was just as bashful as a child could …”
- `jungle-book/en/c11#015` “Now Petersen Sahib had ears all over him, as a man must have who listens to the most silent of all living things--the wild elephant. He turned where he was lyin…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 20  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#047` ““They shall carry thee far through the jungle, manling. But now go hence quickly with thy friends. Go and sleep, for the moon sets, and what follows it is not w…”
- `jungle-book/en/c03#048` “Then he began making loops and figures of eight with his body, and soft, oozy triangles that melted into squares and five-sided figures, and coiled mounds, neve…”
- `alice/en/c10#003` ““It must be a very pretty dance,” said Alice timidly.  “Would you like to see a little of it?” said the Mock Turtle.  “Very much indeed,” said Alice.  “Come, le…”

### Largest losses of `sentence-pack-512` against `fixed-512`

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 25, ru 18, sv 34  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `oz/en/c08#004` “They had just started to cross this queer bridge when a sharp growl made them all look up, and to their horror they saw running toward them two great beasts wit…”
- `oz/en/c22#001` “Chapter XXI. The Lion Becomes the King of Beasts  After climbing down from the china wall the travelers found themselves in a disagreeable country, full of bogs…”
- `jungle-book/en/c05#001` ““Tiger! Tiger!”  What of the hunting, hunter bold? Brother, the watch was long and cold. What of the quarry ye went to kill? Brother, he crops in the jungle sti…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 39  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#024` “Then he began making loops and figures of eight with his body, and soft, oozy triangles that melted into squares and five-sided figures, and coiled mounds, neve…”
- `jungle-book/en/c03#010` “Oh, fat, brown, root-digging fool that I am,” said Baloo, uncoiling himself with a jerk, “it is true what Hathi the Wild Elephant says: `To each his own fear’; …”
- `jungle-book/en/c03#023` “Have a care, manling, that I do not mistake thee for a monkey some twilight when I have newly changed my coat.”  “We be one blood, thou and I,” Mowgli answered.…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 13  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c13#009` “The little girl, seeing she had lost one of her pretty shoes, grew angry, and said to the Witch, “Give me back my shoe!”  “I will not,” retorted the Witch, “for…”
- `oz/en/c03#004` “Dorothy was going to ask another question, but just then the Munchkins, who had been standing silently by, gave a loud shout and pointed to the corner of the ho…”
- `oz/en/c13#008` “The Witch did not bleed where she was bitten, for she was so wicked that the blood in her had dried up many years before.  Dorothy’s life became very sad as she…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 9, ru 11, sv 16  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#005` “Of course my grandfather and all the other Monkeys at once agreed to the condition, and that is how it happens that we are three times the slaves of the owner o…”
- `oz/en/c24#002` ““By means of the Golden Cap I shall command the Winged Monkeys to carry you to the gates of the Emerald City,” said Glinda, “for it would be a shame to deprive …”
- `oz/en/c13#004` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 47, ru 47, sv 51  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”
- `oz/en/c03#005` “As for the little old woman, she took off her cap and balanced the point on the end of her nose, while she counted “One, two, three” in a solemn voice. At once …”
- `oz/en/c24#003` ““I might have passed my whole life in the farmer’s cornfield.”  “And I should not have had my lovely heart,” said the Tin Woodman. “I might have stood and ruste…”

**alice-014** (fact) Why did the Pigeon take Alice for a serpent?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 21  
Evidence: “her neck would bend about easily in any direction, like a serpent” · “I have tasted eggs, certainly”  
Top 3 (en):

- `alice/en/c05#005` ““Serpent!” screamed the Pigeon.  “I’m not a serpent!” said Alice indignantly. “Let me alone!”  “Serpent, I say again!” repeated the Pigeon, but in a more subdue…”
- `alice/en/c05#006` “This was such a new idea to Alice, that she was quite silent for a minute or two, which gave the Pigeon the opportunity of adding, “You’re looking for eggs, I k…”
- `alice/en/c05#004` “Alice remained looking thoughtfully at the mushroom for a minute, trying to make out which were the two sides of it; and as it was perfectly round, she found th…”

### Largest losses of `paragraph-pack-256` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 53, sv 21  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#011` “On and on they walked, and it seemed that the great carpet of deadly flowers that surrounded them would never end. They followed the bend of the river, and at l…”
- `oz/en/c10#007` “The Scarecrow and the Woodman now began to fasten the mice to the truck, using the strings they had brought. One end of a string was tied around the neck of eac…”
- `oz/en/c11#001` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 12, sv 42  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c09#004` “So he sprang into the water, and the Tin Woodman caught fast hold of his tail. Then the Lion began to swim with all his might toward the shore. It was hard work…”
- `oz/en/c11#002` “So, the Lion being fully refreshed, and feeling quite himself again, they all started upon the journey, greatly enjoying the walk through the soft, fresh grass;…”
- `oz/en/c12#002` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 33, ru 29, sv 52  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c11#009` “The man was so surprised at this answer that he sat down to think it over.  “It has been many years since anyone asked me to see Oz,” he said, shaking his head …”
- `oz/en/c16#006` ““You must keep your promises to us!” exclaimed Dorothy.  The Lion thought it might be as well to frighten the Wizard, so he gave a large, loud roar, which was s…”
- `oz/en/c16#004` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 31, sv 31  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#004` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#002` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#048` “A week later he and his army (nearly ten thousand holluschickie and old seals) went away north to the Sea Cow’s tunnel, Kotick leading them, and the seals that …”

**oz-018** (fact) How did the travellers cross the river on the way to the Emerald City?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 29, ru 23, sv 21  
Evidence: “the Woodman took his axe and began to chop down small trees to make a raft”  
Top 3 (en):

- `oz/en/c09#004` “So he sprang into the water, and the Tin Woodman caught fast hold of his tail. Then the Lion began to swim with all his might toward the shore. It was hard work…”
- `oz/en/c11#002` “So, the Lion being fully refreshed, and feeling quite himself again, they all started upon the journey, greatly enjoying the walk through the soft, fresh grass;…”
- `oz/en/c11#011` “Then the Guardian of the Gates put on his own glasses and told them he was ready to show them to the Palace. Taking a big golden key from a peg on the wall, he …”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.22, baseline 0.67 (−0.44); first hit: en 10, ru 6, sv 16  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#044` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#019` ““I didn’t get it,” said Kotick. “It grew.” And just as he was going to roll the speaker over, a couple of black-haired men with flat red faces came from behind …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 17  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#002` “Alice’s Right Foot, Esq., Hearthrug, near the Fender, (with Alice’s love).  Oh dear, what nonsense I’m talking!”  Just then her head struck against the roof of …”
- `alice/en/c02#008` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 3, sv 20  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#020` “Nag waved to and fro, and then Rikki-tikki heard him drinking from the biggest water-jar that was used to fill the bath. “That is good,” said the snake. “Now, w…”
- `jungle-book/en/c09#019` ““I had not thought of that,” said Nag. “I will go, but there is no need that we should hunt for Rikki-tikki afterward. I will kill the big man and his wife, and…”
- `jungle-book/en/c09#023` “Rikki-tikki held on with his eyes shut, for now he was quite sure he was dead. But the head did not move, and the big man picked him up and said, “It’s the mong…”

**jungle-book-022** (paraphrase) What tells the cavalry horse that he is safe during a charge?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 9, sv 49  
Evidence: “I can see Dick’s lance to the right of my right eye”  
Top 3 (en):

- `jungle-book/en/c13#013` ““You must,” said the troop horse. “If you don’t trust your man, you may as well run away at once. That’s what some of our horses do, and I don’t blame them. As …”
- `jungle-book/en/c13#011` ““Oh, that’s quite another set of new shoes,” said the troop horse. “Dick Cunliffe’s on my back then, and drives his knees into me, and all I have to do is to wa…”
- `jungle-book/en/c13#016` ““What sort of men? Any men that came along?” said the troop-horse. “They teach us in riding school to lie down and let our masters fire across us, but Dick Cunl…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 4, sv 78  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#049` “The monkeys on the walls and the empty houses stopped their cries, and in the stillness that fell upon the city Mowgli heard Bagheera shaking his wet sides as h…”
- `jungle-book/en/c03#034` “A great roofless palace crowned the hill, and the marble of the courtyards and the fountains was split, and stained with red and green, and the very cobblestone…”
- `jungle-book/en/c03#038` “No sooner had he walked to the city wall than the monkeys pulled him back, telling him that he did not know how happy he was, and pinching him to make him grate…”

### Largest losses of `paragraph-pack-512` against `fixed-512`

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 29, ru 16, sv 39  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `oz/en/c08#004` “They had just started to cross this queer bridge when a sharp growl made them all look up, and to their horror they saw running toward them two great beasts wit…”
- `oz/en/c22#001` “Chapter XXI. The Lion Becomes the King of Beasts  After climbing down from the china wall the travelers found themselves in a disagreeable country, full of bogs…”
- `oz/en/c08#002` “This was to be an eventful day for the travelers. They had hardly been walking an hour when they saw before them a great ditch that crossed the road and divided…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 8, ru 5, sv 8  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c16#002` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”
- `oz/en/c11#003` ““What is he like?” asked the girl.  “That is hard to tell,” said the man thoughtfully. “You see, Oz is a Great Wizard, and can take on any form he wishes. So th…”
- `oz/en/c16#003` ““I am everywhere,” answered the Voice, “but to the eyes of common mortals I am invisible. I will now seat myself upon my throne, that you may converse with me.”…”

**jungle-book-022** (paraphrase) What tells the cavalry horse that he is safe during a charge?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 11  
Evidence: “I can see Dick’s lance to the right of my right eye”  
Top 3 (en):

- `jungle-book/en/c13#006` ““By the Blue Gums of the Back Blocks,” snorted the troop-horse, “do you mean to say that you aren’t taught to be bridle-wise in your business? How can you do an…”
- `jungle-book/en/c13#007` ““H’m!” said Billy. “It sounds very foolish. Knives are dirty things at any time. The proper thing to do is to climb up a mountain with a well-balanced saddle, h…”
- `jungle-book/en/c13#008` ““We sat down--a hundred of us,” the camel went on, “in a big square, and the men piled our packs and saddles, outside the square, and they fired over our backs,…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 5, sv 13  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#026` ““We be one blood, thou and I,” Mowgli answered. “I take my life from thee tonight. My kill shall be thy kill if ever thou art hungry, O Kaa.”  “All thanks, Litt…”
- `jungle-book/en/c09#006` “If you read the old books of natural history, you will find they say that when the mongoose fights the snake and happens to get bitten, he runs off and eats som…”
- `jungle-book/en/c03#011` ““Fool that I am! Oh, fat, brown, root-digging fool that I am,” said Baloo, uncoiling himself with a jerk, “it is true what Hathi the Wild Elephant says: `To eac…”

**oz-009** (fact) How did Dorothy destroy the Wicked Witch of the West?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 6, sv 18  
Evidence: “she picked up the bucket of water that stood near and dashed it over the Witch”  
Top 3 (en):

- `oz/en/c13#010` “Instantly the wicked woman gave a loud cry of fear, and then, as Dorothy looked at her in wonder, the Witch began to shrink and fall away.  “See what you have d…”
- `oz/en/c13#002` “Now the Wicked Witch of the West had but one eye, yet that was as powerful as a telescope, and could see everywhere. So, as she sat in the door of her castle, s…”
- `oz/en/c13#009` “Now the Wicked Witch had a great longing to have for her own the Silver Shoes which the girl always wore. Her bees and her crows and her wolves were lying in he…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 6, sv 45  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c13#009` “Now the Wicked Witch had a great longing to have for her own the Silver Shoes which the girl always wore. Her bees and her crows and her wolves were lying in he…”
- `oz/en/c13#010` “Instantly the wicked woman gave a loud cry of fear, and then, as Dorothy looked at her in wonder, the Witch began to shrink and fall away.  “See what you have d…”
- `oz/en/c03#004` “The Witch of the North seemed to think for a time, with her head bowed and her eyes upon the ground. Then she looked up and said, “I do not know where Kansas is…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 1, sv 33  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#005` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#005` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c24#002` ““By means of the Golden Cap I shall command the Winged Monkeys to carry you to the gates of the Emerald City,” said Glinda, “for it would be a shame to deprive …”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.44, baseline 0.67 (−0.22); first hit: en 4, ru 4, sv 10  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#017` ““It’s Novastoshnah over again, but ten times better,” said Kotick. “Sea Cow must be wiser than I thought. Men can’t come down the cliffs, even if there were any…”
- `jungle-book/en/c07#012` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”
- `jungle-book/en/c07#013` “He picked up with an old stumpy-tailed albatross, who told him that Kerguelen Island was the very place for peace and quiet, and when Kotick went down there he …”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 28, ru 31, sv 36  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c03#006` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c11#004` “The woman now called to them that supper was ready, so they gathered around the table and Dorothy ate some delicious porridge and a dish of scrambled eggs and a…”
- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”

### Largest losses of `paragraph-64-512` against `fixed-512`

**alice-002** (fact) What did Alice first take the Mouse in the pool for?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 45, sv —  
Evidence: “at first she thought it must be a walrus or hippopotamus”  
Top 3 (en):

- `alice/en/c02#014` ““Would it be of any use, now,” thought Alice, “to speak to this mouse? Everything is so out-of-the-way down here, that I should think very likely it can talk: a…”
- `alice/en/c02#017` ““We indeed!” cried the Mouse, who was trembling down to the end of his tail. “As if I would talk on such a subject! Our family always hated cats: nasty, low, vu…”
- `alice/en/c02#015` ““Perhaps it doesn’t understand English,” thought Alice; “I daresay it’s a French mouse, come over with William the Conqueror.” (For, with all her knowledge of h…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 31, ru 99, sv —  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#004` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#003` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#025` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#016` “After a great deal of hard work, for the Lion was heavy, they managed to get him up on the truck. Then the Queen hurriedly gave her people the order to start, f…”
- `oz/en/c09#022` ““Let us make a chair with our hands and carry her,” said the Scarecrow. So they picked up Toto and put the dog in Dorothy’s lap, and then they made a chair with…”
- `oz/en/c11#001` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 9, sv 51  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#041` ““Nag is dead--is dead--is dead!” sang Darzee. “The valiant Rikki-tikki caught him by the head and held fast. The big man brought the bang-stick, and Nag fell in…”
- `jungle-book/en/c09#035` ““Now, if I kill him here, Nagaina will know; and if I fight him on the open floor, the odds are in his favor. What am I to do?” said Rikki-tikki-tavi.  Nag wave…”
- `jungle-book/en/c09#034` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”

**oz-016** (fact) What must Dorothy do with the Silver Shoes to make them carry her somewhere?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 8, sv 73  
Evidence: “All you have to do is to knock the heels together three times”  
Top 3 (en):

- `oz/en/c24#019` “Dorothy stood up and found she was in her stocking-feet. For the Silver Shoes had fallen off in her flight through the air, and were lost forever in the desert.”
- `oz/en/c03#016` ““What is it?” asked the little old woman, and looked, and began to laugh. The feet of the dead Witch had disappeared entirely, and nothing was left but the silv…”
- `oz/en/c04#003` ““They surely will never do for a long journey, Toto,” she said. And Toto looked up into her face with his little black eyes and wagged his tail to show he knew …”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 4, sv 57  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c11#019` ““We came here to see the Great Oz,” said Dorothy.  The man was so surprised at this answer that he sat down to think it over.  “It has been many years since any…”
- `oz/en/c03#015` ““Who are the wizards?” asked Dorothy.  “Oz himself is the Great Wizard,” answered the Witch, sinking her voice to a whisper. “He is more powerful than all the r…”
- `oz/en/c18#010` “When it was all ready, Oz sent word to his people that he was going to make a visit to a great brother Wizard who lived in the clouds. The news spread rapidly t…”

**alice-037** (detail) What name was engraved on the brass plate on the White Rabbit's door?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 12, ru 25, sv 36  
Evidence: “a bright brass plate with the name “W. RABBIT,” engraved upon it”  
Top 3 (en):

- `alice/en/c11#028` “Alice watched the White Rabbit as he fumbled over the list, feeling very curious to see what the next witness would be like, “—for they haven’t got much evidenc…”
- `alice/en/c12#011` ““Who is it directed to?” said one of the jurymen.  “It isn’t directed at all,” said the White Rabbit; “in fact, there’s nothing written on the outside.” He unfo…”
- `alice/en/c12#010` ““What’s in it?” said the Queen.  “I haven’t opened it yet,” said the White Rabbit, “but it seems to be a letter, written by the prisoner to—to somebody.”  “It m…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 18, ru —, sv —  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `oz/en/c08#015` “They had just started to cross this queer bridge when a sharp growl made them all look up, and to their horror they saw running toward them two great beasts wit…”
- `jungle-book/en/c01#010` ““H’sh. It is neither bullock nor buck he hunts to-night,” said Mother Wolf. “It is Man.”  The whine had changed to a sort of humming purr that seemed to come fr…”
- `oz/en/c22#004` “When morning came, they started again. Before they had gone far they heard a low rumble, as of the growling of many wild animals. Toto whimpered a little, but n…”

**alice-003** (fact) What happened to Bill the Lizard when he climbed down the chimney of the White Rabbit's house?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “she gave one sharp kick, and waited to see what would happen next” · “up I goes like a sky-rocket”  
Top 3 (en):

- `alice/en/c04#016` ““Oh! So Bill’s got to come down the chimney, has he?” said Alice to herself. “Shy, they seem to put everything upon Bill! I wouldn’t be in Bill’s place for a go…”
- `alice/en/c04#015` “She waited for some time without hearing anything more: at last came a rumbling of little cartwheels, and the sound of a good many voices all talking together: …”
- `alice/en/c04#022` “So she swallowed one of the cakes, and was delighted to find that she began shrinking directly. As soon as she was small enough to get through the door, she ran…”

**jungle-book-030** (multi-hop) Who told Rikki-tikki where Nagaina's eggs were, and where were they hidden?  
recall@10 0.00, baseline 0.50 (−0.50); first hit: en 30, ru 21, sv 39  
Evidence: “Darzee, the Tailorbird, helped him” · “In the melon bed, on the end nearest the wall”  
Top 3 (en):

- `jungle-book/en/c09#055` ““Look at your eggs,” said Rikki-tikki, “in the melon bed near the wall. Go and look, Nagaina!”  The big snake turned half around, and saw the egg on the veranda…”
- `jungle-book/en/c09#057` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#052` ““Rikki-tikki, I led Nagaina toward the house, and she has gone into the veranda, and--oh, come quickly--she means killing!”  Rikki-tikki smashed two eggs, and t…”

### Largest losses of `sentence-window-1` against `fixed-512`

**alice-011** (fact) What rule did the King read out to send Alice out of the court?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 77, ru 16, sv 73  
Evidence: “Rule Forty-two. All persons more than a mile high to leave the court”  
Top 3 (en):

- `alice/en/c12#004` ““Oh, I beg your pardon!” she exclaimed in a tone of great dismay, and began picking them up again as quickly as she could, for the accident of the goldfish kept…”
- `alice/en/c11#017` ““Stupid things!” Alice began in a loud, indignant voice, but she stopped hastily, for the White Rabbit cried out, “Silence in the court!” and the King put on hi…”
- `alice/en/c09#063` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 28, ru 20, sv 15  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c04#035` “What will become of me?”  Luckily for Alice, the little magic bottle had now had its full effect, and she grew no larger: still it was very uncomfortable, and, …”
- `alice/en/c05#054` ““Are you content now?” said the Caterpillar.  “Well, I should like to be a little larger, sir, if you wouldn’t mind,” said Alice: “three inches is such a wretch…”
- `alice/en/c01#053` “For, you see, so many out-of-the-way things had happened lately, that Alice had begun to think that very few things indeed were really impossible.  There seemed…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 49, ru 41, sv —  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#333` “A week later he and his army (nearly ten thousand holluschickie and old seals) went away north to the Sea Cow’s tunnel, Kotick leading them, and the seals that …”
- `jungle-book/en/c07#020` “He only wanted room by the sea for his nursery. But as there were forty or fifty thousand other seals hunting for the same thing each spring, the whistling, bel…”
- `jungle-book/en/c07#023` “They fought in the breakers, they fought in the sand, and they fought on the smooth-worn basalt rocks of the nurseries, for they were just as stupid and unaccom…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 16, sv 18  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#218` “But where’s Nagaina?” said Rikki-tikki, looking carefully round him.  “Nagaina came to the bathroom sluice and called for Nag,” Darzee went on, “and Nag came ou…”
- `jungle-book/en/c09#352` “As Rikki-tikki went up the path, he heard his “attention” notes like a tiny dinner gong, and then the steady “Ding-dong-tock! Nag is dead--dong! Nagaina is dead…”
- `jungle-book/en/c09#157` “The house was as still as still, but he thought he could just catch the faintest scratch-scratch in the world--a noise as faint as that of a wasp walking on a w…”

**jungle-book-014** (fact) What did Petersen Sahib give Little Toomai after the drive at the Keddah?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “here are four annas to spend in sweetmeats”  
Top 3 (en):

- `jungle-book/en/c11#179` “He sits down to a sort of revel all by himself. And Little Toomai had been spoken to by Petersen Sahib! If he had not found what he wanted, I believe he would h…”
- `jungle-book/en/c11#108` “He went into the Keddah at the last drive, and threw Barmao there the rope, when we were trying to get that young calf with the blotch on his shoulder away from…”
- `jungle-book/en/c11#277` “Two hours later, as Petersen Sahib was eating early breakfast, his elephants, who had been double chained that night, began to trumpet, and Pudmini, mired to th…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 19, ru 22, sv —  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#342` “From the palace you could see the rows and rows of roofless houses that made up the city looking like empty honeycombs filled with blackness; the shapeless bloc…”
- `jungle-book/en/c03#363` “Baloo will surely beat me, but that is better than chasing silly rose leaves with the Bandar-log.”  No sooner had he walked to the city wall than the monkeys pu…”
- `jungle-book/en/c03#448` “Then the clamor broke out again. The monkeys leaped higher up the walls. They clung around the necks of the big stone idols and shrieked as they skipped along t…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 15, sv 23  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#179` “He sits down to a sort of revel all by himself. And Little Toomai had been spoken to by Petersen Sahib! If he had not found what he wanted, I believe he would h…”
- `jungle-book/en/c11#277` “Two hours later, as Petersen Sahib was eating early breakfast, his elephants, who had been double chained that night, began to trumpet, and Pudmini, mired to th…”
- `jungle-book/en/c11#108` “He went into the Keddah at the last drive, and threw Barmao there the rope, when we were trying to get that young calf with the blotch on his shoulder away from…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 30, ru 32, sv 35  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#469` ““Take him away. He dances like Mao the Peacock. He will crush our young,” said the cobras inside.”
- `jungle-book/en/c03#486` “Thank him according to our customs, Mowgli.”  Mowgli turned and saw the great Python’s head swaying a foot above his own.  “So this is the manling,” said Kaa.”
- `jungle-book/en/c03#349` “Mowgli, who had been trained under the Law of the Jungle, did not like or understand this kind of life. The monkeys dragged him into the Cold Lairs late in the …”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 93, ru —, sv —  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#064` “At first the little creatures, many though they were, could hardly stir the heavily loaded truck; but the Woodman and the Scarecrow both pushed from behind, and…”
- `oz/en/c09#089` “On and on they walked, and it seemed that the great carpet of deadly flowers that surrounded them would never end. They followed the bend of the river, and at l…”
- `oz/en/c11#002` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**oz-013** (fact) Why could the Winged Monkeys not carry Dorothy home to Kansas?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 11, sv —  
Evidence: “We belong to this country alone, and cannot leave it”  
Top 3 (en):

- `oz/en/c17#067` “It was easy to make the Scarecrow and the Lion and the Woodman happy, because they imagined I could do anything. But it will take more than imagination to carry…”
- `oz/en/c23#028` ““It shall be done,” said the King, and at once the Winged Monkeys caught the four travelers and Toto up in their arms and flew away with them. As they passed ov…”
- `oz/en/c15#053` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”

### Largest losses of `sentence-window-2` against `fixed-512`

**alice-011** (fact) What rule did the King read out to send Alice out of the court?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 67, ru 15, sv 65  
Evidence: “Rule Forty-two. All persons more than a mile high to leave the court”  
Top 3 (en):

- `alice/en/c12#004` ““Here!” cried Alice, quite forgetting in the flurry of the moment how large she had grown in the last few minutes, and she jumped up in such a hurry that she ti…”
- `alice/en/c11#017` ““They’re putting down their names,” the Gryphon whispered in reply, “for fear they should forget them before the end of the trial.”  “Stupid things!” Alice bega…”
- `alice/en/c09#063` ““I never saw one, or heard of one,” said Alice.  “Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard…”

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 27, ru 17, sv 15  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c04#035` “Still she went on growing, and, as a last resource, she put one arm out of the window, and one foot up the chimney, and said to herself “Now I can do no more, w…”
- `alice/en/c05#054` “Alice said nothing: she had never been so much contradicted in her life before, and she felt that she was losing her temper.  “Are you content now?” said the Ca…”
- `alice/en/c01#053` “I think I could, if I only knew how to begin.” For, you see, so many out-of-the-way things had happened lately, that Alice had begun to think that very few thin…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 37, sv —  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#333` “All the same he would have scorned to look at or touch one of his wounds.  A week later he and his army (nearly ten thousand holluschickie and old seals) went a…”
- `jungle-book/en/c07#020` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#023` “From a little hill called Hutchinson’s Hill, you could look over three and a half miles of ground covered with fighting seals; and the surf was dotted all over …”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 14, sv 17  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#218` ““All that’s true enough. But where’s Nagaina?” said Rikki-tikki, looking carefully round him.  “Nagaina came to the bathroom sluice and called for Nag,” Darzee …”
- `jungle-book/en/c09#352` “The Coppersmith is a bird who makes a noise exactly like the beating of a little hammer on a copper pot; and the reason he is always making it is because he is …”
- `jungle-book/en/c09#157` “Rikki-tikki listened. The house was as still as still, but he thought he could just catch the faintest scratch-scratch in the world--a noise as faint as that of…”

**jungle-book-014** (fact) What did Petersen Sahib give Little Toomai after the drive at the Keddah?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “here are four annas to spend in sweetmeats”  
Top 3 (en):

- `jungle-book/en/c11#179` “When an Indian child’s heart is full, he does not run about and make a noise in an irregular fashion. He sits down to a sort of revel all by himself. And Little…”
- `jungle-book/en/c11#108` ““This is not a man, but a boy. He went into the Keddah at the last drive, and threw Barmao there the rope, when we were trying to get that young calf with the b…”
- `jungle-book/en/c11#277` “He may have belonged to some little native king’s establishment, fifty or sixty or a hundred miles away.  Two hours later, as Petersen Sahib was eating early br…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 15, sv 13  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#179` “When an Indian child’s heart is full, he does not run about and make a noise in an irregular fashion. He sits down to a sort of revel all by himself. And Little…”
- `jungle-book/en/c11#277` “He may have belonged to some little native king’s establishment, fifty or sixty or a hundred miles away.  Two hours later, as Petersen Sahib was eating early br…”
- `jungle-book/en/c11#108` ““This is not a man, but a boy. He went into the Keddah at the last drive, and threw Barmao there the rope, when we were trying to get that young calf with the b…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 29, ru 30, sv 87  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#469` “The curve of the broken dome was above his head.  “Take him away. He dances like Mao the Peacock. He will crush our young,” said the cobras inside.  “Hah!” said…”
- `jungle-book/en/c03#486` ““But here is Kaa to whom we owe the battle and thou owest thy life. Thank him according to our customs, Mowgli.”  Mowgli turned and saw the great Python’s head …”
- `jungle-book/en/c03#349` “Then all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been tr…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 81, ru —, sv —  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#064` “Then the Queen hurriedly gave her people the order to start, for she feared if the mice stayed among the poppies too long they also would fall asleep.  At first…”
- `oz/en/c09#089` “So they picked up Toto and put the dog in Dorothy’s lap, and then they made a chair with their hands for the seat and their arms for the arms and carried the sl…”
- `oz/en/c11#002` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**oz-013** (fact) Why could the Winged Monkeys not carry Dorothy home to Kansas?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 11, sv —  
Evidence: “We belong to this country alone, and cannot leave it”  
Top 3 (en):

- `oz/en/c17#067` ““How can I help being a humbug,” he said, “when all these people make me do things that everybody knows can’t be done? It was easy to make the Scarecrow and the…”
- `oz/en/c23#028` ““Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall be done,” said the King, and at once the Winged Monkeys caught the four …”
- `oz/en/c15#053` “The King bowed low before Dorothy, and asked, “What is your command?”  “We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We wil…”

**oz-016** (fact) What must Dorothy do with the Silver Shoes to make them carry her somewhere?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 59, ru 44, sv —  
Evidence: “All you have to do is to knock the heels together three times”  
Top 3 (en):

- `oz/en/c03#084` “She reached down and picked up the shoes, and after shaking the dust out of them handed them to Dorothy.  “The Witch of the East was proud of those silver shoes…”
- `oz/en/c17#067` ““How can I help being a humbug,” he said, “when all these people make me do things that everybody knows can’t be done? It was easy to make the Scarecrow and the…”
- `oz/en/c13#120` “Then all the Winged Monkeys, with much laughing and chattering and noise, flew into the air and were soon out of sight.  The Wicked Witch was both surprised and…”

### Largest losses of `parent-child-128-512` against `fixed-512`

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 20, ru 16, sv 17  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c11#005.01` ““It has been many years since anyone asked me to see Oz,” he said, shaking his head in perplexity. “He is powerful and terrible, and if you come on an idle or f…”
- `oz/en/c03#004.02` “The Witch of the North seemed to think for a time, with her head bowed and her eyes upon the ground. Then she looked up and said, “I do not know where Kansas is…”
- `oz/en/c18#002.04` ““True,” answered Oz. “But there is another way to make it float, which is to fill it with hot air. Hot air isn’t as good as gas, for if the air should get cold …”

**oz-009** (fact) How did Dorothy destroy the Wicked Witch of the West?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 11, sv 11  
Evidence: “she picked up the bucket of water that stood near and dashed it over the Witch”  
Top 3 (en):

- `oz/en/c13#002.01` “Now the Wicked Witch of the West had but one eye, yet that was as powerful as a telescope, and could see everywhere. So, as she sat in the door of her castle, s…”
- `oz/en/c12#005.03` “Again the eyes looked at her sharply, and they saw she was telling the truth. Then Oz asked, “What do you wish me to do?”  “Send me back to Kansas, where my Aun…”
- `oz/en/c03#003.04` ““Oh, dear! Oh, dear!” cried Dorothy, clasping her hands together in dismay. “The house must have fallen on her. Whatever shall we do?”  “There is nothing to be …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 12  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#001.04` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#004.04` “As she said this she looked down at her hands, and was surprised to see that she had put on one of the Rabbit’s little white kid gloves while she was talking. “…”
- `oz/en/c14#002.03` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#009.04` “Machua Appa pointed at Little Toomai, and Petersen Sahib looked, and Little Toomai bowed to the earth.  “He throw a rope? He is smaller than a picket-pin. Littl…”
- `jungle-book/en/c11#012.01` “Little Toomai attended to Kala Nag’s supper, and as evening fell, wandered through the camp, unspeakably happy, in search of a tom-tom. When an Indian child’s h…”
- `jungle-book/en/c11#007.02` “Next morning he gave him a scolding and said, “Are not good brick elephant lines and a little tent carrying enough, that thou must needs go elephant catching on…”

**oz-016** (fact) What must Dorothy do with the Silver Shoes to make them carry her somewhere?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 9, sv 46  
Evidence: “All you have to do is to knock the heels together three times”  
Top 3 (en):

- `oz/en/c03#004.04` “The Witch of the North seemed to think for a time, with her head bowed and her eyes upon the ground. Then she looked up and said, “I do not know where Kansas is…”
- `oz/en/c04#001.03` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”
- `oz/en/c12#005.03` “Again the eyes looked at her sharply, and they saw she was telling the truth. Then Oz asked, “What do you wish me to do?”  “Send me back to Kansas, where my Aun…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 14  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c03#004.04` “The Witch of the North seemed to think for a time, with her head bowed and her eyes upon the ground. Then she looked up and said, “I do not know where Kansas is…”
- `oz/en/c13#009.04` “Now the Wicked Witch had a great longing to have for her own the Silver Shoes which the girl always wore. Her bees and her crows and her wolves were lying in he…”
- `oz/en/c04#001.03` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 21, ru 15, sv 13  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#018.01` “Mowgli, who had been trained under the Law of the Jungle, did not like or understand this kind of life. The monkeys dragged him into the Cold Lairs late in the …”
- `jungle-book/en/c03#027.02` “Baloo and Bagheera stood still as stone, growling in their throats, their neck hair bristling, and Mowgli watched and wondered.  “Bandar-log,” said the voice of…”
- `jungle-book/en/c03#007.01` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 50, ru 54, sv 55  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c12#002.02` ““Have you seen Oz?”  “Oh, no,” returned the soldier; “I have never seen him. But I spoke to him as he sat behind his screen and gave him your message. He said h…”
- `oz/en/c09#003.01` “The Lion and the Woodman both shook their heads, for they did not know. So they sat down upon the bank and gazed wistfully at the Scarecrow until a Stork flew b…”
- `oz/en/c20#001.03` “Chapter XIX. Attacked by the Fighting Trees  The next morning Dorothy kissed the pretty green girl good-bye, and they all shook hands with the soldier with the …”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.17, baseline 0.33 (−0.17); first hit: en 18, ru 15, sv 2  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c06#003.02` ““True,” the Tin Woodman returned. “So, if you will allow me to join your party, I will also go to the Emerald City and ask Oz to help me.”  “Come along,” said t…”
- `oz/en/c13#004.01` “The bees came and found no one but the Woodman to sting, so they flew at him and broke off all their stings against the tin, without hurting the Woodman at all.…”
- `oz/en/c13#002.04` “Now the Wicked Witch of the West had but one eye, yet that was as powerful as a telescope, and could see everywhere. So, as she sat in the door of her castle, s…”

**alice-014** (fact) Why did the Pigeon take Alice for a serpent?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 13  
Evidence: “her neck would bend about easily in any direction, like a serpent” · “I have tasted eggs, certainly”  
Top 3 (en):

- `alice/en/c05#005.03` ““I’m not a serpent!” said Alice indignantly. “Let me alone!”  “Serpent, I say again!” repeated the Pigeon, but in a more subdued tone, and added with a kind of …”
- `alice/en/c05#006.01` “This was such a new idea to Alice, that she was quite silent for a minute or two, which gave the Pigeon the opportunity of adding, “You’re looking for eggs, I k…”
- `alice/en/c05#004.05` “Alice remained looking thoughtfully at the mushroom for a minute, trying to make out which were the two sides of it; and as it was perfectly round, she found th…”

### Largest losses of `parent-child-128-1024` against `fixed-512`

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 14, ru 10, sv 12  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c03#002.05` ““No, but I am their friend, although I live in the land of the North. When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, a…”
- `oz/en/c16#002.03` ““You’ve had plenty of time already,” said the Tin Woodman angrily.  “We shan’t wait a day longer,” said the Scarecrow.  “You must keep your promises to us!” exc…”
- `oz/en/c16#001.07` “Chapter XV. The Discovery of Oz, the Terrible  The four travelers walked up to the great gate of Emerald City and rang the bell. After ringing several times, it…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 15  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c13#005.03` “This made Dorothy so very angry that she picked up the bucket of water that stood near and dashed it over the Witch, wetting her from head to foot.  Instantly t…”
- `oz/en/c13#004.08` “With Dorothy hard at work, the Witch thought she would go into the courtyard and harness the Cowardly Lion like a horse; it would amuse her, she was sure, to ma…”
- `oz/en/c03#002.07` ““No, but I am their friend, although I live in the land of the North. When they saw the Witch of the East was dead the Munchkins sent a swift messenger to me, a…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 11, ru 14, sv 18  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c09#002.01` “The Lion and the Woodman both shook their heads, for they did not know. So they sat down upon the bank and gazed wistfully at the Scarecrow until a Stork flew b…”
- `oz/en/c20#001.03` “Chapter XIX. Attacked by the Fighting Trees  The next morning Dorothy kissed the pretty green girl good-bye, and they all shook hands with the soldier with the …”
- `oz/en/c03#003.05` “Dorothy began to sob at this, for she felt lonely among all these strange people. Her tears seemed to grieve the kind-hearted Munchkins, for they immediately to…”

### Largest losses of `semantic-p95` against `fixed-512`

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 28, ru 30, sv 24  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#003` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#029` “Of course it was not all done at once, for the seals are not very clever, and they need a long time to turn things over in their minds, but year after year more…”
- `jungle-book/en/c07#021` “Yet as he pulled out against the gale he could see that even there had once been a seal nursery. And it was so in all the other islands that he visited.  Limmer…”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 18, sv 66  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#005` “(Alice had been to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathi…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 19, ru 33, sv 10  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#005` “Then the Queen hurriedly gave her people the order to start, for she feared if the mice stayed among the poppies too long they also would fall asleep.  At first…”
- `oz/en/c09#007` ““What shall we do?” asked the Tin Woodman.  “If we leave her here she will die,” said the Lion. “The smell of the flowers is killing us all. I myself can scarce…”
- `oz/en/c11#001` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 14, ru 18, sv 9  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c11#002` “How strange it all is! But, comrades, what shall we do now?”  “We must journey on until we find the road of yellow brick again,” said Dorothy, “and then we can …”
- `oz/en/c22#001` “Chapter XXI. The Lion Becomes the King of Beasts  After climbing down from the china wall the travelers found themselves in a disagreeable country, full of bogs…”
- `oz/en/c12#001` “Chapter XI. The Wonderful City of Oz  Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the w…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 10, sv 13  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c16#004` “Promptly at nine o’clock the next morning the green-whiskered soldier came to them, and four minutes later they all went into the Throne Room of the Great Oz.  …”
- `oz/en/c11#004` “He sits day after day in the great Throne Room of his Palace, and even those who wait upon him do not see him face to face.”  “What is he like?” asked the girl.…”
- `oz/en/c16#005` “As it fell with a crash they looked that way, and the next moment all of them were filled with wonder. For they saw, standing in just the spot the screen had hi…”

**jungle-book-007** (fact) Why did the villagers drive Mowgli away with stones after he killed Shere Khan?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 22, ru 20, sv 22  
Evidence: ““Sorcerer! Wolf’s brat! Jungle demon!”  
Top 3 (en):

- `jungle-book/en/c05#010` “Mowgli drove them on to the edge of the plain where the Waingunga came out of the jungle; then he dropped from Rama’s neck, trotted off to a bamboo clump, and f…”
- `jungle-book/en/c05#019` “Akela and Gray Brother ran to and fro nipping the buffaloes’ legs, and though the herd wheeled once to charge up the ravine again, Mowgli managed to turn Rama, …”
- `jungle-book/en/c05#011` “Then they sing long, long songs with odd native quavers at the end of them, and the day seems longer than most people’s whole lives, and perhaps they make a mud…”

**alice-024** (aggregation) What was used for the balls, the mallets and the arches in the Queen's croquet game?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 3, sv 45  
Evidence: “the balls were live hedgehogs” · “the soldiers had to double themselves up and to stand on their hands and feet”  
Top 3 (en):

- `alice/en/c08#001` “Chapter VIII. The Queen’s Croquet-Ground”
- `alice/en/c09#004` ““I’m glad they don’t give birthday presents like that!” But she did not venture to say it out loud.  “Thinking again?” the Duchess asked, with another dig of he…”
- `alice/en/c08#006` “The soldiers were silent, and looked at Alice, as the question was evidently meant for her.  “Yes!” shouted Alice.  “Come on, then!” roared the Queen, and Alice…”

**jungle-book-022** (paraphrase) What tells the cavalry horse that he is safe during a charge?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 30  
Evidence: “I can see Dick’s lance to the right of my right eye”  
Top 3 (en):

- `jungle-book/en/c13#011` ““You must,” said the troop horse. “If you don’t trust your man, you may as well run away at once. That’s what some of our horses do, and I don’t blame them. As …”
- `jungle-book/en/c13#012` “I wish I could show you our business. It’s beautiful. Why, it took me three years to find out what the men were driving at. The science of the thing is never to…”
- `jungle-book/en/c13#010` ““That’s all very well in camp,” said Billy. “I’m not above stampeding myself, for the fun of the thing, when I haven’t been out for a day or two. But what do yo…”

**jungle-book-045** (cross-book) Who is the snake that hypnotises monkeys with a dance?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 7, sv 85  
Evidence: “the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#037` “Then he began making loops and figures of eight with his body, and soft, oozy triangles that melted into squares and five-sided figures, and coiled mounds, neve…”
- `jungle-book/en/c09#012` “Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swaying motion that he had inherited from his family. It looks very fun…”
- `jungle-book/en/c03#036` “Have a care, manling, that I do not mistake thee for a monkey some twilight when I have newly changed my coat.”  “We be one blood, thou and I,” Mowgli answered.…”

**oz-013** (fact) Why could the Winged Monkeys not carry Dorothy home to Kansas?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 1, sv 85  
Evidence: “We belong to this country alone, and cannot leave it”  
Top 3 (en):

- `oz/en/c23#003` “Dorothy ran down and helped the Scarecrow to his feet, and the Lion came up to her, feeling rather bruised and sore, and said, “It is useless to fight people wi…”
- `oz/en/c13#009` “Then, with a great deal of chattering and noise, the Winged Monkeys flew away to the place where Dorothy and her friends were walking.  Some of the Monkeys seiz…”
- `oz/en/c19#003` “The morning after the balloon had gone up with Oz, the four travelers met in the Throne Room and talked matters over. The Scarecrow sat in the big throne and th…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 579 | 579 | 0 | 0 | local | 0.0 s |
| `fixed-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 868 | 868 | 0 | 0 | local | 0.0 s |
| `sentence-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 932 | 932 | 0 | 0 | local | 0.0 s |
| `sentence-pack-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 598 | 598 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,001 | 1,001 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 616 | 616 | 0 | 0 | local | 0.0 s |
| `paragraph-64-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,652 | 1,652 | 0 | 0 | local | 0.0 s |
| `sentence-window-1` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 6,912 | 6,912 | 0 | 0 | local | 0.0 s |
| `sentence-window-2` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 6,912 | 6,912 | 0 | 0 | local | 0.0 s |
| `parent-child-128-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,776 | 1,776 | 0 | 0 | local | 0.0 s |
| `parent-child-128-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,689 | 1,689 | 0 | 0 | local | 0.0 s |
| `semantic-p95` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 7,353 | 7,353 | 0 | 0 | local | 0.0 s |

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

Confirmation on test (80 answerable questions × en/ru/sv); nothing was chosen on these numbers.

- Every strategy with chunks of 256–512 tokens beats `fixed-512` at recall@B2000: `paragraph-pack-256` +0.10
  [+0.04, +0.16], `parent-child-128-512` +0.09 [+0.03, +0.17], `sentence-pack-256` +0.09 [+0.03, +0.15],
  `sentence-pack-512` +0.08, `paragraph-pack-512` +0.07; `paragraph-64-512` is best at both budgets (B1000 0.63,
  B2000 0.73) but worst of the packing strategies at recall@10 (0.66).
- Structure versus size: at 256 tokens, `paragraph-pack` − `fixed` is +0.08 [+0.00, +0.16] at B1000 and +0.05
  [−0.01, +0.11] at B2000: a few points, at the edge of the interval (hypothesis "a few points": met at B1000).
- `parent-child-128-1024` is best at recall@k (recall@10 0.88, full@10 0.86) but not at a budget (B2000 0.66): its
  parents are big (hypothesis "best at recall@2000": refuted).
- `sentence-window` is worst (B2000 0.57–0.59, MRR 0.35–0.39); `semantic` is equal to `sentence-pack-512` and does not
  justify its cost (hypothesis met).
