# EXP-04 — chunk-size-dev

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
| `embeddinggemma` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | embed 0.25 / 0.46 ms, search 1.02 / 1.39 ms |
| `embeddinggemma-pp128` | dense | paragraph-pack-128 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 1,591 | 6 / 93 / 215 | 1,591 / 147,825 | 0.5 s | embed 0.53 / 0.74 ms, search 2.99 / 3.27 ms |
| `gemini-embedding` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | embed 0.53 / 0.75 ms, search 0.83 / 6.35 ms |
| `gemini-embedding-pp128` | dense | paragraph-pack-128 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 1,591 | 6 / 93 / 215 | 1,591 / 147,825 | 78.8 s | embed 0.44 / 0.63 ms, search 1.10 / 1.27 ms |
| `qwen3-emb-8b-no-prefixes` | dense | paragraph-pack-256-o1 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d, no prefixes | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | embed 0.44 / 0.67 ms, search 0.89 / 1.01 ms |
| `qwen3-emb-8b-no-prefixes-pp128` | dense | paragraph-pack-128 | qwen3-emb-8b (`text-embedding-qwen3-embedding-8b`), 4096 d, no prefixes | 1,591 | 6 / 93 / 215 | 1,591 / 147,825 | 120.9 s | embed 0.52 / 0.69 ms, search 1.47 / 1.81 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `embeddinggemma` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `embeddinggemma-pp128` | 0.60 [0.48, 0.70] | 0.66 [0.56, 0.76] | 0.61 [0.49, 0.72] | 0.66 [0.55, 0.75] | 0.74 [0.64, 0.82] | 0.55 [0.45, 0.65] | 1,012 |
| `gemini-embedding` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,102 |
| `gemini-embedding-pp128` | 0.72 [0.62, 0.81] | 0.78 [0.68, 0.87] | 0.73 [0.62, 0.83] | 0.78 [0.68, 0.87] | 0.86 [0.79, 0.93] | 0.67 [0.57, 0.77] | 984 |
| `qwen3-emb-8b-no-prefixes` | 0.69 [0.59, 0.78] | 0.81 [0.73, 0.89] | 0.75 [0.63, 0.84] | 0.67 [0.56, 0.77] | 0.79 [0.71, 0.87] | 0.62 [0.52, 0.72] | 2,105 |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.60 [0.48, 0.71] | 0.68 [0.58, 0.78] | 0.63 [0.51, 0.75] | 0.69 [0.58, 0.78] | 0.76 [0.67, 0.85] | 0.54 [0.44, 0.64] | 984 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `embeddinggemma-pp128` | 0.43 | 0.53 | 0.60 | 0.66 | 0.74 | 0.39 | 0.48 | 0.55 | 0.61 | 0.68 | 0.58 | 0.66 | 0.70 | 0.74 | 0.78 | 0.80 | 0.55 | 103 | 302 | 502 | 1,012 | 1,999 | 0.006 |
| `gemini-embedding` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,102 | 4,224 | 0.008 |
| `gemini-embedding-pp128` | 0.52 | 0.66 | 0.72 | 0.78 | 0.87 | 0.48 | 0.61 | 0.67 | 0.73 | 0.83 | 0.71 | 0.78 | 0.83 | 0.86 | 0.91 | 0.93 | 0.67 | 100 | 293 | 495 | 984 | 1,960 | 0.008 |
| `qwen3-emb-8b-no-prefixes` | 0.46 | 0.62 | 0.69 | 0.81 | 0.91 | 0.42 | 0.56 | 0.62 | 0.75 | 0.87 | 0.55 | 0.67 | 0.73 | 0.79 | 0.86 | 0.89 | 0.62 | 204 | 621 | 1,058 | 2,105 | 4,205 | 0.007 |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.40 | 0.52 | 0.60 | 0.68 | 0.76 | 0.37 | 0.48 | 0.56 | 0.63 | 0.71 | 0.57 | 0.69 | 0.74 | 0.76 | 0.83 | 0.85 | 0.54 | 102 | 297 | 496 | 984 | 1,954 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `embeddinggemma-pp128` | 0.58 | 0.66 | 0.70 | 0.74 | 0.78 | 0.80 | ≈ 22 |
| `gemini-embedding` | 0.65 | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `gemini-embedding-pp128` | **0.71** | 0.78 | 0.83 | 0.86 | 0.91 | 0.93 | ≈ 22 |
| `qwen3-emb-8b-no-prefixes` | 0.55 | 0.67 | 0.73 | 0.79 | 0.86 | 0.89 | ≈ 10 |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.57 | 0.69 | 0.74 | 0.76 | 0.83 | 0.85 | ≈ 22 |

## Paired comparison with `embeddinggemma`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `embeddinggemma-pp128` | -0.08 [-0.17, 0.00] no difference | -0.06 [-0.13, 0.00] no difference | -0.07 [-0.15, +0.01] no difference | +0.01 [-0.06, +0.08] no difference | 0.00 [-0.06, +0.06] no difference | -0.02 [-0.09, +0.05] no difference |
| `gemini-embedding` | +0.13 [+0.06, +0.19] better | +0.18 [+0.11, +0.26] better | +0.19 [+0.10, +0.29] better | +0.15 [+0.08, +0.23] better | +0.16 [+0.09, +0.24] better | +0.14 [+0.07, +0.21] better |
| `gemini-embedding-pp128` | +0.04 [-0.06, +0.14] no difference | +0.05 [-0.05, +0.14] no difference | +0.05 [-0.06, +0.16] no difference | +0.13 [+0.03, +0.24] better | +0.13 [+0.06, +0.20] better | +0.09 [+0.01, +0.19] better |
| `qwen3-emb-8b-no-prefixes` | +0.01 [-0.08, +0.08] no difference | +0.08 [+0.02, +0.15] better | +0.07 [-0.01, +0.14] no difference | +0.02 [-0.07, +0.09] no difference | +0.06 [0.00, +0.13] no difference | +0.05 [-0.02, +0.11] no difference |
| `qwen3-emb-8b-no-prefixes-pp128` | -0.09 [-0.19, +0.01] no difference | -0.05 [-0.13, +0.04] no difference | -0.05 [-0.15, +0.04] no difference | +0.04 [-0.05, +0.13] no difference | +0.03 [-0.04, +0.09] no difference | -0.04 [-0.12, +0.05] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `embeddinggemma` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `embeddinggemma` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `embeddinggemma` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `embeddinggemma-pp128` | en | 0.68 [0.57, 0.80] | 0.70 [0.59, 0.80] | 0.64 [0.51, 0.76] | 0.69 [0.58, 0.80] | 0.80 [0.70, 0.89] | 0.60 [0.49, 0.71] |
| `embeddinggemma-pp128` | ru | 0.61 [0.48, 0.73] | 0.69 [0.58, 0.80] | 0.65 [0.53, 0.76] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.59 [0.47, 0.70] |
| `embeddinggemma-pp128` | sv | 0.50 [0.37, 0.63] | 0.60 [0.48, 0.72] | 0.55 [0.40, 0.67] | 0.60 [0.48, 0.72] | 0.64 [0.53, 0.76] | 0.47 [0.37, 0.59] |
| `gemini-embedding` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `gemini-embedding` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `gemini-embedding` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `gemini-embedding-pp128` | en | 0.73 [0.63, 0.83] | 0.79 [0.69, 0.89] | 0.75 [0.64, 0.85] | 0.79 [0.69, 0.89] | 0.88 [0.81, 0.95] | 0.71 [0.61, 0.81] |
| `gemini-embedding-pp128` | ru | 0.73 [0.62, 0.83] | 0.75 [0.65, 0.85] | 0.69 [0.56, 0.80] | 0.75 [0.65, 0.85] | 0.85 [0.76, 0.93] | 0.66 [0.56, 0.77] |
| `gemini-embedding-pp128` | sv | 0.70 [0.58, 0.80] | 0.78 [0.69, 0.89] | 0.75 [0.64, 0.85] | 0.78 [0.69, 0.89] | 0.86 [0.78, 0.94] | 0.64 [0.54, 0.75] |
| `qwen3-emb-8b-no-prefixes` | en | 0.68 [0.57, 0.79] | 0.82 [0.72, 0.90] | 0.75 [0.62, 0.85] | 0.63 [0.51, 0.75] | 0.80 [0.70, 0.89] | 0.63 [0.53, 0.73] |
| `qwen3-emb-8b-no-prefixes` | ru | 0.73 [0.63, 0.83] | 0.86 [0.77, 0.93] | 0.78 [0.65, 0.89] | 0.71 [0.60, 0.81] | 0.83 [0.73, 0.90] | 0.63 [0.53, 0.72] |
| `qwen3-emb-8b-no-prefixes` | sv | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.71 [0.58, 0.84] | 0.65 [0.54, 0.76] | 0.75 [0.65, 0.85] | 0.61 [0.50, 0.71] |
| `qwen3-emb-8b-no-prefixes-pp128` | en | 0.62 [0.50, 0.74] | 0.67 [0.56, 0.78] | 0.62 [0.49, 0.75] | 0.69 [0.58, 0.80] | 0.77 [0.67, 0.87] | 0.53 [0.43, 0.65] |
| `qwen3-emb-8b-no-prefixes-pp128` | ru | 0.58 [0.45, 0.70] | 0.69 [0.58, 0.80] | 0.64 [0.51, 0.76] | 0.68 [0.57, 0.79] | 0.78 [0.68, 0.88] | 0.57 [0.46, 0.68] |
| `qwen3-emb-8b-no-prefixes-pp128` | sv | 0.59 [0.47, 0.72] | 0.68 [0.57, 0.79] | 0.64 [0.51, 0.76] | 0.68 [0.57, 0.79] | 0.73 [0.62, 0.84] | 0.51 [0.40, 0.63] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-pp128` | 0.69 [0.50, 0.87] | 0.73 [0.50, 0.93] | 0.29 [0.12, 0.48] | 0.67 [0.39, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.78 [0.62, 0.93] | 0.77 [0.47, 1.00] | 0.60 [0.37, 0.81] | 0.81 [0.47, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.84 [0.71, 0.97] | 0.90 [0.70, 1.00] | 0.59 [0.36, 0.80] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.60 [0.40, 0.77] | 0.83 [0.63, 1.00] | 0.44 [0.19, 0.69] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `embeddinggemma-pp128` | 0.68 [0.50, 0.87] | 0.73 [0.50, 0.93] | 0.13 [0.00, 0.33] | 0.56 [0.28, 0.83] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `gemini-embedding-pp128` | 0.77 [0.60, 0.93] | 0.77 [0.47, 1.00] | 0.43 [0.17, 0.70] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.82 [0.67, 0.97] | 0.90 [0.70, 1.00] | 0.43 [0.17, 0.70] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.58 [0.38, 0.77] | 0.83 [0.63, 1.00] | 0.33 [0.07, 0.60] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-pp128` | 0.68 [0.48, 0.85] | 0.80 [0.50, 1.00] | 0.38 [0.17, 0.60] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.83 [0.65, 0.98] | 0.70 [0.40, 1.00] | 0.65 [0.38, 0.88] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.73, 1.00] | 0.90 [0.70, 1.00] | 0.59 [0.34, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.58 [0.38, 0.75] | 0.80 [0.50, 1.00] | 0.41 [0.15, 0.67] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-pp128` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.21 [0.03, 0.41] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.73 [0.53, 0.90] | 0.80 [0.50, 1.00] | 0.54 [0.35, 0.75] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.88 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.49, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.55 [0.35, 0.75] | 0.90 [0.70, 1.00] | 0.44 [0.21, 0.68] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-pp128` | 0.70 [0.50, 0.90] | 0.50 [0.20, 0.80] | 0.27 [0.08, 0.48] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.62 [0.35, 0.87] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.78 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.45 [0.20, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.68 [0.45, 0.85] | 0.80 [0.50, 1.00] | 0.46 [0.18, 0.73] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-pp128` | 0.68 [0.49, 0.84] | 0.73 [0.50, 0.93] | 0.27 [0.11, 0.46] | 0.67 [0.39, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.78 [0.62, 0.93] | 0.77 [0.47, 1.00] | 0.60 [0.37, 0.81] | 0.81 [0.47, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.68 [0.47, 0.86] | 0.73 [0.50, 0.97] | 0.38 [0.17, 0.60] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.62 [0.42, 0.78] | 0.83 [0.63, 1.00] | 0.44 [0.19, 0.69] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-pp128` | 0.77 [0.60, 0.92] | 0.80 [0.57, 1.00] | 0.39 [0.23, 0.57] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemini-embedding-pp128` | 0.88 [0.73, 1.00] | 0.83 [0.63, 1.00] | 0.77 [0.57, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-emb-8b-no-prefixes` | 0.83 [0.69, 0.95] | 0.90 [0.70, 1.00] | 0.54 [0.30, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.73 [0.55, 0.90] | 0.87 [0.67, 1.00] | 0.52 [0.26, 0.77] | 0.81 [0.67, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-pp128` | 0.70 [0.54, 0.84] | 0.83 [0.67, 0.97] | 0.46 [0.25, 0.67] |
| `gemini-embedding` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `gemini-embedding-pp128` | 0.80 [0.66, 0.93] | 0.80 [0.63, 0.95] | 0.72 [0.52, 0.91] |
| `qwen3-emb-8b-no-prefixes` | 0.76 [0.62, 0.90] | 0.94 [0.84, 1.00] | 0.74 [0.56, 0.90] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.68 [0.52, 0.83] | 0.84 [0.67, 0.96] | 0.53 [0.33, 0.73] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `embeddinggemma-pp128` | 0.68 [0.52, 0.83] | 0.83 [0.67, 0.97] | 0.45 [0.24, 0.67] |
| `gemini-embedding` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `gemini-embedding-pp128` | 0.80 [0.66, 0.93] | 0.80 [0.63, 0.95] | 0.72 [0.52, 0.91] |
| `qwen3-emb-8b-no-prefixes` | 0.62 [0.44, 0.79] | 0.84 [0.69, 0.96] | 0.55 [0.36, 0.76] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.67 [0.51, 0.83] | 0.86 [0.70, 1.00] | 0.53 [0.33, 0.73] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-pp128` | 0.77 [0.61, 0.90] | 0.87 [0.75, 0.97] | 0.56 [0.37, 0.76] |
| `gemini-embedding` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `gemini-embedding-pp128` | 0.87 [0.74, 0.97] | 0.96 [0.91, 1.00] | 0.76 [0.58, 0.93] |
| `qwen3-emb-8b-no-prefixes` | 0.75 [0.60, 0.88] | 0.93 [0.82, 1.00] | 0.72 [0.54, 0.88] |
| `qwen3-emb-8b-no-prefixes-pp128` | 0.80 [0.65, 0.92] | 0.90 [0.78, 1.00] | 0.58 [0.37, 0.78] |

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

### Largest losses of `embeddinggemma-pp128` against `embeddinggemma`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 30, sv 34  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#019` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#014` “Alice did not at all like the tone of this remark, and thought it would be as well to introduce some other subject of conversation. While she was trying to fix …”
- `alice/en/c06#012` ““Please would you tell me,” said Alice, a little timidly, for she was not quite sure whether it was good manners for her to speak first, “why your cat grins lik…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 4, ru 4, sv 3  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#021` ““When we were little,” the Mock Turtle went on at last, more calmly, though still sobbing a little now and then, “we went to school in the sea. The master was a…”
- `alice/en/c09#024` ““Ah! then yours wasn’t a really good school,” said the Mock Turtle in a tone of great relief. “Now at ours they had at the end of the bill, ‘French, music, and …”
- `alice/en/c09#022` ““You ought to be ashamed of yourself for asking such a simple question,” added the Gryphon; and then they both sat silent and looked at poor Alice, who felt rea…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 18, ru 15, sv 89  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#086` “The moon was just going down when Mowgli and the two wolves came to the hill of the Council Rock, and they stopped at Mother Wolf’s cave.  “They have cast me ou…”
- `jungle-book/en/c01#044` “Mowgli was still deeply interested in the pebbles, and he did not notice when the wolves came and looked at him one by one. At last they all went down the hill …”
- `jungle-book/en/c05#059` ““Who calls?” said Shere Khan, and a splendid peacock fluttered up out of the ravine screeching.  “I, Mowgli. Cattle thief, it is time to come to the Council Roc…”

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

**oz-004** (fact) How was the Scarecrow rescued after he was left clinging to his pole in the middle of the river?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 12, sv 6  
Evidence: “Then the Stork with her great claws grabbed the Scarecrow by the arm”  
Top 3 (en):

- `oz/en/c09#010` “Then they all looked at the river and saw the Scarecrow perched upon his pole in the middle of the water, looking very lonely and sad.  “What can we do to save …”
- `oz/en/c09#004` ““And I should get no heart,” said the Tin Woodman.  “And I should never get back to Kansas,” said Dorothy.  “We must certainly get to the Emerald City if we can…”
- `oz/en/c09#006` ““I am now worse off than when I first met Dorothy,” he thought. “Then, I was stuck on a pole in a cornfield, where I could make-believe scare the crows, at any …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 57, ru 1, sv 64  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#094` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#093` “Old Sea Catch, his father, saw him tearing past, hauling the grizzled old seals about as though they had been halibut, and upsetting the young bachelors in all …”
- `jungle-book/en/c07#012` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 15, ru 13, sv 30  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#090` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#079` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#066` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 19, ru 19, sv 24  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#010` ““And I should not have had my lovely heart,” said the Tin Woodman. “I might have stood and rusted in the forest till the end of the world.”  “And I should have …”
- `oz/en/c18#004` “Thus each of the little party was satisfied except Dorothy, who longed more than ever to get back to Kansas.  On the fourth day, to her great joy, Oz sent for h…”
- `oz/en/c23#007` ““It shall be done,” said the King, and at once the Winged Monkeys caught the four travelers and Toto up in their arms and flew away with them. As they passed ov…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 3, sv 1  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c13#024` “Some of the Monkeys seized the Tin Woodman and carried him through the air until they were over a country thickly covered with sharp rocks. Here they dropped th…”
- `oz/en/c14#006` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#005` ““Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tools in baskets, she inquired, “Can you straighten out those dents…”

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

### Largest losses of `gemini-embedding-pp128` against `embeddinggemma`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru 13, sv 15  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#020` “Alice caught the baby with some difficulty, as it was a queer-shaped little creature, and held out its arms and legs in all directions, “just like a star-fish,”…”
- `alice/en/c06#019` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#021` “As soon as she had made out the proper way of nursing it, (which was to twist it up into a sort of knot, and then keep tight hold of its right ear and left foot…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 22, sv 15  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#001` “Chapter VIII. The Queen’s Croquet-Ground  A large rose-tree stood near the entrance of the garden: the roses growing on it were white, but there were three gard…”
- `alice/en/c08#013` ““I see!” said the Queen, who had meanwhile been examining the roses. “Off with their heads!” and the procession moved on, three of the soldiers remaining behind…”
- `alice/en/c08#010` ““And who are these?” said the Queen, pointing to the three gardeners who were lying round the rose-tree; for, you see, as they were lying on their faces, and th…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 2, sv 2  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#024` ““Ah! then yours wasn’t a really good school,” said the Mock Turtle in a tone of great relief. “Now at ours they had at the end of the bill, ‘French, music, and …”
- `alice/en/c09#027` ““Well, there was Mystery,” the Mock Turtle replied, counting off the subjects on his flappers, “—Mystery, ancient and modern, with Seaography: then Drawling—the…”
- `alice/en/c09#021` ““When we were little,” the Mock Turtle went on at last, more calmly, though still sobbing a little now and then, “we went to school in the sea. The master was a…”

**oz-004** (fact) How was the Scarecrow rescued after he was left clinging to his pole in the middle of the river?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 4, ru 11, sv 5  
Evidence: “Then the Stork with her great claws grabbed the Scarecrow by the arm”  
Top 3 (en):

- `oz/en/c09#004` ““And I should get no heart,” said the Tin Woodman.  “And I should never get back to Kansas,” said Dorothy.  “We must certainly get to the Emerald City if we can…”
- `oz/en/c09#006` ““I am now worse off than when I first met Dorothy,” he thought. “Then, I was stuck on a pole in a cornfield, where I could make-believe scare the crows, at any …”
- `oz/en/c09#010` “Then they all looked at the river and saw the Scarecrow perched upon his pole in the middle of the water, looking very lonely and sad.  “What can we do to save …”

**oz-005** (fact) How did the Tin Woodman save the Queen of the Field Mice?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 4, sv 27  
Evidence: “he gave it a quick blow that cut the beast’s head clean off from its body”  
Top 3 (en):

- `oz/en/c10#006` “At that moment several mice were seen running up as fast as their little legs could carry them, and when they saw their Queen they exclaimed:  “Oh, your Majesty…”
- `oz/en/c10#005` ““Don’t speak of it, I beg of you,” replied the Woodman. “I have no heart, you know, so I am careful to help all those who may need a friend, even if it happens …”
- `oz/en/c10#008` “At this the Queen of the Mice stuck her head out from underneath a clump of grass and asked, in a timid voice, “Are you sure he will not bite us?”  “I will not …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 23, sv 20  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#077` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#036` ““I didn’t get it,” said Kotick. “It grew.” And just as he was going to roll the speaker over, a couple of black-haired men with flat red faces came from behind …”
- `jungle-book/en/c07#049` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.75 (−0.25); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#013` ““I see!” said the Queen, who had meanwhile been examining the roses. “Off with their heads!” and the procession moved on, three of the soldiers remaining behind…”
- `alice/en/c09#014` “All the time they were playing the Queen never left off quarrelling with the other players, and shouting “Off with his head!” or “Off with her head!” Those whom…”
- `alice/en/c08#020` “Alice began to feel very uneasy: to be sure, she had not as yet had any dispute with the Queen, but she knew that it might happen any minute, “and then,” though…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 2, sv 1  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#033` “It was high time to go, for the pool was getting quite crowded with the birds and animals that had fallen into it: there were a Duck and a Dodo, a Lory and an E…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears”
- `alice/en/c02#020` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 14, ru 27, sv 22  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#013` “Then Rikki-tikki went out into the garden to see what was to be seen. It was a large garden, only half cultivated, with bushes, as big as summer-houses, of Mars…”
- `jungle-book/en/c09#033` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#039` ““Don’t kill me,” said Chuchundra, almost weeping. “Rikki-tikki, don’t kill me!”  “Do you think a snake-killer kills muskrats?” said Rikki-tikki scornfully.  “Th…”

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

### Largest losses of `qwen3-emb-8b-no-prefixes-pp128` against `embeddinggemma`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 33, sv 30  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#019` ““Wow! wow! wow!”  “Here! you may nurse it a bit, if you like!” the Duchess said to Alice, flinging the baby at her as she spoke. “I must go and get ready to pla…”
- `alice/en/c06#031` ““Call it what you like,” said the Cat. “Do you play croquet with the Queen to-day?”  “I should like it very much,” said Alice, “but I haven’t been invited yet.”…”
- `alice/en/c04#002` “It was the White Rabbit, trotting slowly back again, and looking anxiously about as it went, as if it had lost something; and she heard it muttering to itself “…”

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 12, sv 11  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c08#006` “This was to be an eventful day for the travelers. They had hardly been walking an hour when they saw before them a great ditch that crossed the road and divided…”
- `oz/en/c23#002` “Then a head showed itself over the rock and the same voice said, “This hill belongs to us, and we don’t allow anyone to cross it.”  “But we must cross it,” said…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 5, sv 4  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#024` ““Ah! then yours wasn’t a really good school,” said the Mock Turtle in a tone of great relief. “Now at ours they had at the end of the bill, ‘French, music, and …”
- `alice/en/c09#021` ““When we were little,” the Mock Turtle went on at last, more calmly, though still sobbing a little now and then, “we went to school in the sea. The master was a…”
- `alice/en/c09#027` ““Well, there was Mystery,” the Mock Turtle replied, counting off the subjects on his flappers, “—Mystery, ancient and modern, with Seaography: then Drawling—the…”

**oz-005** (fact) How did the Tin Woodman save the Queen of the Field Mice?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 22, ru 16, sv 4  
Evidence: “he gave it a quick blow that cut the beast’s head clean off from its body”  
Top 3 (en):

- `oz/en/c10#005` ““Don’t speak of it, I beg of you,” replied the Woodman. “I have no heart, you know, so I am careful to help all those who may need a friend, even if it happens …”
- `oz/en/c10#006` “At that moment several mice were seen running up as fast as their little legs could carry them, and when they saw their Queen they exclaimed:  “Oh, your Majesty…”
- `oz/en/c10#008` “At this the Queen of the Mice stuck her head out from underneath a clump of grass and asked, in a timid voice, “Are you sure he will not bite us?”  “I will not …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 75, ru —, sv —  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#086` “The moon was just going down when Mowgli and the two wolves came to the hill of the Council Rock, and they stopped at Mother Wolf’s cave.  “They have cast me ou…”
- `jungle-book/en/c05#055` “But Mowgli’s plan was simple enough. All he wanted to do was to make a big circle uphill and get at the head of the ravine, and then take the bulls down it and …”
- `jungle-book/en/c01#044` “Mowgli was still deeply interested in the pebbles, and he did not notice when the wolves came and looked at him one by one. At last they all went down the hill …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.25, baseline 0.75 (−0.50); first hit: en 8, ru 6, sv 5  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#011` “The Queen turned crimson with fury, and, after glaring at her for a moment like a wild beast, screamed “Off with her head! Off—”  “Nonsense!” said Alice, very l…”
- `alice/en/c08#020` “Alice began to feel very uneasy: to be sure, she had not as yet had any dispute with the Queen, but she knew that it might happen any minute, “and then,” though…”
- `alice/en/c09#012` ““Now, I give you fair warning,” shouted the Queen, stamping on the ground as she spoke; “either you or your head must be off, and that in about half no time! Ta…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 10, sv 7  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#016` “Presently the Rabbit came up to the door, and tried to open it; but, as the door opened inwards, and Alice’s elbow was pressed hard against it, that attempt pro…”
- `alice/en/c04#002` “It was the White Rabbit, trotting slowly back again, and looking anxiously about as it went, as if it had lost something; and she heard it muttering to itself “…”
- `alice/en/c04#029` ““A barrowful of what?” thought Alice; but she had not long to doubt, for the next moment a shower of little pebbles came rattling in at the window, and some of …”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 9, ru 11, sv 5  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#018` “Again I went to the tinsmith, and again he made me a leg out of tin. After this the enchanted axe cut off my arms, one after the other; but, nothing daunted, I …”
- `oz/en/c07#016` “During the rest of that day there was no other adventure to mar the peace of their journey. Once, indeed, the Tin Woodman stepped upon a beetle that was crawlin…”
- `oz/en/c07#017` “When Dorothy presently asked him a question the Tin Woodman could not open his mouth, for his jaws were tightly rusted together. He became greatly frightened at…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.11, baseline 0.33 (−0.22); first hit: en 12, ru 10, sv 43  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#010` ““And I should not have had my lovely heart,” said the Tin Woodman. “I might have stood and rusted in the forest till the end of the world.”  “And I should have …”
- `oz/en/c20#002` ““You are now our ruler,” he said to the Scarecrow; “so you must come back to us as soon as possible.”  “I certainly shall if I am able,” the Scarecrow replied; …”
- `oz/en/c24#007` ““My second command to the Winged Monkeys,” said Glinda “will be that they carry you safely to the land of the Winkies. Your brain may not be so large to look at…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.17 (−0.17); first hit: en 35, ru 66, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#088` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#059` ““Who calls?” said Shere Khan, and a splendid peacock fluttered up out of the ravine screeching.  “I, Mowgli. Cattle thief, it is time to come to the Council Roc…”
- `jungle-book/en/c01#081` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `embeddinggemma` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `embeddinggemma-pp128` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,774 | 1,774 | 0 | 0 | local | 0.0 s |
| `gemini-embedding` | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `gemini-embedding-pp128` | gemini-embedding | `google/gemini-embedding-001` | 1,774 | 259 | 24 | 141,926 | 0.021289 | 77.6 s |
| `qwen3-emb-8b-no-prefixes` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,113 | 1,113 | 0 | 0 | local | 0.0 s |
| `qwen3-emb-8b-no-prefixes-pp128` | qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | 1,774 | 264 | 48 | 0 | local | 119.5 s |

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

<details><summary><code>embeddinggemma-pp128</code></summary>

```json
{
  "name": "embeddinggemma-pp128",
  "description": "Re-check of EXP-03: paragraph-pack 128 tokens, no overlap, with this model.",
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

<details><summary><code>gemini-embedding-pp128</code></summary>

```json
{
  "name": "gemini-embedding-pp128",
  "description": "Re-check of EXP-03: paragraph-pack 128 tokens, no overlap, with this model.",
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

<details><summary><code>qwen3-emb-8b-no-prefixes-pp128</code></summary>

```json
{
  "name": "qwen3-emb-8b-no-prefixes-pp128",
  "description": "Re-check of EXP-03: paragraph-pack 128 tokens, no overlap, with this model.",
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

## Conclusion

Re-check of EXP-03 (`paragraph-pack` 128 vs 256 + one paragraph of overlap) with three models, dev.

With every model 128 is equal at the budgets (recall@B2000 gemma +0.00, gemini −0.03, qwen3-8b −0.03, all inside the
CI) and worse at the top ranks (recall@10 −0.06 / −0.13 / −0.13; outside the CI for Gemini and Qwen3). The stronger
models profit more from the larger chunk. The chunking default `paragraph-pack-256-o1` stays.
