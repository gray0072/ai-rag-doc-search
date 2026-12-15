# EXP-08 — embeddinggemma-dense-dev

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `embeddinggemma-none-dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `embeddinggemma-none-dense` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.6 s | 2.73 / 4.40 ms |
| `embeddinggemma-book-chapter-dense` | dense | paragraph-pack-256-o1; enriched: book-chapter | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 198,115 | 22.2 s | 1.17 / 2.49 ms |
| `embeddinggemma-llm-context-deepseek-dense` | dense | paragraph-pack-256-o1; enriched: context deepseek-flash chunk-context.v1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 233,075 | 19.5 s | 0.29 / 0.79 ms |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | dense | paragraph-pack-256-o1; enriched: book-chapter + context deepseek-flash chunk-context.v1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 245,125 | 17.4 s | 0.28 / 0.73 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `embeddinggemma-none-dense` | **0.68 [0.58, 0.78]** | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | **0.65 [0.54, 0.75]** | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `embeddinggemma-book-chapter-dense` | 0.64 [0.53, 0.74] | 0.73 [0.63, 0.81] | 0.68 [0.58, 0.78] | 0.62 [0.51, 0.73] | 0.72 [0.63, 0.81] | **0.60 [0.50, 0.69]** | 2,091 |
| `embeddinggemma-llm-context-deepseek-dense` | 0.67 [0.55, 0.77] | **0.75 [0.65, 0.84]** | **0.70 [0.59, 0.80]** | 0.65 [0.53, 0.75] | **0.75 [0.65, 0.83]** | 0.59 [0.50, 0.68] | 2,051 |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.64 [0.53, 0.74] | 0.72 [0.62, 0.82] | 0.67 [0.55, 0.78] | 0.63 [0.52, 0.73] | 0.72 [0.62, 0.81] | 0.57 [0.47, 0.66] | 2,032 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma-none-dense` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `embeddinggemma-book-chapter-dense` | 0.44 | 0.58 | 0.64 | 0.73 | 0.83 | 0.39 | 0.53 | 0.59 | 0.68 | 0.79 | 0.53 | 0.62 | 0.67 | 0.72 | 0.78 | 0.83 | 0.60 | 209 | 625 | 1,042 | 2,091 | 4,163 | 0.006 |
| `embeddinggemma-llm-context-deepseek-dense` | 0.41 | 0.62 | 0.67 | 0.75 | 0.83 | 0.36 | 0.56 | 0.62 | 0.70 | 0.79 | 0.54 | 0.65 | 0.71 | 0.75 | 0.80 | 0.83 | 0.59 | 206 | 608 | 1,019 | 2,051 | 4,102 | 0.006 |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.38 | 0.58 | 0.64 | 0.72 | 0.84 | 0.34 | 0.52 | 0.58 | 0.67 | 0.81 | 0.53 | 0.63 | 0.68 | 0.72 | 0.80 | 0.84 | 0.57 | 202 | 606 | 1,014 | 2,032 | 4,061 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma-none-dense` | 0.54 | **0.65** | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `embeddinggemma-book-chapter-dense` | 0.53 | 0.62 | 0.67 | 0.72 | 0.78 | 0.83 | ≈ 10 |
| `embeddinggemma-llm-context-deepseek-dense` | **0.54** | 0.65 | **0.71** | **0.75** | **0.80** | 0.83 | ≈ 10 |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.53 | 0.63 | 0.68 | 0.72 | 0.80 | **0.84** | ≈ 10 |

## Paired comparison with `embeddinggemma-none-dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `embeddinggemma-book-chapter-dense` | -0.05 [-0.10, 0.00] worse | 0.00 [-0.06, +0.05] no difference | +0.01 [-0.04, +0.05] no difference | -0.03 [-0.08, +0.02] no difference | -0.02 [-0.07, +0.03] no difference | +0.02 [-0.02, +0.06] no difference |
| `embeddinggemma-llm-context-deepseek-dense` | -0.01 [-0.07, +0.05] no difference | +0.02 [-0.02, +0.07] no difference | +0.02 [-0.02, +0.07] no difference | 0.00 [-0.06, +0.06] no difference | +0.01 [-0.03, +0.06] no difference | +0.02 [-0.02, +0.06] no difference |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | -0.05 [-0.12, +0.03] no difference | 0.00 [-0.06, +0.05] no difference | -0.01 [-0.08, +0.05] no difference | -0.02 [-0.09, +0.05] no difference | -0.01 [-0.08, +0.05] no difference | -0.01 [-0.06, +0.05] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `embeddinggemma-none-dense` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `embeddinggemma-none-dense` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `embeddinggemma-book-chapter-dense` | en | 0.69 [0.58, 0.80] | 0.78 [0.68, 0.88] | 0.73 [0.60, 0.84] | 0.65 [0.54, 0.76] | 0.77 [0.66, 0.87] | 0.67 [0.57, 0.77] |
| `embeddinggemma-book-chapter-dense` | ru | 0.67 [0.55, 0.78] | 0.75 [0.63, 0.85] | 0.71 [0.58, 0.82] | 0.66 [0.55, 0.77] | 0.75 [0.63, 0.85] | 0.60 [0.49, 0.70] |
| `embeddinggemma-book-chapter-dense` | sv | 0.55 [0.42, 0.67] | 0.66 [0.53, 0.77] | 0.62 [0.49, 0.75] | 0.54 [0.41, 0.66] | 0.64 [0.51, 0.75] | 0.52 [0.40, 0.63] |
| `embeddinggemma-llm-context-deepseek-dense` | en | 0.72 [0.59, 0.82] | 0.80 [0.70, 0.89] | 0.75 [0.62, 0.85] | 0.70 [0.58, 0.81] | 0.80 [0.69, 0.89] | 0.63 [0.54, 0.73] |
| `embeddinggemma-llm-context-deepseek-dense` | ru | 0.69 [0.57, 0.80] | 0.77 [0.66, 0.87] | 0.73 [0.60, 0.84] | 0.63 [0.50, 0.75] | 0.77 [0.66, 0.87] | 0.60 [0.50, 0.71] |
| `embeddinggemma-llm-context-deepseek-dense` | sv | 0.60 [0.48, 0.73] | 0.67 [0.55, 0.79] | 0.64 [0.51, 0.76] | 0.60 [0.48, 0.73] | 0.67 [0.55, 0.79] | 0.54 [0.42, 0.65] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | en | 0.71 [0.59, 0.81] | 0.76 [0.65, 0.86] | 0.69 [0.56, 0.80] | 0.70 [0.57, 0.80] | 0.76 [0.65, 0.86] | 0.64 [0.53, 0.74] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | ru | 0.65 [0.52, 0.76] | 0.75 [0.63, 0.85] | 0.69 [0.56, 0.82] | 0.63 [0.51, 0.75] | 0.74 [0.62, 0.84] | 0.60 [0.49, 0.70] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | sv | 0.55 [0.41, 0.68] | 0.67 [0.54, 0.78] | 0.62 [0.47, 0.75] | 0.56 [0.42, 0.69] | 0.67 [0.54, 0.78] | 0.46 [0.35, 0.57] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.77 [0.63, 0.90] | 0.80 [0.60, 0.97] | 0.47 [0.23, 0.73] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.80 [0.65, 0.93] | 0.83 [0.63, 0.97] | 0.46 [0.22, 0.72] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.73 [0.57, 0.87] | 0.80 [0.60, 0.97] | 0.45 [0.20, 0.71] | 0.75 [0.53, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.77 [0.63, 0.90] | 0.80 [0.60, 0.97] | 0.40 [0.13, 0.70] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.80 [0.65, 0.93] | 0.83 [0.63, 0.97] | 0.33 [0.10, 0.63] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.73 [0.57, 0.87] | 0.80 [0.60, 0.97] | 0.30 [0.00, 0.60] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.58 [0.30, 0.85] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.48 [0.20, 0.73] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.48 [0.20, 0.73] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.46 [0.17, 0.73] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.75 [0.55, 0.90] | 0.90 [0.70, 1.00] | 0.48 [0.23, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.46 [0.20, 0.73] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.75 [0.55, 0.90] | 0.70 [0.40, 0.90] | 0.36 [0.11, 0.65] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.80 [0.65, 0.95] | 0.70 [0.40, 0.90] | 0.41 [0.17, 0.68] | 0.42 [0.08, 0.75] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.75 [0.55, 0.90] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.63 [0.45, 0.80] | 0.63 [0.37, 0.87] | 0.36 [0.12, 0.63] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.68 [0.52, 0.85] | 0.67 [0.40, 0.93] | 0.38 [0.15, 0.65] | 0.64 [0.42, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.67 [0.50, 0.83] | 0.67 [0.43, 0.90] | 0.33 [0.13, 0.56] | 0.67 [0.47, 0.86] | 0.94 [0.83, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `embeddinggemma-none-dense` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-book-chapter-dense` | 0.75 [0.60, 0.88] | 0.80 [0.60, 0.97] | 0.46 [0.21, 0.72] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.80 [0.65, 0.93] | 0.83 [0.63, 0.97] | 0.47 [0.23, 0.73] | 0.69 [0.50, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.73 [0.57, 0.87] | 0.80 [0.60, 0.97] | 0.45 [0.20, 0.71] | 0.72 [0.50, 0.92] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma-none-dense` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-book-chapter-dense` | 0.65 [0.50, 0.80] | 0.93 [0.84, 1.00] | 0.62 [0.44, 0.78] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.71 [0.54, 0.86] | 0.94 [0.88, 1.00] | 0.61 [0.42, 0.79] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.63 [0.48, 0.79] | 0.94 [0.87, 1.00] | 0.62 [0.44, 0.79] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma-none-dense` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `embeddinggemma-book-chapter-dense` | 0.60 [0.43, 0.76] | 0.84 [0.70, 0.96] | 0.43 [0.24, 0.63] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.60 [0.44, 0.76] | 0.85 [0.72, 0.96] | 0.49 [0.29, 0.71] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.54 [0.38, 0.71] | 0.86 [0.73, 0.98] | 0.50 [0.32, 0.69] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `embeddinggemma-none-dense` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `embeddinggemma-book-chapter-dense` | 0.65 [0.50, 0.80] | 0.93 [0.84, 1.00] | 0.59 [0.42, 0.76] |
| `embeddinggemma-llm-context-deepseek-dense` | 0.71 [0.54, 0.86] | 0.92 [0.84, 1.00] | 0.62 [0.43, 0.79] |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.63 [0.47, 0.79] | 0.94 [0.87, 1.00] | 0.62 [0.44, 0.79] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | total |
|---|---:|---:|---:|
| `embeddinggemma-none-dense` | 0.89 / 1.93 | 1.87 / 2.36 | 2.73 / 4.40 |
| `embeddinggemma-book-chapter-dense` | 0.25 / 0.73 | 0.90 / 1.74 | 1.17 / 2.49 |
| `embeddinggemma-llm-context-deepseek-dense` | 0.16 / 0.58 | 0.13 / 0.22 | 0.29 / 0.79 |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | 0.15 / 0.49 | 0.13 / 0.19 | 0.28 / 0.73 |

## Failures

### Worst questions of `embeddinggemma-none-dense`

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

### Largest losses of `embeddinggemma-book-chapter-dense` against `embeddinggemma-none-dense`

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 11, sv 32  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c23#003` “A chorus of boisterous laughter came from the other rocks, and Dorothy saw hundreds of the armless Hammer-Heads upon the hillside, one behind every rock.  The L…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.50 (−0.50); first hit: en 12, ru 21, sv 16  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**oz-019** (fact) What protection did the Witch of the North give Dorothy for her journey?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 2, sv 18  
Evidence: “no one will dare injure a person who has been kissed by the Witch of the North”  
Top 3 (en):

- `oz/en/c03#013` ““Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled by Oz, the Great Wizard I told you of.”  “Is he a good man?” inq…”
- `oz/en/c13#015` “But Dorothy they did not harm at all. She stood, with Toto in her arms, watching the sad fate of her comrades and thinking it would soon be her turn. The leader…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 43, ru 13, sv 9  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 14, ru 95, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 2, sv 4  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

### Largest losses of `embeddinggemma-llm-context-deepseek-dense` against `embeddinggemma-none-dense`

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 11, sv 10  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 18, ru 9, sv 40  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#054` ““No man’s cub can run with the people of the jungle,” howled Shere Khan. “Give him to me!””
- `jungle-book/en/c01#026` “There was a clamor of scores of voices, saying: “What matter? He will die in the winter rains. He will scorch in the sun. What harm can a naked frog do us? Let …”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 13, ru —, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c16#003` “The soldier with the green whiskers was still on guard before the door, but he let them in at once, and they were again met by the beautiful green girl, who sho…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 12  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.22, baseline 0.33 (−0.11); first hit: en 17, ru 7, sv 7  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c15#014` “As the Monkey King finished his story Dorothy looked down and saw the green, shining walls of the Emerald City before them. She wondered at the rapid flight of …”
- `oz/en/c20#002` ““I have been very kindly treated in your lovely City, and everyone has been good to me. I cannot tell you how grateful I am.”  “Don’t try, my dear,” he answered…”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 11, ru 14, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#018` “Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swaying motion that he had inherited from his family. It looks very fun…”
- `jungle-book/en/c09#014` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67, baseline 0.75 (−0.08); first hit: en 1, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”

### Largest losses of `embeddinggemma-book-chapter+llm-context-deepseek-dense` against `embeddinggemma-none-dense`

**oz-015** (fact) How did the travellers finally get past the hill of the Hammer-Heads?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 30, sv 46  
Evidence: “As they passed over the hill the Hammer-Heads yelled with vexation”  
Top 3 (en):

- `oz/en/c23#002` ““But you shall not!” replied the voice, and there stepped from behind the rock the strangest man the travelers had ever seen.  He was quite short and stout and …”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 6, sv 11  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c11#005` ““Oh, yes,” said the girl, “and he is a great coward, too. He will be more afraid of you than you are of him.”  “Well,” said the woman, after thinking it over an…”
- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 20, ru 14, sv 51  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#054` ““No man’s cub can run with the people of the jungle,” howled Shere Khan. “Give him to me!””
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c01#026` “There was a clamor of scores of voices, saying: “What matter? He will die in the winter rains. He will scorch in the sun. What harm can a naked frog do us? Let …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 15, ru —, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c16#003` “The soldier with the green whiskers was still on guard before the door, but he let them in at once, and they were again met by the beautiful green girl, who sho…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 17, ru 11, sv 12  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c23#004` ““What are your commands?” inquired the King of the Monkeys, bowing low.  “Carry us over the hill to the country of the Quadlings,” answered the girl.  “It shall…”
- `oz/en/c15#014` “As the Monkey King finished his story Dorothy looked down and saw the green, shining walls of the Emerald City before them. She wondered at the rapid flight of …”
- `oz/en/c14#008` ““And I shall get back to Kansas,” cried Dorothy, clapping her hands. “Oh, let us start for the Emerald City tomorrow!”  This they decided to do. The next day th…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 4  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.58, baseline 0.75 (−0.17); first hit: en 1, ru 2, sv 2  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#007` ““My name is Alice, so please your Majesty,” said Alice very politely; but she added, to herself, “Why, they’re only a pack of cards, after all. I needn’t be afr…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `embeddinggemma-none-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `embeddinggemma-book-chapter-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 183 | 30 | 0 | 0 | local | 20.5 s |
| `embeddinggemma-llm-context-deepseek-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 930 | 930 | 0 | 0 | 0 | local | 0.0 s |
| `embeddinggemma-llm-context-deepseek-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 183 | 30 | 0 | 0 | local | 18.3 s |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 930 | 930 | 0 | 0 | 0 | local | 0.0 s |
| `embeddinggemma-book-chapter+llm-context-deepseek-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 183 | 30 | 0 | 0 | local | 16.3 s |

## Effective configurations

<details><summary><code>embeddinggemma-none-dense</code></summary>

```json
{
  "name": "embeddinggemma-none-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>embeddinggemma-book-chapter-dense</code></summary>

```json
{
  "name": "embeddinggemma-book-chapter-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "headers": "book-chapter",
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>embeddinggemma-llm-context-deepseek-dense</code></summary>

```json
{
  "name": "embeddinggemma-llm-context-deepseek-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "context": {
      "profile": "deepseek-flash",
      "prompt": "chunk-context.v1",
      "parallel": 8,
      "maxTokens": 160
    },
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

<details><summary><code>embeddinggemma-book-chapter+llm-context-deepseek-dense</code></summary>

```json
{
  "name": "embeddinggemma-book-chapter+llm-context-deepseek-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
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
    "headers": "book-chapter",
    "context": {
      "profile": "deepseek-flash",
      "prompt": "chunk-context.v1",
      "parallel": 8,
      "maxTokens": 160
    },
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
  },
  "answer": {
    "method": "rag",
    "profile": "deepseek-flash",
    "prompt": "answer.v1",
    "contextBudget": 2000,
    "order": "rank",
    "neighbors": 0
  }
}
```

</details>

## Conclusion

Dev, dense only, EmbeddingGemma (the offline default): does a weaker embedder gain from enrichment?

- No: `llm-context` recall@B2000 +0.01 [−0.03, +0.06], MRR +0.02; `book-chapter` −0.02, recall@5 −0.05 [−0.10, 0.00];
  both −0.01. The DeepSeek contexts of the Gemini runs were reused (cached).
