# EXP-05 — bm25-tuning-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `7488af1+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 61 queries in en |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `bm25` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `bm25` | bm25 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | 0.16 / 1.58 ms |
| `bm25-k0.9-b0.3` | bm25 (bm25 k1 0.9, b 0.3) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 0.13 / 0.21 ms |
| `bm25-k1.5-b0.5` | bm25 (bm25 k1 1.5, b 0.5) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 0.30 / 0.57 ms |
| `bm25-k2.0-b0.3` | bm25 (bm25 k1 2, b 0.3) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.1 s | 0.07 / 0.09 ms |
| `bm25-k1.2-b1.0` | bm25 (bm25 k1 1.2, b 1) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.1 s | 0.07 / 0.10 ms |
| `dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 4.62 / 5.78 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `bm25` | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.74] | 0.73 [0.61, 0.82] | 0.53 [0.42, 0.64] | 2,143 |
| `bm25-k0.9-b0.3` | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.61 [0.48, 0.72] | 0.73 [0.61, 0.82] | 0.51 [0.40, 0.62] | 2,214 |
| `bm25-k1.5-b0.5` | 0.64 [0.52, 0.75] | 0.72 [0.60, 0.82] | 0.65 [0.53, 0.76] | 0.64 [0.52, 0.75] | 0.71 [0.60, 0.81] | 0.54 [0.43, 0.65] | 2,193 |
| `bm25-k2.0-b0.3` | 0.65 [0.53, 0.76] | 0.72 [0.60, 0.82] | 0.65 [0.53, 0.76] | 0.64 [0.52, 0.75] | 0.70 [0.58, 0.80] | 0.54 [0.43, 0.65] | 2,212 |
| `bm25-k1.2-b1.0` | 0.62 [0.50, 0.73] | 0.72 [0.61, 0.83] | 0.67 [0.55, 0.78] | 0.60 [0.48, 0.72] | 0.72 [0.60, 0.82] | 0.55 [0.43, 0.66] | 2,082 |
| `dense` | **0.83 [0.74, 0.91]** | **0.91 [0.84, 0.97]** | **0.87 [0.78, 0.95]** | **0.85 [0.76, 0.93]** | **0.91 [0.84, 0.97]** | **0.73 [0.64, 0.83]** | 2,123 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `bm25` | 0.36 | 0.59 | 0.64 | 0.74 | 0.80 | 0.33 | 0.53 | 0.58 | 0.69 | 0.73 | 0.47 | 0.62 | 0.67 | 0.73 | 0.75 | 0.79 | 0.53 | 216 | 639 | 1,064 | 2,143 | 4,268 | 0.007 |
| `bm25-k0.9-b0.3` | 0.32 | 0.58 | 0.64 | 0.74 | 0.80 | 0.29 | 0.53 | 0.58 | 0.69 | 0.73 | 0.46 | 0.61 | 0.66 | 0.73 | 0.75 | 0.79 | 0.51 | 225 | 658 | 1,094 | 2,214 | 4,406 | 0.007 |
| `bm25-k1.5-b0.5` | 0.35 | 0.61 | 0.64 | 0.72 | 0.80 | 0.31 | 0.55 | 0.58 | 0.65 | 0.73 | 0.48 | 0.64 | 0.67 | 0.71 | 0.76 | 0.79 | 0.54 | 224 | 645 | 1,087 | 2,193 | 4,353 | 0.007 |
| `bm25-k2.0-b0.3` | 0.35 | 0.60 | 0.65 | 0.72 | 0.80 | 0.31 | 0.53 | 0.58 | 0.65 | 0.75 | 0.47 | 0.64 | 0.67 | 0.70 | 0.77 | 0.80 | 0.54 | 228 | 666 | 1,100 | 2,212 | 4,405 | 0.006 |
| `bm25-k1.2-b1.0` | 0.38 | 0.57 | 0.62 | 0.72 | 0.80 | 0.35 | 0.51 | 0.56 | 0.67 | 0.73 | 0.50 | 0.60 | 0.67 | 0.72 | 0.75 | 0.79 | 0.55 | 202 | 613 | 1,016 | 2,082 | 4,195 | 0.007 |
| `dense` | 0.53 | 0.74 | 0.83 | 0.91 | 0.96 | 0.44 | 0.65 | 0.78 | 0.87 | 0.95 | 0.65 | 0.85 | 0.86 | 0.91 | 0.95 | 0.95 | 0.73 | 208 | 634 | 1,057 | 2,123 | 4,242 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `bm25` | 0.47 | 0.62 | 0.67 | 0.73 | 0.75 | 0.79 | ≈ 10 |
| `bm25-k0.9-b0.3` | 0.46 | 0.61 | 0.66 | 0.73 | 0.75 | 0.79 | ≈ 10 |
| `bm25-k1.5-b0.5` | 0.48 | 0.64 | 0.67 | 0.71 | 0.76 | 0.79 | ≈ 10 |
| `bm25-k2.0-b0.3` | 0.47 | 0.64 | 0.67 | 0.70 | 0.77 | 0.80 | ≈ 10 |
| `bm25-k1.2-b1.0` | 0.50 | 0.60 | 0.67 | 0.72 | 0.75 | 0.79 | ≈ 10 |
| `dense` | **0.65** | **0.85** | **0.86** | **0.91** | **0.95** | **0.95** | ≈ 10 |

## Paired comparison with `bm25`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `bm25-k0.9-b0.3` | 0.00 [-0.05, +0.05] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | -0.01 [-0.06, +0.05] no difference | 0.00 [0.00, 0.00] no difference | -0.02 [-0.05, 0.00] worse |
| `bm25-k1.5-b0.5` | 0.00 [0.00, 0.00] no difference | -0.03 [-0.07, 0.00] no difference | -0.04 [-0.09, 0.00] no difference | +0.02 [0.00, +0.05] no difference | -0.02 [-0.07, 0.00] no difference | 0.00 [-0.03, +0.03] no difference |
| `bm25-k2.0-b0.3` | +0.01 [0.00, +0.04] no difference | -0.03 [-0.07, 0.00] no difference | -0.04 [-0.09, 0.00] no difference | +0.02 [0.00, +0.05] no difference | -0.03 [-0.09, +0.01] no difference | 0.00 [-0.04, +0.04] no difference |
| `bm25-k1.2-b1.0` | -0.02 [-0.05, 0.00] no difference | -0.02 [-0.07, 0.00] no difference | -0.02 [-0.07, 0.00] no difference | -0.02 [-0.05, 0.00] no difference | -0.01 [-0.05, +0.03] no difference | +0.01 [0.00, +0.03] no difference |
| `dense` | +0.19 [+0.09, +0.31] better | +0.17 [+0.08, +0.27] better | +0.18 [+0.07, +0.31] better | +0.23 [+0.13, +0.35] better | +0.18 [+0.09, +0.28] better | +0.20 [+0.08, +0.31] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `bm25` | en | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.74] | 0.73 [0.61, 0.82] | 0.53 [0.42, 0.64] |
| `bm25-k0.9-b0.3` | en | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.61 [0.48, 0.72] | 0.73 [0.61, 0.82] | 0.51 [0.40, 0.62] |
| `bm25-k1.5-b0.5` | en | 0.64 [0.52, 0.75] | 0.72 [0.60, 0.82] | 0.65 [0.53, 0.76] | 0.64 [0.52, 0.75] | 0.71 [0.60, 0.81] | 0.54 [0.43, 0.65] |
| `bm25-k2.0-b0.3` | en | 0.65 [0.53, 0.76] | 0.72 [0.60, 0.82] | 0.65 [0.53, 0.76] | 0.64 [0.52, 0.75] | 0.70 [0.58, 0.80] | 0.54 [0.43, 0.65] |
| `bm25-k1.2-b1.0` | en | 0.62 [0.50, 0.73] | 0.72 [0.61, 0.83] | 0.67 [0.55, 0.78] | 0.60 [0.48, 0.72] | 0.72 [0.60, 0.82] | 0.55 [0.43, 0.66] |
| `dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `bm25` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k0.9-b0.3` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.5-b0.5` | 0.83 [0.68, 0.98] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k2.0-b0.3` | 0.83 [0.68, 0.98] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.2-b1.0` | 0.85 [0.70, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `bm25` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.20 [0.00, 0.50] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k0.9-b0.3` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.20 [0.00, 0.50] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.5-b0.5` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.20 [0.00, 0.50] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k2.0-b0.3` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.20 [0.00, 0.50] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.2-b1.0` | 0.85 [0.70, 1.00] | 0.70 [0.40, 1.00] | 0.20 [0.00, 0.50] | 0.67 [0.33, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.60 [0.30, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `bm25` | 0.73 [0.50, 0.90] | 0.70 [0.40, 1.00] | 0.26 [0.07, 0.49] | 0.67 [0.42, 0.92] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k0.9-b0.3` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.26 [0.07, 0.49] | 0.67 [0.42, 0.92] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.5-b0.5` | 0.78 [0.58, 0.95] | 0.70 [0.40, 1.00] | 0.26 [0.07, 0.49] | 0.67 [0.42, 0.92] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k2.0-b0.3` | 0.78 [0.58, 0.95] | 0.70 [0.40, 1.00] | 0.26 [0.07, 0.49] | 0.67 [0.42, 0.92] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.2-b1.0` | 0.73 [0.50, 0.90] | 0.60 [0.30, 0.90] | 0.26 [0.07, 0.49] | 0.67 [0.42, 0.92] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |
| `dense` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.75] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `bm25` | 0.88 [0.73, 1.00] | 0.70 [0.40, 1.00] | 0.35 [0.16, 0.57] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k0.9-b0.3` | 0.88 [0.73, 1.00] | 0.70 [0.40, 1.00] | 0.35 [0.16, 0.57] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.5-b0.5` | 0.83 [0.68, 0.98] | 0.70 [0.40, 1.00] | 0.35 [0.16, 0.57] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k2.0-b0.3` | 0.83 [0.68, 0.98] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.67 [0.42, 0.92] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-k1.2-b1.0` | 0.85 [0.70, 1.00] | 0.70 [0.40, 1.00] | 0.35 [0.16, 0.57] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `bm25` | 0.81 [0.66, 0.94] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k0.9-b0.3` | 0.81 [0.66, 0.94] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k1.5-b0.5` | 0.74 [0.56, 0.88] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k2.0-b0.3` | 0.74 [0.56, 0.88] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k1.2-b1.0` | 0.77 [0.58, 0.90] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |
| `dense` | 0.88 [0.74, 1.00] | 0.99 [0.96, 1.00] | 0.87 [0.73, 1.00] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `bm25` | 0.65 [0.45, 0.83] | 0.76 [0.57, 0.94] | 0.44 [0.24, 0.68] |
| `bm25-k0.9-b0.3` | 0.63 [0.41, 0.81] | 0.76 [0.56, 0.92] | 0.44 [0.24, 0.68] |
| `bm25-k1.5-b0.5` | 0.65 [0.45, 0.83] | 0.82 [0.64, 0.96] | 0.44 [0.24, 0.68] |
| `bm25-k2.0-b0.3` | 0.65 [0.45, 0.83] | 0.82 [0.64, 0.96] | 0.44 [0.24, 0.68] |
| `bm25-k1.2-b1.0` | 0.65 [0.45, 0.83] | 0.70 [0.51, 0.90] | 0.44 [0.24, 0.68] |
| `dense` | 0.82 [0.63, 0.95] | 0.97 [0.91, 1.00] | 0.76 [0.56, 0.94] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `bm25` | 0.79 [0.63, 0.91] | 0.88 [0.73, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k0.9-b0.3` | 0.79 [0.63, 0.91] | 0.88 [0.73, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k1.5-b0.5` | 0.74 [0.56, 0.88] | 0.88 [0.73, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k2.0-b0.3` | 0.74 [0.56, 0.88] | 0.84 [0.66, 1.00] | 0.50 [0.26, 0.74] |
| `bm25-k1.2-b1.0` | 0.77 [0.58, 0.90] | 0.88 [0.73, 1.00] | 0.50 [0.26, 0.74] |
| `dense` | 0.88 [0.74, 1.00] | 0.99 [0.96, 1.00] | 0.87 [0.73, 1.00] |

## Latency per stage

Milliseconds per query, median / p95 over 61 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | total |
|---|---:|---:|---:|
| `bm25` | — | 0.16 / 1.58 | 0.16 / 1.58 |
| `bm25-k0.9-b0.3` | — | 0.13 / 0.21 | 0.13 / 0.21 |
| `bm25-k1.5-b0.5` | — | 0.30 / 0.57 | 0.30 / 0.57 |
| `bm25-k2.0-b0.3` | — | 0.07 / 0.09 | 0.07 / 0.09 |
| `bm25-k1.2-b1.0` | — | 0.07 / 0.10 | 0.07 / 0.10 |
| `dense` | 0.50 / 0.73 | 4.13 / 5.14 | 4.62 / 5.78 |

## Failures

### Worst questions of `bm25`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00; first hit: en —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en —  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00; first hit: en —  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00; first hit: en —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00; first hit: en 87  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#004` “I knew who “they” were, so I put on my boots and waterproof and scuttled out into the slush. Little Vixen, my fox terrier, went out through the other side; and …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00; first hit: en 70  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c01#035` ““As many times as there are nuts on that palm,” said Mowgli, who, naturally, could not count. “What of it? I am sleepy, Bagheera, and Shere Khan is all long tai…”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.00; first hit: en 42  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `oz/en/c01#001` “Introduction  Folklore, legends, myths and fairy tales have followed childhood through the ages, for every healthy youngster has a wholesome and instinctive lov…”
- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00; first hit: en 35  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#040` ““What you must do,” said old Sea Catch, after he had heard his son’s adventures, “is to grow up and be a big seal like your father, and have a nursery on the be…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00; first hit: en 18  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00; first hit: en 16  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#047` ““Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the end of it. Art thou not afraid?”  “No. Why should…”

### Largest losses of `bm25-k0.9-b0.3` against `bm25`

None: no question has a lower recall@10.

### Largest losses of `bm25-k1.5-b0.5` against `bm25`

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c10#001` “Chapter IX. The Queen of the Field Mice  “We cannot be far from the road of yellow brick, now,” remarked the Scarecrow, as he stood beside the girl, “for we hav…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

### Largest losses of `bm25-k2.0-b0.3` against `bm25`

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 2  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c10#001` “Chapter IX. The Queen of the Field Mice  “We cannot be far from the road of yellow brick, now,” remarked the Scarecrow, as he stood beside the girl, “for we hav…”

### Largest losses of `bm25-k1.2-b1.0` against `bm25`

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

### Largest losses of `dense` against `bm25`

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.25 (−0.25); first hit: en 18  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 991 | 991 | 0 | 0 | 0 | local | 0.0 s |

## Effective configurations

<details><summary><code>bm25</code></summary>

```json
{
  "name": "bm25",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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
    "mode": "bm25",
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

<details><summary><code>bm25-k0.9-b0.3</code></summary>

```json
{
  "name": "bm25-k0.9-b0.3",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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
    "mode": "bm25",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 0.9,
      "b": 0.3
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>bm25-k1.5-b0.5</code></summary>

```json
{
  "name": "bm25-k1.5-b0.5",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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
    "mode": "bm25",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.5,
      "b": 0.5
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>bm25-k2.0-b0.3</code></summary>

```json
{
  "name": "bm25-k2.0-b0.3",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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
    "mode": "bm25",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 2,
      "b": 0.3
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>bm25-k1.2-b1.0</code></summary>

```json
{
  "name": "bm25-k1.2-b1.0",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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
    "mode": "bm25",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 1
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>dense</code></summary>

```json
{
  "name": "dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense, k = 10.",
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

## Conclusion

English questions only, dev (BM25 cannot match ru/sv questions against English text).

- **BM25 parameters do not matter here**: over a grid of k1 0.6–2.0 × b 0.3–1.0 (25 runs, the five recorded here)
  recall@B2000 moves within 0.70–0.74 and MRR within 0.51–0.55, far inside the CI (±0.10). The Lucene defaults
  (k1 1.2, b 0.75) stay. Chunks are of nearly equal length (paragraph-pack 256), so `b` has little to normalize.
- BM25 alone is far below Gemini dense on English: recall@B2000 0.73 vs 0.91.
- Library or own code: the own BM25 of I04 stays; no package added.
