# EXP-04 — prefixes-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `2e2873d+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `embeddinggemma` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `embeddinggemma` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | embed 0.16 / 0.37 ms, search 0.82 / 1.24 ms |
| `embeddinggemma-no-prefixes` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 22.6 s | embed 24 / 33 ms, search 0.42 / 2.18 ms |
| `nomic` | dense | paragraph-pack-256-o1 | nomic (`text-embedding-nomic-embed-text-v1.5`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | embed 0.34 / 0.63 ms, search 0.32 / 0.36 ms |
| `nomic-no-prefixes` | dense | paragraph-pack-256-o1 | nomic (`text-embedding-nomic-embed-text-v1.5`), 768 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 12.0 s | embed 19 / 27 ms, search 0.35 / 0.56 ms |
| `qwen3-emb-0.6b` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b (`text-embedding-qwen3-embedding-0.6b`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.36 / 0.56 ms, search 0.36 / 0.41 ms |
| `qwen3-emb-0.6b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b (`text-embedding-qwen3-embedding-0.6b`), 1024 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 27 / 36 ms, search 0.34 / 0.46 ms |
| `qwen3-emb-4b` | dense | paragraph-pack-256-o1 | qwen3-emb-4b (`text-embedding-qwen3-embedding-4b`), 2560 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.40 / 0.64 ms, search 0.56 / 0.75 ms |
| `qwen3-emb-4b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-4b (`text-embedding-qwen3-embedding-4b`), 2560 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 35 / 43 ms, search 0.58 / 0.73 ms |
| `qwen3-emb-8b` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.49 / 0.66 ms, search 0.89 / 1.10 ms |
| `qwen3-emb-8b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 47 / 59 ms, search 0.87 / 1.11 ms |
| `e5-instruct` | dense | paragraph-pack-256-o1 | e5-instruct (`text-embedding-multilingual-e5-large-instruct`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.33 / 0.53 ms, search 0.33 / 0.38 ms |
| `e5-instruct-no-prefixes` | dense | paragraph-pack-256-o1 | e5-instruct (`text-embedding-multilingual-e5-large-instruct`), 1024 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 23 / 32 ms, search 0.36 / 0.52 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `embeddinggemma` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `embeddinggemma-no-prefixes` | 0.63 [0.52, 0.73] | 0.72 [0.63, 0.81] | 0.68 [0.58, 0.78] | 0.63 [0.53, 0.74] | 0.72 [0.62, 0.81] | 0.53 [0.45, 0.61] | 1,877 |
| `nomic` | 0.22 [0.17, 0.27] | 0.28 [0.23, 0.34] | 0.25 [0.19, 0.31] | 0.22 [0.17, 0.27] | 0.28 [0.23, 0.34] | 0.21 [0.17, 0.25] | 1,939 |
| `nomic-no-prefixes` | 0.23 [0.18, 0.29] | 0.27 [0.22, 0.32] | 0.24 [0.19, 0.30] | 0.23 [0.18, 0.29] | 0.27 [0.22, 0.32] | 0.19 [0.15, 0.24] | 1,794 |
| `qwen3-emb-0.6b` | 0.48 [0.38, 0.57] | 0.54 [0.44, 0.63] | 0.48 [0.38, 0.59] | 0.44 [0.35, 0.54] | 0.52 [0.42, 0.62] | 0.41 [0.32, 0.49] | 2,157 |
| `qwen3-emb-0.6b-no-prefixes` | 0.52 [0.41, 0.62] | 0.59 [0.49, 0.69] | 0.53 [0.42, 0.64] | 0.51 [0.41, 0.61] | 0.58 [0.48, 0.67] | 0.46 [0.38, 0.56] | 2,034 |
| `qwen3-emb-4b` | 0.61 [0.50, 0.72] | 0.71 [0.61, 0.81] | 0.66 [0.54, 0.77] | 0.59 [0.48, 0.69] | 0.69 [0.59, 0.78] | 0.53 [0.44, 0.62] | 2,122 |
| `qwen3-emb-4b-no-prefixes` | 0.66 [0.55, 0.77] | 0.76 [0.66, 0.84] | 0.70 [0.58, 0.81] | 0.65 [0.53, 0.75] | 0.73 [0.63, 0.82] | 0.58 [0.48, 0.67] | 2,077 |
| `qwen3-emb-8b` | 0.68 [0.58, 0.77] | 0.76 [0.67, 0.84] | 0.69 [0.58, 0.79] | 0.62 [0.52, 0.73] | 0.73 [0.65, 0.82] | 0.57 [0.48, 0.66] | 2,146 |
| `qwen3-emb-8b-no-prefixes` | **0.69 [0.59, 0.78]** | **0.81 [0.73, 0.89]** | **0.75 [0.63, 0.84]** | **0.67 [0.56, 0.77]** | **0.79 [0.71, 0.87]** | **0.62 [0.52, 0.72]** | 2,105 |
| `e5-instruct` | 0.56 [0.45, 0.66] | 0.63 [0.52, 0.72] | 0.56 [0.45, 0.67] | 0.55 [0.44, 0.65] | 0.62 [0.52, 0.71] | 0.50 [0.41, 0.58] | 1,956 |
| `e5-instruct-no-prefixes` | 0.49 [0.39, 0.59] | 0.59 [0.49, 0.68] | 0.53 [0.43, 0.64] | 0.50 [0.40, 0.60] | 0.61 [0.50, 0.70] | 0.43 [0.34, 0.53] | 1,588 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `embeddinggemma-no-prefixes` | 0.34 | 0.53 | 0.63 | 0.72 | 0.83 | 0.30 | 0.47 | 0.59 | 0.68 | 0.81 | 0.48 | 0.63 | 0.67 | 0.72 | 0.79 | 0.83 | 0.53 | 187 | 558 | 933 | 1,877 | 3,792 | 0.007 |
| `nomic` | 0.14 | 0.19 | 0.22 | 0.28 | 0.32 | 0.12 | 0.16 | 0.19 | 0.25 | 0.30 | 0.17 | 0.22 | 0.25 | 0.28 | 0.30 | 0.32 | 0.21 | 180 | 563 | 956 | 1,939 | 3,886 | 0.003 |
| `nomic-no-prefixes` | 0.12 | 0.20 | 0.23 | 0.27 | 0.32 | 0.11 | 0.18 | 0.21 | 0.24 | 0.28 | 0.19 | 0.23 | 0.24 | 0.27 | 0.29 | 0.32 | 0.19 | 132 | 482 | 853 | 1,794 | 3,707 | 0.002 |
| `qwen3-emb-0.6b` | 0.27 | 0.39 | 0.48 | 0.54 | 0.64 | 0.24 | 0.35 | 0.44 | 0.48 | 0.58 | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | 0.41 | 213 | 645 | 1,078 | 2,157 | 4,282 | 0.005 |
| `qwen3-emb-0.6b-no-prefixes` | 0.32 | 0.45 | 0.52 | 0.59 | 0.65 | 0.28 | 0.42 | 0.47 | 0.53 | 0.59 | 0.41 | 0.51 | 0.53 | 0.58 | 0.63 | 0.65 | 0.46 | 198 | 604 | 1,021 | 2,034 | 4,110 | 0.005 |
| `qwen3-emb-4b` | 0.37 | 0.53 | 0.61 | 0.71 | 0.81 | 0.35 | 0.45 | 0.56 | 0.66 | 0.76 | 0.48 | 0.59 | 0.66 | 0.69 | 0.76 | 0.81 | 0.53 | 205 | 633 | 1,056 | 2,122 | 4,200 | 0.006 |
| `qwen3-emb-4b-no-prefixes` | 0.42 | 0.58 | 0.66 | 0.76 | 0.85 | 0.38 | 0.51 | 0.61 | 0.70 | 0.80 | 0.52 | 0.65 | 0.70 | 0.73 | 0.81 | 0.84 | 0.58 | 203 | 615 | 1,037 | 2,077 | 4,138 | 0.007 |
| `qwen3-emb-8b` | 0.41 | 0.58 | 0.68 | 0.76 | 0.87 | 0.38 | 0.52 | 0.61 | 0.69 | 0.83 | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | 0.57 | 211 | 643 | 1,074 | 2,146 | 4,296 | 0.007 |
| `qwen3-emb-8b-no-prefixes` | 0.46 | 0.62 | 0.69 | 0.81 | 0.91 | 0.42 | 0.56 | 0.62 | 0.75 | 0.87 | 0.55 | 0.67 | 0.73 | 0.79 | 0.86 | 0.89 | 0.62 | 204 | 621 | 1,058 | 2,105 | 4,205 | 0.007 |
| `e5-instruct` | 0.33 | 0.51 | 0.56 | 0.63 | 0.74 | 0.29 | 0.45 | 0.49 | 0.56 | 0.68 | 0.44 | 0.55 | 0.58 | 0.62 | 0.70 | 0.75 | 0.50 | 186 | 587 | 988 | 1,956 | 3,915 | 0.006 |
| `e5-instruct-no-prefixes` | 0.27 | 0.41 | 0.49 | 0.59 | 0.68 | 0.22 | 0.36 | 0.44 | 0.53 | 0.61 | 0.39 | 0.50 | 0.57 | 0.61 | 0.67 | 0.70 | 0.43 | 149 | 458 | 782 | 1,588 | 3,273 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `embeddinggemma-no-prefixes` | 0.48 | 0.63 | 0.67 | 0.72 | 0.79 | 0.83 | ≈ 10 |
| `nomic` | 0.17 | 0.22 | 0.25 | 0.28 | 0.30 | 0.32 | ≈ 10 |
| `nomic-no-prefixes` | 0.19 | 0.23 | 0.24 | 0.27 | 0.29 | 0.32 | ≈ 10 |
| `qwen3-emb-0.6b` | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | ≈ 10 |
| `qwen3-emb-0.6b-no-prefixes` | 0.41 | 0.51 | 0.53 | 0.58 | 0.63 | 0.65 | ≈ 10 |
| `qwen3-emb-4b` | 0.48 | 0.59 | 0.66 | 0.69 | 0.76 | 0.81 | ≈ 10 |
| `qwen3-emb-4b-no-prefixes` | 0.52 | 0.65 | 0.70 | 0.73 | 0.81 | 0.84 | ≈ 10 |
| `qwen3-emb-8b` | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | ≈ 10 |
| `qwen3-emb-8b-no-prefixes` | **0.55** | **0.67** | **0.73** | **0.79** | **0.86** | **0.89** | ≈ 10 |
| `e5-instruct` | 0.44 | 0.55 | 0.58 | 0.62 | 0.70 | 0.75 | ≈ 10 |
| `e5-instruct-no-prefixes` | 0.39 | 0.50 | 0.57 | 0.61 | 0.67 | 0.70 | ≈ 10 |

## Paired comparison with `embeddinggemma`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `embeddinggemma-no-prefixes` | -0.05 [-0.11, -0.01] worse | 0.00 [-0.05, +0.04] no difference | 0.00 [-0.05, +0.05] no difference | -0.01 [-0.07, +0.03] no difference | -0.02 [-0.06, +0.02] no difference | -0.05 [-0.09, 0.00] worse |
| `nomic` | -0.46 [-0.55, -0.37] worse | -0.45 [-0.52, -0.37] worse | -0.43 [-0.52, -0.34] worse | -0.43 [-0.52, -0.34] worse | -0.46 [-0.53, -0.37] worse | -0.37 [-0.44, -0.30] worse |
| `nomic-no-prefixes` | -0.45 [-0.53, -0.36] worse | -0.46 [-0.53, -0.37] worse | -0.44 [-0.52, -0.35] worse | -0.41 [-0.50, -0.33] worse | -0.47 [-0.54, -0.39] worse | -0.38 [-0.45, -0.31] worse |
| `qwen3-emb-0.6b` | -0.21 [-0.29, -0.12] worse | -0.19 [-0.28, -0.11] worse | -0.19 [-0.28, -0.10] worse | -0.20 [-0.30, -0.12] worse | -0.21 [-0.30, -0.13] worse | -0.16 [-0.23, -0.11] worse |
| `qwen3-emb-0.6b-no-prefixes` | -0.16 [-0.24, -0.09] worse | -0.14 [-0.21, -0.06] worse | -0.15 [-0.22, -0.06] worse | -0.14 [-0.21, -0.08] worse | -0.16 [-0.24, -0.08] worse | -0.11 [-0.16, -0.06] worse |
| `qwen3-emb-4b` | -0.07 [-0.14, -0.01] worse | -0.01 [-0.09, +0.06] no difference | -0.02 [-0.11, +0.08] no difference | -0.06 [-0.13, 0.00] no difference | -0.04 [-0.12, +0.03] no difference | -0.04 [-0.10, +0.01] no difference |
| `qwen3-emb-4b-no-prefixes` | -0.02 [-0.08, +0.03] no difference | +0.03 [-0.02, +0.09] no difference | +0.02 [-0.06, +0.10] no difference | 0.00 [-0.06, +0.05] no difference | 0.00 [-0.07, +0.07] no difference | 0.00 [-0.06, +0.06] no difference |
| `qwen3-emb-8b` | 0.00 [-0.10, +0.09] no difference | +0.03 [-0.04, +0.11] no difference | +0.01 [-0.07, +0.10] no difference | -0.03 [-0.12, +0.06] no difference | 0.00 [-0.08, +0.08] no difference | 0.00 [-0.06, +0.07] no difference |
| `qwen3-emb-8b-no-prefixes` | +0.01 [-0.08, +0.08] no difference | +0.08 [+0.02, +0.15] better | +0.07 [-0.01, +0.14] no difference | +0.02 [-0.07, +0.09] no difference | +0.06 [0.00, +0.13] no difference | +0.05 [-0.02, +0.11] no difference |
| `e5-instruct` | -0.12 [-0.22, -0.05] worse | -0.10 [-0.17, -0.04] worse | -0.12 [-0.19, -0.05] worse | -0.10 [-0.18, -0.03] worse | -0.11 [-0.19, -0.05] worse | -0.08 [-0.14, -0.01] worse |
| `e5-instruct-no-prefixes` | -0.19 [-0.28, -0.11] worse | -0.14 [-0.22, -0.06] worse | -0.15 [-0.24, -0.06] worse | -0.15 [-0.24, -0.07] worse | -0.13 [-0.20, -0.05] worse | -0.14 [-0.22, -0.07] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `embeddinggemma` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `embeddinggemma-no-prefixes` | en | 0.68 [0.57, 0.79] | 0.79 [0.69, 0.88] | 0.73 [0.62, 0.84] | 0.65 [0.53, 0.75] | 0.77 [0.67, 0.87] | 0.63 [0.53, 0.73] |
| `embeddinggemma-no-prefixes` | ru | 0.69 [0.57, 0.81] | 0.78 [0.66, 0.88] | 0.75 [0.62, 0.85] | 0.74 [0.62, 0.85] | 0.77 [0.66, 0.87] | 0.55 [0.44, 0.66] |
| `embeddinggemma-no-prefixes` | sv | 0.52 [0.39, 0.65] | 0.60 [0.47, 0.74] | 0.56 [0.44, 0.71] | 0.52 [0.39, 0.65] | 0.60 [0.47, 0.74] | 0.39 [0.29, 0.50] |
| `nomic` | en | 0.57 [0.45, 0.69] | 0.67 [0.55, 0.78] | 0.60 [0.47, 0.73] | 0.57 [0.45, 0.68] | 0.67 [0.55, 0.78] | 0.55 [0.44, 0.65] |
| `nomic` | ru | 0.02 [0.00, 0.05] | 0.04 [0.00, 0.09] | 0.04 [0.00, 0.09] | 0.02 [0.00, 0.05] | 0.04 [0.00, 0.09] | 0.02 [0.00, 0.06] |
| `nomic` | sv | 0.08 [0.02, 0.14] | 0.13 [0.05, 0.22] | 0.11 [0.04, 0.18] | 0.08 [0.02, 0.14] | 0.13 [0.05, 0.22] | 0.05 [0.02, 0.08] |
| `nomic-no-prefixes` | en | 0.61 [0.48, 0.72] | 0.69 [0.58, 0.80] | 0.62 [0.49, 0.73] | 0.61 [0.48, 0.72] | 0.67 [0.56, 0.78] | 0.50 [0.40, 0.61] |
| `nomic-no-prefixes` | ru | 0.02 [0.00, 0.05] | 0.02 [0.00, 0.05] | 0.02 [0.00, 0.05] | 0.02 [0.00, 0.05] | 0.02 [0.00, 0.05] | 0.01 [0.00, 0.03] |
| `nomic-no-prefixes` | sv | 0.08 [0.02, 0.15] | 0.11 [0.04, 0.19] | 0.09 [0.02, 0.16] | 0.08 [0.02, 0.15] | 0.11 [0.04, 0.19] | 0.07 [0.02, 0.12] |
| `qwen3-emb-0.6b` | en | 0.61 [0.48, 0.72] | 0.65 [0.54, 0.76] | 0.58 [0.45, 0.71] | 0.58 [0.45, 0.69] | 0.65 [0.54, 0.76] | 0.52 [0.41, 0.63] |
| `qwen3-emb-0.6b` | ru | 0.48 [0.35, 0.60] | 0.53 [0.40, 0.64] | 0.47 [0.35, 0.60] | 0.43 [0.31, 0.55] | 0.53 [0.40, 0.64] | 0.42 [0.30, 0.51] |
| `qwen3-emb-0.6b` | sv | 0.35 [0.22, 0.46] | 0.43 [0.30, 0.55] | 0.40 [0.27, 0.53] | 0.33 [0.21, 0.45] | 0.39 [0.26, 0.51] | 0.29 [0.19, 0.39] |
| `qwen3-emb-0.6b-no-prefixes` | en | 0.60 [0.48, 0.72] | 0.66 [0.55, 0.77] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.65 [0.54, 0.77] | 0.56 [0.45, 0.68] |
| `qwen3-emb-0.6b-no-prefixes` | ru | 0.56 [0.44, 0.68] | 0.61 [0.50, 0.72] | 0.55 [0.42, 0.67] | 0.56 [0.44, 0.68] | 0.61 [0.50, 0.72] | 0.52 [0.41, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | sv | 0.39 [0.27, 0.51] | 0.50 [0.37, 0.63] | 0.45 [0.31, 0.58] | 0.37 [0.25, 0.49] | 0.46 [0.34, 0.58] | 0.31 [0.21, 0.41] |
| `qwen3-emb-4b` | en | 0.64 [0.52, 0.75] | 0.76 [0.65, 0.86] | 0.69 [0.56, 0.80] | 0.59 [0.46, 0.71] | 0.71 [0.60, 0.81] | 0.54 [0.43, 0.65] |
| `qwen3-emb-4b` | ru | 0.63 [0.50, 0.74] | 0.74 [0.62, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.73] | 0.72 [0.60, 0.82] | 0.55 [0.44, 0.64] |
| `qwen3-emb-4b` | sv | 0.57 [0.44, 0.69] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.55 [0.43, 0.67] | 0.65 [0.52, 0.76] | 0.51 [0.40, 0.62] |
| `qwen3-emb-4b-no-prefixes` | en | 0.68 [0.57, 0.79] | 0.78 [0.69, 0.88] | 0.71 [0.58, 0.82] | 0.66 [0.54, 0.77] | 0.76 [0.66, 0.86] | 0.61 [0.50, 0.71] |
| `qwen3-emb-4b-no-prefixes` | ru | 0.67 [0.55, 0.78] | 0.80 [0.71, 0.89] | 0.73 [0.60, 0.84] | 0.67 [0.55, 0.77] | 0.76 [0.65, 0.85] | 0.57 [0.47, 0.66] |
| `qwen3-emb-4b-no-prefixes` | sv | 0.64 [0.52, 0.75] | 0.69 [0.56, 0.80] | 0.65 [0.53, 0.78] | 0.62 [0.49, 0.74] | 0.67 [0.55, 0.78] | 0.55 [0.44, 0.65] |
| `qwen3-emb-8b` | en | 0.66 [0.55, 0.76] | 0.73 [0.63, 0.83] | 0.67 [0.55, 0.78] | 0.59 [0.47, 0.71] | 0.73 [0.63, 0.82] | 0.59 [0.50, 0.70] |
| `qwen3-emb-8b` | ru | 0.74 [0.64, 0.83] | 0.82 [0.73, 0.90] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.80 [0.71, 0.88] | 0.60 [0.51, 0.70] |
| `qwen3-emb-8b` | sv | 0.63 [0.51, 0.74] | 0.73 [0.62, 0.83] | 0.67 [0.55, 0.80] | 0.59 [0.47, 0.71] | 0.67 [0.55, 0.78] | 0.52 [0.42, 0.63] |
| `qwen3-emb-8b-no-prefixes` | en | 0.68 [0.57, 0.79] | 0.82 [0.72, 0.90] | 0.75 [0.62, 0.85] | 0.63 [0.51, 0.75] | 0.80 [0.70, 0.89] | 0.63 [0.53, 0.73] |
| `qwen3-emb-8b-no-prefixes` | ru | 0.73 [0.63, 0.83] | 0.86 [0.77, 0.93] | 0.78 [0.65, 0.89] | 0.71 [0.60, 0.81] | 0.83 [0.73, 0.90] | 0.63 [0.53, 0.72] |
| `qwen3-emb-8b-no-prefixes` | sv | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.71 [0.58, 0.84] | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.61 [0.50, 0.71] |
| `e5-instruct` | en | 0.59 [0.47, 0.70] | 0.67 [0.55, 0.77] | 0.60 [0.47, 0.73] | 0.56 [0.45, 0.68] | 0.65 [0.54, 0.75] | 0.53 [0.43, 0.64] |
| `e5-instruct` | ru | 0.54 [0.41, 0.65] | 0.61 [0.48, 0.72] | 0.55 [0.42, 0.65] | 0.54 [0.41, 0.65] | 0.60 [0.48, 0.71] | 0.47 [0.36, 0.57] |
| `e5-instruct` | sv | 0.54 [0.42, 0.65] | 0.61 [0.50, 0.72] | 0.55 [0.42, 0.67] | 0.54 [0.42, 0.65] | 0.61 [0.50, 0.72] | 0.49 [0.38, 0.59] |
| `e5-instruct-no-prefixes` | en | 0.58 [0.47, 0.70] | 0.66 [0.55, 0.76] | 0.60 [0.49, 0.71] | 0.59 [0.47, 0.70] | 0.67 [0.57, 0.77] | 0.47 [0.37, 0.57] |
| `e5-instruct-no-prefixes` | ru | 0.45 [0.33, 0.57] | 0.56 [0.43, 0.67] | 0.51 [0.38, 0.64] | 0.45 [0.33, 0.55] | 0.58 [0.45, 0.69] | 0.41 [0.30, 0.52] |
| `e5-instruct-no-prefixes` | sv | 0.44 [0.32, 0.56] | 0.55 [0.43, 0.67] | 0.49 [0.38, 0.62] | 0.46 [0.34, 0.58] | 0.58 [0.46, 0.69] | 0.41 [0.31, 0.53] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-no-prefixes` | 0.77 [0.63, 0.88] | 0.67 [0.40, 0.90] | 0.53 [0.32, 0.77] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `nomic` | 0.34 [0.26, 0.43] | 0.17 [0.03, 0.30] | 0.18 [0.08, 0.29] | 0.36 [0.19, 0.53] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `nomic-no-prefixes` | 0.33 [0.25, 0.42] | 0.23 [0.10, 0.37] | 0.18 [0.08, 0.29] | 0.25 [0.11, 0.42] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.52 [0.35, 0.70] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.67 [0.47, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.55 [0.38, 0.72] | 0.67 [0.47, 0.90] | 0.33 [0.14, 0.56] | 0.78 [0.58, 0.94] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.75 [0.58, 0.90] | 0.80 [0.67, 0.97] | 0.45 [0.22, 0.69] | 0.72 [0.44, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.78 [0.61, 0.92] | 0.87 [0.63, 1.00] | 0.51 [0.28, 0.73] | 0.72 [0.50, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `qwen3-emb-8b` | 0.73 [0.56, 0.88] | 0.93 [0.83, 1.00] | 0.59 [0.36, 0.79] | 0.72 [0.44, 0.94] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.84 [0.71, 0.97] | 0.90 [0.70, 1.00] | 0.59 [0.36, 0.80] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `e5-instruct` | 0.74 [0.59, 0.88] | 0.43 [0.13, 0.73] | 0.41 [0.19, 0.62] | 0.64 [0.50, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.71 [0.55, 0.86] | 0.40 [0.10, 0.70] | 0.39 [0.16, 0.61] | 0.67 [0.44, 0.89] | 0.83 [0.61, 1.00] | 0.50 [0.00, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `embeddinggemma-no-prefixes` | 0.77 [0.63, 0.88] | 0.67 [0.40, 0.90] | 0.40 [0.17, 0.67] | 0.67 [0.44, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `nomic` | 0.33 [0.25, 0.43] | 0.17 [0.03, 0.30] | 0.10 [0.00, 0.20] | 0.28 [0.06, 0.50] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `nomic-no-prefixes` | 0.32 [0.23, 0.40] | 0.23 [0.10, 0.37] | 0.10 [0.00, 0.20] | 0.17 [0.00, 0.39] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.23 [0.00, 0.47] | 0.44 [0.11, 0.78] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.53 [0.37, 0.70] | 0.67 [0.47, 0.90] | 0.23 [0.00, 0.47] | 0.56 [0.17, 0.89] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.73 [0.55, 0.90] | 0.80 [0.67, 0.97] | 0.30 [0.00, 0.60] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.75 [0.58, 0.90] | 0.87 [0.63, 1.00] | 0.33 [0.07, 0.60] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.70 [0.52, 0.87] | 0.93 [0.83, 1.00] | 0.40 [0.13, 0.67] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.82 [0.67, 0.97] | 0.90 [0.70, 1.00] | 0.43 [0.17, 0.70] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `e5-instruct` | 0.73 [0.58, 0.87] | 0.43 [0.13, 0.73] | 0.23 [0.00, 0.50] | 0.44 [0.22, 0.67] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.68 [0.52, 0.85] | 0.40 [0.10, 0.70] | 0.27 [0.07, 0.53] | 0.50 [0.22, 0.78] | 0.83 [0.61, 1.00] | 0.33 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-no-prefixes` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.61 [0.38, 0.83] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic` | 0.83 [0.68, 0.98] | 0.40 [0.10, 0.70] | 0.43 [0.19, 0.70] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic-no-prefixes` | 0.83 [0.68, 0.98] | 0.60 [0.30, 0.90] | 0.44 [0.19, 0.72] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.63 [0.40, 0.83] | 0.80 [0.50, 1.00] | 0.43 [0.18, 0.70] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-no-prefixes` | 0.58 [0.35, 0.78] | 0.80 [0.50, 1.00] | 0.44 [0.22, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b` | 0.83 [0.65, 0.98] | 0.80 [0.50, 1.00] | 0.51 [0.28, 0.73] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.83 [0.65, 0.98] | 0.80 [0.50, 1.00] | 0.57 [0.33, 0.79] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.59 [0.33, 0.83] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.73, 1.00] | 0.90 [0.70, 1.00] | 0.59 [0.34, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct` | 0.73 [0.53, 0.90] | 0.50 [0.20, 0.80] | 0.47 [0.22, 0.72] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.78 [0.60, 0.95] | 0.40 [0.10, 0.70] | 0.50 [0.25, 0.75] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-no-prefixes` | 0.75 [0.55, 0.90] | 0.80 [0.50, 1.00] | 0.53 [0.25, 0.80] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `nomic` | 0.05 [0.00, 0.15] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `nomic-no-prefixes` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `qwen3-emb-0.6b` | 0.48 [0.25, 0.68] | 0.40 [0.10, 0.70] | 0.35 [0.10, 0.65] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-no-prefixes` | 0.58 [0.38, 0.78] | 0.60 [0.30, 0.90] | 0.41 [0.16, 0.68] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b` | 0.75 [0.55, 0.95] | 0.90 [0.70, 1.00] | 0.43 [0.15, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.78 [0.58, 0.93] | 0.90 [0.70, 1.00] | 0.62 [0.37, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b` | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 0.65 [0.43, 0.85] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.49, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `e5-instruct` | 0.70 [0.50, 0.85] | 0.40 [0.10, 0.70] | 0.39 [0.17, 0.61] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.63 [0.43, 0.80] | 0.40 [0.10, 0.70] | 0.33 [0.12, 0.57] | 0.75 [0.42, 1.00] | 0.83 [0.50, 1.00] | 0.50 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-no-prefixes` | 0.65 [0.45, 0.85] | 0.50 [0.20, 0.80] | 0.47 [0.20, 0.77] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic` | 0.15 [0.00, 0.30] | 0.10 [0.00, 0.30] | 0.13 [0.00, 0.27] | 0.33 [0.00, 0.67] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `nomic-no-prefixes` | 0.15 [0.00, 0.30] | 0.10 [0.00, 0.30] | 0.10 [0.00, 0.23] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `qwen3-emb-0.6b` | 0.45 [0.25, 0.65] | 0.40 [0.10, 0.70] | 0.10 [0.00, 0.30] | 0.67 [0.33, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `qwen3-emb-0.6b-no-prefixes` | 0.50 [0.25, 0.70] | 0.60 [0.30, 0.90] | 0.15 [0.00, 0.35] | 0.75 [0.58, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `qwen3-emb-4b` | 0.68 [0.48, 0.85] | 0.70 [0.40, 1.00] | 0.41 [0.17, 0.67] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.73 [0.53, 0.90] | 0.90 [0.70, 1.00] | 0.35 [0.10, 0.65] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.68 [0.45, 0.88] | 1.00 [1.00, 1.00] | 0.52 [0.25, 0.80] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.78 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.45 [0.20, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct` | 0.80 [0.60, 0.95] | 0.40 [0.10, 0.70] | 0.36 [0.13, 0.60] | 0.42 [0.17, 0.67] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.73 [0.53, 0.90] | 0.40 [0.10, 0.70] | 0.33 [0.10, 0.57] | 0.50 [0.17, 0.83] | 0.67 [0.33, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-no-prefixes` | 0.64 [0.45, 0.83] | 0.60 [0.37, 0.83] | 0.41 [0.18, 0.67] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `nomic` | 0.26 [0.18, 0.35] | 0.17 [0.03, 0.30] | 0.14 [0.06, 0.25] | 0.17 [0.06, 0.28] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `nomic-no-prefixes` | 0.31 [0.23, 0.40] | 0.13 [0.00, 0.27] | 0.14 [0.06, 0.23] | 0.19 [0.11, 0.28] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.48 [0.32, 0.67] | 0.43 [0.23, 0.67] | 0.21 [0.05, 0.39] | 0.47 [0.22, 0.72] | 0.72 [0.50, 0.94] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.48 [0.31, 0.63] | 0.53 [0.33, 0.77] | 0.26 [0.08, 0.48] | 0.64 [0.42, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.63 [0.44, 0.81] | 0.60 [0.33, 0.87] | 0.31 [0.12, 0.53] | 0.53 [0.25, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.71 [0.53, 0.88] | 0.67 [0.40, 0.90] | 0.36 [0.14, 0.59] | 0.61 [0.33, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.63 [0.42, 0.81] | 0.73 [0.53, 0.93] | 0.37 [0.20, 0.54] | 0.56 [0.25, 0.86] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.68 [0.47, 0.86] | 0.73 [0.50, 0.97] | 0.38 [0.17, 0.60] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct` | 0.68 [0.53, 0.82] | 0.33 [0.10, 0.60] | 0.30 [0.11, 0.53] | 0.47 [0.25, 0.72] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.58 [0.39, 0.75] | 0.40 [0.10, 0.70] | 0.30 [0.10, 0.51] | 0.53 [0.36, 0.72] | 0.72 [0.44, 0.94] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-no-prefixes` | 0.77 [0.63, 0.88] | 0.67 [0.40, 0.90] | 0.48 [0.26, 0.73] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `nomic` | 0.34 [0.26, 0.43] | 0.17 [0.03, 0.30] | 0.18 [0.08, 0.29] | 0.36 [0.19, 0.53] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `nomic-no-prefixes` | 0.33 [0.25, 0.42] | 0.20 [0.07, 0.33] | 0.18 [0.08, 0.29] | 0.25 [0.11, 0.42] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.61 [0.42, 0.83] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.52 [0.35, 0.68] | 0.67 [0.47, 0.90] | 0.33 [0.14, 0.56] | 0.75 [0.58, 0.92] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.73 [0.57, 0.88] | 0.77 [0.57, 0.97] | 0.40 [0.17, 0.65] | 0.69 [0.42, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b-no-prefixes` | 0.76 [0.59, 0.91] | 0.77 [0.53, 1.00] | 0.49 [0.27, 0.72] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `qwen3-emb-8b` | 0.71 [0.53, 0.87] | 0.90 [0.80, 1.00] | 0.54 [0.34, 0.73] | 0.64 [0.42, 0.86] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.83 [0.69, 0.95] | 0.90 [0.70, 1.00] | 0.54 [0.30, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `e5-instruct` | 0.74 [0.59, 0.88] | 0.43 [0.13, 0.73] | 0.40 [0.19, 0.61] | 0.58 [0.42, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct-no-prefixes` | 0.73 [0.57, 0.87] | 0.40 [0.10, 0.70] | 0.40 [0.19, 0.62] | 0.69 [0.50, 0.89] | 0.89 [0.67, 1.00] | 0.50 [0.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-no-prefixes` | 0.69 [0.54, 0.81] | 0.89 [0.77, 1.00] | 0.59 [0.41, 0.77] |
| `nomic` | 0.21 [0.15, 0.28] | 0.36 [0.28, 0.44] | 0.28 [0.15, 0.42] |
| `nomic-no-prefixes` | 0.23 [0.16, 0.29] | 0.32 [0.24, 0.41] | 0.28 [0.17, 0.41] |
| `qwen3-emb-0.6b` | 0.56 [0.39, 0.71] | 0.61 [0.43, 0.76] | 0.44 [0.25, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | 0.65 [0.51, 0.79] | 0.70 [0.53, 0.86] | 0.42 [0.22, 0.64] |
| `qwen3-emb-4b` | 0.71 [0.55, 0.86] | 0.86 [0.73, 0.97] | 0.58 [0.40, 0.77] |
| `qwen3-emb-4b-no-prefixes` | 0.76 [0.62, 0.89] | 0.93 [0.86, 0.98] | 0.59 [0.39, 0.76] |
| `qwen3-emb-8b` | 0.73 [0.59, 0.84] | 0.90 [0.81, 0.97] | 0.67 [0.45, 0.86] |
| `qwen3-emb-8b-no-prefixes` | 0.76 [0.62, 0.90] | 0.94 [0.84, 1.00] | 0.74 [0.56, 0.90] |
| `e5-instruct` | 0.65 [0.48, 0.81] | 0.81 [0.67, 0.92] | 0.42 [0.22, 0.63] |
| `e5-instruct-no-prefixes` | 0.53 [0.38, 0.69] | 0.84 [0.71, 0.95] | 0.41 [0.22, 0.63] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `embeddinggemma-no-prefixes` | 0.62 [0.44, 0.76] | 0.88 [0.76, 1.00] | 0.41 [0.22, 0.62] |
| `nomic` | 0.21 [0.15, 0.28] | 0.25 [0.17, 0.34] | 0.20 [0.09, 0.33] |
| `nomic-no-prefixes` | 0.20 [0.14, 0.26] | 0.30 [0.22, 0.39] | 0.21 [0.10, 0.34] |
| `qwen3-emb-0.6b` | 0.49 [0.33, 0.64] | 0.51 [0.34, 0.68] | 0.32 [0.15, 0.53] |
| `qwen3-emb-0.6b-no-prefixes` | 0.51 [0.37, 0.65] | 0.67 [0.50, 0.84] | 0.34 [0.16, 0.57] |
| `qwen3-emb-4b` | 0.59 [0.42, 0.75] | 0.78 [0.62, 0.92] | 0.39 [0.20, 0.61] |
| `qwen3-emb-4b-no-prefixes` | 0.65 [0.47, 0.80] | 0.86 [0.71, 0.98] | 0.43 [0.24, 0.65] |
| `qwen3-emb-8b` | 0.58 [0.41, 0.73] | 0.77 [0.61, 0.93] | 0.52 [0.32, 0.74] |
| `qwen3-emb-8b-no-prefixes` | 0.62 [0.44, 0.79] | 0.84 [0.69, 0.96] | 0.55 [0.36, 0.76] |
| `e5-instruct` | 0.57 [0.41, 0.72] | 0.67 [0.50, 0.83] | 0.40 [0.21, 0.61] |
| `e5-instruct-no-prefixes` | 0.44 [0.29, 0.60] | 0.73 [0.58, 0.88] | 0.33 [0.16, 0.54] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-no-prefixes` | 0.68 [0.52, 0.81] | 0.89 [0.77, 1.00] | 0.58 [0.40, 0.76] |
| `nomic` | 0.21 [0.15, 0.28] | 0.36 [0.28, 0.44] | 0.28 [0.15, 0.42] |
| `nomic-no-prefixes` | 0.21 [0.15, 0.28] | 0.32 [0.24, 0.41] | 0.28 [0.17, 0.41] |
| `qwen3-emb-0.6b` | 0.54 [0.37, 0.68] | 0.59 [0.41, 0.75] | 0.44 [0.25, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | 0.61 [0.47, 0.75] | 0.70 [0.53, 0.86] | 0.41 [0.22, 0.63] |
| `qwen3-emb-4b` | 0.69 [0.52, 0.85] | 0.84 [0.70, 0.96] | 0.55 [0.35, 0.75] |
| `qwen3-emb-4b-no-prefixes` | 0.73 [0.57, 0.86] | 0.93 [0.86, 0.98] | 0.54 [0.35, 0.74] |
| `qwen3-emb-8b` | 0.72 [0.58, 0.83] | 0.88 [0.77, 0.97] | 0.60 [0.41, 0.78] |
| `qwen3-emb-8b-no-prefixes` | 0.75 [0.60, 0.88] | 0.93 [0.82, 1.00] | 0.72 [0.54, 0.88] |
| `e5-instruct` | 0.65 [0.48, 0.81] | 0.78 [0.64, 0.92] | 0.42 [0.22, 0.63] |
| `e5-instruct-no-prefixes` | 0.56 [0.39, 0.72] | 0.84 [0.71, 0.95] | 0.44 [0.25, 0.65] |

## Failures

### Worst questions of `embeddinggemma`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 59, ru 79, sv 32  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”
- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00; first hit: en 22, ru 40, sv 37  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00; first hit: en 31, ru 22, sv 42  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00; first hit: en 22, ru 62, sv 20  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#002` “Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. Their house was small, for …”
- `oz/en/c02#009` “Hour after hour passed away, and slowly Dorothy got over her fright; but she felt quite lonely, and the wind shrieked so loudly all about her that she nearly be…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00; first hit: en 13, ru 25, sv 55  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00; first hit: en 13, ru 14, sv 58  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `oz/en/c12#025` “The next morning the soldier with the green whiskers led the Lion to the great Throne Room and bade him enter the presence of Oz.  The Lion at once passed throu…”
- `oz/en/c22#003` “As he spoke several of the beasts caught sight of him, and at once the great assemblage hushed as if by magic. The biggest of the tigers came up to the Lion and…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11; first hit: en 13, ru 10, sv 11  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#050` ““He saved our lives and Teddy’s life,” she said to her husband. “Just think, he saved all our lives.”  Rikki-tikki woke up with a jump, for the mongooses are li…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17; first hit: en 9, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33; first hit: en 2, ru 9, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33; first hit: en 9, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

### Largest losses of `embeddinggemma-no-prefixes` against `embeddinggemma`

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 13  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 3, sv 12  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c11#005` ““Oh, yes,” said the girl, “and he is a great coward, too. He will be more afraid of you than you are of him.”  “Well,” said the woman, after thinking it over an…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 15  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `jungle-book/en/c11#018` ““What--what will happen?” said Little Toomai.”
- `oz/en/c16#017` ““Can’t you give me brains?” asked the Scarecrow.  “You don’t need them. You are learning something every day. A baby has brains, but it doesn’t know much. Exper…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru —, sv 19  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `jungle-book/en/c11#018` ““What--what will happen?” said Little Toomai.”
- `alice/en/c12#002` ““The trial cannot proceed,” said the King in a very grave voice, “until all the jurymen are back in their proper places—all,” he repeated with great emphasis, l…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 17, ru 2, sv 27  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 15, ru 12, sv 7  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.75 (−0.25); first hit: en 1, ru 2, sv 14  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

### Largest losses of `nomic` against `embeddinggemma`

**oz-019** (fact) What protection did the Witch of the North give Dorothy for her journey?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 37, ru —, sv —  
Evidence: “no one will dare injure a person who has been kissed by the Witch of the North”  
Top 3 (en):

- `oz/en/c04#007` “Toward evening, when Dorothy was tired with her long walk and began to wonder where she should pass the night, she came to a house rather larger than the rest. …”
- `oz/en/c12#028` ““I haven’t the heart to harm even a Witch,” remarked the Tin Woodman; “but if you go I certainly shall go with you.”  Therefore it was decided to start upon the…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru —, sv —  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `jungle-book/en/c05#003` “Now we must go back to the first tale. When Mowgli left the wolf’s cave after the fight with the Pack at the Council Rock, he went down to the plowed lands wher…”
- `oz/en/c15#002` ““If we walk far enough,” said Dorothy, “I am sure we shall sometime come to some place.”  But day by day passed away, and they still saw nothing before them but…”
- `oz/en/c14#008` ““And I shall get back to Kansas,” cried Dorothy, clapping her hands. “Oh, let us start for the Emerald City tomorrow!”  This they decided to do. The next day th…”

**alice-001** (fact) What was written on the label of the bottle Alice found on the glass table?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “with the words “DRINK ME,” beautifully printed on it in large letters”  
Top 3 (en):

- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”
- `alice/en/c01#004` “Either the well was very deep, or she fell very slowly, for she had plenty of time as she went down to look about her and to wonder what was going to happen nex…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru —, sv —  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c01#009` “Alice was not a bit hurt, and she jumped up on to her feet in a moment: she looked up, but it was all dark overhead; before her was another long passage, and th…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru —, sv —  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c04#019` “Alice noticed with some surprise that the pebbles were all turning into little cakes as they lay on the floor, and a bright idea came into her head. “If I eat o…”
- `alice/en/c06#011` “Alice caught the baby with some difficulty, as it was a queer-shaped little creature, and held out its arms and legs in all directions, “just like a star-fish,”…”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 46  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”
- `alice/en/c09#004` ““Ah, well! It means much the same thing,” said the Duchess, digging her sharp little chin into Alice’s shoulder as she added, “and the moral of that is—‘Take ca…”

**alice-020** (paraphrase) Why could Alice not explain to the smoking insect who she was?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru —, sv —  
Evidence: “being so many different sizes in a day is very confusing”  
Top 3 (en):

- `alice/en/c04#024` “The great question certainly was, what? Alice looked all round her at the flowers and the blades of grass, but she did not see anything that looked like the rig…”
- `alice/en/c08#006` “Alice was rather doubtful whether she ought not to lie down on her face like the three gardeners, but she could not remember ever having heard of such a rule at…”
- `alice/en/c05#001` “Chapter V. Advice from a Caterpillar  The Caterpillar and Alice looked at each other for some time in silence: at last the Caterpillar took the hookah out of it…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#003` ““Would you tell me,” said Alice, a little timidly, “why you are painting those roses?”  Five and Seven said nothing, but looked at Two. Two began in a low voice…”
- `alice/en/c08#001` “Chapter VIII. The Queen’s Croquet-Ground  A large rose-tree stood near the entrance of the garden: the roses growing on it were white, but there were three gard…”
- `alice/en/c08#002` ““Yes, it is his business!” said Five, “and I’ll tell him—it was for bringing the cook tulip-roots instead of onions.”  Seven flung down his brush, and had just …”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru —, sv —  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#014` ““Certainly not!” said Alice indignantly.  “Ah! then yours wasn’t a really good school,” said the Mock Turtle in a tone of great relief. “Now at ours they had at…”
- `alice/en/c09#016` ““I never went to him,” the Mock Turtle said with a sigh: “he taught Laughing and Grief, they used to say.”  “So he did, so he did,” said the Gryphon, sighing in…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 72  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c04#019` “Alice noticed with some surprise that the pebbles were all turning into little cakes as they lay on the floor, and a bright idea came into her head. “If I eat o…”
- `alice/en/c12#013` “First, she dreamed of little Alice herself, and once again the tiny hands were clasped upon her knee, and the bright eager eyes were looking up into hers—she co…”

### Largest losses of `nomic-no-prefixes` against `embeddinggemma`

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru —, sv —  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#004` ““It is the same thing with you,” said the Hatter, and here the conversation dropped, and the party sat silent for a minute, while Alice thought over all she cou…”
- `alice/en/c07#002` ““It wasn’t very civil of you to sit down without being invited,” said the March Hare.  “I didn’t know it was your table,” said Alice; “it’s laid for a great man…”
- `alice/en/c07#005` “The March Hare took the watch and looked at it gloomily: then he dipped it into his cup of tea, and looked at it again: but he could think of nothing better to …”

**oz-019** (fact) What protection did the Witch of the North give Dorothy for her journey?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 16, ru —, sv 71  
Evidence: “no one will dare injure a person who has been kissed by the Witch of the North”  
Top 3 (en):

- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”
- `oz/en/c12#028` ““I haven’t the heart to harm even a Witch,” remarked the Tin Woodman; “but if you go I certainly shall go with you.”  Therefore it was decided to start upon the…”
- `oz/en/c13#015` “But Dorothy they did not harm at all. She stood, with Toto in her arms, watching the sad fate of her comrades and thinking it would soon be her turn. The leader…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 39, ru —, sv —  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#002` ““If we walk far enough,” said Dorothy, “I am sure we shall sometime come to some place.”  But day by day passed away, and they still saw nothing before them but…”
- `oz/en/c21#005` ““How shall we get down?” asked Dorothy.  They found the ladder so heavy they could not pull it up, so the Scarecrow fell off the wall and the others jumped down…”
- `oz/en/c13#003` “The Emerald City was soon left far behind. As they advanced the ground became rougher and hillier, for there were no farms nor houses in this country of the Wes…”

**alice-001** (fact) What was written on the label of the bottle Alice found on the glass table?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “with the words “DRINK ME,” beautifully printed on it in large letters”  
Top 3 (en):

- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”
- `alice/en/c01#004` “Either the well was very deep, or she fell very slowly, for she had plenty of time as she went down to look about her and to wonder what was going to happen nex…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 5, ru —, sv —  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c02#004` “After a time she heard a little pattering of feet in the distance, and she hastily dried her eyes to see what was coming. It was the White Rabbit returning, spl…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru —, sv —  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#013` “The baby grunted again, and Alice looked very anxiously into its face to see what was the matter with it. There could be no doubt that it had a very turn-up nos…”
- `alice/en/c06#012` “As soon as she had made out the proper way of nursing it, (which was to twist it up into a sort of knot, and then keep tight hold of its right ear and left foot…”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 66, sv 56  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”
- `alice/en/c09#002` ““When I’m a Duchess,” she said to herself, (not in a very hopeful tone though), “I won’t have any pepper in my kitchen at all. Soup does very well without—Maybe…”

**alice-020** (paraphrase) Why could Alice not explain to the smoking insect who she was?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru —, sv —  
Evidence: “being so many different sizes in a day is very confusing”  
Top 3 (en):

- `alice/en/c04#024` “The great question certainly was, what? Alice looked all round her at the flowers and the blades of grass, but she did not see anything that looked like the rig…”
- `alice/en/c05#002` ““It isn’t,” said the Caterpillar.  “Well, perhaps you haven’t found it so yet,” said Alice; “but when you have to turn into a chrysalis—you will some day, you k…”
- `alice/en/c08#006` “Alice was rather doubtful whether she ought not to lie down on her face like the three gardeners, but she could not remember ever having heard of such a rule at…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#003` ““Would you tell me,” said Alice, a little timidly, “why you are painting those roses?”  Five and Seven said nothing, but looked at Two. Two began in a low voice…”
- `alice/en/c08#002` ““Yes, it is his business!” said Five, “and I’ll tell him—it was for bringing the cook tulip-roots instead of onions.”  Seven flung down his brush, and had just …”
- `alice/en/c08#001` “Chapter VIII. The Queen’s Croquet-Ground  A large rose-tree stood near the entrance of the garden: the roses growing on it were white, but there were three gard…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru —, sv —  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#016` ““I never went to him,” the Mock Turtle said with a sigh: “he taught Laughing and Grief, they used to say.”  “So he did, so he did,” said the Gryphon, sighing in…”
- `alice/en/c09#015` ““Yes,” said Alice doubtfully: “it means—to—make—anything—prettier.”  “Well, then,” the Gryphon went on, “if you don’t know what to uglify is, you are a simpleto…”

### Largest losses of `qwen3-emb-0.6b` against `embeddinggemma`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 27, ru 44, sv 40  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c02#004` “After a time she heard a little pattering of feet in the distance, and she hastily dried her eyes to see what was coming. It was the White Rabbit returning, spl…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c12#006` ““That proves his guilt,” said the Queen.  “It proves nothing of the sort!” said Alice. “Why, you don’t even know what they’re about!”  “Read them,” said the Kin…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 34, sv 29  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c03#013` ““Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of.”  “Is he a good man?” inq…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”
- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 19, ru 4, sv 24  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#007` ““They all can,” said the Duchess; “and most of ’em do.”  “I don’t know of any that do,” Alice said very politely, feeling quite pleased to have got into a conve…”
- `alice/en/c06#009` “Alice glanced rather anxiously at the cook, to see if she meant to take the hint; but the cook was busily stirring the soup, and seemed not to be listening, so …”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 13, sv 22  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”

**alice-020** (paraphrase) Why could Alice not explain to the smoking insect who she was?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 11, sv 16  
Evidence: “being so many different sizes in a day is very confusing”  
Top 3 (en):

- `alice/en/c05#010` ““What can all that green stuff be?” said Alice. “And where have my shoulders got to? And oh, my poor hands, how is it I can’t see you?” She was moving them abou…”
- `alice/en/c05#012` ““I’m very sorry you’ve been annoyed,” said Alice, who was beginning to see its meaning.  “And just as I’d taken the highest tree in the wood,” continued the Pig…”
- `alice/en/c01#018` ““Come, there’s no use in crying like that!” said Alice to herself, rather sharply; “I advise you to leave off this minute!” She generally gave herself very good…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 27, sv —  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 17, sv 30  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c13#003` “The Emerald City was soon left far behind. As they advanced the ground became rougher and hillier, for there were no farms nor houses in this country of the Wes…”
- `oz/en/c20#004` ““Oz was not such a bad Wizard, after all,” said the Tin Woodman, as he felt his heart rattling around in his breast.  “He knew how to give me brains, and very g…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c13#008` ““Go to the strangers and sting them to death!” commanded the Witch, and the bees turned and flew rapidly until they came to where Dorothy and her friends were w…”
- `oz/en/c17#003` “Dorothy looked at him curiously. His head was quite bulged out at the top with brains.  “How do you feel?” she asked.  “I feel wise indeed,” he answered earnest…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.33, baseline 0.75 (−0.42); first hit: en 2, ru 1, sv 38  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”

### Largest losses of `qwen3-emb-0.6b-no-prefixes` against `embeddinggemma`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 28, sv 29  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c04#017` ““We must burn the house down!” said the Rabbit’s voice; and Alice called out as loud as she could, “If you do, I’ll set Dinah at you!”  There was a dead silence…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 22, ru 2, sv 25  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#007` ““They all can,” said the Duchess; “and most of ’em do.”  “I don’t know of any that do,” Alice said very politely, feeling quite pleased to have got into a conve…”
- `alice/en/c09#006` ““That’s nothing to what I could say if I chose,” the Duchess replied, in a pleased tone.  “Pray don’t trouble yourself to say it any longer than that,” said Ali…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 22, ru 27, sv 10  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”
- `oz/en/c03#013` ““Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of.”  “Is he a good man?” inq…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 30, sv 93  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c16#018` ““But how about my courage?” asked the Lion anxiously.  “You have plenty of courage, I am sure,” answered Oz. “All you need is confidence in yourself. There is n…”
- `oz/en/c12#027` ““And I shall never have a heart,” spoke the Tin Woodman.  “And I shall never see Aunt Em and Uncle Henry,” said Dorothy, beginning to cry.  “Be careful!” cried …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 12, ru 24, sv 48  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#003` “Now we must go back to the first tale. When Mowgli left the wolf’s cave after the fight with the Pack at the Council Rock, he went down to the plowed lands wher…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.50 (−0.50); first hit: en 26, ru 13, sv 27  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.33, baseline 0.75 (−0.42); first hit: en 3, ru 1, sv 23  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 5, sv —  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 15, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c03#004` ““Not I!” said the Lory hastily.  “I thought you did,” said the Mouse. “—I proceed. ‘Edwin and Morcar, the earls of Mercia and Northumbria, declared for him: and…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 3, sv 54  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#012` “These words were followed by a very long silence, broken only by an occasional exclamation of “Hjckrrh!” from the Gryphon, and the constant heavy sobbing of the…”
- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#011` “So they went up to the Mock Turtle, who looked at them with large eyes full of tears, but said nothing.  “This here young lady,” said the Gryphon, “she wants fo…”

### Largest losses of `qwen3-emb-4b` against `embeddinggemma`

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 24, ru 49, sv 97  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”
- `oz/en/c24#002` “Dorothy told the Witch all her story: how the cyclone had brought her to the Land of Oz, how she had found her companions, and of the wonderful adventures they …”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c05#010` ““What can all that green stuff be?” said Alice. “And where have my shoulders got to? And oh, my poor hands, how is it I can’t see you?” She was moving them abou…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 11  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c08#011` ““We are lost, for they will surely tear us to pieces with their sharp claws. But stand close behind me, and I will fight them as long as I am alive.”  “Wait a m…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 9, ru 10, sv 5  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c08#011` ““We are lost, for they will surely tear us to pieces with their sharp claws. But stand close behind me, and I will fight them as long as I am alive.”  “Wait a m…”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 49, ru 13, sv 22  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 10, ru 17, sv 38  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#022` ““We sat down--a hundred of us,” the camel went on, “in a big square, and the men piled our packs and saddles, outside the square, and they fired over our backs,…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 7, ru 27, sv 13  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 20, ru 100, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c16#009` ““You’re more than that,” said the Scarecrow, in a grieved tone; “you’re a humbug.”  “Exactly so!” declared the little man, rubbing his hands together as if it p…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.75 (−0.25); first hit: en 5, ru 2, sv 4  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#013` “The players all played at once without waiting for turns, quarrelling all the while, and fighting for the hedgehogs; and in a very short time the Queen was in a…”
- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”
- `alice/en/c11#001` “Chapter XI. Who Stole the Tarts?  The King and Queen of Hearts were seated on their throne when they arrived, with a great crowd assembled about them—all sorts …”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.11, baseline 0.33 (−0.22); first hit: en 2, ru 23, sv 49  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#003` ““For my part, I am content in knowing I am as brave as any beast that ever lived, if not braver,” said the Lion modestly.  “If Dorothy would only be contented t…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”
- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”

### Largest losses of `qwen3-emb-4b-no-prefixes` against `embeddinggemma`

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 17, ru 9, sv 20  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”
- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 13, ru 3, sv 3  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 59, ru 49, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#013` “Just then she heard something splashing about in the pool a little way off, and she swam nearer to make out what it was: at first she thought it must be a walru…”
- `alice/en/c05#010` ““What can all that green stuff be?” said Alice. “And where have my shoulders got to? And oh, my poor hands, how is it I can’t see you?” She was moving them abou…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 2, ru 1, sv 3  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 16, ru 17, sv 13  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#002` “This is the story of the great war that Rikki-tikki-tavi fought single-handed, through the bath-rooms of the big bungalow in Segowlee cantonment. Darzee, the Ta…”
- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67, baseline 0.75 (−0.08); first hit: en 4, ru 2, sv 7  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#013` “The players all played at once without waiting for turns, quarrelling all the while, and fighting for the hedgehogs; and in a very short time the Queen was in a…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”

### Largest losses of `qwen3-emb-8b` against `embeddinggemma`

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 6, ru 15, sv 34  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c16#009` ““You’re more than that,” said the Scarecrow, in a grieved tone; “you’re a humbug.”  “Exactly so!” declared the little man, rubbing his hands together as if it p…”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 16, ru 27, sv 23  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 19, ru 10, sv 5  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c09#006` ““That’s nothing to what I could say if I chose,” the Duchess replied, in a pleased tone.  “Pray don’t trouble yourself to say it any longer than that,” said Ali…”
- `alice/en/c09#001` “Chapter IX. The Mock Turtle’s Story  “You can’t think how glad I am to see you again, you dear old thing!” said the Duchess, as she tucked her arm affectionatel…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 5, sv 15  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 2, sv 14  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 3, ru 5, sv 5  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#012` “These words were followed by a very long silence, broken only by an occasional exclamation of “Hjckrrh!” from the Gryphon, and the constant heavy sobbing of the…”
- `alice/en/c09#015` ““Yes,” said Alice doubtfully: “it means—to—make—anything—prettier.”  “Well, then,” the Gryphon went on, “if you don’t know what to uglify is, you are a simpleto…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 6, ru 6, sv 10  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c06#003` “Just then another groan reached their ears, and the sound seemed to come from behind them. They turned and walked through the forest a few steps, when Dorothy d…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 0.33 (−0.17); first hit: en 16, ru 4, sv 18  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 2, ru 2, sv 1  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”

### Largest losses of `qwen3-emb-8b-no-prefixes` against `embeddinggemma`

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 5, ru 14, sv 20  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#013` “It was not such an awful voice as she had expected to come from the big Head; so she took courage and answered:  “I am Dorothy, the Small and Meek. I have come …”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 2, ru 2, sv 1  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 27, ru 38, sv 35  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#040` “Teddy’s eyes were fixed on his father, and all his father could do was to whisper, “Sit still, Teddy. You mustn’t move. Teddy, keep still.”  Then Rikki-tikki ca…”
- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67, baseline 0.75 (−0.08); first hit: en 2, ru 1, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#013` “The players all played at once without waiting for turns, quarrelling all the while, and fighting for the hedgehogs; and in a very short time the Queen was in a…”

### Largest losses of `e5-instruct` against `embeddinggemma`

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 72, sv 75  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”
- `oz/en/c13#002` ““Oh, that is different,” said the Guardian of the Gates. “No one has ever destroyed her before, so I naturally thought she would make slaves of you, as she has …”
- `oz/en/c13#010` “When they returned to the castle the Wicked Witch beat them well with a strap, and sent them back to their work, after which she sat down to think what she shou…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 22, sv 14  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c05#003` “The Scarecrow listened carefully, and said, “I cannot understand why you should wish to leave this beautiful country and go back to the dry, gray place you call…”
- `oz/en/c07#011` ““This will serve me a lesson,” said he, “to look where I step. For if I should kill another bug or beetle I should surely cry again, and crying rusts my jaws so…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 12, ru 17, sv 11  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 51, ru 18, sv 11  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#006` “From a little hill called Hutchinson’s Hill, you could look over three and a half miles of ground covered with fighting seals; and the surf was dotted all over …”
- `jungle-book/en/c07#063` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#041` “That autumn he left the beach as soon as he could, and set off alone because of a notion in his bullet-head. He was going to find Sea Cow, if there was such a p…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 3, ru 11, sv 9  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#012` “These words were followed by a very long silence, broken only by an occasional exclamation of “Hjckrrh!” from the Gryphon, and the constant heavy sobbing of the…”
- `alice/en/c09#015` ““Yes,” said Alice doubtfully: “it means—to—make—anything—prettier.”  “Well, then,” the Gryphon went on, “if you don’t know what to uglify is, you are a simpleto…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 19, ru 2, sv 3  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#017` ““We must burn the house down!” said the Rabbit’s voice; and Alice called out as loud as she could, “If you do, I’ll set Dinah at you!”  There was a dead silence…”
- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c02#004` “After a time she heard a little pattering of feet in the distance, and she hastily dried her eyes to see what was coming. It was the White Rabbit returning, spl…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 43, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 7, sv 12  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#002` ““It wasn’t very civil of you to sit down without being invited,” said the March Hare.  “I didn’t know it was your table,” said Alice; “it’s laid for a great man…”
- `alice/en/c06#018` ““I thought it would,” said the Cat, and vanished again.  Alice waited a little, half expecting to see it again, but it did not appear, and after a minute or two…”
- `alice/en/c07#013` ““I want a clean cup,” interrupted the Hatter: “let’s all move one place on.”  He moved on as he spoke, and the Dormouse followed him: the March Hare moved into …”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en —, ru 48, sv 66  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 2, sv 18  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#055` “Ever since Akela had been deposed, the Pack had been without a leader, hunting and fighting at their own pleasure. But they answered the call from habit; and so…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”

### Largest losses of `e5-instruct-no-prefixes` against `embeddinggemma`

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 20, ru 55, sv 37  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c13#010` “When they returned to the castle the Wicked Witch beat them well with a strap, and sent them back to their work, after which she sat down to think what she shou…”
- `jungle-book/en/c05#002` “What of the hunting, hunter bold? Brother, the watch was long and cold. What of the quarry ye went to kill? Brother, he crops in the jungle still. Where is the …”
- `jungle-book/en/c11#018` ““What--what will happen?” said Little Toomai.”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 55, sv 67  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `jungle-book/en/c11#018` ““What--what will happen?” said Little Toomai.”
- `oz/en/c05#003` “The Scarecrow listened carefully, and said, “I cannot understand why you should wish to leave this beautiful country and go back to the dry, gray place you call…”
- `jungle-book/en/c03#015` ““I--I? How was I to guess he would play with such dirt. The Monkey People! Faugh!””

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 14, ru 9, sv 16  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c11#008` ““I don’t know,” replied Dorothy sorrowfully, “but it is my home, and I’m sure it’s somewhere.”  “Very likely. Well, Oz can do anything; so I suppose he will fin…”

**oz-048** (detail) How many eyes did the Beast have when Oz appeared to the Tin Woodman?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 26, sv 27  
Evidence: “there were five eyes in its face”  
Top 3 (en):

- `oz/en/c12#022` “But when the Woodman entered the great Throne Room he saw neither the Head nor the Lady, for Oz had taken the shape of a most terrible Beast. It was nearly as b…”
- `oz/en/c12#023` ““Why should I do this?” demanded the Beast.  “Because I ask it, and you alone can grant my request,” answered the Woodman.  Oz gave a low growl at this, but sai…”
- `oz/en/c12#020` ““Oz has sent for you. Follow me.”  So the Tin Woodman followed him and came to the great Throne Room. He did not know whether he would find Oz a lovely Lady or …”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 11, ru 30, sv 14  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#004` “I knew who “they” were, so I put on my boots and waterproof and scuttled out into the slush. Little Vixen, my fox terrier, went out through the other side; and …”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 53, ru 31, sv 39  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#006` “From a little hill called Hutchinson’s Hill, you could look over three and a half miles of ground covered with fighting seals; and the surf was dotted all over …”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 2, ru 2, sv 14  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 4, ru 14, sv 8  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”
- `alice/en/c09#012` “These words were followed by a very long silence, broken only by an occasional exclamation of “Hjckrrh!” from the Gryphon, and the constant heavy sobbing of the…”
- `alice/en/c10#002` ““Why,” said the Gryphon, “you first form into a line along the sea-shore—”  “Two lines!” cried the Mock Turtle. “Seals, turtles, salmon, and so on; then, when y…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 58, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `jungle-book/en/c09#029` ““It must be the head”’ he said at last; “the head above the hood. And, when I am once there, I must not let go.””
- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”

**oz-047** (detail) At what time did the frightened Wizard tell the travellers to come to the Throne Room after the Witch was dead?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 11  
Evidence: “four minutes after nine o’clock the next morning”  
Top 3 (en):

- `oz/en/c16#004` “The soldier had the news carried straight to Oz that Dorothy and the other travelers had come back again, after destroying the Wicked Witch; but Oz made no repl…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c13#010` “When they returned to the castle the Wicked Witch beat them well with a strap, and sent them back to their work, after which she sat down to think what she shou…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `embeddinggemma-no-prefixes` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 0 | 213 | 0 | local | 26.0 s |
| `nomic` | nomic | `text-embedding-nomic-embed-text-v1.5` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `nomic-no-prefixes` | nomic | `text-embedding-nomic-embed-text-v1.5` | 1,113 | 0 | 213 | 0 | local | 14.5 s |
| `qwen3-emb-0.6b` | qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-0.6b-no-prefixes` | qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 930 | 183 | 0 | local | 6.1 s |
| `qwen3-emb-4b` | qwen3-emb-4b | `text-embedding-qwen3-embedding-4b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-4b-no-prefixes` | qwen3-emb-4b | `text-embedding-qwen3-embedding-4b` | 1,113 | 930 | 183 | 0 | local | 8.9 s |
| `qwen3-emb-8b` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b-no-prefixes` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 930 | 183 | 0 | local | 11.7 s |
| `e5-instruct` | e5-instruct | `text-embedding-multilingual-e5-large-instruct` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `e5-instruct-no-prefixes` | e5-instruct | `text-embedding-multilingual-e5-large-instruct` | 1,113 | 930 | 183 | 0 | local | 6.0 s |

## Effective configurations

<details><summary><code>embeddinggemma</code></summary>

```json
{
  "name": "embeddinggemma",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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

<details><summary><code>embeddinggemma-no-prefixes</code></summary>

```json
{
  "name": "embeddinggemma-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "prefixes": false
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

<details><summary><code>nomic</code></summary>

```json
{
  "name": "nomic",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "nomic",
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

<details><summary><code>nomic-no-prefixes</code></summary>

```json
{
  "name": "nomic-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "nomic",
    "prefixes": false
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

<details><summary><code>qwen3-emb-0.6b</code></summary>

```json
{
  "name": "qwen3-emb-0.6b",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-0.6b",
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

<details><summary><code>qwen3-emb-0.6b-no-prefixes</code></summary>

```json
{
  "name": "qwen3-emb-0.6b-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-0.6b",
    "prefixes": false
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

<details><summary><code>qwen3-emb-4b</code></summary>

```json
{
  "name": "qwen3-emb-4b",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-4b",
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

<details><summary><code>qwen3-emb-4b-no-prefixes</code></summary>

```json
{
  "name": "qwen3-emb-4b-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-4b",
    "prefixes": false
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

<details><summary><code>qwen3-emb-8b</code></summary>

```json
{
  "name": "qwen3-emb-8b",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-8b",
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

<details><summary><code>qwen3-emb-8b-no-prefixes</code></summary>

```json
{
  "name": "qwen3-emb-8b-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "qwen3-emb-8b",
    "prefixes": false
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

<details><summary><code>e5-instruct</code></summary>

```json
{
  "name": "e5-instruct",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "e5-instruct",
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

<details><summary><code>e5-instruct-no-prefixes</code></summary>

```json
{
  "name": "e5-instruct-no-prefixes",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + EmbeddingGemma + dense, k = 10.",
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
    "embedding": "e5-instruct",
    "prefixes": false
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

Each profile with and without its prefixes (documents and queries), dev.

- **Qwen3-Embedding is better without the instruction prefix**, at every size: 0.6B recall@B2000 +0.05
  [+0.01, +0.11], 4B +0.04 [−0.00, +0.09] (recall@10 and MRR better), 8B +0.06 [+0.01, +0.12]. The documents
  have no prefix either way, so only the query changed. A second wording (the model card's
  web-search instruction, [qwen3-instruction report](2026-12-11_EXP-04_qwen3-instruction-dev.md)) sits between ours and
  none. Likely cause: the GGUF served by LM Studio pools the last token without the `<|endoftext|>` the model was
  trained with, so the instruction shifts the query vector more than it guides it; we did not verify this.
- `embeddinggemma` and `e5-instruct`: no difference at the budgets, but MRR is worse without the prefixes
  (−0.05 [−0.09, −0.00] and −0.07 [−0.12, −0.01]): their prefixes help ranking a little.
- `nomic`: no difference (it fails ru/sv either way).
- Hypothesis "prefixes matter more for small models": refuted. The prefixes help the models trained with fixed task
  prefixes (EmbeddingGemma, e5) a little and hurt the instruction-tuned Qwen3 at every size.
