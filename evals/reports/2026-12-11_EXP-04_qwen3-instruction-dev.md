# EXP-04 — qwen3-instruction-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `2e2873d+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `qwen3-emb-8b` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `qwen3-emb-8b` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | embed 0.55 / 0.81 ms, search 5.14 / 7.61 ms |
| `qwen3-emb-8b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.9 s | embed 0.54 / 0.76 ms, search 1.02 / 1.19 ms |
| `qwen3-emb-8b-card` | dense | paragraph-pack-256-o1 | qwen3-emb-8b-card (`text-embedding-qwen3-embedding-8b`), 4096 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 55 / 71 ms, search 0.89 / 1.12 ms |
| `qwen3-emb-0.6b` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b (`text-embedding-qwen3-embedding-0.6b`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.34 / 0.56 ms, search 0.34 / 0.40 ms |
| `qwen3-emb-0.6b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b (`text-embedding-qwen3-embedding-0.6b`), 1024 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.33 / 0.68 ms, search 0.34 / 0.39 ms |
| `qwen3-emb-0.6b-card` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b-card (`text-embedding-qwen3-embedding-0.6b`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 27 / 35 ms, search 0.34 / 0.42 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `qwen3-emb-8b` | 0.68 [0.58, 0.77] | 0.76 [0.67, 0.84] | 0.69 [0.58, 0.79] | 0.62 [0.52, 0.73] | 0.73 [0.65, 0.82] | 0.57 [0.48, 0.66] | 2,146 |
| `qwen3-emb-8b-no-prefixes` | **0.69 [0.59, 0.78]** | **0.81 [0.73, 0.89]** | **0.75 [0.63, 0.84]** | **0.67 [0.56, 0.77]** | **0.79 [0.71, 0.87]** | **0.62 [0.52, 0.72]** | 2,105 |
| `qwen3-emb-8b-card` | 0.68 [0.58, 0.78] | 0.78 [0.68, 0.86] | 0.70 [0.59, 0.81] | 0.66 [0.56, 0.76] | 0.76 [0.67, 0.84] | 0.62 [0.52, 0.71] | 2,141 |
| `qwen3-emb-0.6b` | 0.48 [0.38, 0.57] | 0.54 [0.44, 0.63] | 0.48 [0.38, 0.59] | 0.44 [0.35, 0.54] | 0.52 [0.42, 0.62] | 0.41 [0.32, 0.49] | 2,157 |
| `qwen3-emb-0.6b-no-prefixes` | 0.52 [0.41, 0.62] | 0.59 [0.49, 0.69] | 0.53 [0.42, 0.64] | 0.51 [0.41, 0.61] | 0.58 [0.48, 0.67] | 0.46 [0.38, 0.56] | 2,034 |
| `qwen3-emb-0.6b-card` | 0.48 [0.38, 0.58] | 0.55 [0.45, 0.65] | 0.50 [0.39, 0.61] | 0.47 [0.36, 0.56] | 0.54 [0.44, 0.63] | 0.44 [0.35, 0.53] | 2,093 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `qwen3-emb-8b` | 0.41 | 0.58 | 0.68 | 0.76 | 0.87 | 0.38 | 0.52 | 0.61 | 0.69 | 0.83 | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | 0.57 | 211 | 643 | 1,074 | 2,146 | 4,296 | 0.007 |
| `qwen3-emb-8b-no-prefixes` | 0.46 | 0.62 | 0.69 | 0.81 | 0.91 | 0.42 | 0.56 | 0.62 | 0.75 | 0.87 | 0.55 | 0.67 | 0.73 | 0.79 | 0.86 | 0.89 | 0.62 | 204 | 621 | 1,058 | 2,105 | 4,205 | 0.007 |
| `qwen3-emb-8b-card` | 0.45 | 0.62 | 0.68 | 0.78 | 0.87 | 0.41 | 0.55 | 0.62 | 0.70 | 0.84 | 0.56 | 0.66 | 0.72 | 0.76 | 0.82 | 0.87 | 0.62 | 205 | 635 | 1,067 | 2,141 | 4,265 | 0.007 |
| `qwen3-emb-0.6b` | 0.27 | 0.39 | 0.48 | 0.54 | 0.64 | 0.24 | 0.35 | 0.44 | 0.48 | 0.58 | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | 0.41 | 213 | 645 | 1,078 | 2,157 | 4,282 | 0.005 |
| `qwen3-emb-0.6b-no-prefixes` | 0.32 | 0.45 | 0.52 | 0.59 | 0.65 | 0.28 | 0.42 | 0.47 | 0.53 | 0.59 | 0.41 | 0.51 | 0.53 | 0.58 | 0.63 | 0.65 | 0.46 | 198 | 604 | 1,021 | 2,034 | 4,110 | 0.005 |
| `qwen3-emb-0.6b-card` | 0.30 | 0.44 | 0.48 | 0.55 | 0.64 | 0.27 | 0.40 | 0.44 | 0.50 | 0.58 | 0.37 | 0.47 | 0.49 | 0.54 | 0.58 | 0.63 | 0.44 | 207 | 635 | 1,055 | 2,093 | 4,193 | 0.005 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `qwen3-emb-8b` | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | ≈ 10 |
| `qwen3-emb-8b-no-prefixes` | 0.55 | **0.67** | **0.73** | **0.79** | **0.86** | **0.89** | ≈ 10 |
| `qwen3-emb-8b-card` | **0.56** | 0.66 | 0.72 | 0.76 | 0.82 | 0.87 | ≈ 10 |
| `qwen3-emb-0.6b` | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | ≈ 10 |
| `qwen3-emb-0.6b-no-prefixes` | 0.41 | 0.51 | 0.53 | 0.58 | 0.63 | 0.65 | ≈ 10 |
| `qwen3-emb-0.6b-card` | 0.37 | 0.47 | 0.49 | 0.54 | 0.58 | 0.63 | ≈ 10 |

## Paired comparison with `qwen3-emb-8b`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b-no-prefixes` | +0.01 [-0.04, +0.06] no difference | +0.05 [-0.01, +0.11] no difference | +0.05 [-0.01, +0.12] no difference | +0.04 [-0.01, +0.10] no difference | +0.06 [+0.01, +0.12] better | +0.05 [+0.01, +0.09] better |
| `qwen3-emb-8b-card` | 0.00 [-0.03, +0.04] no difference | +0.02 [-0.02, +0.05] no difference | +0.01 [-0.02, +0.05] no difference | +0.04 [-0.01, +0.08] no difference | +0.03 [-0.01, +0.07] no difference | +0.04 [+0.01, +0.08] better |
| `qwen3-emb-0.6b` | -0.20 [-0.29, -0.11] worse | -0.23 [-0.31, -0.14] worse | -0.21 [-0.30, -0.12] worse | -0.18 [-0.27, -0.09] worse | -0.21 [-0.30, -0.12] worse | -0.16 [-0.24, -0.09] worse |
| `qwen3-emb-0.6b-no-prefixes` | -0.16 [-0.24, -0.08] worse | -0.17 [-0.26, -0.08] worse | -0.16 [-0.25, -0.07] worse | -0.11 [-0.19, -0.03] worse | -0.16 [-0.24, -0.08] worse | -0.11 [-0.17, -0.05] worse |
| `qwen3-emb-0.6b-card` | -0.20 [-0.28, -0.12] worse | -0.21 [-0.29, -0.12] worse | -0.19 [-0.27, -0.11] worse | -0.16 [-0.23, -0.08] worse | -0.19 [-0.27, -0.11] worse | -0.14 [-0.21, -0.07] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | en | 0.66 [0.55, 0.76] | 0.73 [0.63, 0.83] | 0.67 [0.55, 0.78] | 0.59 [0.47, 0.71] | 0.73 [0.63, 0.82] | 0.59 [0.50, 0.70] |
| `qwen3-emb-8b` | ru | 0.74 [0.64, 0.83] | 0.82 [0.73, 0.90] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.80 [0.71, 0.88] | 0.60 [0.51, 0.70] |
| `qwen3-emb-8b` | sv | 0.63 [0.51, 0.74] | 0.73 [0.62, 0.83] | 0.67 [0.55, 0.80] | 0.59 [0.47, 0.71] | 0.67 [0.55, 0.78] | 0.52 [0.42, 0.63] |
| `qwen3-emb-8b-no-prefixes` | en | 0.68 [0.57, 0.79] | 0.82 [0.72, 0.90] | 0.75 [0.62, 0.85] | 0.63 [0.51, 0.75] | 0.80 [0.70, 0.89] | 0.63 [0.53, 0.73] |
| `qwen3-emb-8b-no-prefixes` | ru | 0.73 [0.63, 0.83] | 0.86 [0.77, 0.93] | 0.78 [0.65, 0.89] | 0.71 [0.60, 0.81] | 0.83 [0.73, 0.90] | 0.63 [0.53, 0.72] |
| `qwen3-emb-8b-no-prefixes` | sv | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.71 [0.58, 0.84] | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.61 [0.50, 0.71] |
| `qwen3-emb-8b-card` | en | 0.67 [0.55, 0.78] | 0.78 [0.67, 0.87] | 0.71 [0.58, 0.82] | 0.65 [0.53, 0.76] | 0.74 [0.64, 0.85] | 0.64 [0.54, 0.75] |
| `qwen3-emb-8b-card` | ru | 0.72 [0.61, 0.82] | 0.82 [0.73, 0.90] | 0.73 [0.60, 0.84] | 0.69 [0.58, 0.79] | 0.82 [0.73, 0.90] | 0.64 [0.55, 0.74] |
| `qwen3-emb-8b-card` | sv | 0.65 [0.54, 0.77] | 0.73 [0.63, 0.84] | 0.67 [0.55, 0.78] | 0.63 [0.51, 0.75] | 0.72 [0.61, 0.82] | 0.56 [0.45, 0.67] |
| `qwen3-emb-0.6b` | en | 0.61 [0.48, 0.72] | 0.65 [0.54, 0.76] | 0.58 [0.45, 0.71] | 0.58 [0.45, 0.69] | 0.65 [0.54, 0.76] | 0.52 [0.41, 0.63] |
| `qwen3-emb-0.6b` | ru | 0.48 [0.35, 0.60] | 0.53 [0.40, 0.64] | 0.47 [0.35, 0.60] | 0.43 [0.31, 0.55] | 0.53 [0.40, 0.64] | 0.42 [0.30, 0.51] |
| `qwen3-emb-0.6b` | sv | 0.35 [0.22, 0.46] | 0.43 [0.30, 0.55] | 0.40 [0.27, 0.53] | 0.33 [0.21, 0.45] | 0.39 [0.26, 0.51] | 0.29 [0.19, 0.39] |
| `qwen3-emb-0.6b-no-prefixes` | en | 0.60 [0.48, 0.72] | 0.66 [0.55, 0.77] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.65 [0.54, 0.77] | 0.56 [0.45, 0.68] |
| `qwen3-emb-0.6b-no-prefixes` | ru | 0.56 [0.44, 0.68] | 0.61 [0.50, 0.72] | 0.55 [0.42, 0.67] | 0.56 [0.44, 0.68] | 0.61 [0.50, 0.72] | 0.52 [0.41, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | sv | 0.39 [0.27, 0.51] | 0.50 [0.37, 0.63] | 0.45 [0.31, 0.58] | 0.37 [0.25, 0.49] | 0.46 [0.34, 0.58] | 0.31 [0.21, 0.41] |
| `qwen3-emb-0.6b-card` | en | 0.59 [0.47, 0.71] | 0.66 [0.54, 0.77] | 0.60 [0.47, 0.73] | 0.58 [0.46, 0.70] | 0.64 [0.53, 0.75] | 0.54 [0.43, 0.65] |
| `qwen3-emb-0.6b-card` | ru | 0.53 [0.40, 0.65] | 0.59 [0.47, 0.70] | 0.53 [0.40, 0.65] | 0.50 [0.37, 0.62] | 0.59 [0.47, 0.70] | 0.46 [0.36, 0.58] |
| `qwen3-emb-0.6b-card` | sv | 0.32 [0.20, 0.44] | 0.41 [0.28, 0.54] | 0.38 [0.25, 0.51] | 0.32 [0.20, 0.44] | 0.39 [0.26, 0.50] | 0.30 [0.20, 0.41] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.73 [0.56, 0.88] | 0.93 [0.83, 1.00] | 0.59 [0.36, 0.79] | 0.72 [0.44, 0.94] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.84 [0.71, 0.97] | 0.90 [0.70, 1.00] | 0.59 [0.36, 0.80] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-card` | 0.73 [0.54, 0.90] | 0.97 [0.90, 1.00] | 0.59 [0.37, 0.78] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-0.6b` | 0.52 [0.35, 0.70] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.67 [0.47, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.55 [0.38, 0.72] | 0.67 [0.47, 0.90] | 0.33 [0.14, 0.56] | 0.78 [0.58, 0.94] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-card` | 0.51 [0.34, 0.68] | 0.63 [0.43, 0.83] | 0.29 [0.10, 0.51] | 0.69 [0.44, 0.92] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.70 [0.52, 0.87] | 0.93 [0.83, 1.00] | 0.40 [0.13, 0.67] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.82 [0.67, 0.97] | 0.90 [0.70, 1.00] | 0.43 [0.17, 0.70] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-card` | 0.70 [0.52, 0.88] | 0.97 [0.90, 1.00] | 0.40 [0.17, 0.63] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.23 [0.00, 0.47] | 0.44 [0.11, 0.78] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.53 [0.37, 0.70] | 0.67 [0.47, 0.90] | 0.23 [0.00, 0.47] | 0.56 [0.17, 0.89] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |
| `qwen3-emb-0.6b-card` | 0.48 [0.32, 0.65] | 0.63 [0.43, 0.83] | 0.23 [0.00, 0.47] | 0.50 [0.17, 0.83] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.59 [0.33, 0.83] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.73, 1.00] | 0.90 [0.70, 1.00] | 0.59 [0.34, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-card` | 0.73 [0.53, 0.90] | 0.90 [0.70, 1.00] | 0.67 [0.42, 0.88] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.63 [0.40, 0.83] | 0.80 [0.50, 1.00] | 0.43 [0.18, 0.70] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-no-prefixes` | 0.58 [0.35, 0.78] | 0.80 [0.50, 1.00] | 0.44 [0.22, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-card` | 0.63 [0.40, 0.83] | 0.80 [0.50, 1.00] | 0.38 [0.13, 0.67] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 0.65 [0.43, 0.85] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.49, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-card` | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 0.65 [0.43, 0.85] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-0.6b` | 0.48 [0.25, 0.68] | 0.40 [0.10, 0.70] | 0.35 [0.10, 0.65] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-no-prefixes` | 0.58 [0.38, 0.78] | 0.60 [0.30, 0.90] | 0.41 [0.16, 0.68] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b-card` | 0.53 [0.33, 0.73] | 0.60 [0.30, 0.90] | 0.38 [0.13, 0.67] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.68 [0.45, 0.88] | 1.00 [1.00, 1.00] | 0.52 [0.25, 0.80] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.78 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.45 [0.20, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-card` | 0.68 [0.45, 0.88] | 1.00 [1.00, 1.00] | 0.44 [0.18, 0.71] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.45 [0.25, 0.65] | 0.40 [0.10, 0.70] | 0.10 [0.00, 0.30] | 0.67 [0.33, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `qwen3-emb-0.6b-no-prefixes` | 0.50 [0.25, 0.70] | 0.60 [0.30, 0.90] | 0.15 [0.00, 0.35] | 0.75 [0.58, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `qwen3-emb-0.6b-card` | 0.38 [0.18, 0.58] | 0.50 [0.20, 0.80] | 0.10 [0.00, 0.30] | 0.58 [0.25, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.63 [0.42, 0.81] | 0.73 [0.53, 0.93] | 0.37 [0.20, 0.54] | 0.56 [0.25, 0.86] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.68 [0.47, 0.86] | 0.73 [0.50, 0.97] | 0.38 [0.17, 0.60] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-card` | 0.64 [0.44, 0.83] | 0.77 [0.57, 0.97] | 0.40 [0.20, 0.59] | 0.69 [0.42, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.48 [0.32, 0.67] | 0.43 [0.23, 0.67] | 0.21 [0.05, 0.39] | 0.47 [0.22, 0.72] | 0.72 [0.50, 0.94] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.48 [0.31, 0.63] | 0.53 [0.33, 0.77] | 0.26 [0.08, 0.48] | 0.64 [0.42, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-card` | 0.44 [0.28, 0.61] | 0.47 [0.27, 0.67] | 0.25 [0.07, 0.47] | 0.47 [0.22, 0.72] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `qwen3-emb-8b` | 0.71 [0.53, 0.87] | 0.90 [0.80, 1.00] | 0.54 [0.34, 0.73] | 0.64 [0.42, 0.86] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.83 [0.69, 0.95] | 0.90 [0.70, 1.00] | 0.54 [0.30, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-card` | 0.73 [0.54, 0.90] | 0.93 [0.83, 1.00] | 0.53 [0.32, 0.73] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.61 [0.42, 0.83] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-no-prefixes` | 0.52 [0.35, 0.68] | 0.67 [0.47, 0.90] | 0.33 [0.14, 0.56] | 0.75 [0.58, 0.92] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-0.6b-card` | 0.49 [0.33, 0.65] | 0.63 [0.43, 0.83] | 0.29 [0.10, 0.51] | 0.64 [0.42, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `qwen3-emb-8b` | 0.73 [0.59, 0.84] | 0.90 [0.81, 0.97] | 0.67 [0.45, 0.86] |
| `qwen3-emb-8b-no-prefixes` | 0.76 [0.62, 0.90] | 0.94 [0.84, 1.00] | 0.74 [0.56, 0.90] |
| `qwen3-emb-8b-card` | 0.72 [0.56, 0.85] | 0.94 [0.86, 1.00] | 0.69 [0.50, 0.87] |
| `qwen3-emb-0.6b` | 0.56 [0.39, 0.71] | 0.61 [0.43, 0.76] | 0.44 [0.25, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | 0.65 [0.51, 0.79] | 0.70 [0.53, 0.86] | 0.42 [0.22, 0.64] |
| `qwen3-emb-0.6b-card` | 0.55 [0.40, 0.70] | 0.69 [0.51, 0.84] | 0.42 [0.23, 0.61] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `qwen3-emb-8b` | 0.58 [0.41, 0.73] | 0.77 [0.61, 0.93] | 0.52 [0.32, 0.74] |
| `qwen3-emb-8b-no-prefixes` | 0.62 [0.44, 0.79] | 0.84 [0.69, 0.96] | 0.55 [0.36, 0.76] |
| `qwen3-emb-8b-card` | 0.62 [0.46, 0.77] | 0.84 [0.69, 0.96] | 0.52 [0.33, 0.74] |
| `qwen3-emb-0.6b` | 0.49 [0.33, 0.64] | 0.51 [0.34, 0.68] | 0.32 [0.15, 0.53] |
| `qwen3-emb-0.6b-no-prefixes` | 0.51 [0.37, 0.65] | 0.67 [0.50, 0.84] | 0.34 [0.16, 0.57] |
| `qwen3-emb-0.6b-card` | 0.49 [0.34, 0.63] | 0.57 [0.40, 0.74] | 0.33 [0.14, 0.55] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `qwen3-emb-8b` | 0.72 [0.58, 0.83] | 0.88 [0.77, 0.97] | 0.60 [0.41, 0.78] |
| `qwen3-emb-8b-no-prefixes` | 0.75 [0.60, 0.88] | 0.93 [0.82, 1.00] | 0.72 [0.54, 0.88] |
| `qwen3-emb-8b-card` | 0.70 [0.55, 0.84] | 0.93 [0.85, 1.00] | 0.66 [0.47, 0.84] |
| `qwen3-emb-0.6b` | 0.54 [0.37, 0.68] | 0.59 [0.41, 0.75] | 0.44 [0.25, 0.64] |
| `qwen3-emb-0.6b-no-prefixes` | 0.61 [0.47, 0.75] | 0.70 [0.53, 0.86] | 0.41 [0.22, 0.63] |
| `qwen3-emb-0.6b-card` | 0.54 [0.39, 0.67] | 0.67 [0.51, 0.82] | 0.42 [0.23, 0.61] |

## Failures

### Worst questions of `qwen3-emb-8b`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 48, ru —, sv 30  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00; first hit: en 34, ru 33, sv 32  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#040` “Teddy’s eyes were fixed on his father, and all his father could do was to whisper, “Sit still, Teddy. You mustn’t move. Teddy, keep still.”  Then Rikki-tikki ca…”
- `jungle-book/en/c09#039` ““Rikki-tikki, I led Nagaina toward the house, and she has gone into the veranda, and--oh, come quickly--she means killing!”  Rikki-tikki smashed two eggs, and t…”
- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00; first hit: en 25, ru 17, sv 36  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#039` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00; first hit: en 16, ru 27, sv 23  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.08; first hit: en 21, ru 4, sv 25  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17; first hit: en 12, ru 5, sv 53  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17; first hit: en 16, ru 4, sv 18  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33; first hit: en 6, ru 15, sv 34  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c16#009` ““You’re more than that,” said the Scarecrow, in a grieved tone; “you’re a humbug.”  “Exactly so!” declared the little man, rubbing his hands together as if it p…”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33; first hit: en 13, ru 6, sv 38  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33; first hit: en 12, ru 2, sv 14  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”

### Largest losses of `qwen3-emb-8b-no-prefixes` against `qwen3-emb-8b`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 14, ru 14, sv 11  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#022` “Dorothy’s life became very sad as she grew to understand that it would be harder than ever to get back to Kansas and Aunt Em again. Sometimes she would cry bitt…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c02#009` “Hour after hour passed away, and slowly Dorothy got over her fright; but she felt quite lonely, and the wind shrieked so loudly all about her that she nearly be…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 9, sv 12  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 2, sv 18  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#009` ““You’re more than that,” said the Scarecrow, in a grieved tone; “you’re a humbug.”  “Exactly so!” declared the little man, rubbing his hands together as if it p…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

### Largest losses of `qwen3-emb-8b-card` against `qwen3-emb-8b`

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 10, ru 7, sv 13  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 14, ru 27, sv 28  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c12#019` ““I never grant favors without some return,” said Oz; “but this much I will promise. If you will kill for me the Wicked Witch of the West, I will bestow upon you…”
- `oz/en/c12#017` “Sorrowfully Dorothy left the Throne Room and went back where the Lion and the Scarecrow and the Tin Woodman were waiting to hear what Oz had said to her. “There…”

### Largest losses of `qwen3-emb-0.6b` against `qwen3-emb-8b`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 27, ru 44, sv 40  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c02#004` “After a time she heard a little pattering of feet in the distance, and she hastily dried her eyes to see what was coming. It was the White Rabbit returning, spl…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c12#006` ““That proves his guilt,” said the Queen.  “It proves nothing of the sort!” said Alice. “Why, you don’t even know what they’re about!”  “Read them,” said the Kin…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 20, ru 59, sv 39  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#044` ““I wish to eat,” said Mowgli. “I am a stranger in this part of the jungle. Bring me food, or give me leave to hunt here.”  Twenty or thirty monkeys bounded away…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 63, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c03#055` “The Panther lay gasping for breath, his head just out of the water, while the monkeys stood three deep on the red steps, dancing up and down with rage, ready to…”
- `jungle-book/en/c05#012` ““All except the wolves that were burned with the Red Flower. Now, listen. Shere Khan has gone away to hunt far off till his coat grows again, for he is badly si…”
- `jungle-book/en/c01#013` ““Ye choose and ye do not choose! What talk is this of choosing? By the bull that I killed, am I to stand nosing into your dog’s den for my fair dues? It is I, S…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 5, ru 32, sv 20  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 46, ru 16, sv —  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c03#013` ““Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of.”  “Is he a good man?” inq…”
- `oz/en/c16#006` “They looked again in every part of the room, and then, seeing no one, Dorothy asked, “Where are you?”  “I am everywhere,” answered the Voice, “but to the eyes o…”
- `oz/en/c12#017` “Sorrowfully Dorothy left the Throne Room and went back where the Lion and the Scarecrow and the Tin Woodman were waiting to hear what Oz had said to her. “There…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c12#002` ““The trial cannot proceed,” said the King in a very grave voice, “until all the jurymen are back in their proper places—all,” he repeated with great emphasis, l…”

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

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru 74, sv 35  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#022` ““We sat down--a hundred of us,” the camel went on, “in a big square, and the men piled our packs and saddles, outside the square, and they fired over our backs,…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 17, sv 30  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c13#003` “The Emerald City was soon left far behind. As they advanced the ground became rougher and hillier, for there were no farms nor houses in this country of the Wes…”
- `oz/en/c20#004` ““Oz was not such a bad Wizard, after all,” said the Tin Woodman, as he felt his heart rattling around in his breast.  “He knew how to give me brains, and very g…”

### Largest losses of `qwen3-emb-0.6b-no-prefixes` against `qwen3-emb-8b`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 28, sv 29  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c04#017` ““We must burn the house down!” said the Rabbit’s voice; and Alice called out as loud as she could, “If you do, I’ll set Dinah at you!”  There was a dead silence…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 26, ru 41, sv 42  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#053` ““Baloo must be at hand; Bagheera would not have come alone,” Mowgli thought. And then he called aloud: “To the tank, Bagheera. Roll to the water tanks. Roll and…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 54, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c03#055` “The Panther lay gasping for breath, his head just out of the water, while the monkeys stood three deep on the red steps, dancing up and down with rage, ready to…”
- `oz/en/c22#004` ““Are there any other lions in this forest?” he asked.  “No; there were some, but the monster has eaten them all. And, besides, they were none of them nearly so …”
- `oz/en/c07#005` ““Is he made of tin, or stuffed?” asked the Lion.  “Neither. He’s a—a—a meat dog,” said the girl.  “Oh! He’s a curious animal and seems remarkably small, now tha…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 26, ru 13, sv 27  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 72  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c08#018` “The hedgehog was engaged in a fight with another hedgehog, which seemed to Alice an excellent opportunity for croqueting one of them with the other: the only di…”
- `alice/en/c04#021` “An enormous puppy was looking down at her with large round eyes, and feebly stretching out one paw, trying to touch her. “Poor little thing!” said Alice, in a c…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 7, ru 59, sv 54  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#022` ““We sat down--a hundred of us,” the camel went on, “in a big square, and the men piled our packs and saddles, outside the square, and they fired over our backs,…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 30, sv 93  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c16#018` ““But how about my courage?” asked the Lion anxiously.  “You have plenty of courage, I am sure,” answered Oz. “All you need is confidence in yourself. There is n…”
- `oz/en/c12#027` ““And I shall never have a heart,” spoke the Tin Woodman.  “And I shall never see Aunt Em and Uncle Henry,” said Dorothy, beginning to cry.  “Be careful!” cried …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 27, ru 60, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”
- `oz/en/c16#010` ““But, I don’t understand,” said Dorothy, in bewilderment. “How was it that you appeared to me as a great Head?”  “That was one of my tricks,” answered Oz. “Step…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 0.67 (−0.44); first hit: en 9, ru 1, sv 83  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#006` ““But then I should not have had my wonderful brains!” cried the Scarecrow. “I might have passed my whole life in the farmer’s cornfield.”  “And I should not hav…”
- `oz/en/c15#002` ““If we walk far enough,” said Dorothy, “I am sure we shall sometime come to some place.”  But day by day passed away, and they still saw nothing before them but…”
- `oz/en/c15#003` “Then Dorothy lost heart. She sat down on the grass and looked at her companions, and they sat down and looked at her, and Toto found that for the first time in …”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 5, sv —  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”

### Largest losses of `qwen3-emb-0.6b-card` against `qwen3-emb-8b`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 21, sv 23  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c02#004` “After a time she heard a little pattering of feet in the distance, and she hastily dried her eyes to see what was coming. It was the White Rabbit returning, spl…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 19, ru 51, sv 40  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#010` ““Mowgli,” said Baloo, “thou hast been talking with the Bandar-log--the Monkey People.”  Mowgli looked at Bagheera to see if the Panther was angry too, and Baghe…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 16, ru 45, sv —  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c03#055` “The Panther lay gasping for breath, his head just out of the water, while the monkeys stood three deep on the red steps, dancing up and down with rage, ready to…”
- `oz/en/c07#006` ““It’s a mystery,” replied the Lion. “I suppose I was born that way. All the other animals in the forest naturally expect me to be brave, for the Lion is everywh…”
- `oz/en/c07#005` ““Is he made of tin, or stuffed?” asked the Lion.  “Neither. He’s a—a—a meat dog,” said the girl.  “Oh! He’s a curious animal and seems remarkably small, now tha…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 19, ru 20, sv 23  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 95, sv 39  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c12#002` ““The trial cannot proceed,” said the King in a very grave voice, “until all the jurymen are back in their proper places—all,” he repeated with great emphasis, l…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 7, ru 50, sv 56  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#022` ““We sat down--a hundred of us,” the camel went on, “in a big square, and the men piled our packs and saddles, outside the square, and they fired over our backs,…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c16#018` ““But how about my courage?” asked the Lion anxiously.  “You have plenty of courage, I am sure,” answered Oz. “All you need is confidence in yourself. There is n…”
- `oz/en/c12#027` ““And I shall never have a heart,” spoke the Tin Woodman.  “And I shall never see Aunt Em and Uncle Henry,” said Dorothy, beginning to cry.  “Be careful!” cried …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 24, ru 62, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c16#010` ““But, I don’t understand,” said Dorothy, in bewilderment. “How was it that you appeared to me as a great Head?”  “That was one of my tricks,” answered Oz. “Step…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.11, baseline 0.67 (−0.56); first hit: en 18, ru 6, sv —  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c12#017` “Sorrowfully Dorothy left the Throne Room and went back where the Lion and the Scarecrow and the Tin Woodman were waiting to hear what Oz had said to her. “There…”
- `oz/en/c13#015` “But Dorothy they did not harm at all. She stood, with Toto in her arms, watching the sad fate of her comrades and thinking it would soon be her turn. The leader…”
- `oz/en/c15#006` ““We wish to go to the Emerald City,” said the child, “and we have lost our way.”  “We will carry you,” replied the King, and no sooner had he spoken than two of…”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 7, sv 54  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `qwen3-emb-8b` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b-no-prefixes` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b-card` | qwen3-emb-8b-card | `text-embedding-qwen3-embedding-8b` | 1,113 | 930 | 183 | 0 | local | 13.5 s |
| `qwen3-emb-0.6b` | qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-0.6b-no-prefixes` | qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-0.6b-card` | qwen3-emb-0.6b-card | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 930 | 183 | 0 | local | 6.7 s |

## Effective configurations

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

<details><summary><code>qwen3-emb-8b-card</code></summary>

```json
{
  "name": "qwen3-emb-8b-card",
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
    "embedding": "qwen3-emb-8b-card",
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

<details><summary><code>qwen3-emb-0.6b-card</code></summary>

```json
{
  "name": "qwen3-emb-0.6b-card",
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
    "embedding": "qwen3-emb-0.6b-card",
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

## Conclusion

Three query variants of Qwen3-Embedding 0.6B and 8B on dev: our book-specific instruction (`Given a question
about a book, retrieve passages of the book that answer the question`), the model card's default (`Given a web search
query, retrieve relevant passages that answer the query`, profiles `*-card`) and no instruction.

No instruction ≥ card instruction ≥ our instruction for both sizes (8B recall@B2000 0.79 / 0.76 / 0.73; 0.6B 0.58 /
0.54 / 0.52); the differences between neighbors are inside the CI, no instruction vs ours is outside for both. The
`*-card` profiles stay in the configuration for reproduction; experiments use `qwen3-emb-8b` with `prefixes: false`.
