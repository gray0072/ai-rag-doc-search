# EXP-03 — paragraph-pack-dev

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
| `fixed-512` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 312 / 147,875 | 0.5 s | embed 0.11 / 0.24 ms, search 0.35 / 0.52 ms |
| `paragraph-pack-128` | dense | paragraph-pack-128 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,591 | 6 / 93 / 215 | 1,591 / 147,825 | 11.2 s | embed 0.18 / 0.34 ms, search 1.75 / 2.35 ms |
| `paragraph-pack-256` | dense | paragraph-pack-256 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 734 | 13 / 201 / 256 | 734 / 147,840 | 0.4 s | embed 0.13 / 0.22 ms, search 0.18 / 0.25 ms |
| `paragraph-pack-384` | dense | paragraph-pack-384 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 471 | 24 / 314 / 383 | 471 / 147,841 | 7.8 s | embed 0.13 / 0.23 ms, search 0.12 / 0.15 ms |
| `paragraph-pack-512` | dense | paragraph-pack-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 349 | 30 / 424 / 508 | 349 / 147,840 | 0.1 s | embed 0.08 / 0.16 ms, search 0.05 / 0.06 ms |
| `paragraph-pack-1024` | dense | paragraph-pack-1024 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 180 | 86 / 821 / 1017 | 180 / 147,843 | 5.8 s | embed 0.11 / 0.20 ms, search 0.04 / 0.05 ms |
| `paragraph-pack-256-o1` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 930 | 12 / 201 / 256 | 930 / 186,875 | 7.9 s | embed 0.10 / 0.18 ms, search 0.13 / 0.19 ms |
| `paragraph-pack-256-o2` | dense | paragraph-pack-256-o2 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 1,197 | 12 / 202 / 256 | 1,197 / 241,752 | 7.4 s | embed 0.09 / 0.13 ms, search 0.16 / 0.17 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 0 / 1 / 2 / 3 / 5 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `fixed-512` | 0.69 [0.58, 0.79] | 0.79 [0.69, 0.87] | 0.75 [0.65, 0.85] | 0.42 [0.32, 0.52] | 0.62 [0.50, 0.73] | 0.58 [0.48, 0.67] | 4,812 |
| `paragraph-pack-128` | 0.60 [0.48, 0.70] | 0.66 [0.56, 0.76] | 0.61 [0.49, 0.72] | **0.66 [0.55, 0.75]** | **0.74 [0.64, 0.82]** | 0.55 [0.45, 0.65] | 1,012 |
| `paragraph-pack-256` | 0.62 [0.51, 0.72] | 0.73 [0.64, 0.82] | 0.68 [0.58, 0.78] | 0.58 [0.47, 0.68] | 0.72 [0.63, 0.81] | 0.55 [0.45, 0.64] | 2,087 |
| `paragraph-pack-384` | 0.66 [0.57, 0.76] | 0.75 [0.66, 0.84] | 0.69 [0.59, 0.79] | 0.55 [0.45, 0.65] | 0.68 [0.59, 0.78] | 0.58 [0.49, 0.67] | 3,234 |
| `paragraph-pack-512` | 0.69 [0.59, 0.78] | 0.78 [0.69, 0.86] | 0.73 [0.63, 0.82] | 0.58 [0.48, 0.68] | 0.65 [0.56, 0.75] | 0.60 [0.52, 0.69] | 4,339 |
| `paragraph-pack-1024` | **0.77 [0.68, 0.85]** | **0.85 [0.77, 0.92]** | **0.82 [0.72, 0.90]** | 0.42 [0.32, 0.53] | 0.61 [0.51, 0.71] | **0.65 [0.56, 0.73]** | 8,314 |
| `paragraph-pack-256-o1` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `paragraph-pack-256-o2` | 0.62 [0.51, 0.72] | 0.69 [0.59, 0.78] | 0.63 [0.52, 0.73] | 0.59 [0.48, 0.69] | 0.68 [0.58, 0.77] | 0.54 [0.45, 0.64] | 2,083 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.39 | 0.59 | 0.69 | 0.79 | 0.87 | 0.35 | 0.55 | 0.62 | 0.75 | 0.84 | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | 0.58 | 470 | 1,430 | 2,389 | 4,812 | 9,574 | 0.006 |
| `paragraph-pack-128` | 0.43 | 0.53 | 0.60 | 0.66 | 0.74 | 0.39 | 0.48 | 0.55 | 0.61 | 0.68 | 0.58 | 0.66 | 0.70 | 0.74 | 0.78 | 0.80 | 0.55 | 103 | 302 | 502 | 1,012 | 1,999 | 0.006 |
| `paragraph-pack-256` | 0.38 | 0.57 | 0.62 | 0.73 | 0.83 | 0.34 | 0.50 | 0.56 | 0.68 | 0.79 | 0.48 | 0.58 | 0.67 | 0.72 | 0.78 | 0.82 | 0.55 | 203 | 618 | 1,035 | 2,087 | 4,170 | 0.006 |
| `paragraph-pack-384` | 0.37 | 0.59 | 0.66 | 0.75 | 0.88 | 0.32 | 0.53 | 0.59 | 0.69 | 0.85 | 0.37 | 0.55 | 0.65 | 0.68 | 0.74 | 0.80 | 0.58 | 320 | 975 | 1,610 | 3,234 | 6,459 | 0.006 |
| `paragraph-pack-512` | 0.42 | 0.62 | 0.69 | 0.78 | 0.90 | 0.38 | 0.55 | 0.62 | 0.73 | 0.88 | 0.42 | 0.58 | 0.63 | 0.65 | 0.72 | 0.77 | 0.60 | 423 | 1,288 | 2,147 | 4,339 | 8,687 | 0.006 |
| `paragraph-pack-1024` | 0.46 | 0.69 | 0.77 | 0.85 | 0.90 | 0.41 | 0.64 | 0.72 | 0.82 | 0.87 | 0.08 | 0.42 | 0.50 | 0.61 | 0.69 | 0.74 | 0.65 | 810 | 2,492 | 4,112 | 8,314 | 16,789 | 0.006 |
| `paragraph-pack-256-o1` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `paragraph-pack-256-o2` | 0.37 | 0.54 | 0.62 | 0.69 | 0.80 | 0.32 | 0.48 | 0.56 | 0.63 | 0.73 | 0.47 | 0.59 | 0.66 | 0.68 | 0.74 | 0.79 | 0.54 | 206 | 624 | 1,037 | 2,083 | 4,176 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `fixed-512` | 0.06 | 0.42 | 0.54 | 0.62 | 0.70 | 0.74 | ≈ 4 |
| `paragraph-pack-128` | **0.58** | **0.66** | **0.70** | **0.74** | 0.78 | 0.80 | ≈ 22 |
| `paragraph-pack-256` | 0.48 | 0.58 | 0.67 | 0.72 | **0.78** | **0.82** | ≈ 10 |
| `paragraph-pack-384` | 0.37 | 0.55 | 0.65 | 0.68 | 0.74 | 0.80 | ≈ 6 |
| `paragraph-pack-512` | 0.42 | 0.58 | 0.63 | 0.65 | 0.72 | 0.77 | ≈ 5 |
| `paragraph-pack-1024` | 0.08 | 0.42 | 0.50 | 0.61 | 0.69 | 0.74 | ≈ 2 |
| `paragraph-pack-256-o1` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `paragraph-pack-256-o2` | 0.47 | 0.59 | 0.66 | 0.68 | 0.74 | 0.79 | ≈ 10 |

## Paired comparison with `fixed-512`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `paragraph-pack-128` | -0.09 [-0.20, +0.02] no difference | -0.12 [-0.23, -0.01] worse | -0.14 [-0.26, -0.01] worse | +0.23 [+0.13, +0.34] better | +0.12 [+0.01, +0.21] better | -0.02 [-0.13, +0.07] no difference |
| `paragraph-pack-256` | -0.07 [-0.14, +0.01] no difference | -0.05 [-0.13, +0.02] no difference | -0.07 [-0.15, +0.02] no difference | +0.16 [+0.06, +0.26] better | +0.10 [+0.02, +0.18] better | -0.03 [-0.11, +0.04] no difference |
| `paragraph-pack-384` | -0.03 [-0.11, +0.06] no difference | -0.04 [-0.12, +0.04] no difference | -0.06 [-0.15, +0.02] no difference | +0.13 [+0.03, +0.22] better | +0.06 [-0.03, +0.15] no difference | 0.00 [-0.08, +0.09] no difference |
| `paragraph-pack-512` | 0.00 [-0.08, +0.09] no difference | -0.01 [-0.08, +0.06] no difference | -0.02 [-0.08, +0.06] no difference | +0.16 [+0.06, +0.26] better | +0.03 [-0.04, +0.11] no difference | +0.03 [-0.05, +0.11] no difference |
| `paragraph-pack-1024` | +0.08 [-0.02, +0.18] no difference | +0.07 [-0.01, +0.15] no difference | +0.07 [-0.02, +0.16] no difference | 0.00 [-0.09, +0.10] no difference | -0.01 [-0.11, +0.09] no difference | +0.07 [-0.01, +0.15] no difference |
| `paragraph-pack-256-o1` | -0.01 [-0.09, +0.08] no difference | -0.06 [-0.15, +0.03] no difference | -0.07 [-0.17, +0.03] no difference | +0.23 [+0.13, +0.33] better | +0.11 [+0.02, +0.20] better | 0.00 [-0.09, +0.08] no difference |
| `paragraph-pack-256-o2` | -0.07 [-0.15, +0.02] no difference | -0.10 [-0.18, -0.02] worse | -0.12 [-0.21, -0.04] worse | +0.17 [+0.08, +0.27] better | +0.06 [-0.02, +0.13] no difference | -0.03 [-0.11, +0.04] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `fixed-512` | en | 0.77 [0.66, 0.86] | 0.83 [0.72, 0.92] | 0.78 [0.65, 0.87] | 0.54 [0.40, 0.67] | 0.72 [0.60, 0.82] | 0.69 [0.59, 0.79] |
| `fixed-512` | ru | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.88] | 0.75 [0.62, 0.85] | 0.45 [0.32, 0.57] | 0.62 [0.50, 0.74] | 0.59 [0.47, 0.70] |
| `fixed-512` | sv | 0.62 [0.48, 0.74] | 0.75 [0.63, 0.87] | 0.73 [0.60, 0.85] | 0.28 [0.17, 0.40] | 0.52 [0.38, 0.64] | 0.45 [0.35, 0.55] |
| `paragraph-pack-128` | en | 0.68 [0.57, 0.80] | 0.70 [0.59, 0.80] | 0.64 [0.51, 0.76] | 0.69 [0.58, 0.80] | 0.80 [0.70, 0.89] | 0.60 [0.49, 0.71] |
| `paragraph-pack-128` | ru | 0.61 [0.48, 0.73] | 0.69 [0.58, 0.80] | 0.65 [0.53, 0.76] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.59 [0.47, 0.70] |
| `paragraph-pack-128` | sv | 0.50 [0.37, 0.63] | 0.60 [0.48, 0.72] | 0.55 [0.40, 0.67] | 0.60 [0.48, 0.72] | 0.64 [0.53, 0.76] | 0.47 [0.37, 0.59] |
| `paragraph-pack-256` | en | 0.68 [0.57, 0.79] | 0.79 [0.68, 0.88] | 0.75 [0.62, 0.85] | 0.64 [0.52, 0.75] | 0.78 [0.68, 0.88] | 0.61 [0.50, 0.70] |
| `paragraph-pack-256` | ru | 0.65 [0.53, 0.77] | 0.77 [0.66, 0.88] | 0.73 [0.60, 0.84] | 0.62 [0.49, 0.74] | 0.77 [0.66, 0.87] | 0.57 [0.45, 0.67] |
| `paragraph-pack-256` | sv | 0.53 [0.40, 0.65] | 0.64 [0.52, 0.76] | 0.58 [0.45, 0.71] | 0.48 [0.36, 0.60] | 0.62 [0.50, 0.73] | 0.47 [0.36, 0.57] |
| `paragraph-pack-384` | en | 0.76 [0.66, 0.85] | 0.79 [0.69, 0.87] | 0.73 [0.60, 0.84] | 0.64 [0.53, 0.75] | 0.76 [0.66, 0.85] | 0.66 [0.57, 0.75] |
| `paragraph-pack-384` | ru | 0.67 [0.55, 0.78] | 0.76 [0.65, 0.86] | 0.71 [0.60, 0.84] | 0.58 [0.46, 0.70] | 0.69 [0.58, 0.80] | 0.59 [0.49, 0.70] |
| `paragraph-pack-384` | sv | 0.56 [0.44, 0.68] | 0.70 [0.58, 0.81] | 0.64 [0.49, 0.76] | 0.42 [0.30, 0.55] | 0.59 [0.47, 0.71] | 0.49 [0.39, 0.60] |
| `paragraph-pack-512` | en | 0.76 [0.65, 0.85] | 0.82 [0.72, 0.90] | 0.78 [0.65, 0.89] | 0.68 [0.56, 0.79] | 0.75 [0.64, 0.84] | 0.68 [0.58, 0.77] |
| `paragraph-pack-512` | ru | 0.70 [0.59, 0.82] | 0.83 [0.73, 0.92] | 0.78 [0.65, 0.89] | 0.58 [0.46, 0.70] | 0.68 [0.56, 0.79] | 0.63 [0.53, 0.73] |
| `paragraph-pack-512` | sv | 0.60 [0.48, 0.72] | 0.68 [0.57, 0.80] | 0.64 [0.51, 0.76] | 0.47 [0.36, 0.59] | 0.54 [0.41, 0.66] | 0.50 [0.41, 0.61] |
| `paragraph-pack-1024` | en | 0.84 [0.74, 0.92] | 0.90 [0.82, 0.97] | 0.87 [0.76, 0.95] | 0.55 [0.42, 0.68] | 0.73 [0.61, 0.83] | 0.75 [0.65, 0.83] |
| `paragraph-pack-1024` | ru | 0.74 [0.62, 0.84] | 0.85 [0.75, 0.93] | 0.82 [0.71, 0.91] | 0.40 [0.28, 0.52] | 0.57 [0.45, 0.69] | 0.63 [0.52, 0.73] |
| `paragraph-pack-1024` | sv | 0.73 [0.62, 0.84] | 0.81 [0.70, 0.90] | 0.76 [0.64, 0.87] | 0.32 [0.21, 0.44] | 0.54 [0.41, 0.67] | 0.56 [0.45, 0.66] |
| `paragraph-pack-256-o1` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `paragraph-pack-256-o1` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `paragraph-pack-256-o1` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `paragraph-pack-256-o2` | en | 0.67 [0.56, 0.78] | 0.78 [0.68, 0.88] | 0.73 [0.62, 0.84] | 0.65 [0.54, 0.76] | 0.77 [0.66, 0.86] | 0.60 [0.50, 0.71] |
| `paragraph-pack-256-o2` | ru | 0.65 [0.52, 0.76] | 0.69 [0.57, 0.80] | 0.64 [0.49, 0.76] | 0.59 [0.47, 0.71] | 0.69 [0.56, 0.80] | 0.57 [0.46, 0.68] |
| `paragraph-pack-256-o2` | sv | 0.54 [0.42, 0.67] | 0.59 [0.47, 0.71] | 0.53 [0.40, 0.65] | 0.53 [0.40, 0.65] | 0.59 [0.47, 0.71] | 0.45 [0.35, 0.55] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.66 [0.46, 0.85] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-128` | 0.69 [0.50, 0.87] | 0.73 [0.50, 0.93] | 0.29 [0.12, 0.48] | 0.67 [0.39, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.76 [0.58, 0.90] | 0.80 [0.60, 0.97] | 0.44 [0.21, 0.68] | 0.72 [0.61, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `paragraph-pack-384` | 0.78 [0.61, 0.91] | 0.80 [0.60, 0.97] | 0.59 [0.42, 0.77] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.78 [0.62, 0.92] | 0.87 [0.63, 1.00] | 0.57 [0.35, 0.78] | 0.72 [0.56, 0.86] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `paragraph-pack-1024` | 0.93 [0.88, 0.98] | 0.87 [0.63, 1.00] | 0.71 [0.49, 0.88] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `paragraph-pack-256-o2` | 0.72 [0.53, 0.87] | 0.73 [0.50, 0.93] | 0.46 [0.23, 0.69] | 0.64 [0.47, 0.78] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.53 [0.27, 0.80] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-128` | 0.68 [0.50, 0.87] | 0.73 [0.50, 0.93] | 0.13 [0.00, 0.33] | 0.56 [0.28, 0.83] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256` | 0.75 [0.58, 0.88] | 0.80 [0.60, 0.97] | 0.27 [0.07, 0.53] | 0.61 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `paragraph-pack-384` | 0.77 [0.60, 0.90] | 0.80 [0.60, 0.97] | 0.43 [0.23, 0.67] | 0.56 [0.33, 0.78] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `paragraph-pack-512` | 0.78 [0.62, 0.92] | 0.87 [0.63, 1.00] | 0.40 [0.13, 0.67] | 0.61 [0.44, 0.78] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `paragraph-pack-1024` | 0.93 [0.88, 0.98] | 0.87 [0.63, 1.00] | 0.57 [0.33, 0.80] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `paragraph-pack-256-o2` | 0.72 [0.53, 0.87] | 0.73 [0.50, 0.93] | 0.30 [0.07, 0.57] | 0.44 [0.17, 0.72] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.53, 0.93] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-128` | 0.68 [0.48, 0.85] | 0.80 [0.50, 1.00] | 0.38 [0.17, 0.60] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.49 [0.24, 0.75] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-384` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.69 [0.51, 0.88] | 0.67 [0.42, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.66 [0.40, 0.88] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-1024` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.82 [0.60, 0.97] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256-o2` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.56 [0.30, 0.80] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.65 [0.38, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-128` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.21 [0.03, 0.41] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.40 [0.17, 0.63] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-384` | 0.75 [0.55, 0.90] | 0.80 [0.50, 1.00] | 0.56 [0.32, 0.80] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.80 [0.65, 0.95] | 0.90 [0.70, 1.00] | 0.54 [0.29, 0.77] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `paragraph-pack-1024` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.45, 0.93] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256-o2` | 0.70 [0.50, 0.90] | 0.80 [0.50, 1.00] | 0.41 [0.14, 0.70] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.75 [0.55, 0.95] | 0.80 [0.50, 1.00] | 0.58 [0.33, 0.85] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-128` | 0.70 [0.50, 0.90] | 0.50 [0.20, 0.80] | 0.27 [0.08, 0.48] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.73 [0.53, 0.90] | 0.70 [0.40, 0.90] | 0.43 [0.18, 0.70] | 0.33 [0.08, 0.67] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-384` | 0.78 [0.60, 0.93] | 0.70 [0.40, 0.90] | 0.53 [0.28, 0.78] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.70 [0.50, 0.90] | 0.80 [0.50, 1.00] | 0.52 [0.25, 0.78] | 0.42 [0.17, 0.67] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-1024` | 0.90 [0.75, 1.00] | 0.80 [0.50, 1.00] | 0.59 [0.32, 0.84] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256-o2` | 0.65 [0.45, 0.85] | 0.60 [0.30, 0.90] | 0.40 [0.17, 0.63] | 0.33 [0.08, 0.67] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.38 [0.22, 0.53] | 0.50 [0.27, 0.70] | 0.27 [0.09, 0.51] | 0.31 [0.08, 0.53] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.33] |
| `paragraph-pack-128` | 0.68 [0.49, 0.84] | 0.73 [0.50, 0.93] | 0.27 [0.11, 0.46] | 0.67 [0.39, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.62 [0.43, 0.78] | 0.67 [0.40, 0.90] | 0.27 [0.09, 0.47] | 0.50 [0.31, 0.72] | 1.00 [1.00, 1.00] | 0.39 [0.00, 0.67] |
| `paragraph-pack-384` | 0.61 [0.43, 0.77] | 0.53 [0.30, 0.73] | 0.31 [0.14, 0.52] | 0.39 [0.19, 0.58] | 0.94 [0.83, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.68 [0.53, 0.83] | 0.60 [0.37, 0.80] | 0.27 [0.09, 0.48] | 0.47 [0.25, 0.72] | 0.83 [0.50, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-1024` | 0.48 [0.32, 0.63] | 0.60 [0.37, 0.83] | 0.25 [0.10, 0.45] | 0.25 [0.08, 0.44] | 0.56 [0.22, 0.89] | 0.11 [0.00, 0.33] |
| `paragraph-pack-256-o1` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-256-o2` | 0.62 [0.45, 0.78] | 0.63 [0.37, 0.87] | 0.28 [0.07, 0.53] | 0.58 [0.42, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `fixed-512` | 0.63 [0.45, 0.80] | 0.73 [0.50, 0.93] | 0.36 [0.16, 0.62] | 0.50 [0.22, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-128` | 0.77 [0.60, 0.92] | 0.80 [0.57, 1.00] | 0.39 [0.23, 0.57] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `paragraph-pack-256` | 0.74 [0.58, 0.88] | 0.80 [0.60, 0.97] | 0.41 [0.20, 0.64] | 0.72 [0.61, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `paragraph-pack-384` | 0.73 [0.55, 0.88] | 0.73 [0.50, 0.93] | 0.46 [0.27, 0.65] | 0.58 [0.31, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-512` | 0.73 [0.58, 0.88] | 0.70 [0.50, 0.87] | 0.40 [0.21, 0.60] | 0.53 [0.28, 0.78] | 0.94 [0.83, 1.00] | 0.50 [0.00, 1.00] |
| `paragraph-pack-1024` | 0.75 [0.62, 0.88] | 0.63 [0.40, 0.83] | 0.36 [0.19, 0.56] | 0.36 [0.11, 0.64] | 0.83 [0.50, 1.00] | 0.56 [0.00, 1.00] |
| `paragraph-pack-256-o1` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `paragraph-pack-256-o2` | 0.72 [0.53, 0.87] | 0.73 [0.50, 0.93] | 0.45 [0.23, 0.68] | 0.58 [0.42, 0.78] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.69 [0.52, 0.83] | 0.87 [0.73, 0.98] | 0.83 [0.67, 0.97] |
| `paragraph-pack-128` | 0.70 [0.54, 0.84] | 0.83 [0.67, 0.97] | 0.46 [0.25, 0.67] |
| `paragraph-pack-256` | 0.72 [0.54, 0.86] | 0.90 [0.83, 0.96] | 0.59 [0.40, 0.77] |
| `paragraph-pack-384` | 0.77 [0.63, 0.90] | 0.78 [0.62, 0.93] | 0.68 [0.51, 0.84] |
| `paragraph-pack-512` | 0.76 [0.61, 0.89] | 0.86 [0.75, 0.96] | 0.71 [0.51, 0.89] |
| `paragraph-pack-1024` | 0.76 [0.62, 0.90] | 0.84 [0.68, 0.98] | 0.98 [0.94, 1.00] |
| `paragraph-pack-256-o1` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `paragraph-pack-256-o2` | 0.64 [0.47, 0.79] | 0.90 [0.81, 0.97] | 0.54 [0.34, 0.73] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.33 [0.17, 0.48] | 0.62 [0.47, 0.76] | 0.34 [0.18, 0.52] |
| `paragraph-pack-128` | 0.68 [0.52, 0.83] | 0.83 [0.67, 0.97] | 0.45 [0.24, 0.67] |
| `paragraph-pack-256` | 0.59 [0.41, 0.76] | 0.73 [0.58, 0.88] | 0.41 [0.22, 0.61] |
| `paragraph-pack-384` | 0.61 [0.46, 0.74] | 0.58 [0.37, 0.75] | 0.44 [0.26, 0.64] |
| `paragraph-pack-512` | 0.56 [0.40, 0.71] | 0.72 [0.54, 0.87] | 0.46 [0.26, 0.67] |
| `paragraph-pack-1024` | 0.41 [0.27, 0.56] | 0.55 [0.37, 0.71] | 0.31 [0.15, 0.49] |
| `paragraph-pack-256-o1` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `paragraph-pack-256-o2` | 0.56 [0.37, 0.73] | 0.77 [0.64, 0.90] | 0.45 [0.25, 0.65] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `fixed-512` | 0.51 [0.33, 0.67] | 0.80 [0.65, 0.94] | 0.57 [0.38, 0.76] |
| `paragraph-pack-128` | 0.77 [0.61, 0.90] | 0.87 [0.75, 0.97] | 0.56 [0.37, 0.76] |
| `paragraph-pack-256` | 0.69 [0.53, 0.84] | 0.89 [0.82, 0.96] | 0.59 [0.40, 0.77] |
| `paragraph-pack-384` | 0.72 [0.57, 0.87] | 0.71 [0.52, 0.87] | 0.59 [0.41, 0.78] |
| `paragraph-pack-512` | 0.63 [0.47, 0.77] | 0.78 [0.61, 0.93] | 0.56 [0.37, 0.74] |
| `paragraph-pack-1024` | 0.59 [0.42, 0.74] | 0.65 [0.45, 0.80] | 0.61 [0.43, 0.79] |
| `paragraph-pack-256-o1` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `paragraph-pack-256-o2` | 0.64 [0.47, 0.79] | 0.88 [0.76, 0.97] | 0.54 [0.34, 0.73] |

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

### Largest losses of `paragraph-pack-128` against `fixed-512`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 30, sv 34  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#019` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#014` “Alice did not at all like the tone of this remark, and thought it would be as well to introduce some other subject of conversation. While she was trying to fix …”
- `alice/en/c06#012` ““Please would you tell me,” said Alice, a little timidly, for she was not quite sure whether it was good manners for her to speak first, “why your cat grins lik…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#090` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#052` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#046` “Akela said nothing. He was thinking of the time that comes to every leader of every pack when his strength goes from him and he gets feebler and feebler, till a…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 15, sv 89  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#086` “The moon was just going down when Mowgli and the two wolves came to the hill of the Council Rock, and they stopped at Mother Wolf’s cave.  “They have cast me ou…”
- `jungle-book/en/c01#044` “Mowgli was still deeply interested in the pebbles, and he did not notice when the wolves came and looked at him one by one. At last they all went down the hill …”
- `jungle-book/en/c05#059` ““Who calls?” said Shere Khan, and a splendid peacock fluttered up out of the ravine screeching.  “I, Mowgli. Cattle thief, it is time to come to the Council Roc…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 15, ru 13, sv 30  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#090` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#079` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#066` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 4, sv 3  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#021` ““When we were little,” the Mock Turtle went on at last, more calmly, though still sobbing a little now and then, “we went to school in the sea. The master was a…”
- `alice/en/c09#024` ““Ah! then yours wasn’t a really good school,” said the Mock Turtle in a tone of great relief. “Now at ours they had at the end of the bill, ‘French, music, and …”
- `alice/en/c09#022` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11, baseline 0.78 (−0.67); first hit: en 17, ru 27, sv 6  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#025` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#033` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#088` ““Oh, it’s you,” said he. “What are you bothering for? All the cobras are dead. And if they weren’t, I’m here.”  Rikki-tikki had a right to be proud of himself. …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 57, ru 1, sv 64  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#094` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#093` “Old Sea Catch, his father, saw him tearing past, hauling the grizzled old seals about as though they had been halibut, and upsetting the young bachelors in all …”
- `jungle-book/en/c07#012` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 17, sv 7  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#008` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#005` “But Mowgli, as a man-cub, had to learn a great deal more than this. Sometimes Bagheera the Black Panther would come lounging through the jungle to see how his p…”
- `jungle-book/en/c03#016` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#005` “Poor Alice! It was as much as she could do, lying down on one side, to look through into the garden with one eye; but to get through was more hopeless than ever…”
- `alice/en/c02#033` “It was high time to go, for the pool was getting quite crowded with the birds and animals that had fallen into it: there were a Duck and a Dodo, a Lory and an E…”
- `alice/en/c02#020` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.25, baseline 0.75 (−0.50); first hit: en 1, ru 3, sv 18  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#013` ““I see!” said the Queen, who had meanwhile been examining the roses. “Off with their heads!” and the procession moved on, three of the soldiers remaining behind…”
- `alice/en/c08#011` “The Queen turned crimson with fury, and, after glaring at her for a moment like a wild beast, screamed “Off with her head! Off—”  “Nonsense!” said Alice, very l…”
- `alice/en/c09#014` “All the time they were playing the Queen never left off quarrelling with the other players, and shouting “Off with his head!” or “Off with her head!” Those whom…”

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

### Largest losses of `paragraph-pack-384` against `fixed-512`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 11, sv 29  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#007` “The first thing she heard was a general chorus of “There goes Bill!” then the Rabbit’s voice along—“Catch him, you by the hedge!” then silence, and then another…”
- `alice/en/c04#005` ““Digging for apples, indeed!” said the Rabbit angrily. “Here! Come and help me out of this!” (Sounds of more broken glass.)  “Now tell me, Pat, what’s that in t…”
- `alice/en/c04#004` ““Oh, you foolish Alice!” she answered herself. “How can you learn lessons in here? Why, there’s hardly room for you, and no room at all for any lesson-books!”  …”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 7, sv 13  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#004` ““I haven’t the slightest idea,” said the Hatter.  “Nor I,” said the March Hare.  Alice sighed wearily. “I think you might do something better with the time,” sh…”
- `alice/en/c07#003` ““Two days wrong!” sighed the Hatter. “I told you butter wouldn’t suit the works!” he added looking angrily at the March Hare.  “It was the best butter,” the Mar…”
- `alice/en/c07#006` ““But what happens when you come to the beginning again?” Alice ventured to ask.  “Suppose we change the subject,” the March Hare interrupted, yawning. “I’m gett…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 20, sv 9  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#013` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#025` ““Also, I paid for him with a bull when he was accepted. The worth of a bull is little, but Bagheera’s honor is something that he will perhaps fight for,” said B…”
- `jungle-book/en/c01#015` “He would go down the hillside into the cultivated lands by night, and look very curiously at the villagers in their huts, but he had a mistrust of men because B…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2, ru 2, sv 2  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#002` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#005` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#003` “Suddenly Uncle Henry stood up.  “There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the co…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c03#001` “Chapter II. The Council with the Munchkins  She was awakened by a shock, so sudden and severe that if Dorothy had not been lying on the soft bed she might have …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 4, sv 60  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#022` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `oz/en/c12#011` “So the Tin Woodman was forced to return sorrowfully to his friends and tell them of the terrible Beast he had seen. They all wondered greatly at the many forms …”
- `oz/en/c22#002` “When morning came, they started again. Before they had gone far they heard a low rumble, as of the growling of many wild animals. Toto whimpered a little, but n…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 14, sv 8  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#002` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#027` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#003` “From a little hill called Hutchinson’s Hill, you could look over three and a half miles of ground covered with fighting seals; and the surf was dotted all over …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 16, ru 27, sv 49  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#007` “Mowgli looked at Bagheera to see if the Panther was angry too, and Bagheera’s eyes were as hard as jade stones.  “Thou hast been with the Monkey People--the gra…”
- `jungle-book/en/c03#009` ““Forbidden,” said Bagheera, “but I still think Baloo should have warned thee against them.”  “I--I? How was I to guess he would play with such dirt. The Monkey …”
- `jungle-book/en/c03#006` ““There--there! That was worth a little bruise,” said the brown bear tenderly. “Some day thou wilt remember me.” Then he turned aside to tell Bagheera how he had…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.56, baseline 0.78 (−0.22); first hit: en 1, ru 1, sv 3  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#008` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#009` “Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swaying motion that he had inherited from his family. It looks very fun…”
- `jungle-book/en/c09#024` “When Rikki got to the house, Teddy and Teddy’s mother (she looked very white still, for she had been fainting) and Teddy’s father came out and almost cried over…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 5, ru 2, sv 8  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#026` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#025` ““It’s Novastoshnah over again, but ten times better,” said Kotick. “Sea Cow must be wiser than I thought. Men can’t come down the cliffs, even if there were any…”
- `jungle-book/en/c07#028` “At night, just as the Northern Lights were winking and flashing through the fog, Kotick climbed a bare rock and looked down on the scattered nurseries and the t…”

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

### Largest losses of `paragraph-pack-1024` against `fixed-512`

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 23, sv 31  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#001` “Chapter VII. A Mad Tea-Party  There was a table set out under a tree in front of the house, and the March Hare and the Hatter were having tea at it: a Dormouse …”
- `alice/en/c07#002` ““The Dormouse is asleep again,” said the Hatter, and he poured a little hot tea upon its nose.  The Dormouse shook its head impatiently, and said, without openi…”
- `alice/en/c06#004` ““I should like it very much,” said Alice, “but I haven’t been invited yet.”  “You’ll see me there,” said the Cat, and vanished.  Alice was not much surprised at…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 30  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#002` ““True,” the Tin Woodman returned. “So, if you will allow me to join your party, I will also go to the Emerald City and ask Oz to help me.”  “Come along,” said t…”
- `oz/en/c06#003` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#001` “Chapter V. The Rescue of the Tin Woodman  When Dorothy awoke the sun was shining through the trees and Toto had long been out chasing birds around him and squir…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”
- `oz/en/c03#003` “Dorothy began to sob at this, for she felt lonely among all these strange people. Her tears seemed to grieve the kind-hearted Munchkins, for they immediately to…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 15, sv 17  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c23#002` ““It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon reach it.”  Thanking the good woman, they started afresh and …”
- `oz/en/c24#002` ““And I should have lived a coward forever,” declared the Lion, “and no beast in all the forest would have had a good word to say to me.”  “This is all true,” sa…”
- `oz/en/c14#002` “Dorothy picked them up and had the Winkies carry them back to the castle, where they were stuffed with nice, clean straw; and behold! here was the Scarecrow, as…”

### Largest losses of `paragraph-pack-256-o1` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 14, sv 58  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `oz/en/c12#025` “The next morning the soldier with the green whiskers led the Lion to the great Throne Room and bade him enter the presence of Oz.  The Lion at once passed throu…”
- `oz/en/c22#003` “As he spoke several of the beasts caught sight of him, and at once the great assemblage hushed as if by magic. The biggest of the tigers came up to the Lion and…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11, baseline 0.78 (−0.67); first hit: en 13, ru 10, sv 11  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#050` ““He saved our lives and Teddy’s life,” she said to her husband. “Just think, he saved all our lives.”  Rikki-tikki woke up with a jump, for the mongooses are li…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 5, ru 8, sv 5  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 4, ru 1, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 5, sv 15  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#056` ““He is a man--a man--a man!” snarled the Pack. And most of the wolves began to gather round Shere Khan, whose tail was beginning to switch.  “Now the business i…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 4, sv 11  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 26, ru 1, sv 10  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#009` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 20  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”
- `jungle-book/en/c03#068` ““Many will walk by that road before the moon rises again,” said Baloo. “He will have good hunting--after his own fashion.”  “But what was the meaning of it all?…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

### Largest losses of `paragraph-pack-256-o2` against `fixed-512`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 27, ru 44, sv 41  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#039` ““Ay, roar well,” said Bagheera, under his whiskers, “for the time will come when this naked thing will make thee roar to another tune, or I know nothing of man.…”
- `jungle-book/en/c01#044` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#041` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11, baseline 0.78 (−0.67); first hit: en 19, ru 13, sv 7  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#022` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#021` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#052` “Rikki-tikki heard them going up the path from the stables, and he raced for the end of the melon patch near the wall. There, in the warm litter above the melons…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 29, ru 1, sv 16  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#078` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#005` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#011` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 11, sv 9  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#006` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#004` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#010` ““That is all one to me,” said Baloo, though he was hurt and grieved. “Tell Bagheera, then, the Master Words of the Jungle that I have taught thee this day.”  “M…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 5, ru 1, sv 17  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#074` ““Will you come with me if I win?” said Kotick. And a green light came into his eye, for he was very angry at having to fight at all.  “Very good,” said the youn…”
- `jungle-book/en/c07#075` ““Very good,” said the young seal carelessly. “If you win, I’ll come.”  He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the bl…”
- `jungle-book/en/c07#079` ““My wig!” said old Sea Catch, boosting himself up stiffly, for he was fearfully mauled. “The Killer Whale himself could not have cut them up worse. Son, I’m pro…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#007` ““Quick, Dorothy!” she screamed. “Run for the cellar!”  Toto jumped out of Dorothy’s arms and hid under the bed, and the girl started to get him. Aunt Em, badly …”
- `oz/en/c02#008` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 4, sv 16  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#011` ““Yes, please do!” pleaded Alice.  “And be quick about it,” added the Hatter, “or you’ll be asleep again before it’s done.”  “Once upon a time there were three l…”
- `alice/en/c07#007` ““If you knew Time as well as I do,” said the Hatter, “you wouldn’t talk about wasting it. It’s him.”  “I don’t know what you mean,” said Alice.  “Of course you …”
- `alice/en/c07#002` ““Then it wasn’t very civil of you to offer it,” said Alice angrily.  “It wasn’t very civil of you to sit down without being invited,” said the March Hare.  “I d…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 5, sv 17  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#068` “The moon was just going down when Mowgli and the two wolves came to the hill of the Council Rock, and they stopped at Mother Wolf’s cave.  “They have cast me ou…”
- `jungle-book/en/c05#067` “He turned on his heel and walked away with the Lone Wolf, and as he looked up at the stars he felt happy. “No more sleeping in traps for me, Akela. Let us get S…”
- `jungle-book/en/c05#053` “Shere Khan needed no more trampling. He was dead, and the kites were coming for him already.  “Brothers, that was a dog’s death,” said Mowgli, feeling for the k…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 6, sv 71  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#066` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `oz/en/c12#028` ““If he is a Beast when I go to see him, I shall roar my loudest, and so frighten him that he will grant all I ask. And if he is the lovely Lady, I shall pretend…”
- `oz/en/c12#029` “The Lion at once passed through the door, and glancing around saw, to his surprise, that before the throne was a Ball of Fire, so fierce and glowing he could sc…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 16  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#011` “Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a perfectly indescribable hiss,…”
- `jungle-book/en/c03#012` ““There--there! That was worth a little bruise,” said the brown bear tenderly. “Some day thou wilt remember me.” Then he turned aside to tell Bagheera how he had…”
- `jungle-book/en/c03#086` ““Whoof!” said Baloo, when he stood under the still trees again. “Never more will I make an ally of Kaa,” and he shook himself all over.  “He knows more than we,…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `fixed-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 495 | 495 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-128` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,774 | 1,108 | 21 | 0 | local | 10.6 s |
| `paragraph-pack-256` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 917 | 917 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-384` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 654 | 254 | 13 | 0 | local | 7.5 s |
| `paragraph-pack-512` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 532 | 532 | 0 | 0 | local | 0.0 s |
| `paragraph-pack-1024` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 363 | 203 | 5 | 0 | local | 5.6 s |
| `paragraph-pack-256-o1` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 627 | 16 | 0 | local | 7.6 s |
| `paragraph-pack-256-o2` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,380 | 950 | 14 | 0 | local | 7.1 s |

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

<details><summary><code>paragraph-pack-384</code></summary>

```json
{
  "name": "paragraph-pack-384",
  "description": "Whole paragraphs packed up to 384 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 384,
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

<details><summary><code>paragraph-pack-1024</code></summary>

```json
{
  "name": "paragraph-pack-1024",
  "description": "Whole paragraphs packed up to 1024 tokens.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 1024,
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

<details><summary><code>paragraph-pack-256-o2</code></summary>

```json
{
  "name": "paragraph-pack-256-o2",
  "description": "Whole paragraphs packed up to 256 tokens; neighbors share two paragraphs.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 2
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

Tuning run (dev). The best sizes at a budget are 128 and 256 (B2000 0.74 and 0.72; 512 0.65, 1024 0.61). One paragraph
of overlap at 256 tokens adds +0.07 [+0.02, +0.13] at B1000 and +0.06 at recall@5 and ties with `paragraph-pack-128`
at B1000/B2000 while keeping recall@5 and MRR higher (0.68 / 0.57 against 0.60 / 0.55); two paragraphs is worse than
one. **Choice for the default: `paragraph-pack`, 256 tokens, `overlapParagraphs` 1**: as good as the best at both
budgets, better at the top ranks than 128, one index entry per chunk (simpler than `parent-child`), and chunks of about
200 tokens, readable context for the answer model.
