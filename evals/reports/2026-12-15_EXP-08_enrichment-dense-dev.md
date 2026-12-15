# EXP-08 — enrichment-dense-dev

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none-dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 2.2 s | 6.50 / 8.29 ms |
| `book-chapter-dense` | dense | paragraph-pack-256-o1; enriched: book-chapter | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 198,115 | 50.8 s | 1.00 / 1.78 ms |
| `llm-context-deepseek-dense` | dense | paragraph-pack-256-o1; enriched: context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 233,075 | 160.1 s | 1.04 / 1.82 ms |
| `book-chapter+llm-context-deepseek-dense` | dense | paragraph-pack-256-o1; enriched: book-chapter + context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 245,125 | 51.9 s | 0.83 / 1.47 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none-dense` | 0.81 [0.72, 0.89] | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | 0.80 [0.72, 0.88] | **0.89 [0.82, 0.96]** | 0.71 [0.63, 0.80] | 2,101 |
| `book-chapter-dense` | 0.81 [0.73, 0.89] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.92] | **0.81 [0.73, 0.89]** | 0.89 [0.82, 0.95] | **0.74 [0.65, 0.83]** | 2,129 |
| `llm-context-deepseek-dense` | **0.82 [0.74, 0.90]** | 0.89 [0.82, 0.95] | 0.82 [0.72, 0.91] | 0.81 [0.72, 0.89] | 0.89 [0.82, 0.95] | 0.72 [0.64, 0.80] | 2,099 |
| `book-chapter+llm-context-deepseek-dense` | 0.80 [0.73, 0.88] | 0.89 [0.82, 0.95] | 0.83 [0.73, 0.91] | 0.77 [0.68, 0.85] | 0.89 [0.83, 0.95] | 0.72 [0.64, 0.80] | 2,110 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |
| `book-chapter-dense` | 0.54 | 0.70 | 0.81 | 0.89 | 0.95 | 0.45 | 0.62 | 0.75 | 0.84 | 0.94 | 0.66 | 0.81 | 0.84 | 0.89 | 0.92 | 0.93 | 0.74 | 211 | 642 | 1,064 | 2,129 | 4,259 | 0.008 |
| `llm-context-deepseek-dense` | 0.52 | 0.71 | 0.82 | 0.89 | 0.95 | 0.45 | 0.64 | 0.75 | 0.82 | 0.92 | 0.62 | 0.81 | 0.85 | 0.89 | 0.92 | 0.94 | 0.72 | 205 | 625 | 1,045 | 2,099 | 4,206 | 0.008 |
| `book-chapter+llm-context-deepseek-dense` | 0.53 | 0.71 | 0.80 | 0.89 | 0.94 | 0.46 | 0.64 | 0.72 | 0.83 | 0.92 | 0.63 | 0.77 | 0.84 | 0.89 | 0.91 | 0.94 | 0.72 | 208 | 625 | 1,038 | 2,110 | 4,207 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.65 | 0.80 | 0.84 | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `book-chapter-dense` | **0.66** | **0.81** | 0.84 | 0.89 | 0.92 | 0.93 | ≈ 10 |
| `llm-context-deepseek-dense` | 0.62 | 0.81 | **0.85** | 0.89 | 0.92 | 0.94 | ≈ 10 |
| `book-chapter+llm-context-deepseek-dense` | 0.63 | 0.77 | 0.84 | 0.89 | 0.91 | 0.94 | ≈ 10 |

## Paired comparison with `none-dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `book-chapter-dense` | 0.00 [-0.05, +0.05] no difference | -0.02 [-0.06, +0.03] no difference | -0.04 [-0.09, +0.02] no difference | +0.01 [-0.04, +0.06] no difference | 0.00 [-0.04, +0.03] no difference | +0.03 [-0.01, +0.06] no difference |
| `llm-context-deepseek-dense` | +0.02 [-0.02, +0.06] no difference | -0.02 [-0.06, +0.01] no difference | -0.05 [-0.11, 0.00] worse | +0.01 [-0.05, +0.05] no difference | -0.01 [-0.03, +0.02] no difference | +0.01 [-0.04, +0.06] no difference |
| `book-chapter+llm-context-deepseek-dense` | 0.00 [-0.05, +0.05] no difference | -0.02 [-0.05, +0.01] no difference | -0.04 [-0.09, -0.01] worse | -0.03 [-0.08, +0.03] no difference | 0.00 [-0.03, +0.02] no difference | +0.01 [-0.04, +0.06] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `none-dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `none-dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `book-chapter-dense` | en | 0.82 [0.73, 0.91] | 0.91 [0.83, 0.96] | 0.85 [0.75, 0.93] | 0.84 [0.75, 0.92] | 0.91 [0.83, 0.96] | 0.77 [0.68, 0.86] |
| `book-chapter-dense` | ru | 0.82 [0.73, 0.90] | 0.88 [0.80, 0.95] | 0.84 [0.73, 0.93] | 0.80 [0.70, 0.88] | 0.88 [0.80, 0.95] | 0.74 [0.65, 0.83] |
| `book-chapter-dense` | sv | 0.80 [0.70, 0.88] | 0.88 [0.80, 0.95] | 0.82 [0.71, 0.91] | 0.80 [0.70, 0.88] | 0.88 [0.80, 0.95] | 0.70 [0.60, 0.80] |
| `llm-context-deepseek-dense` | en | 0.85 [0.76, 0.92] | 0.90 [0.83, 0.96] | 0.84 [0.73, 0.93] | 0.83 [0.74, 0.91] | 0.90 [0.83, 0.96] | 0.76 [0.68, 0.85] |
| `llm-context-deepseek-dense` | ru | 0.83 [0.74, 0.91] | 0.90 [0.83, 0.95] | 0.84 [0.73, 0.93] | 0.81 [0.72, 0.90] | 0.89 [0.82, 0.95] | 0.74 [0.65, 0.83] |
| `llm-context-deepseek-dense` | sv | 0.79 [0.70, 0.88] | 0.87 [0.80, 0.94] | 0.80 [0.69, 0.89] | 0.79 [0.69, 0.88] | 0.87 [0.80, 0.94] | 0.66 [0.56, 0.76] |
| `book-chapter+llm-context-deepseek-dense` | en | 0.81 [0.71, 0.89] | 0.90 [0.83, 0.96] | 0.85 [0.75, 0.95] | 0.79 [0.68, 0.88] | 0.89 [0.82, 0.95] | 0.76 [0.67, 0.84] |
| `book-chapter+llm-context-deepseek-dense` | ru | 0.83 [0.74, 0.90] | 0.90 [0.83, 0.96] | 0.84 [0.73, 0.93] | 0.81 [0.70, 0.89] | 0.90 [0.83, 0.95] | 0.74 [0.65, 0.83] |
| `book-chapter+llm-context-deepseek-dense` | sv | 0.77 [0.67, 0.87] | 0.87 [0.79, 0.94] | 0.80 [0.69, 0.89] | 0.73 [0.62, 0.83] | 0.89 [0.82, 0.95] | 0.67 [0.57, 0.76] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 0.97 [0.92, 1.00] | 0.87 [0.63, 1.00] | 0.70 [0.44, 0.92] | 0.92 [0.86, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.54, 0.86] | 0.89 [0.78, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.53, 0.88] | 0.89 [0.78, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `book-chapter-dense` | 0.97 [0.92, 1.00] | 0.87 [0.63, 1.00] | 0.50 [0.20, 0.80] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.43 [0.17, 0.70] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.47 [0.23, 0.70] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.69 [0.44, 0.92] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.56, 0.91] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.52, 0.95] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.71 [0.45, 0.93] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.68 [0.50, 0.86] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.72 [0.54, 0.88] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.69 [0.44, 0.92] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.53, 0.86] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.69 [0.48, 0.88] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 0.93 [0.83, 1.00] | 0.77 [0.53, 1.00] | 0.53 [0.32, 0.73] | 0.75 [0.61, 0.89] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.92 [0.82, 1.00] | 0.80 [0.50, 1.00] | 0.48 [0.27, 0.70] | 0.81 [0.67, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.88 [0.77, 0.98] | 0.80 [0.57, 1.00] | 0.44 [0.24, 0.66] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter-dense` | 0.97 [0.92, 1.00] | 0.87 [0.63, 1.00] | 0.70 [0.44, 0.92] | 0.92 [0.86, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.53, 0.86] | 0.89 [0.78, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter+llm-context-deepseek-dense` | 0.97 [0.90, 1.00] | 0.90 [0.70, 1.00] | 0.69 [0.49, 0.85] | 0.89 [0.78, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `book-chapter-dense` | 0.83 [0.69, 0.94] | 0.99 [0.96, 1.00] | 0.87 [0.75, 0.98] |
| `llm-context-deepseek-dense` | 0.86 [0.74, 0.96] | 0.99 [0.96, 1.00] | 0.83 [0.70, 0.95] |
| `book-chapter+llm-context-deepseek-dense` | 0.86 [0.73, 0.97] | 0.99 [0.96, 1.00] | 0.84 [0.71, 0.96] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `book-chapter-dense` | 0.74 [0.59, 0.88] | 0.95 [0.88, 1.00] | 0.75 [0.60, 0.89] |
| `llm-context-deepseek-dense` | 0.78 [0.61, 0.91] | 0.96 [0.88, 1.00] | 0.70 [0.53, 0.87] |
| `book-chapter+llm-context-deepseek-dense` | 0.74 [0.57, 0.89] | 0.93 [0.81, 1.00] | 0.67 [0.52, 0.82] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none-dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `book-chapter-dense` | 0.83 [0.69, 0.94] | 0.99 [0.96, 1.00] | 0.87 [0.75, 0.98] |
| `llm-context-deepseek-dense` | 0.86 [0.74, 0.96] | 0.98 [0.94, 1.00] | 0.83 [0.70, 0.95] |
| `book-chapter+llm-context-deepseek-dense` | 0.84 [0.71, 0.96] | 0.99 [0.96, 1.00] | 0.86 [0.75, 0.96] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | total |
|---|---:|---:|---:|
| `none-dense` | 1.49 / 2.49 | 5.08 / 6.27 | 6.50 / 8.29 |
| `book-chapter-dense` | 0.40 / 1.19 | 0.58 / 0.73 | 1.00 / 1.78 |
| `llm-context-deepseek-dense` | 0.43 / 1.18 | 0.58 / 0.88 | 1.04 / 1.82 |
| `book-chapter+llm-context-deepseek-dense` | 0.34 / 0.99 | 0.48 / 0.60 | 0.83 / 1.47 |

## Failures

### Worst questions of `none-dense`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 39, ru 63, sv 17  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00; first hit: en 18, ru 14, sv 13  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11; first hit: en 9, ru 13, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#039` ““Rikki-tikki, I led Nagaina toward the house, and she has gone into the veranda, and--oh, come quickly--she means killing!”  Rikki-tikki smashed two eggs, and t…”
- `jungle-book/en/c09#038` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50; first hit: en 3, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.67; first hit: en 12, ru 10, sv 10  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67; first hit: en 2, ru 2, sv 4  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67; first hit: en 1, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67; first hit: en 1, ru 1, sv 12  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.83; first hit: en 1, ru 2, sv 2  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89; first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

### Largest losses of `book-chapter-dense` against `none-dense`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 37, ru 38, sv 36  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 14, sv 5  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#006` “From a little hill called Hutchinson’s Hill, you could look over three and a half miles of ground covered with fighting seals; and the surf was dotted all over …”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 8, ru 8, sv 19  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c12#019` ““I never grant favors without some return,” said Oz; “but this much I will promise. If you will kill for me the Wicked Witch of the West, I will bestow upon you…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.67, baseline 0.89 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 7  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”
- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 12, ru 14, sv 15  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#008` “But Teddy’s mother wouldn’t think of anything so awful.  Early in the morning Rikki-tikki came to early breakfast in the veranda riding on Teddy’s shoulder, and…”
- `jungle-book/en/c09#038` ““I was not a day too soon,” he said, for he could see the baby cobras curled up inside the skin, and he knew that the minute they were hatched they could each k…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”

### Largest losses of `llm-context-deepseek-dense` against `none-dense`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 21, ru 16, sv 15  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 1, ru 4, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 3, sv 4  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 5  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#049` ““By the Great Combers of Magellan!” he said, beneath his mustache. “Who in the Deep Sea are these people?”  They were like no walrus, sea lion, seal, bear, whal…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”
- `oz/en/c13#010` “When they returned to the castle the Wicked Witch beat them well with a strap, and sent them back to their work, after which she sat down to think what she shou…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 0.89 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c04#006` “She was surprised, as she walked along, to see how pretty the country was about her. There were neat fences at the sides of the road, painted a dainty blue colo…”

### Largest losses of `book-chapter+llm-context-deepseek-dense` against `none-dense`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 34, ru 35, sv 31  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#017` “Then all the Winged Monkeys, with much laughing and chattering and noise, flew into the air and were soon out of sight.  The Wicked Witch was both surprised and…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 2, ru 5, sv 5  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 4, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 4  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#049` ““By the Great Combers of Magellan!” he said, beneath his mustache. “Who in the Deep Sea are these people?”  They were like no walrus, sea lion, seal, bear, whal…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”
- `oz/en/c13#010` “When they returned to the castle the Wicked Witch beat them well with a strap, and sent them back to their work, after which she sat down to think what she shou…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.78, baseline 0.89 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 183 | 15 | 201,473 | 0 | 0.030221 | 48.9 s |
| `llm-context-deepseek-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 930 | 208 | 722 | 4,914,067 (3 318 578 cached) | 37,878 | 0.109562 | 731.5 s |
| `llm-context-deepseek-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 391 | 12 | 180,531 | 0 | 0.02708 | 40.6 s |
| `book-chapter+llm-context-deepseek-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 930 | 930 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter+llm-context-deepseek-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 183 | 15 | 247,474 | 0 | 0.037121 | 50.1 s |

## Effective configurations

<details><summary><code>none-dense</code></summary>

```json
{
  "name": "none-dense",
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

<details><summary><code>book-chapter-dense</code></summary>

```json
{
  "name": "book-chapter-dense",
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

<details><summary><code>llm-context-deepseek-dense</code></summary>

```json
{
  "name": "llm-context-deepseek-dense",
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

<details><summary><code>book-chapter+llm-context-deepseek-dense</code></summary>

```json
{
  "name": "book-chapter+llm-context-deepseek-dense",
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

Dev, dense only (no reranker), Gemini embedding.

- Neither enrichment changes retrieval: `book-chapter` recall@B2000 0.00 [−0.04, +0.03], MRR +0.03 [−0.01, +0.06];
  `llm-context` −0.01 [−0.03, +0.02]; both together 0.00. full@10 drops a little with contexts (−0.05 [−0.11, 0.00]).
- Why: a context names the scene, so the chunks of one scene become alike and fill the top 10 (oz-035: four chunks
  each of chapters 19 and 24; jungle-book-023: all ten from chapter 1); aggregation questions lose the evidence that
  sits in another chapter (aggregation full@10 0.57 → 0.43).
- Cost: 930 DeepSeek contexts $0.13 (this report shows the 722 written in this run; 208 of *Alice* came from a smoke
  run), 68% of the input from the provider's prompt cache; re-embedding the enriched corpus $0.03 per variant.
