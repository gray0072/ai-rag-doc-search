# EXP-03 — sizes-test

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
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.5 s | embed 0.11 / 0.23 ms, search 0.34 / 0.46 ms |
| `fixed-128` | dense | fixed-128 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,181 | 1 / 125 / 130 | 1,181 / 147,967 | 0.3 s | embed 0.12 / 0.25 ms, search 1.12 / 1.63 ms |
| `fixed-256-o51` | dense | fixed-256-o51 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 731 | 52 / 250 / 258 | 731 / 182,595 | 0.2 s | embed 0.14 / 0.31 ms, search 0.72 / 1.40 ms |
| `paragraph-pack-128` | dense | paragraph-pack-128 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,591 | 6 / 93 / 215 | 1,591 / 147,825 | 0.8 s | embed 0.27 / 0.44 ms, search 0.66 / 3.42 ms |
| `paragraph-pack-256` | dense | paragraph-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 734 / 147,840 | 0.2 s | embed 0.18 / 0.28 ms, search 0.16 / 0.22 ms |
| `paragraph-pack-256-o1` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | embed 0.14 / 0.22 ms, search 0.19 / 0.25 ms |
| `parent-child-128-256` | dense | parent-child-128-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 1,621 / 147,807 | 0.4 s | embed 0.21 / 0.37 ms, search 0.87 / 1.29 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | **0.67 [0.59, 0.75]** | **0.76 [0.68, 0.83]** | **0.71 [0.62, 0.79]** | 0.41 [0.33, 0.51] | 0.59 [0.50, 0.67] | 0.53 [0.46, 0.61] | 4,757 |
| `fixed-128` | 0.50 [0.41, 0.59] | 0.60 [0.51, 0.68] | 0.54 [0.45, 0.63] | 0.53 [0.45, 0.62] | 0.66 [0.58, 0.73] | 0.40 [0.34, 0.48] | 1,260 |
| `fixed-256-o51` | 0.67 [0.58, 0.75] | 0.72 [0.63, 0.80] | 0.66 [0.56, 0.75] | 0.60 [0.51, 0.68] | 0.70 [0.62, 0.78] | 0.54 [0.46, 0.61] | 2,503 |
| `paragraph-pack-128` | 0.57 [0.48, 0.65] | 0.67 [0.59, 0.75] | 0.60 [0.50, 0.69] | **0.66 [0.58, 0.74]** | **0.75 [0.68, 0.82]** | 0.51 [0.43, 0.60] | 979 |
| `paragraph-pack-256` | 0.62 [0.53, 0.70] | 0.70 [0.61, 0.78] | 0.65 [0.55, 0.74] | 0.61 [0.52, 0.69] | 0.68 [0.60, 0.76] | 0.50 [0.42, 0.58] | 2,060 |
| `paragraph-pack-256-o1` | 0.65 [0.57, 0.73] | 0.73 [0.65, 0.80] | 0.68 [0.59, 0.77] | 0.64 [0.56, 0.71] | 0.71 [0.63, 0.78] | **0.55 [0.48, 0.63]** | 2,053 |
| `parent-child-128-256` | 0.59 [0.50, 0.68] | 0.66 [0.58, 0.75] | 0.60 [0.51, 0.70] | 0.56 [0.47, 0.65] | 0.66 [0.57, 0.74] | 0.54 [0.46, 0.62] | 2,115 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.38 | 0.56 | 0.67 | 0.76 | 0.84 | 0.36 | 0.54 | 0.63 | 0.71 | 0.81 | 0.05 | 0.41 | 0.52 | 0.59 | 0.69 | 0.74 | 0.53 | 468 | 1,419 | 2,375 | 4,757 | 9,525 | 0.006 |
| `fixed-128` | 0.23 | 0.42 | 0.50 | 0.60 | 0.70 | 0.19 | 0.36 | 0.44 | 0.54 | 0.63 | 0.43 | 0.53 | 0.61 | 0.66 | 0.71 | 0.77 | 0.40 | 126 | 378 | 629 | 1,260 | 2,522 | 0.006 |
| `fixed-256-o51` | 0.36 | 0.57 | 0.67 | 0.72 | 0.80 | 0.32 | 0.54 | 0.62 | 0.66 | 0.75 | 0.37 | 0.60 | 0.68 | 0.70 | 0.74 | 0.77 | 0.54 | 252 | 750 | 1,249 | 2,503 | 5,004 | 0.007 |
| `paragraph-pack-128` | 0.35 | 0.51 | 0.57 | 0.67 | 0.74 | 0.32 | 0.46 | 0.51 | 0.60 | 0.67 | 0.56 | 0.66 | 0.73 | 0.75 | 0.80 | 0.82 | 0.51 | 97 | 290 | 483 | 979 | 1,960 | 0.007 |
| `paragraph-pack-256` | 0.33 | 0.51 | 0.62 | 0.70 | 0.76 | 0.29 | 0.46 | 0.57 | 0.65 | 0.70 | 0.46 | 0.61 | 0.65 | 0.68 | 0.72 | 0.76 | 0.50 | 211 | 618 | 1,028 | 2,060 | 4,110 | 0.006 |
| `paragraph-pack-256-o1` | 0.39 | 0.57 | 0.65 | 0.73 | 0.78 | 0.35 | 0.52 | 0.60 | 0.68 | 0.73 | 0.51 | 0.64 | 0.67 | 0.71 | 0.75 | 0.77 | 0.55 | 209 | 616 | 1,031 | 2,053 | 4,109 | 0.006 |
| `parent-child-128-256` | 0.40 | 0.52 | 0.59 | 0.66 | 0.75 | 0.36 | 0.47 | 0.53 | 0.60 | 0.70 | 0.48 | 0.56 | 0.62 | 0.66 | 0.71 | 0.75 | 0.54 | 217 | 641 | 1,061 | 2,115 | 4,207 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.05 | 0.41 | 0.52 | 0.59 | 0.69 | 0.74 | ≈ 4 |
| `fixed-128` | 0.43 | 0.53 | 0.61 | 0.66 | 0.71 | 0.77 | ≈ 16 |
| `fixed-256-o51` | 0.37 | 0.60 | 0.68 | 0.70 | 0.74 | 0.77 | ≈ 8 |
| `paragraph-pack-128` | **0.56** | **0.66** | **0.73** | **0.75** | **0.80** | **0.82** | ≈ 22 |
| `paragraph-pack-256` | 0.46 | 0.61 | 0.65 | 0.68 | 0.72 | 0.76 | ≈ 10 |
| `paragraph-pack-256-o1` | 0.51 | 0.64 | 0.67 | 0.71 | 0.75 | 0.77 | ≈ 10 |
| `parent-child-128-256` | 0.48 | 0.56 | 0.62 | 0.66 | 0.71 | 0.75 | ≈ 10 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `fixed-128` | -0.18 [-0.26, -0.10] worse | -0.16 [-0.23, -0.10] worse | -0.17 [-0.25, -0.10] worse | +0.12 [+0.04, +0.20] better | +0.07 [-0.01, +0.15] no difference | -0.13 [-0.19, -0.06] worse |
| `fixed-256-o51` | 0.00 [-0.07, +0.07] no difference | -0.04 [-0.11, +0.02] no difference | -0.05 [-0.12, +0.03] no difference | +0.18 [+0.10, +0.26] better | +0.11 [+0.05, +0.19] better | 0.00 [-0.06, +0.06] no difference |
| `paragraph-pack-128` | -0.10 [-0.18, -0.02] worse | -0.09 [-0.17, -0.01] worse | -0.10 [-0.19, -0.02] worse | +0.25 [+0.15, +0.34] better | +0.16 [+0.09, +0.24] better | -0.02 [-0.11, +0.07] no difference |
| `paragraph-pack-256` | -0.05 [-0.13, +0.02] no difference | -0.06 [-0.13, 0.00] no difference | -0.06 [-0.14, +0.01] no difference | +0.19 [+0.11, +0.27] better | +0.10 [+0.04, +0.16] better | -0.03 [-0.10, +0.04] no difference |
| `paragraph-pack-256-o1` | -0.02 [-0.09, +0.05] no difference | -0.03 [-0.10, +0.04] no difference | -0.03 [-0.10, +0.05] no difference | +0.22 [+0.13, +0.31] better | +0.12 [+0.05, +0.20] better | +0.02 [-0.05, +0.09] no difference |
| `parent-child-128-256` | -0.08 [-0.16, -0.01] worse | -0.10 [-0.17, -0.03] worse | -0.10 [-0.18, -0.03] worse | +0.15 [+0.05, +0.24] better | +0.07 [+0.01, +0.14] better | 0.00 [-0.07, +0.08] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.73 [0.64, 0.82] | 0.82 [0.74, 0.89] | 0.76 [0.66, 0.85] | 0.48 [0.37, 0.58] | 0.71 [0.61, 0.81] | 0.60 [0.52, 0.68] |
| `fixed-512` | ru | 0.76 [0.66, 0.84] | 0.79 [0.70, 0.87] | 0.75 [0.65, 0.84] | 0.47 [0.36, 0.58] | 0.64 [0.53, 0.74] | 0.58 [0.49, 0.68] |
| `fixed-512` | sv | 0.52 [0.41, 0.63] | 0.67 [0.56, 0.77] | 0.61 [0.50, 0.73] | 0.30 [0.21, 0.40] | 0.42 [0.32, 0.53] | 0.41 [0.33, 0.51] |
| `fixed-128` | en | 0.58 [0.48, 0.68] | 0.72 [0.62, 0.80] | 0.66 [0.56, 0.76] | 0.65 [0.55, 0.75] | 0.77 [0.69, 0.85] | 0.48 [0.40, 0.58] |
| `fixed-128` | ru | 0.51 [0.40, 0.61] | 0.62 [0.53, 0.72] | 0.55 [0.44, 0.65] | 0.53 [0.42, 0.63] | 0.69 [0.60, 0.78] | 0.42 [0.34, 0.52] |
| `fixed-128` | sv | 0.40 [0.31, 0.50] | 0.46 [0.36, 0.56] | 0.40 [0.30, 0.50] | 0.42 [0.32, 0.52] | 0.51 [0.41, 0.60] | 0.31 [0.23, 0.40] |
| `fixed-256-o51` | en | 0.74 [0.64, 0.83] | 0.80 [0.71, 0.88] | 0.75 [0.64, 0.85] | 0.69 [0.59, 0.79] | 0.78 [0.69, 0.86] | 0.61 [0.53, 0.70] |
| `fixed-256-o51` | ru | 0.72 [0.62, 0.81] | 0.74 [0.65, 0.83] | 0.69 [0.59, 0.79] | 0.63 [0.52, 0.73] | 0.74 [0.65, 0.83] | 0.56 [0.48, 0.65] |
| `fixed-256-o51` | sv | 0.55 [0.44, 0.65] | 0.60 [0.49, 0.71] | 0.55 [0.44, 0.65] | 0.48 [0.36, 0.58] | 0.58 [0.47, 0.68] | 0.43 [0.34, 0.52] |
| `paragraph-pack-128` | en | 0.65 [0.55, 0.75] | 0.75 [0.66, 0.84] | 0.69 [0.59, 0.79] | 0.75 [0.66, 0.84] | 0.85 [0.78, 0.91] | 0.60 [0.51, 0.69] |
| `paragraph-pack-128` | ru | 0.62 [0.52, 0.71] | 0.70 [0.61, 0.79] | 0.63 [0.51, 0.73] | 0.70 [0.61, 0.79] | 0.78 [0.69, 0.86] | 0.54 [0.45, 0.63] |
| `paragraph-pack-128` | sv | 0.45 [0.35, 0.55] | 0.56 [0.46, 0.66] | 0.50 [0.39, 0.60] | 0.54 [0.44, 0.64] | 0.63 [0.52, 0.72] | 0.40 [0.31, 0.49] |
| `paragraph-pack-256` | en | 0.71 [0.61, 0.80] | 0.79 [0.71, 0.88] | 0.75 [0.65, 0.84] | 0.69 [0.59, 0.78] | 0.77 [0.68, 0.85] | 0.59 [0.50, 0.68] |
| `paragraph-pack-256` | ru | 0.68 [0.58, 0.78] | 0.75 [0.66, 0.84] | 0.70 [0.60, 0.80] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.52 [0.44, 0.62] |
| `paragraph-pack-256` | sv | 0.48 [0.38, 0.58] | 0.55 [0.44, 0.65] | 0.49 [0.38, 0.60] | 0.48 [0.37, 0.58] | 0.55 [0.44, 0.65] | 0.39 [0.30, 0.48] |
| `paragraph-pack-256-o1` | en | 0.73 [0.64, 0.82] | 0.79 [0.70, 0.87] | 0.75 [0.64, 0.85] | 0.73 [0.64, 0.81] | 0.78 [0.69, 0.86] | 0.63 [0.56, 0.72] |
| `paragraph-pack-256-o1` | ru | 0.71 [0.61, 0.80] | 0.79 [0.70, 0.87] | 0.74 [0.64, 0.84] | 0.67 [0.57, 0.77] | 0.77 [0.69, 0.85] | 0.58 [0.50, 0.67] |
| `paragraph-pack-256-o1` | sv | 0.51 [0.41, 0.61] | 0.61 [0.50, 0.70] | 0.56 [0.45, 0.66] | 0.51 [0.41, 0.61] | 0.58 [0.47, 0.68] | 0.44 [0.34, 0.53] |
| `parent-child-128-256` | en | 0.67 [0.57, 0.76] | 0.75 [0.66, 0.84] | 0.70 [0.60, 0.80] | 0.64 [0.54, 0.73] | 0.74 [0.65, 0.83] | 0.60 [0.52, 0.69] |
| `parent-child-128-256` | ru | 0.64 [0.54, 0.74] | 0.70 [0.60, 0.80] | 0.65 [0.54, 0.76] | 0.60 [0.50, 0.70] | 0.70 [0.60, 0.80] | 0.57 [0.48, 0.67] |
| `parent-child-128-256` | sv | 0.46 [0.35, 0.57] | 0.53 [0.43, 0.63] | 0.46 [0.36, 0.58] | 0.45 [0.35, 0.56] | 0.53 [0.43, 0.63] | 0.43 [0.34, 0.53] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.61, 0.88] | 0.77 [0.62, 0.90] | 0.65 [0.46, 0.83] | 0.83 [0.67, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `fixed-128` | 0.55 [0.42, 0.69] | 0.69 [0.51, 0.85] | 0.46 [0.27, 0.65] | 0.59 [0.35, 0.83] | 0.70 [0.44, 0.93] | 0.92 [0.75, 1.00] |
| `fixed-256-o51` | 0.77 [0.63, 0.89] | 0.67 [0.46, 0.85] | 0.56 [0.34, 0.76] | 0.67 [0.48, 0.85] | 0.74 [0.48, 0.93] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.72 [0.58, 0.85] | 0.79 [0.64, 0.92] | 0.44 [0.27, 0.62] | 0.56 [0.39, 0.72] | 0.70 [0.41, 0.93] | 0.83 [0.67, 1.00] |
| `paragraph-pack-256` | 0.72 [0.59, 0.85] | 0.64 [0.46, 0.82] | 0.56 [0.37, 0.74] | 0.63 [0.39, 0.85] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256-o1` | 0.80 [0.70, 0.91] | 0.67 [0.49, 0.85] | 0.55 [0.34, 0.74] | 0.61 [0.37, 0.83] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.71 [0.57, 0.84] | 0.62 [0.44, 0.79] | 0.53 [0.33, 0.73] | 0.57 [0.35, 0.78] | 0.74 [0.44, 0.96] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.73 [0.59, 0.86] | 0.77 [0.62, 0.90] | 0.46 [0.21, 0.72] | 0.74 [0.48, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `fixed-128` | 0.50 [0.35, 0.65] | 0.69 [0.51, 0.85] | 0.28 [0.10, 0.51] | 0.48 [0.19, 0.78] | 0.70 [0.44, 0.93] | 0.92 [0.75, 1.00] |
| `fixed-256-o51` | 0.76 [0.61, 0.88] | 0.67 [0.46, 0.85] | 0.36 [0.15, 0.59] | 0.52 [0.26, 0.78] | 0.74 [0.48, 0.93] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.71 [0.57, 0.83] | 0.79 [0.64, 0.92] | 0.23 [0.05, 0.44] | 0.30 [0.07, 0.56] | 0.70 [0.41, 0.93] | 0.83 [0.67, 1.00] |
| `paragraph-pack-256` | 0.72 [0.58, 0.84] | 0.64 [0.46, 0.82] | 0.36 [0.15, 0.59] | 0.48 [0.19, 0.78] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256-o1` | 0.80 [0.70, 0.91] | 0.67 [0.49, 0.85] | 0.38 [0.15, 0.62] | 0.44 [0.19, 0.74] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.71 [0.56, 0.83] | 0.62 [0.44, 0.79] | 0.33 [0.13, 0.59] | 0.37 [0.11, 0.67] | 0.74 [0.44, 0.96] | 0.83 [0.50, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.78 [0.64, 0.92] | 0.92 [0.77, 1.00] | 0.74 [0.56, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `fixed-128` | 0.66 [0.50, 0.81] | 0.92 [0.77, 1.00] | 0.52 [0.29, 0.74] | 0.61 [0.33, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `fixed-256-o51` | 0.86 [0.73, 0.97] | 0.85 [0.62, 1.00] | 0.60 [0.35, 0.82] | 0.61 [0.33, 0.83] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.78 [0.63, 0.91] | 1.00 [1.00, 1.00] | 0.56 [0.38, 0.75] | 0.56 [0.33, 0.78] | 0.78 [0.44, 1.00] | 0.75 [0.25, 1.00] |
| `paragraph-pack-256` | 0.81 [0.69, 0.94] | 0.85 [0.62, 1.00] | 0.65 [0.44, 0.85] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256-o1` | 0.84 [0.72, 0.97] | 0.85 [0.62, 1.00] | 0.60 [0.37, 0.82] | 0.61 [0.33, 0.83] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.81 [0.69, 0.94] | 0.77 [0.54, 1.00] | 0.59 [0.37, 0.80] | 0.61 [0.33, 0.83] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.80 [0.66, 0.94] | 0.85 [0.62, 1.00] | 0.62 [0.40, 0.85] | 0.83 [0.61, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `fixed-128` | 0.61 [0.45, 0.75] | 0.62 [0.38, 0.85] | 0.53 [0.31, 0.74] | 0.72 [0.50, 0.94] | 0.67 [0.33, 0.89] | 0.75 [0.25, 1.00] |
| `fixed-256-o51` | 0.80 [0.64, 0.92] | 0.69 [0.46, 0.92] | 0.62 [0.41, 0.81] | 0.78 [0.56, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.80 [0.66, 0.92] | 0.77 [0.54, 1.00] | 0.46 [0.26, 0.67] | 0.61 [0.39, 0.78] | 0.67 [0.33, 0.89] | 0.75 [0.25, 1.00] |
| `paragraph-pack-256` | 0.78 [0.63, 0.91] | 0.69 [0.46, 0.92] | 0.62 [0.41, 0.81] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256-o1` | 0.88 [0.75, 0.97] | 0.69 [0.46, 0.92] | 0.61 [0.41, 0.81] | 0.67 [0.39, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.78 [0.63, 0.94] | 0.62 [0.31, 0.85] | 0.58 [0.37, 0.79] | 0.61 [0.33, 0.83] | 0.78 [0.44, 1.00] | 0.75 [0.25, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.67 [0.52, 0.83] | 0.54 [0.31, 0.77] | 0.60 [0.37, 0.80] | 0.78 [0.56, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `fixed-128` | 0.39 [0.23, 0.55] | 0.54 [0.31, 0.77] | 0.32 [0.13, 0.53] | 0.44 [0.17, 0.72] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] |
| `fixed-256-o51` | 0.66 [0.50, 0.81] | 0.46 [0.23, 0.69] | 0.45 [0.23, 0.69] | 0.61 [0.39, 0.89] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.58 [0.41, 0.75] | 0.62 [0.38, 0.85] | 0.30 [0.11, 0.51] | 0.50 [0.28, 0.72] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256` | 0.58 [0.41, 0.75] | 0.38 [0.15, 0.62] | 0.41 [0.19, 0.65] | 0.56 [0.33, 0.78] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `paragraph-pack-256-o1` | 0.69 [0.53, 0.84] | 0.46 [0.23, 0.69] | 0.42 [0.19, 0.67] | 0.56 [0.33, 0.78] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.55 [0.38, 0.72] | 0.46 [0.23, 0.69] | 0.42 [0.21, 0.66] | 0.50 [0.28, 0.72] | 0.67 [0.33, 0.89] | 0.75 [0.25, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.45 [0.29, 0.60] | 0.36 [0.15, 0.59] | 0.35 [0.14, 0.56] | 0.28 [0.06, 0.56] | 0.48 [0.22, 0.78] | 0.67 [0.25, 1.00] |
| `fixed-128` | 0.49 [0.35, 0.64] | 0.51 [0.31, 0.72] | 0.42 [0.24, 0.62] | 0.54 [0.28, 0.80] | 0.70 [0.44, 0.93] | 0.83 [0.67, 1.00] |
| `fixed-256-o51` | 0.67 [0.53, 0.79] | 0.54 [0.36, 0.72] | 0.41 [0.23, 0.61] | 0.50 [0.28, 0.72] | 0.70 [0.41, 0.93] | 0.83 [0.67, 1.00] |
| `paragraph-pack-128` | 0.71 [0.57, 0.83] | 0.79 [0.64, 0.92] | 0.43 [0.26, 0.62] | 0.54 [0.35, 0.72] | 0.70 [0.41, 0.93] | 0.83 [0.67, 1.00] |
| `paragraph-pack-256` | 0.66 [0.53, 0.80] | 0.54 [0.33, 0.74] | 0.45 [0.25, 0.64] | 0.52 [0.31, 0.72] | 0.74 [0.48, 0.93] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256-o1` | 0.70 [0.56, 0.83] | 0.62 [0.41, 0.79] | 0.46 [0.28, 0.64] | 0.50 [0.30, 0.70] | 0.78 [0.52, 0.96] | 0.75 [0.50, 1.00] |
| `parent-child-128-256` | 0.61 [0.46, 0.74] | 0.51 [0.31, 0.72] | 0.41 [0.23, 0.60] | 0.52 [0.31, 0.72] | 0.70 [0.41, 0.93] | 0.67 [0.25, 1.00] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.64 [0.49, 0.76] | 0.51 [0.33, 0.69] | 0.42 [0.21, 0.64] | 0.57 [0.33, 0.78] | 0.74 [0.48, 0.93] | 0.67 [0.25, 1.00] |
| `fixed-128` | 0.58 [0.45, 0.71] | 0.74 [0.56, 0.90] | 0.55 [0.36, 0.72] | 0.70 [0.46, 0.93] | 0.74 [0.52, 0.93] | 1.00 [1.00, 1.00] |
| `fixed-256-o51` | 0.76 [0.63, 0.86] | 0.64 [0.44, 0.85] | 0.54 [0.33, 0.74] | 0.63 [0.44, 0.81] | 0.74 [0.48, 0.93] | 1.00 [1.00, 1.00] |
| `paragraph-pack-128` | 0.80 [0.68, 0.91] | 0.82 [0.69, 0.92] | 0.55 [0.38, 0.72] | 0.69 [0.54, 0.85] | 0.78 [0.52, 0.96] | 0.92 [0.75, 1.00] |
| `paragraph-pack-256` | 0.72 [0.59, 0.85] | 0.62 [0.44, 0.79] | 0.54 [0.34, 0.73] | 0.61 [0.37, 0.83] | 0.81 [0.59, 0.96] | 0.92 [0.75, 1.00] |
| `paragraph-pack-256-o1` | 0.77 [0.66, 0.88] | 0.64 [0.44, 0.85] | 0.54 [0.34, 0.73] | 0.59 [0.37, 0.80] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `parent-child-128-256` | 0.71 [0.57, 0.84] | 0.62 [0.44, 0.79] | 0.52 [0.33, 0.72] | 0.56 [0.35, 0.76] | 0.74 [0.44, 0.96] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.77 [0.66, 0.88] | 0.83 [0.71, 0.91] | 0.67 [0.51, 0.83] |
| `fixed-128` | 0.63 [0.49, 0.75] | 0.75 [0.62, 0.85] | 0.40 [0.26, 0.55] |
| `fixed-256-o51` | 0.74 [0.62, 0.86] | 0.81 [0.72, 0.89] | 0.58 [0.42, 0.74] |
| `paragraph-pack-128` | 0.73 [0.62, 0.83] | 0.67 [0.53, 0.78] | 0.59 [0.43, 0.75] |
| `paragraph-pack-256` | 0.69 [0.55, 0.82] | 0.80 [0.69, 0.88] | 0.59 [0.45, 0.74] |
| `paragraph-pack-256-o1` | 0.74 [0.62, 0.86] | 0.84 [0.76, 0.90] | 0.59 [0.44, 0.73] |
| `parent-child-128-256` | 0.66 [0.52, 0.79] | 0.74 [0.62, 0.85] | 0.58 [0.42, 0.74] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.43 [0.28, 0.59] | 0.54 [0.40, 0.67] | 0.27 [0.12, 0.42] |
| `fixed-128` | 0.60 [0.45, 0.74] | 0.67 [0.53, 0.78] | 0.29 [0.16, 0.44] |
| `fixed-256-o51` | 0.64 [0.52, 0.76] | 0.68 [0.57, 0.78] | 0.44 [0.28, 0.62] |
| `paragraph-pack-128` | 0.71 [0.60, 0.82] | 0.67 [0.53, 0.78] | 0.59 [0.42, 0.75] |
| `paragraph-pack-256` | 0.62 [0.48, 0.75] | 0.72 [0.61, 0.82] | 0.47 [0.30, 0.64] |
| `paragraph-pack-256-o1` | 0.68 [0.56, 0.81] | 0.75 [0.67, 0.83] | 0.45 [0.29, 0.62] |
| `parent-child-128-256` | 0.58 [0.43, 0.71] | 0.65 [0.53, 0.76] | 0.45 [0.29, 0.64] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `fixed-512` | 0.56 [0.43, 0.70] | 0.72 [0.60, 0.82] | 0.49 [0.33, 0.64] |
| `fixed-128` | 0.67 [0.54, 0.80] | 0.78 [0.66, 0.87] | 0.50 [0.34, 0.65] |
| `fixed-256-o51` | 0.73 [0.60, 0.85] | 0.81 [0.72, 0.89] | 0.55 [0.37, 0.71] |
| `paragraph-pack-128` | 0.80 [0.71, 0.90] | 0.77 [0.68, 0.85] | 0.66 [0.51, 0.82] |
| `paragraph-pack-256` | 0.68 [0.54, 0.81] | 0.80 [0.69, 0.88] | 0.57 [0.42, 0.72] |
| `paragraph-pack-256-o1` | 0.73 [0.60, 0.85] | 0.83 [0.76, 0.90] | 0.55 [0.39, 0.70] |
| `parent-child-128-256` | 0.66 [0.51, 0.79] | 0.74 [0.61, 0.84] | 0.58 [0.42, 0.74] |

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

### Largest losses of `fixed-128` against `fixed-512`

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 63, sv 23  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#003` “come in the summer months by hundreds and hundreds of thousands out of the cold gray sea. For Novastoshnah Beach has the finest accommodation for seals of any p…”
- `jungle-book/en/c07#005` “chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty or fifty thousand oth…”
- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 34, ru 20, sv 40  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#016` “go, and just under him whizzed by the head of Nagaina, Nag’s wicked wife. She had crept up behind him as he was talking, to make an end of him. He heard her sav…”
- `jungle-book/en/c09#031` “I can, and come away quietly. Then the bungalow will be empty, and Rikki-tikki will go.”  Rikki-tikki tingled all over with rage and hatred at this, and then Na…”
- `jungle-book/en/c09#050` “ups, safe and out of reach of Nagaina.  “Tricked! Tricked! Tricked! Rikk-tck-tck!” chuckled Rikki-tikki. “The boy is safe, and it was I--I--I that caught Nag by…”

**jungle-book-012** (fact) What does the name Kala Nag mean?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 32, ru 31, sv 32  
Evidence: “Kala Nag, which means Black Snake”  
Top 3 (en):

- `jungle-book/en/c11#042` “elephant fore-foot to hind-foot, but slipped a loop of grass string round Kala Nag’s leg, and told him to remember that he was tied fast. He knew that he and hi…”
- `jungle-book/en/c11#046` “the thicket; and in the darkness between the tree stems he heard a hog-bear digging hard in the moist warm earth, and snuffing as it digged.  Then the branches …”
- `jungle-book/en/c11#050` “with trumpetings and crashings, and the sound of breaking branches on every side of them.  At last Kala Nag stood still between two tree-trunks at the very top …”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 49, ru 20, sv 23  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#012` “to get him up on the truck. Then the Queen hurriedly gave her people the order to start, for she feared if the mice stayed among the poppies too long they also …”
- `oz/en/c09#018` “green fields before them.  “We can do nothing for him,” said the Tin Woodman, sadly; “for he is much too heavy to lift. We must leave him here to sleep on forev…”
- `oz/en/c09#017` “Toto and put the dog in Dorothy’s lap, and then they made a chair with their hands for the seat and their arms for the arms and carried the sleeping girl betwee…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 50, ru 24, sv 36  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c03#012` “izards amongst us.”  “Who are the wizards?” asked Dorothy.  “Oz himself is the Great Wizard,” answered the Witch, sinking her voice to a whisper. “He is more po…”
- `oz/en/c18#011` “Wonderful Wizard, though he may have reached Omaha safely, and be there now, for all we know. But the people remembered him lovingly, and said to one another:  …”
- `oz/en/c11#016` ““But it is not a foolish errand, nor an idle one,” replied the Scarecrow; “it is important. And we have been told that Oz is a good Wizard.”  “So he is,” said t…”

**oz-001** (fact) What was the name of the rich Munchkin in whose house Dorothy spent her first night on the road?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 49, sv 57  
Evidence: “waited upon by the rich Munchkin himself, whose name was Boq”  
Top 3 (en):

- `oz/en/c04#006` “and able to raise large crops. Once in a while she would pass a house, and the people came out to look at her and bow low as she went by; for everyone knew she …”
- `oz/en/c04#007` “than the rest. On the green lawn before it many men and women were dancing. Five little fiddlers played as loudly as possible, and the people were laughing and …”
- `oz/en/c04#005` “toward the Emerald City, her silver shoes tinkling merrily on the hard, yellow road-bed. The sun shone bright and the birds sang sweetly, and Dorothy did not fe…”

**oz-010** (fact) What two trades did the Wizard follow before he came to Oz?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 13, ru 1, sv 15  
Evidence: “When I grew up I became a ventriloquist” · “I tired of that, and became a balloonist”  
Top 3 (en):

- `oz/en/c20#005` “and very good brains, too,” said the Scarecrow.  “If Oz had taken a dose of the same courage he gave me,” added the Lion, “he would have been a brave man.”  Dor…”
- `oz/en/c11#008` “Does he never go out?” asked the Scarecrow.  “Never. He sits day after day in the great Throne Room of his Palace, and even those who wait upon him do not see h…”
- `oz/en/c11#016` ““But it is not a foolish errand, nor an idle one,” replied the Scarecrow; “it is important. And we have been told that Oz is a good Wizard.”  “So he is,” said t…”

**alice-028** (aggregation) What did Alice eat or drink in Wonderland that changed her size?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 3, ru 3, sv 8  
Evidence: “a very small cake, on which the words “EAT ME” were beautifully marked in currants” · “her eye fell upon a little bottle that stood near the looking-glass” · “the pebbles were all turning into little cakes” · “One side will make you grow taller”  
Top 3 (en):

- `alice/en/c01#021` “on the top of her head to feel which way it was growing, and she was quite surprised to find that she remained the same size: to be sure, this generally happens…”
- `alice/en/c02#011` “done that?” she thought. “I must be growing small again.” She got up and went to the table to measure herself by it, and found that, as nearly as she could gues…”
- `alice/en/c01#020` “!”  Soon her eye fell on a little glass box that was lying under the table: she opened it, and found in it a very small cake, on which the words “EAT ME” were b…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 1, ru 1, sv 14  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#055` “monkeys called the place their city, and pretended to despise the Jungle-People because they lived in the forest. And yet they never knew what the buildings wer…”
- `jungle-book/en/c03#060` “starved or killed here, it will be all my own fault. But I must try to return to my own jungle. Baloo will surely beat me, but that is better than chasing silly…”
- `jungle-book/en/c03#020` “bear, the monkeys would torment him, and would throw sticks and nuts at any beast for fun and in the hope of being noticed. Then they would howl and shriek sens…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 1, sv 8  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#035` “year, of course the men get to know of it, and unless you can find an island where no men ever come you will always be driven.”  “Isn’t there any such island?” …”
- `jungle-book/en/c07#026` “get it,” said Kotick. “It grew.” And just as he was going to roll the speaker over, a couple of black-haired men with flat red faces came from behind a sand dun…”
- `jungle-book/en/c07#044` “worthy ruffians that loaf up and down the seas, and the heavy polite fish, and the scarlet spotted scallops that are moored in one place for hundreds of years, …”

### Largest losses of `fixed-256-o51` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 19, sv 11  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#011` “put the dog in Dorothy’s lap, and then they made a chair with their hands for the seat and their arms for the arms and carried the sleeping girl between them th…”
- `oz/en/c10#008` “stayed among the poppies too long they also would fall asleep.  At first the little creatures, many though they were, could hardly stir the heavily loaded truck…”
- `oz/en/c09#010` “where she was and fell among the poppies, fast asleep.  “What shall we do?” asked the Tin Woodman.  “If we leave her here she will die,” said the Lion. “The sme…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 33, sv 16  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#031` “up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or white, who ever t…”
- `jungle-book/en/c07#044` “would have scorned to look at or touch one of his wounds.  A week later he and his army (nearly ten thousand holluschickie and old seals) went away north to the…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 4, sv 12  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c16#004` “and four minutes later they all went into the Throne Room of the Great Oz.  Of course each one of them expected to see the Wizard in the shape he had taken befo…”
- `oz/en/c11#005` “you sure that Oz will see you?”  “Why not?” she replied.  “Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City man…”
- `oz/en/c18#007` “ye!”  “Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into t…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 26, ru 27, sv 83  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c05#027` “ravine just as boulders go down in floodtime; the weaker buffaloes being shouldered out to the sides of the ravine where they tore through the creepers. They kn…”
- `jungle-book/en/c07#032` “had fallen on the trail of a great shoal of halibut, and he needed at least one hundred pounds of fish a day to keep him in good condition. He chased them till …”
- `oz/en/c08#009` “close behind me, and I will fight them as long as I am alive.”  “Wait a minute!” called the Scarecrow. He had been thinking what was best to be done, and now he…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.22, baseline 0.67 (−0.44); first hit: en 6, ru 2, sv 14  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#039` “have dreamed of there being such a place, and when he looked back at the cliffs even Kotick could hardly believe that he had been under them.  He was six days g…”
- `jungle-book/en/c07#030` “on a rock and they told him that men came there too.  That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he…”
- `jungle-book/en/c07#040` “just married that year, and was making a great fuss about it.  “I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 3, sv —  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#008` “as before, “and things are worse than ever,” thought the poor child, “for I never was so small as this before, never! And I declare it’s too bad, that it is!”  …”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#002` “the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s own feet! And how odd the directions will look!  Alice’s Right Foot, Esq., Heart…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#018` “Petersen Sahib. “A boy who can face a full Keddah at his age does not end in jails. See, little one, here are four annas to spend in sweetmeats because thou has…”
- `jungle-book/en/c11#017` “Then Little Toomai covered his face with his hands, for he was only a child, and except where elephants were concerned, he was just as bashful as a child could …”
- `jungle-book/en/c11#016` “wild elephant. He turned where he was lying all along on Pudmini’s back and said, “What is that? I did not know of a man among the plains-drivers who had wit en…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 12  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#006` “of habit, for he remembered when he was made of flesh; but not being able to sleep, he passed the night moving his joints up and down to make sure they kept in …”
- `oz/en/c20#002` “he answered. “We should like to keep you with us, but if it is your wish to return to Kansas, I hope you will find a way.” He then opened the gate of the outer …”
- `oz/en/c11#002` “the Lion being fully refreshed, and feeling quite himself again, they all started upon the journey, greatly enjoying the walk through the soft, fresh grass; and…”

**oz-042** (multi-hop) What became of the shoes of the witch that Dorothy's house fell on?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 3, sv 17  
Evidence: “nothing was left but the silver shoes” · “But the silver shoes are yours, and you shall have them to wear”  
Top 3 (en):

- `oz/en/c03#008` “her voice to a whisper. “He is more powerful than all the rest of us together. He lives in the City of Emeralds.”  Dorothy was going to ask another question, bu…”
- `oz/en/c13#019` “way.  But the wicked creature was very cunning, and she finally thought of a trick that would give her what she wanted. She placed a bar of iron in the middle o…”
- `oz/en/c13#020` “retorted the Witch, “for it is now my shoe, and not yours.”  “You are a wicked creature!” cried Dorothy. “You have no right to take my shoe from me.”  “I shall …”

**alice-014** (fact) Why did the Pigeon take Alice for a serpent?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 2, ru 2, sv 22  
Evidence: “her neck would bend about easily in any direction, like a serpent” · “I have tasted eggs, certainly”  
Top 3 (en):

- `alice/en/c05#010` “curving it down into a graceful zigzag, and was going to dive in among the leaves, which she found to be nothing but the tops of the trees under which she had b…”
- `alice/en/c05#012` “number of changes she had gone through that day.  “A likely story indeed!” said the Pigeon in a tone of the deepest contempt. “I’ve seen a good many little girl…”
- `alice/en/c05#011` “there was no use in saying anything more till the Pigeon had finished.  “As if it wasn’t trouble enough hatching the eggs,” said the Pigeon; “but I must be on t…”

### Largest losses of `paragraph-pack-128` against `fixed-512`

**alice-002** (fact) What did Alice first take the Mouse in the pool for?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 50, sv —  
Evidence: “at first she thought it must be a walrus or hippopotamus”  
Top 3 (en):

- `alice/en/c02#031` “And it’ll fetch things when you throw them, and it’ll sit up and beg for its dinner, and all sorts of things—I can’t remember half of them—and it belongs to a f…”
- `alice/en/c02#022` ““Would it be of any use, now,” thought Alice, “to speak to this mouse? Everything is so out-of-the-way down here, that I should think very likely it can talk: a…”
- `alice/en/c02#028` “She is such a dear quiet thing,” Alice went on, half to herself, as she swam lazily about in the pool, “and she sits purring so nicely by the fire, licking her …”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 76, ru 63, sv —  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#006` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#098` “Of course it was not all done at once, for the seals are not very clever, and they need a long time to turn things over in their minds, but year after year more…”
- `jungle-book/en/c07#003` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#022` “On and on they walked, and it seemed that the great carpet of deadly flowers that surrounded them would never end. They followed the bend of the river, and at l…”
- `oz/en/c10#016` “After a great deal of hard work, for the Lion was heavy, they managed to get him up on the truck. Then the Queen hurriedly gave her people the order to start, f…”
- `oz/en/c10#017` “At first the little creatures, many though they were, could hardly stir the heavily loaded truck; but the Woodman and the Scarecrow both pushed from behind, and…”

**alice-025** (aggregation) Who got prizes after the Caucus-race, and what were they?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 2, sv 13  
Evidence: “pulled out a box of comfits” · “Only a thimble”  
Top 3 (en):

- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `alice/en/c03#008` ““What I was going to say,” said the Dodo in an offended tone, “was, that the best thing to get us dry would be a Caucus-race.”  “What is a Caucus-race?” said Al…”
- `alice/en/c03#013` ““Why, she, of course,” said the Dodo, pointing to Alice with one finger; and the whole party at once crowded round her, calling out in a confused way, “Prizes! …”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 11, sv —  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#083` “No sooner had he walked to the city wall than the monkeys pulled him back, telling him that he did not know how happy he was, and pinching him to make him grate…”
- `jungle-book/en/c03#074` “From the palace you could see the rows and rows of roofless houses that made up the city looking like empty honeycombs filled with blackness; the shapeless bloc…”
- `jungle-book/en/c03#107` “The monkeys on the walls and the empty houses stopped their cries, and in the stillness that fell upon the city Mowgli heard Bagheera shaking his wet sides as h…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 7, sv 5  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#041` ““Of that I have my doubts,” said Petersen Sahib. “A boy who can face a full Keddah at his age does not end in jails. See, little one, here are four annas to spe…”
- `jungle-book/en/c11#037` “Machua Appa pointed at Little Toomai, and Petersen Sahib looked, and Little Toomai bowed to the earth.  “He throw a rope? He is smaller than a picket-pin. Littl…”
- `jungle-book/en/c11#053` “Little Toomai attended to Kala Nag’s supper, and as evening fell, wandered through the camp, unspeakably happy, in search of a tom-tom. When an Indian child’s h…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 3, sv 64  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c03#015` ““Then that accounts for it. In the civilized countries I believe there are no witches left, nor wizards, nor sorceresses, nor magicians. But, you see, the Land …”
- `oz/en/c16#008` “Of course each one of them expected to see the Wizard in the shape he had taken before, and all were greatly surprised when they looked about and saw no one at …”
- `oz/en/c11#020` ““But it is not a foolish errand, nor an idle one,” replied the Scarecrow; “it is important. And we have been told that Oz is a good Wizard.”  “So he is,” said t…”

**alice-037** (detail) What name was engraved on the brass plate on the White Rabbit's door?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 13, ru 24, sv 36  
Evidence: “a bright brass plate with the name “W. RABBIT,” engraved upon it”  
Top 3 (en):

- `alice/en/c04#016` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c11#026` “Alice watched the White Rabbit as he fumbled over the list, feeling very curious to see what the next witness would be like, “—for they haven’t got much evidenc…”
- `alice/en/c12#008` ““There’s more evidence to come yet, please your Majesty,” said the White Rabbit, jumping up in a great hurry; “this paper has just been picked up.”  “What’s in …”

**alice-031** (multi-hop) Why is it always six o'clock at the Hatter's tea-table?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 4  
Evidence: “He’s murdering the time! Off with his head!” · “It’s always six o’clock now”  
Top 3 (en):

- `alice/en/c07#016` ““And ever since that,” the Hatter went on in a mournful tone, “he won’t do a thing I ask! It’s always six o’clock now.”  A bright idea came into Alice’s head. “…”
- `alice/en/c07#012` ““Ah! that accounts for it,” said the Hatter. “He won’t stand beating. Now, if you only kept on good terms with him, he’d do almost anything you liked with the c…”
- `alice/en/c07#009` ““Why should it?” muttered the Hatter. “Does your watch tell you what year it is?”  “Of course not,” Alice replied very readily: “but that’s because it stays the…”

**oz-032** (aggregation) What did the Wicked Witch of the West send against the travellers, one after another?  
recall@10 0.53, baseline 1.00 (−0.47); first hit: en 1, ru 1, sv 1  
Evidence: “there came running to her from all directions a pack of great wolves” · “a great flock of wild crows came flying toward her” · “a swarm of black bees came flying toward her” · “gave them sharp spears, telling them to go to the strangers and destroy them” · “So the Wicked Witch took the Golden Cap from her cupboard”  
Top 3 (en):

- `oz/en/c13#010` “Now this same morning the Wicked Witch came to the door of her castle and looked out with her one eye that could see far off. She saw all her wolves lying dead,…”
- `oz/en/c13#023` ““Go to the strangers who are within my land and destroy them all except the Lion,” said the Wicked Witch. “Bring that beast to me, for I have a mind to harness …”
- `oz/en/c13#016` “The Wicked Witch was so angry when she saw her black bees in little heaps like fine coal that she stamped her foot and tore her hair and gnashed her teeth. And …”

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

### Largest losses of `paragraph-pack-256-o1` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 28, ru 41, sv 24  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c10#008` “After a great deal of hard work, for the Lion was heavy, they managed to get him up on the truck. Then the Queen hurriedly gave her people the order to start, f…”
- `oz/en/c09#013` ““We can do nothing for him,” said the Tin Woodman, sadly; “for he is much too heavy to lift. We must leave him here to sleep on forever, and perhaps he will dre…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 52, ru 42, sv 57  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c16#008` ““I am Oz, the Great and Terrible,” said the little man, in a trembling voice. “But don’t strike me—please don’t—and I’ll do anything you want me to.”  Our frien…”

**jungle-book-022** (paraphrase) What tells the cavalry horse that he is safe during a charge?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 12, sv 65  
Evidence: “I can see Dick’s lance to the right of my right eye”  
Top 3 (en):

- `jungle-book/en/c13#015` ““That’s all very well in camp,” said Billy. “I’m not above stampeding myself, for the fun of the thing, when I haven’t been out for a day or two. But what do yo…”
- `jungle-book/en/c13#020` ““Don’t you ever trip?” said the troop-horse.  “They say that when a mule trips you can split a hen’s ear,” said Billy. “Now and again perhaps a badly packed sad…”
- `jungle-book/en/c13#019` ““H’m!” said Billy. “It sounds very foolish. Knives are dirty things at any time. The proper thing to do is to climb up a mountain with a well-balanced saddle, h…”

**oz-030** (paraphrase) Which beasts, half bear and half tiger, chased the travellers across the gulf?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 19, ru 65, sv —  
Evidence: “They are monstrous beasts with bodies like bears and heads like tigers”  
Top 3 (en):

- `jungle-book/en/c01#006` ““Shall I tell him of your gratitude?” said Tabaqui.  “Out!” snapped Father Wolf. “Out and hunt with thy master. Thou hast done harm enough for one night.”  “I g…”
- `oz/en/c08#009` ““That is a first-rate idea,” said the Lion. “One would almost suspect you had brains in your head, instead of straw.”  The Woodman set to work at once, and so s…”
- `jungle-book/en/c05#038` ““Ha! Ha!” said Mowgli, on his back. “Now thou knowest!” and the torrent of black horns, foaming muzzles, and staring eyes whirled down the ravine just as boulde…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.22, baseline 0.67 (−0.44); first hit: en 1, ru 1, sv 13  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 3, sv 67  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#002` “And she went on planning to herself how she would manage it. “They must go by the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s ow…”

**alice-028** (aggregation) What did Alice eat or drink in Wonderland that changed her size?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 1, ru 1, sv 3  
Evidence: “a very small cake, on which the words “EAT ME” were beautifully marked in currants” · “her eye fell upon a little bottle that stood near the looking-glass” · “the pebbles were all turning into little cakes” · “One side will make you grow taller”  
Top 3 (en):

- `alice/en/c01#019` “Soon her eye fell on a little glass box that was lying under the table: she opened it, and found in it a very small cake, on which the words “EAT ME” were beaut…”
- `alice/en/c04#019` “Alice noticed with some surprise that the pebbles were all turning into little cakes as they lay on the floor, and a bright idea came into her head. “If I eat o…”
- `alice/en/c04#018` ““A barrowful of what?” thought Alice; but she had not long to doubt, for the next moment a shower of little pebbles came rattling in at the window, and some of …”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 22, sv 8  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#003` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”
- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 7, ru 5, sv 26  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#026` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”
- `jungle-book/en/c09#027` “Nag waved to and fro, and then Rikki-tikki heard him drinking from the biggest water-jar that was used to fill the bath. “That is good,” said the snake. “Now, w…”
- `jungle-book/en/c09#024` ““That’s Nag or Nagaina,” he said to himself, “and he is crawling into the bath-room sluice. You’re right, Chuchundra; I should have talked to Chua.”  He stole o…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 5, sv —  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#059` “The monkeys on the walls and the empty houses stopped their cries, and in the stillness that fell upon the city Mowgli heard Bagheera shaking his wet sides as h…”
- `jungle-book/en/c03#041` “A great roofless palace crowned the hill, and the marble of the courtyards and the fountains was split, and stained with red and green, and the very cobblestone…”
- `jungle-book/en/c03#040` “In the Cold Lairs the Monkey-People were not thinking of Mowgli’s friends at all. They had brought the boy to the Lost City, and were very much pleased with the…”

### Largest losses of `parent-child-128-256` against `fixed-512`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 66, ru 57, sv 64  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#007.03` “The Scarecrow and the Woodman now began to fasten the mice to the truck, using the strings they had brought. One end of a string was tied around the neck of eac…”
- `oz/en/c09#011.01` “On and on they walked, and it seemed that the great carpet of deadly flowers that surrounded them would never end. They followed the bend of the river, and at l…”
- `oz/en/c11#001.01` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 30, ru 23, sv —  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c10#007.03` “The Scarecrow and the Woodman now began to fasten the mice to the truck, using the strings they had brought. One end of a string was tied around the neck of eac…”
- `oz/en/c11#002.01` “So, the Lion being fully refreshed, and feeling quite himself again, they all started upon the journey, greatly enjoying the walk through the soft, fresh grass;…”
- `oz/en/c09#011.01` “On and on they walked, and it seemed that the great carpet of deadly flowers that surrounded them would never end. They followed the bend of the river, and at l…”

**oz-044** (multi-hop) How did the Wizard arrive in Oz, and why did the people believe he was a great wizard?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 29, ru 30, sv 65  
Evidence: “It went way up above the clouds, so far that a current of air struck it” · “who, seeing me come from the clouds, thought I was a great Wizard”  
Top 3 (en):

- `oz/en/c03#007.02` “The Witch of the North seemed to think for a time, with her head bowed and her eyes upon the ground. Then she looked up and said, “I do not know where Kansas is…”
- `oz/en/c16#004.02` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#009.01` “The man was so surprised at this answer that he sat down to think it over.  “It has been many years since anyone asked me to see Oz,” he said, shaking his head …”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 46, sv 98  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#004.01` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#048.02` “A week later he and his army (nearly ten thousand holluschickie and old seals) went away north to the Sea Cow’s tunnel, Kotick leading them, and the seals that …”
- `jungle-book/en/c07#002.01` “Nobody comes to Novastoshnah except on business, and the only people who have regular business there are the seals. They come in the summer months by hundreds a…”

**jungle-book-022** (paraphrase) What tells the cavalry horse that he is safe during a charge?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 15, ru 13, sv 7  
Evidence: “I can see Dick’s lance to the right of my right eye”  
Top 3 (en):

- `jungle-book/en/c13#016.01` ““What sort of men? Any men that came along?” said the troop-horse. “They teach us in riding school to lie down and let our masters fire across us, but Dick Cunl…”
- `jungle-book/en/c13#014.02` ““They say that when a mule trips you can split a hen’s ear,” said Billy. “Now and again perhaps a badly packed saddle will upset a mule, but it’s very seldom. I…”
- `jungle-book/en/c13#011.02` ““Oh, that’s quite another set of new shoes,” said the troop horse. “Dick Cunliffe’s on my back then, and drives his knees into me, and all I have to do is to wa…”

**alice-037** (detail) What name was engraved on the brass plate on the White Rabbit's door?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 11, ru 18, sv 33  
Evidence: “a bright brass plate with the name “W. RABBIT,” engraved upon it”  
Top 3 (en):

- `alice/en/c11#012.01` “Alice watched the White Rabbit as he fumbled over the list, feeling very curious to see what the next witness would be like, “—for they haven’t got much evidenc…”
- `alice/en/c04#007.01` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c12#004.02` ““Well, I shan’t go, at any rate,” said Alice: “besides, that’s not a regular rule: you invented it just now.”  “It’s the oldest rule in the book,” said the King…”

**oz-018** (fact) How did the travellers cross the river on the way to the Emerald City?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 59, ru 76, sv 34  
Evidence: “the Woodman took his axe and began to chop down small trees to make a raft”  
Top 3 (en):

- `oz/en/c09#004.01` “So he sprang into the water, and the Tin Woodman caught fast hold of his tail. Then the Lion began to swim with all his might toward the shore. It was hard work…”
- `oz/en/c15#002.03` “But day by day passed away, and they still saw nothing before them but the scarlet fields. The Scarecrow began to grumble a bit.  “We have surely lost our way,”…”
- `oz/en/c11#002.01` “So, the Lion being fully refreshed, and feeling quite himself again, they all started upon the journey, greatly enjoying the walk through the soft, fresh grass;…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#020.02` ““Of that I have my doubts,” said Petersen Sahib. “A boy who can face a full Keddah at his age does not end in jails. See, little one, here are four annas to spe…”
- `jungle-book/en/c11#018.02` “Now Petersen Sahib had ears all over him, as a man must have who listens to the most silent of all living things--the wild elephant. He turned where he was lyin…”
- `jungle-book/en/c11#019.01` “Little Toomai was too frightened to speak, but Kala Nag was behind him, and Toomai made a sign with his hand, and the elephant caught him up in his trunk and he…”

**oz-032** (aggregation) What did the Wicked Witch of the West send against the travellers, one after another?  
recall@10 0.60, baseline 1.00 (−0.40); first hit: en 1, ru 1, sv 1  
Evidence: “there came running to her from all directions a pack of great wolves” · “a great flock of wild crows came flying toward her” · “a swarm of black bees came flying toward her” · “gave them sharp spears, telling them to go to the strangers and destroy them” · “So the Wicked Witch took the Golden Cap from her cupboard”  
Top 3 (en):

- `oz/en/c13#005.01` “Now this same morning the Wicked Witch came to the door of her castle and looked out with her one eye that could see far off. She saw all her wolves lying dead,…”
- `oz/en/c13#003.01` “Now the Wicked Witch of the West had but one eye, yet that was as powerful as a telescope, and could see everywhere. So, as she sat in the door of her castle, s…”
- `oz/en/c13#010.02` ““Ep-pe, pep-pe, kak-ke!”  Next she stood upon her right foot and said:  “Hil-lo, hol-lo, hel-lo!”  After this she stood upon both feet and cried in a loud voice…”

**alice-005** (fact) What did the Caterpillar tell Alice about the two sides of the mushroom?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 4, sv 14  
Evidence: “One side will make you grow taller, and the other side will make you grow shorter”  
Top 3 (en):

- `alice/en/c05#007.01` ““One side of what? The other side of what?” thought Alice to herself.  “Of the mushroom,” said the Caterpillar, just as if she had asked it aloud; and in anothe…”
- `alice/en/c05#001.02` “Chapter V. Advice from a Caterpillar  The Caterpillar and Alice looked at each other for some time in silence: at last the Caterpillar took the hookah out of it…”
- `alice/en/c05#002.02` ““Well, perhaps you haven’t found it so yet,” said Alice; “but when you have to turn into a chrysalis—you will some day, you know—and then after that into a butt…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 579 | 579 | 0 | 0 | local | 0.0 s |
| `fixed-128` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,448 | 1,448 | 0 | 0 | local | 0.0 s |
| `fixed-256-o51` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 998 | 998 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-128` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,858 | 1,858 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,001 | 1,001 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-256-o1` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,197 | 1,197 | 0 | 0 | local | 0.0 s |
| `parent-child-128-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,888 | 1,888 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>paragraph-pack-128</code></summary>

```json
{
  "name": "paragraph-pack-128",
  "description": "Whole paragraphs packed up to 128 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 128,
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

<details><summary><code>paragraph-pack-256-o1</code></summary>

```json
{
  "name": "paragraph-pack-256-o1",
  "description": "Whole paragraphs packed up to 256 tokens; neighbors share one paragraph.",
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

## Conclusion

Confirmation on test of the default chosen on dev (`paragraph-pack-256-o1`).

- Against `fixed-512`: recall@B1000 +0.22 [+0.13, +0.31], recall@B2000 +0.12 [+0.05, +0.20], recall@k and full@10
  no difference (−0.02 to −0.03), tokens@10 2,053 instead of 4,757. The gain is largest for Russian and Swedish
  questions (B2000 +0.13 and +0.16, both better; English +0.07 [−0.01, +0.16]).
- `paragraph-pack-128` has higher budget recall on test (B2000 +0.04 [−0.01, +0.10], no difference; B4000 +0.05,
  better) and lower top ranks (recall@5 −0.08, full@10 −0.08, both worse). The default stays as chosen on dev.
- Overlap: one paragraph adds +0.03 (no difference) at 256 tokens; for `fixed-256`, 20% overlap gives B2000 0.70
  against 0.64 for no overlap (EXP-02 test). Hypothesis "overlap helps `fixed`, useless for paragraph-aligned chunks":
  roughly met; both effects are small.
- `parent-child-128-256` is no better than the simpler packs (B2000 0.66).
