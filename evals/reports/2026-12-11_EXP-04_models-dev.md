# EXP-04 — models-dev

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
| `embeddinggemma` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | embed 0.26 / 0.77 ms, search 1.02 / 1.77 ms |
| `nomic` | dense | paragraph-pack-256-o1 | nomic (`text-embedding-nomic-embed-text-v1.5`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | embed 0.42 / 0.85 ms, search 1.36 / 2.14 ms |
| `qwen3-emb-0.6b` | dense | paragraph-pack-256-o1 | qwen3-emb-0.6b (`text-embedding-qwen3-embedding-0.6b`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | embed 0.48 / 0.68 ms, search 0.53 / 2.83 ms |
| `qwen3-emb-4b` | dense | paragraph-pack-256-o1 | qwen3-emb-4b (`text-embedding-qwen3-embedding-4b`), 2560 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.47 / 0.96 ms, search 0.61 / 0.85 ms |
| `qwen3-emb-8b` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | embed 0.55 / 1.09 ms, search 0.95 / 1.57 ms |
| `bge-m3` | dense | paragraph-pack-256-o1 | bge-m3 (`text-embedding-bge-m3`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.38 / 0.83 ms, search 0.36 / 0.68 ms |
| `e5-instruct` | dense | paragraph-pack-256-o1 | e5-instruct (`text-embedding-multilingual-e5-large-instruct`), 1024 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.50 / 1.11 ms, search 0.41 / 1.03 ms |
| `openai-3-small` | dense | paragraph-pack-256-o1 | openai-3-small (`openai/text-embedding-3-small`), 1536 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.43 / 0.96 ms, search 0.45 / 0.78 ms |
| `openai-3-large` | dense | paragraph-pack-256-o1 | openai-3-large (`openai/text-embedding-3-large`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.44 / 0.82 ms, search 0.66 / 0.76 ms |
| `gemini-embedding` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.45 / 0.64 ms, search 0.69 / 0.78 ms |
| `qwen3-emb-8b-cloud` | dense | paragraph-pack-256-o1 | qwen3-emb-8b-cloud (`qwen/qwen3-embedding-8b`), 4096 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.44 / 0.73 ms, search 0.88 / 1.01 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `embeddinggemma` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `nomic` | 0.22 [0.17, 0.27] | 0.28 [0.23, 0.34] | 0.25 [0.19, 0.31] | 0.22 [0.17, 0.27] | 0.28 [0.23, 0.34] | 0.21 [0.17, 0.25] | 1,939 |
| `qwen3-emb-0.6b` | 0.48 [0.38, 0.57] | 0.54 [0.44, 0.63] | 0.48 [0.38, 0.59] | 0.44 [0.35, 0.54] | 0.52 [0.42, 0.62] | 0.41 [0.32, 0.49] | 2,157 |
| `qwen3-emb-4b` | 0.61 [0.50, 0.72] | 0.71 [0.61, 0.81] | 0.66 [0.54, 0.77] | 0.59 [0.48, 0.69] | 0.69 [0.59, 0.78] | 0.53 [0.44, 0.62] | 2,122 |
| `qwen3-emb-8b` | 0.68 [0.58, 0.77] | 0.76 [0.67, 0.84] | 0.69 [0.58, 0.79] | 0.62 [0.52, 0.73] | 0.73 [0.65, 0.82] | 0.57 [0.48, 0.66] | 2,146 |
| `bge-m3` | 0.64 [0.53, 0.73] | 0.74 [0.65, 0.83] | 0.69 [0.59, 0.79] | 0.60 [0.50, 0.69] | 0.73 [0.64, 0.82] | 0.54 [0.45, 0.63] | 2,142 |
| `e5-instruct` | 0.56 [0.45, 0.66] | 0.63 [0.52, 0.72] | 0.56 [0.45, 0.67] | 0.55 [0.44, 0.65] | 0.62 [0.52, 0.71] | 0.50 [0.41, 0.58] | 1,956 |
| `openai-3-small` | 0.49 [0.38, 0.58] | 0.57 [0.47, 0.66] | 0.50 [0.40, 0.61] | 0.47 [0.37, 0.56] | 0.56 [0.46, 0.65] | 0.40 [0.33, 0.48] | 2,022 |
| `openai-3-large` | 0.72 [0.62, 0.82] | 0.79 [0.70, 0.87] | 0.72 [0.61, 0.82] | 0.69 [0.59, 0.79] | 0.77 [0.67, 0.85] | 0.60 [0.50, 0.68] | 2,113 |
| `gemini-embedding` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,102 |
| `qwen3-emb-8b-cloud` | 0.67 [0.58, 0.76] | 0.78 [0.70, 0.86] | 0.72 [0.61, 0.82] | 0.63 [0.53, 0.73] | 0.75 [0.66, 0.83] | 0.57 [0.48, 0.66] | 2,143 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `nomic` | 0.14 | 0.19 | 0.22 | 0.28 | 0.32 | 0.12 | 0.16 | 0.19 | 0.25 | 0.30 | 0.17 | 0.22 | 0.25 | 0.28 | 0.30 | 0.32 | 0.21 | 180 | 563 | 956 | 1,939 | 3,886 | 0.003 |
| `qwen3-emb-0.6b` | 0.27 | 0.39 | 0.48 | 0.54 | 0.64 | 0.24 | 0.35 | 0.44 | 0.48 | 0.58 | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | 0.41 | 213 | 645 | 1,078 | 2,157 | 4,282 | 0.005 |
| `qwen3-emb-4b` | 0.37 | 0.53 | 0.61 | 0.71 | 0.81 | 0.35 | 0.45 | 0.56 | 0.66 | 0.76 | 0.48 | 0.59 | 0.66 | 0.69 | 0.76 | 0.81 | 0.53 | 205 | 633 | 1,056 | 2,122 | 4,200 | 0.006 |
| `qwen3-emb-8b` | 0.41 | 0.58 | 0.68 | 0.76 | 0.87 | 0.38 | 0.52 | 0.61 | 0.69 | 0.83 | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | 0.57 | 211 | 643 | 1,074 | 2,146 | 4,296 | 0.007 |
| `bge-m3` | 0.36 | 0.53 | 0.64 | 0.74 | 0.85 | 0.31 | 0.47 | 0.57 | 0.69 | 0.81 | 0.46 | 0.60 | 0.67 | 0.73 | 0.79 | 0.84 | 0.54 | 207 | 631 | 1,068 | 2,142 | 4,278 | 0.006 |
| `e5-instruct` | 0.33 | 0.51 | 0.56 | 0.63 | 0.74 | 0.29 | 0.45 | 0.49 | 0.56 | 0.68 | 0.44 | 0.55 | 0.58 | 0.62 | 0.70 | 0.75 | 0.50 | 186 | 587 | 988 | 1,956 | 3,915 | 0.006 |
| `openai-3-small` | 0.25 | 0.40 | 0.49 | 0.57 | 0.69 | 0.22 | 0.35 | 0.42 | 0.50 | 0.63 | 0.35 | 0.47 | 0.50 | 0.56 | 0.64 | 0.68 | 0.40 | 198 | 595 | 999 | 2,022 | 4,051 | 0.005 |
| `openai-3-large` | 0.42 | 0.59 | 0.72 | 0.79 | 0.88 | 0.38 | 0.52 | 0.65 | 0.72 | 0.82 | 0.52 | 0.69 | 0.75 | 0.77 | 0.84 | 0.87 | 0.60 | 202 | 617 | 1,046 | 2,113 | 4,230 | 0.007 |
| `gemini-embedding` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,102 | 4,224 | 0.008 |
| `qwen3-emb-8b-cloud` | 0.40 | 0.56 | 0.67 | 0.78 | 0.86 | 0.36 | 0.50 | 0.61 | 0.72 | 0.82 | 0.52 | 0.63 | 0.71 | 0.75 | 0.81 | 0.86 | 0.57 | 209 | 635 | 1,069 | 2,143 | 4,279 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `nomic` | 0.17 | 0.22 | 0.25 | 0.28 | 0.30 | 0.32 | ≈ 10 |
| `qwen3-emb-0.6b` | 0.37 | 0.44 | 0.50 | 0.52 | 0.57 | 0.62 | ≈ 10 |
| `qwen3-emb-4b` | 0.48 | 0.59 | 0.66 | 0.69 | 0.76 | 0.81 | ≈ 10 |
| `qwen3-emb-8b` | 0.52 | 0.62 | 0.71 | 0.73 | 0.81 | 0.86 | ≈ 10 |
| `bge-m3` | 0.46 | 0.60 | 0.67 | 0.73 | 0.79 | 0.84 | ≈ 10 |
| `e5-instruct` | 0.44 | 0.55 | 0.58 | 0.62 | 0.70 | 0.75 | ≈ 10 |
| `openai-3-small` | 0.35 | 0.47 | 0.50 | 0.56 | 0.64 | 0.68 | ≈ 10 |
| `openai-3-large` | 0.52 | 0.69 | 0.75 | 0.77 | 0.84 | 0.87 | ≈ 10 |
| `gemini-embedding` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `qwen3-emb-8b-cloud` | 0.52 | 0.63 | 0.71 | 0.75 | 0.81 | 0.86 | ≈ 10 |

## Paired comparison with `embeddinggemma`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `nomic` | -0.46 [-0.55, -0.37] worse | -0.45 [-0.52, -0.37] worse | -0.43 [-0.52, -0.34] worse | -0.43 [-0.52, -0.34] worse | -0.46 [-0.53, -0.37] worse | -0.37 [-0.44, -0.30] worse |
| `qwen3-emb-0.6b` | -0.21 [-0.29, -0.12] worse | -0.19 [-0.28, -0.11] worse | -0.19 [-0.28, -0.10] worse | -0.20 [-0.30, -0.12] worse | -0.21 [-0.30, -0.13] worse | -0.16 [-0.23, -0.11] worse |
| `qwen3-emb-4b` | -0.07 [-0.14, -0.01] worse | -0.01 [-0.09, +0.06] no difference | -0.02 [-0.11, +0.08] no difference | -0.06 [-0.13, 0.00] no difference | -0.04 [-0.12, +0.03] no difference | -0.04 [-0.10, +0.01] no difference |
| `qwen3-emb-8b` | 0.00 [-0.10, +0.09] no difference | +0.03 [-0.04, +0.11] no difference | +0.01 [-0.07, +0.10] no difference | -0.03 [-0.12, +0.06] no difference | 0.00 [-0.08, +0.08] no difference | 0.00 [-0.06, +0.07] no difference |
| `bge-m3` | -0.05 [-0.11, +0.02] no difference | +0.01 [-0.05, +0.08] no difference | +0.01 [-0.06, +0.08] no difference | -0.04 [-0.11, +0.02] no difference | 0.00 [-0.07, +0.07] no difference | -0.03 [-0.09, +0.03] no difference |
| `e5-instruct` | -0.12 [-0.22, -0.05] worse | -0.10 [-0.17, -0.04] worse | -0.12 [-0.19, -0.05] worse | -0.10 [-0.18, -0.03] worse | -0.11 [-0.19, -0.05] worse | -0.08 [-0.14, -0.01] worse |
| `openai-3-small` | -0.20 [-0.29, -0.11] worse | -0.16 [-0.25, -0.08] worse | -0.18 [-0.27, -0.09] worse | -0.18 [-0.27, -0.10] worse | -0.18 [-0.26, -0.10] worse | -0.17 [-0.24, -0.10] worse |
| `openai-3-large` | +0.04 [-0.06, +0.13] no difference | +0.06 [-0.03, +0.16] no difference | +0.04 [-0.06, +0.15] no difference | +0.04 [-0.06, +0.14] no difference | +0.03 [-0.06, +0.13] no difference | +0.02 [-0.07, +0.11] no difference |
| `gemini-embedding` | +0.13 [+0.06, +0.19] better | +0.18 [+0.11, +0.26] better | +0.19 [+0.10, +0.29] better | +0.15 [+0.08, +0.23] better | +0.16 [+0.09, +0.24] better | +0.14 [+0.07, +0.21] better |
| `qwen3-emb-8b-cloud` | -0.01 [-0.10, +0.08] no difference | +0.05 [-0.02, +0.13] no difference | +0.04 [-0.05, +0.13] no difference | -0.02 [-0.11, +0.08] no difference | +0.02 [-0.07, +0.09] no difference | -0.01 [-0.08, +0.06] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `embeddinggemma` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `nomic` | en | 0.57 [0.45, 0.69] | 0.67 [0.55, 0.78] | 0.60 [0.47, 0.73] | 0.57 [0.45, 0.68] | 0.67 [0.55, 0.78] | 0.55 [0.44, 0.65] |
| `nomic` | ru | 0.02 [0.00, 0.05] | 0.04 [0.00, 0.09] | 0.04 [0.00, 0.09] | 0.02 [0.00, 0.05] | 0.04 [0.00, 0.09] | 0.02 [0.00, 0.06] |
| `nomic` | sv | 0.08 [0.02, 0.14] | 0.13 [0.05, 0.22] | 0.11 [0.04, 0.18] | 0.08 [0.02, 0.14] | 0.13 [0.05, 0.22] | 0.05 [0.02, 0.08] |
| `qwen3-emb-0.6b` | en | 0.61 [0.48, 0.72] | 0.65 [0.54, 0.76] | 0.58 [0.45, 0.71] | 0.58 [0.45, 0.69] | 0.65 [0.54, 0.76] | 0.52 [0.41, 0.63] |
| `qwen3-emb-0.6b` | ru | 0.48 [0.35, 0.60] | 0.53 [0.40, 0.64] | 0.47 [0.35, 0.60] | 0.43 [0.31, 0.55] | 0.53 [0.40, 0.64] | 0.42 [0.30, 0.51] |
| `qwen3-emb-0.6b` | sv | 0.35 [0.22, 0.46] | 0.43 [0.30, 0.55] | 0.40 [0.27, 0.53] | 0.33 [0.21, 0.45] | 0.39 [0.26, 0.51] | 0.29 [0.19, 0.39] |
| `qwen3-emb-4b` | en | 0.64 [0.52, 0.75] | 0.76 [0.65, 0.86] | 0.69 [0.56, 0.80] | 0.59 [0.46, 0.71] | 0.71 [0.60, 0.81] | 0.54 [0.43, 0.65] |
| `qwen3-emb-4b` | ru | 0.63 [0.50, 0.74] | 0.74 [0.62, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.73] | 0.72 [0.60, 0.82] | 0.55 [0.44, 0.64] |
| `qwen3-emb-4b` | sv | 0.57 [0.44, 0.69] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.55 [0.43, 0.67] | 0.65 [0.52, 0.76] | 0.51 [0.40, 0.62] |
| `qwen3-emb-8b` | en | 0.66 [0.55, 0.76] | 0.73 [0.63, 0.83] | 0.67 [0.55, 0.78] | 0.59 [0.47, 0.71] | 0.73 [0.63, 0.82] | 0.59 [0.50, 0.70] |
| `qwen3-emb-8b` | ru | 0.74 [0.64, 0.83] | 0.82 [0.73, 0.90] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.80 [0.71, 0.88] | 0.60 [0.51, 0.70] |
| `qwen3-emb-8b` | sv | 0.63 [0.51, 0.74] | 0.73 [0.62, 0.83] | 0.67 [0.55, 0.80] | 0.59 [0.47, 0.71] | 0.67 [0.55, 0.78] | 0.52 [0.42, 0.63] |
| `bge-m3` | en | 0.63 [0.51, 0.74] | 0.75 [0.65, 0.85] | 0.71 [0.60, 0.84] | 0.61 [0.49, 0.71] | 0.75 [0.65, 0.85] | 0.57 [0.47, 0.68] |
| `bge-m3` | ru | 0.65 [0.52, 0.77] | 0.75 [0.64, 0.86] | 0.71 [0.58, 0.84] | 0.60 [0.48, 0.72] | 0.74 [0.63, 0.85] | 0.54 [0.43, 0.64] |
| `bge-m3` | sv | 0.62 [0.51, 0.73] | 0.71 [0.60, 0.82] | 0.65 [0.53, 0.78] | 0.60 [0.48, 0.71] | 0.70 [0.59, 0.81] | 0.52 [0.42, 0.63] |
| `e5-instruct` | en | 0.59 [0.47, 0.70] | 0.67 [0.55, 0.77] | 0.60 [0.47, 0.73] | 0.56 [0.45, 0.68] | 0.65 [0.54, 0.75] | 0.53 [0.43, 0.64] |
| `e5-instruct` | ru | 0.54 [0.41, 0.65] | 0.61 [0.48, 0.72] | 0.55 [0.42, 0.65] | 0.54 [0.41, 0.65] | 0.60 [0.48, 0.71] | 0.47 [0.36, 0.57] |
| `e5-instruct` | sv | 0.54 [0.42, 0.65] | 0.61 [0.50, 0.72] | 0.55 [0.42, 0.67] | 0.54 [0.42, 0.65] | 0.61 [0.50, 0.72] | 0.49 [0.38, 0.59] |
| `openai-3-small` | en | 0.60 [0.48, 0.72] | 0.69 [0.57, 0.80] | 0.62 [0.49, 0.75] | 0.59 [0.47, 0.70] | 0.66 [0.55, 0.77] | 0.53 [0.43, 0.63] |
| `openai-3-small` | ru | 0.39 [0.28, 0.50] | 0.43 [0.32, 0.55] | 0.36 [0.24, 0.49] | 0.36 [0.25, 0.48] | 0.45 [0.33, 0.57] | 0.31 [0.22, 0.40] |
| `openai-3-small` | sv | 0.47 [0.34, 0.60] | 0.57 [0.45, 0.70] | 0.53 [0.40, 0.67] | 0.45 [0.32, 0.57] | 0.56 [0.43, 0.68] | 0.37 [0.27, 0.47] |
| `openai-3-large` | en | 0.81 [0.71, 0.89] | 0.87 [0.79, 0.95] | 0.82 [0.71, 0.93] | 0.76 [0.66, 0.85] | 0.84 [0.75, 0.92] | 0.65 [0.55, 0.74] |
| `openai-3-large` | ru | 0.70 [0.58, 0.81] | 0.78 [0.68, 0.88] | 0.71 [0.58, 0.84] | 0.68 [0.56, 0.79] | 0.76 [0.65, 0.86] | 0.59 [0.48, 0.69] |
| `openai-3-large` | sv | 0.65 [0.54, 0.77] | 0.71 [0.59, 0.82] | 0.64 [0.51, 0.76] | 0.63 [0.51, 0.75] | 0.70 [0.58, 0.81] | 0.55 [0.44, 0.65] |
| `gemini-embedding` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `gemini-embedding` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `gemini-embedding` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `qwen3-emb-8b-cloud` | en | 0.66 [0.55, 0.77] | 0.76 [0.67, 0.85] | 0.69 [0.56, 0.80] | 0.59 [0.48, 0.71] | 0.73 [0.63, 0.84] | 0.56 [0.47, 0.67] |
| `qwen3-emb-8b-cloud` | ru | 0.73 [0.63, 0.83] | 0.84 [0.75, 0.91] | 0.76 [0.64, 0.87] | 0.69 [0.58, 0.79] | 0.83 [0.73, 0.90] | 0.60 [0.50, 0.70] |
| `qwen3-emb-8b-cloud` | sv | 0.63 [0.51, 0.74] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.82] | 0.61 [0.49, 0.73] | 0.69 [0.58, 0.80] | 0.54 [0.43, 0.64] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `nomic` | 0.34 [0.26, 0.43] | 0.17 [0.03, 0.30] | 0.18 [0.08, 0.29] | 0.36 [0.19, 0.53] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.52 [0.35, 0.70] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.67 [0.47, 0.86] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.75 [0.58, 0.90] | 0.80 [0.67, 0.97] | 0.45 [0.22, 0.69] | 0.72 [0.44, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.73 [0.56, 0.88] | 0.93 [0.83, 1.00] | 0.59 [0.36, 0.79] | 0.72 [0.44, 0.94] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `bge-m3` | 0.78 [0.65, 0.92] | 0.80 [0.60, 0.97] | 0.40 [0.18, 0.65] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.61 [0.00, 1.00] |
| `e5-instruct` | 0.74 [0.59, 0.88] | 0.43 [0.13, 0.73] | 0.41 [0.19, 0.62] | 0.64 [0.50, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.66 [0.53, 0.78] | 0.47 [0.23, 0.73] | 0.38 [0.19, 0.58] | 0.50 [0.28, 0.75] | 0.89 [0.78, 1.00] | 0.39 [0.00, 0.67] |
| `openai-3-large` | 0.87 [0.73, 0.97] | 0.87 [0.67, 1.00] | 0.46 [0.26, 0.66] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.76 [0.58, 0.92] | 0.93 [0.83, 1.00] | 0.62 [0.38, 0.83] | 0.69 [0.42, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `nomic` | 0.33 [0.25, 0.43] | 0.17 [0.03, 0.30] | 0.10 [0.00, 0.20] | 0.28 [0.06, 0.50] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.23 [0.00, 0.47] | 0.44 [0.11, 0.78] | 0.94 [0.83, 1.00] | 0.22 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.73 [0.55, 0.90] | 0.80 [0.67, 0.97] | 0.30 [0.00, 0.60] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.70 [0.52, 0.87] | 0.93 [0.83, 1.00] | 0.40 [0.13, 0.67] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `bge-m3` | 0.77 [0.62, 0.90] | 0.80 [0.60, 0.97] | 0.30 [0.07, 0.57] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `e5-instruct` | 0.73 [0.58, 0.87] | 0.43 [0.13, 0.73] | 0.23 [0.00, 0.50] | 0.44 [0.22, 0.67] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `openai-3-small` | 0.63 [0.48, 0.77] | 0.47 [0.23, 0.73] | 0.23 [0.07, 0.43] | 0.33 [0.06, 0.61] | 0.89 [0.78, 1.00] | 0.22 [0.00, 0.67] |
| `openai-3-large` | 0.87 [0.73, 0.97] | 0.87 [0.67, 1.00] | 0.23 [0.03, 0.47] | 0.61 [0.28, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-emb-8b-cloud` | 0.73 [0.55, 0.90] | 0.93 [0.83, 1.00] | 0.43 [0.17, 0.70] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic` | 0.83 [0.68, 0.98] | 0.40 [0.10, 0.70] | 0.43 [0.19, 0.70] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-0.6b` | 0.63 [0.40, 0.83] | 0.80 [0.50, 1.00] | 0.43 [0.18, 0.70] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b` | 0.83 [0.65, 0.98] | 0.80 [0.50, 1.00] | 0.51 [0.28, 0.73] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.59 [0.33, 0.83] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bge-m3` | 0.78 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.38 [0.13, 0.67] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `e5-instruct` | 0.73 [0.53, 0.90] | 0.50 [0.20, 0.80] | 0.47 [0.22, 0.72] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.83 [0.65, 0.95] | 0.50 [0.20, 0.80] | 0.54 [0.27, 0.82] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-large` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.61 [0.34, 0.86] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.78 [0.58, 0.95] | 0.80 [0.50, 1.00] | 0.59 [0.33, 0.83] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `nomic` | 0.05 [0.00, 0.15] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `qwen3-emb-0.6b` | 0.48 [0.25, 0.68] | 0.40 [0.10, 0.70] | 0.35 [0.10, 0.65] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-4b` | 0.75 [0.55, 0.95] | 0.90 [0.70, 1.00] | 0.43 [0.15, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 0.65 [0.43, 0.85] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-m3` | 0.78 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.48 [0.22, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `e5-instruct` | 0.70 [0.50, 0.85] | 0.40 [0.10, 0.70] | 0.39 [0.17, 0.61] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.43 [0.23, 0.63] | 0.30 [0.10, 0.60] | 0.38 [0.16, 0.63] | 0.67 [0.42, 0.92] | 0.67 [0.33, 1.00] | 0.17 [0.00, 0.50] |
| `openai-3-large` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.35 [0.15, 0.55] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 0.72 [0.49, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic` | 0.15 [0.00, 0.30] | 0.10 [0.00, 0.30] | 0.13 [0.00, 0.27] | 0.33 [0.00, 0.67] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `qwen3-emb-0.6b` | 0.45 [0.25, 0.65] | 0.40 [0.10, 0.70] | 0.10 [0.00, 0.30] | 0.67 [0.33, 0.92] | 0.83 [0.50, 1.00] | 0.17 [0.00, 0.50] |
| `qwen3-emb-4b` | 0.68 [0.48, 0.85] | 0.70 [0.40, 1.00] | 0.41 [0.17, 0.67] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.68 [0.45, 0.88] | 1.00 [1.00, 1.00] | 0.52 [0.25, 0.80] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bge-m3` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.33 [0.10, 0.58] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct` | 0.80 [0.60, 0.95] | 0.40 [0.10, 0.70] | 0.36 [0.13, 0.60] | 0.42 [0.17, 0.67] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.73 [0.53, 0.90] | 0.60 [0.30, 0.90] | 0.21 [0.03, 0.41] | 0.25 [0.00, 0.58] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-large` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.41 [0.17, 0.66] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.73 [0.50, 0.90] | 1.00 [1.00, 1.00] | 0.54 [0.27, 0.82] | 0.58 [0.25, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `nomic` | 0.26 [0.18, 0.35] | 0.17 [0.03, 0.30] | 0.14 [0.06, 0.25] | 0.17 [0.06, 0.28] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.48 [0.32, 0.67] | 0.43 [0.23, 0.67] | 0.21 [0.05, 0.39] | 0.47 [0.22, 0.72] | 0.72 [0.50, 0.94] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.63 [0.44, 0.81] | 0.60 [0.33, 0.87] | 0.31 [0.12, 0.53] | 0.53 [0.25, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.63 [0.42, 0.81] | 0.73 [0.53, 0.93] | 0.37 [0.20, 0.54] | 0.56 [0.25, 0.86] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `bge-m3` | 0.67 [0.52, 0.82] | 0.50 [0.27, 0.73] | 0.29 [0.13, 0.46] | 0.75 [0.61, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `e5-instruct` | 0.68 [0.53, 0.82] | 0.33 [0.10, 0.60] | 0.30 [0.11, 0.53] | 0.47 [0.25, 0.72] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.53 [0.36, 0.68] | 0.37 [0.13, 0.67] | 0.25 [0.11, 0.39] | 0.47 [0.25, 0.72] | 0.83 [0.72, 0.94] | 0.39 [0.00, 0.67] |
| `openai-3-large` | 0.74 [0.58, 0.89] | 0.80 [0.57, 1.00] | 0.35 [0.18, 0.55] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemini-embedding` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.66 [0.46, 0.83] | 0.70 [0.50, 0.90] | 0.39 [0.22, 0.55] | 0.61 [0.28, 0.92] | 0.94 [0.83, 1.00] | 0.44 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `nomic` | 0.34 [0.26, 0.43] | 0.17 [0.03, 0.30] | 0.18 [0.08, 0.29] | 0.36 [0.19, 0.53] | 0.39 [0.33, 0.50] | 0.17 [0.00, 0.33] |
| `qwen3-emb-0.6b` | 0.50 [0.33, 0.67] | 0.53 [0.33, 0.73] | 0.29 [0.09, 0.51] | 0.61 [0.42, 0.83] | 0.94 [0.83, 1.00] | 0.39 [0.00, 0.67] |
| `qwen3-emb-4b` | 0.73 [0.57, 0.88] | 0.77 [0.57, 0.97] | 0.40 [0.17, 0.65] | 0.69 [0.42, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b` | 0.71 [0.53, 0.87] | 0.90 [0.80, 1.00] | 0.54 [0.34, 0.73] | 0.64 [0.42, 0.86] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `bge-m3` | 0.78 [0.65, 0.92] | 0.80 [0.60, 0.97] | 0.37 [0.17, 0.60] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.61 [0.00, 1.00] |
| `e5-instruct` | 0.74 [0.59, 0.88] | 0.43 [0.13, 0.73] | 0.40 [0.19, 0.61] | 0.58 [0.42, 0.78] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `openai-3-small` | 0.66 [0.52, 0.78] | 0.43 [0.23, 0.70] | 0.36 [0.17, 0.56] | 0.50 [0.28, 0.75] | 0.89 [0.78, 1.00] | 0.39 [0.00, 0.67] |
| `openai-3-large` | 0.87 [0.73, 0.97] | 0.87 [0.67, 1.00] | 0.43 [0.23, 0.65] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-cloud` | 0.73 [0.54, 0.89] | 0.90 [0.80, 1.00] | 0.54 [0.34, 0.73] | 0.69 [0.42, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `nomic` | 0.21 [0.15, 0.28] | 0.36 [0.28, 0.44] | 0.28 [0.15, 0.42] |
| `qwen3-emb-0.6b` | 0.56 [0.39, 0.71] | 0.61 [0.43, 0.76] | 0.44 [0.25, 0.64] |
| `qwen3-emb-4b` | 0.71 [0.55, 0.86] | 0.86 [0.73, 0.97] | 0.58 [0.40, 0.77] |
| `qwen3-emb-8b` | 0.73 [0.59, 0.84] | 0.90 [0.81, 0.97] | 0.67 [0.45, 0.86] |
| `bge-m3` | 0.75 [0.61, 0.87] | 0.84 [0.69, 0.97] | 0.61 [0.39, 0.80] |
| `e5-instruct` | 0.65 [0.48, 0.81] | 0.81 [0.67, 0.92] | 0.42 [0.22, 0.63] |
| `openai-3-small` | 0.49 [0.34, 0.63] | 0.72 [0.55, 0.87] | 0.51 [0.35, 0.65] |
| `openai-3-large` | 0.76 [0.62, 0.89] | 0.88 [0.76, 0.98] | 0.74 [0.54, 0.89] |
| `gemini-embedding` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `qwen3-emb-8b-cloud` | 0.72 [0.58, 0.84] | 0.94 [0.87, 0.99] | 0.71 [0.50, 0.89] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `nomic` | 0.21 [0.15, 0.28] | 0.25 [0.17, 0.34] | 0.20 [0.09, 0.33] |
| `qwen3-emb-0.6b` | 0.49 [0.33, 0.64] | 0.51 [0.34, 0.68] | 0.32 [0.15, 0.53] |
| `qwen3-emb-4b` | 0.59 [0.42, 0.75] | 0.78 [0.62, 0.92] | 0.39 [0.20, 0.61] |
| `qwen3-emb-8b` | 0.58 [0.41, 0.73] | 0.77 [0.61, 0.93] | 0.52 [0.32, 0.74] |
| `bge-m3` | 0.60 [0.44, 0.75] | 0.72 [0.56, 0.87] | 0.49 [0.29, 0.69] |
| `e5-instruct` | 0.57 [0.41, 0.72] | 0.67 [0.50, 0.83] | 0.40 [0.21, 0.61] |
| `openai-3-small` | 0.40 [0.27, 0.53] | 0.67 [0.50, 0.84] | 0.34 [0.18, 0.53] |
| `openai-3-large` | 0.61 [0.45, 0.76] | 0.81 [0.66, 0.95] | 0.68 [0.48, 0.85] |
| `gemini-embedding` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `qwen3-emb-8b-cloud` | 0.56 [0.40, 0.71] | 0.76 [0.60, 0.91] | 0.59 [0.40, 0.80] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `nomic` | 0.21 [0.15, 0.28] | 0.36 [0.28, 0.44] | 0.28 [0.15, 0.42] |
| `qwen3-emb-0.6b` | 0.54 [0.37, 0.68] | 0.59 [0.41, 0.75] | 0.44 [0.25, 0.64] |
| `qwen3-emb-4b` | 0.69 [0.52, 0.85] | 0.84 [0.70, 0.96] | 0.55 [0.35, 0.75] |
| `qwen3-emb-8b` | 0.72 [0.58, 0.83] | 0.88 [0.77, 0.97] | 0.60 [0.41, 0.78] |
| `bge-m3` | 0.75 [0.61, 0.87] | 0.83 [0.67, 0.95] | 0.61 [0.39, 0.80] |
| `e5-instruct` | 0.65 [0.48, 0.81] | 0.78 [0.64, 0.92] | 0.42 [0.22, 0.63] |
| `openai-3-small` | 0.48 [0.33, 0.62] | 0.71 [0.55, 0.87] | 0.49 [0.33, 0.65] |
| `openai-3-large` | 0.74 [0.59, 0.87] | 0.84 [0.69, 0.98] | 0.74 [0.54, 0.89] |
| `gemini-embedding` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `qwen3-emb-8b-cloud` | 0.70 [0.54, 0.83] | 0.92 [0.86, 0.98] | 0.64 [0.44, 0.82] |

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

### Largest losses of `bge-m3` against `embeddinggemma`

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 11, ru 11, sv 3  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#017` ““We must burn the house down!” said the Rabbit’s voice; and Alice called out as loud as she could, “If you do, I’ll set Dinah at you!”  There was a dead silence…”
- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c04#010` ““Oh, you foolish Alice!” she answered herself. “How can you learn lessons in here? Why, there’s hardly room for you, and no room at all for any lesson-books!”  …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en —, ru 17, sv 11  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#063` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#009` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 2, sv 35  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 25  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c05#008` ““‘I wonder if that farmer thought to fool me in this clumsy manner. Any crow of sense could see that you are only stuffed with straw.’ Then he hopped down at my…”
- `oz/en/c12#018` “When the Scarecrow had bowed, as prettily as his straw stuffing would let him, before this beautiful creature, she looked upon him sweetly, and said:  “I am Oz,…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en —, ru 82, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#017` ““I’ll fetch the executioner myself,” said the King eagerly, and he hurried off.  Alice thought she might as well go back, and see how the game was going on, as …”
- `jungle-book/en/c13#038` ““The man who walks at your head--Or sits on your back--Or holds the nose rope--Or twists your tail,” said Billy and the troop-horse and the camel and the bulloc…”
- `jungle-book/en/c13#037` ““Not alarmed, exactly,” said the troop-horse, “but it made me feel as though I had hornets where my saddle ought to be. Don’t begin again.”  “I’m frightened of …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 12, ru 40, sv 85  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”
- `oz/en/c12#005` ““Have you seen Oz?”  “Oh, no,” returned the soldier; “I have never seen him. But I spoke to him as he sat behind his screen and gave him your message. He said h…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.75 (−0.25); first hit: en 3, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#006` “Alice was rather doubtful whether she ought not to lie down on her face like the three gardeners, but she could not remember ever having heard of such a rule at…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.33, baseline 0.50 (−0.17); first hit: en 18, ru 1, sv 13  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 22, ru 19, sv 75  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”
- `alice/en/c02#019` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”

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

### Largest losses of `openai-3-small` against `embeddinggemma`

**alice-034** (multi-hop) Who told Alice where the Hatter and the March Hare lived, and what did he say about both of them?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12, ru 27, sv 16  
Evidence: “the Cat said, waving its right paw round” · “Visit either you like: they’re both mad”  
Top 3 (en):

- `alice/en/c07#005` “The March Hare took the watch and looked at it gloomily: then he dipped it into his cup of tea, and looked at it again: but he could think of nothing better to …”
- `alice/en/c07#009` ““How dreadfully savage!” exclaimed Alice.  “And ever since that,” the Hatter went on in a mournful tone, “he won’t do a thing I ask! It’s always six o’clock now…”
- `alice/en/c07#004` ““It is the same thing with you,” said the Hatter, and here the conversation dropped, and the party sat silent for a minute, while Alice thought over all she cou…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 19, ru 31, sv 33  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `jungle-book/en/c14#002` “SCREW-GUN MULES  As me and my companions were scrambling up a hill, The path was lost in rolling stones, but we went forward still; For we can wriggle and climb…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 39, sv —  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c07#005` ““Is he made of tin, or stuffed?” asked the Lion.  “Neither. He’s a—a—a meat dog,” said the girl.  “Oh! He’s a curious animal and seems remarkably small, now tha…”
- `jungle-book/en/c11#009` ““He is afraid of me also,” said Little Toomai, standing up to his full height of four feet, with only one rag upon him. He was ten years old, the eldest son of …”
- `jungle-book/en/c05#005` ““Umph!” he said, for he had come across more than one such barricade in his night rambles after things to eat. “So men are afraid of the People of the Jungle he…”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 20, sv —  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c13#003` “The Emerald City was soon left far behind. As they advanced the ground became rougher and hillier, for there were no farms nor houses in this country of the Wes…”
- `oz/en/c13#002` ““Oh, that is different,” said the Guardian of the Gates. “No one has ever destroyed her before, so I naturally thought she would make slaves of you, as she has …”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**oz-027** (paraphrase) Why could the good old witch not free the little blue people herself?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 19, ru —, sv 37  
Evidence: “I am not as powerful as the Wicked Witch was who ruled here”  
Top 3 (en):

- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”
- `oz/en/c13#015` “But Dorothy they did not harm at all. She stood, with Toto in her arms, watching the sad fate of her comrades and thinking it would soon be her turn. The leader…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 19, sv 1  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#018` ““A barrowful of what?” thought Alice; but she had not long to doubt, for the next moment a shower of little pebbles came rattling in at the window, and some of …”
- `alice/en/c04#011` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru —, sv 2  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 51  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#019` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”

**alice-039** (detail) What were the names of the three sisters in the Dormouse's story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 11, sv 4  
Evidence: “their names were Elsie, Lacie, and Tillie”  
Top 3 (en):

- `alice/en/c07#010` ““Then the Dormouse shall!” they both cried. “Wake up, Dormouse!” And they pinched it on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asle…”
- `alice/en/c07#012` “The Dormouse again took a minute or two to think about it, and then said, “It was a treacle-well.”  “There’s no such thing!” Alice was beginning very angrily, b…”
- `alice/en/c12#013` “First, she dreamed of little Alice herself, and once again the tiny hands were clasped upon her knee, and the bright eager eyes were looking up into hers—she co…”

**jungle-book-002** (fact) Why did Shere Khan's mother call him Lungri?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 11, sv 2  
Evidence: “He has been lame in one foot from his birth”  
Top 3 (en):

- `jungle-book/en/c01#005` ““Shere Khan, the Big One, has shifted his hunting grounds. He will hunt among these hills for the next moon, so he has told me.”  Shere Khan was the tiger who l…”
- `jungle-book/en/c01#061` “Shere Khan’s ears lay flat back on his head, and he shut his eyes, for the blazing branch was very near.  “This cattle-killer said he would kill me in the Counc…”
- `jungle-book/en/c01#062` ““This cattle-killer said he would kill me in the Council because he had not killed me when I was a cub. Thus and thus, then, do we beat dogs when we are men. St…”

### Largest losses of `openai-3-large` against `embeddinggemma`

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 58, sv 16  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#016` ““I never went to him,” the Mock Turtle said with a sigh: “he taught Laughing and Grief, they used to say.”  “So he did, so he did,” said the Gryphon, sighing in…”
- `alice/en/c09#015` ““Yes,” said Alice doubtfully: “it means—to—make—anything—prettier.”  “Well, then,” the Gryphon went on, “if you don’t know what to uglify is, you are a simpleto…”
- `alice/en/c09#013` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 27, sv 46  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#003` “A chorus of boisterous laughter came from the other rocks, and Dorothy saw hundreds of the armless Hammer-Heads upon the hillside, one behind every rock.  The L…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 14, ru 17, sv 13  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#041` “That autumn he left the beach as soon as he could, and set off alone because of a notion in his bullet-head. He was going to find Sea Cow, if there was such a p…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 3, ru 5, sv 3  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c11#010` ““That must be the Emerald City,” said Dorothy.  As they walked on, the green glow became brighter and brighter, and it seemed that at last they were nearing the…”
- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”

**oz-028** (paraphrase) What is the only thing the straw man says he is afraid of?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 20  
Evidence: “it’s a lighted match”  
Top 3 (en):

- `oz/en/c04#015` “They walked back to the road. Dorothy helped him over the fence, and they started along the path of yellow brick for the Emerald City.  Toto did not like this a…”
- `oz/en/c07#004` ““No, but you tried to,” she retorted. “You are nothing but a big coward.”  “I know it,” said the Lion, hanging his head in shame. “I’ve always known it. But how…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 2, ru 4, sv 3  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 4, ru 87, sv 52  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c11#005` “Alice could see, as well as if she were looking over their shoulders, that all the jurors were writing down “stupid things!” on their slates, and she could even…”
- `alice/en/c11#006` “On this the White Rabbit blew three blasts on the trumpet, and then unrolled the parchment scroll, and read as follows:—  “The Queen of Hearts, she made some ta…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 14, ru 78, sv 74  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c03#004` “Three were men and one a woman, and all were oddly dressed. They wore round hats that rose to a small point a foot above their heads, with little bells around t…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.58, baseline 0.75 (−0.17); first hit: en 2, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 14, ru 12, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#038` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”
- `jungle-book/en/c09#009` “Then Rikki-tikki went out into the garden to see what was to be seen. It was a large garden, only half cultivated, with bushes, as big as summer-houses, of Mars…”
- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”

### Largest losses of `gemini-embedding` against `embeddinggemma`

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67, baseline 0.75 (−0.08); first hit: en 1, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

### Largest losses of `qwen3-emb-8b-cloud` against `embeddinggemma`

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 24, sv 52  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c16#019` ““That must be a matter of opinion,” said the Tin Woodman. “For my part, I will bear all the unhappiness without a murmur, if you will give me the heart.”  “Very…”
- `oz/en/c16#007` ““Dear me,” said the Voice, “how sudden! Well, come to me tomorrow, for I must have time to think it over.”  “You’ve had plenty of time already,” said the Tin Wo…”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 21, ru 41, sv 21  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.33, baseline 0.83 (−0.50); first hit: en 7, ru 7, sv 11  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c06#003` “Just then another groan reached their ears, and the sound seemed to come from behind them. They turned and walked through the forest a few steps, when Dorothy d…”
- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 17, ru 6, sv 2  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#010` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c09#006` ““That’s nothing to what I could say if I chose,” the Duchess replied, in a pleased tone.  “Pray don’t trouble yourself to say it any longer than that,” said Ali…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 5, sv 18  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 0.33 (−0.17); first hit: en 19, ru 4, sv 19  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#036` ““Hah! Ho! Hmph! What’s that?” said Sea Vitch, and he struck the next walrus a blow with his tusks and waked him up, and the next struck the next, and so on till…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 4, ru 3, sv 1  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c07#010` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c06#003` “Just then another groan reached their ears, and the sound seemed to come from behind them. They turned and walked through the forest a few steps, when Dorothy d…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 37, ru 34, sv 34  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#040` “Teddy’s eyes were fixed on his father, and all his father could do was to whisper, “Sit still, Teddy. You mustn’t move. Teddy, keep still.”  Then Rikki-tikki ca…”
- `jungle-book/en/c09#039` ““Rikki-tikki, I led Nagaina toward the house, and she has gone into the veranda, and--oh, come quickly--she means killing!”  Rikki-tikki smashed two eggs, and t…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `nomic` | nomic | `text-embedding-nomic-embed-text-v1.5` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-0.6b` | qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-4b` | qwen3-emb-4b | `text-embedding-qwen3-embedding-4b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `bge-m3` | bge-m3 | `text-embedding-bge-m3` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `e5-instruct` | e5-instruct | `text-embedding-multilingual-e5-large-instruct` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `openai-3-small` | openai-3-small | `openai/text-embedding-3-small` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `openai-3-large` | openai-3-large | `openai/text-embedding-3-large` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `gemini-embedding` | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b-cloud` | qwen3-emb-8b-cloud | `qwen/qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>bge-m3</code></summary>

```json
{
  "name": "bge-m3",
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
    "embedding": "bge-m3",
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

<details><summary><code>openai-3-small</code></summary>

```json
{
  "name": "openai-3-small",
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
    "embedding": "openai-3-small",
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

<details><summary><code>openai-3-large</code></summary>

```json
{
  "name": "openai-3-large",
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
    "embedding": "openai-3-large",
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

<details><summary><code>gemini-embedding</code></summary>

```json
{
  "name": "gemini-embedding",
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

<details><summary><code>qwen3-emb-8b-cloud</code></summary>

```json
{
  "name": "qwen3-emb-8b-cloud",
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
    "embedding": "qwen3-emb-8b-cloud",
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

Dev, 61 answerable questions × en/ru/sv, chunking `paragraph-pack-256-o1`, dense, prefixes of each profile.

- **`gemini-embedding` is the best model by a wide margin**: recall@B2000 0.89 vs 0.73 for `embeddinggemma`
  (+0.16 [+0.09, +0.24]), better in every language (sv +0.22) and on every metric. It gains most on `paraphrase`
  (+0.27 recall@10), `aggregation` and `multi-hop` questions and nothing on `detail`; it loses almost no question.
- Locally, `embeddinggemma`, `qwen3-emb-8b`, `bge-m3` and `openai-3-large` (cloud) are equal within the CI;
  `qwen3-emb-4b` is equal at the budgets, worse at recall@5.
- `nomic` fails Russian and Swedish (recall@B2000 ru 0.04, sv 0.13; en 0.67): English only, as FilmSearch found.
- `qwen3-emb-0.6b` (−0.21), `openai-3-small` (−0.18, weak on ru) and `e5-instruct` (−0.11) are clearly worse.
- Hypothesis "larger Qwen3 beats EmbeddingGemma on English by a small margin and on ru/sv by more": not met on dev
  with the instruction prefix (8B: en −0.04, ru +0.02, sv +0.01); see the prefix report.

Speed and cost: [speed report](2026-12-11_EXP-04_speed-dev.md) (the index build and query times in this report are
warm-cache reads).
