# EXP-08 — enrichment-test

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none-dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.1 s | 6.88 / 9.04 ms |
| `book-chapter-dense` | dense | paragraph-pack-256-o1; enriched: book-chapter | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 198,115 | 1.1 s | 1.50 / 2.22 ms |
| `llm-context-deepseek-dense` | dense | paragraph-pack-256-o1; enriched: context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 233,075 | 1.5 s | 1.31 / 1.72 ms |
| `none` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 4.30 / 7.12 ms |
| `llm-context-deepseek` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1; enriched: context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 233,075 | 1.0 s | 772 / 1376 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none-dense` | 0.76 [0.68, 0.85] | 0.85 [0.78, 0.91] | 0.81 [0.72, 0.89] | 0.75 [0.66, 0.84] | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 2,098 |
| `book-chapter-dense` | 0.79 [0.71, 0.86] | 0.85 [0.79, 0.91] | 0.81 [0.73, 0.89] | 0.76 [0.68, 0.84] | 0.85 [0.79, 0.91] | 0.68 [0.61, 0.75] | 2,107 |
| `llm-context-deepseek-dense` | 0.76 [0.68, 0.85] | 0.86 [0.80, 0.92] | 0.81 [0.73, 0.89] | 0.75 [0.66, 0.83] | 0.85 [0.78, 0.91] | 0.69 [0.62, 0.78] | 2,067 |
| `none` | 0.90 [0.84, 0.95] | 0.91 [0.86, 0.95] | 0.85 [0.78, 0.93] | 0.88 [0.82, 0.93] | 0.91 [0.86, 0.95] | 0.86 [0.80, 0.91] | 2,114 |
| `llm-context-deepseek` | **0.90 [0.84, 0.95]** | **0.92 [0.88, 0.96]** | **0.87 [0.78, 0.93]** | **0.89 [0.83, 0.94]** | **0.92 [0.87, 0.96]** | **0.87 [0.81, 0.93]** | 2,083 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.53 | 0.71 | 0.76 | 0.85 | 0.91 | 0.48 | 0.66 | 0.71 | 0.81 | 0.87 | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.92 | 0.71 | 214 | 642 | 1,062 | 2,098 | 4,159 | 0.008 |
| `book-chapter-dense` | 0.48 | 0.70 | 0.79 | 0.85 | 0.92 | 0.43 | 0.65 | 0.73 | 0.81 | 0.88 | 0.65 | 0.76 | 0.83 | 0.85 | 0.89 | 0.93 | 0.68 | 216 | 640 | 1,065 | 2,107 | 4,184 | 0.008 |
| `llm-context-deepseek-dense` | 0.51 | 0.70 | 0.76 | 0.86 | 0.93 | 0.44 | 0.64 | 0.70 | 0.81 | 0.88 | 0.63 | 0.75 | 0.81 | 0.85 | 0.90 | 0.93 | 0.69 | 210 | 629 | 1,042 | 2,067 | 4,106 | 0.008 |
| `none` | 0.73 | 0.86 | 0.90 | 0.91 | 0.91 | 0.68 | 0.81 | 0.83 | 0.85 | 0.87 | 0.82 | 0.88 | 0.90 | 0.91 | 0.91 | 0.92 | 0.86 | 217 | 642 | 1,063 | 2,114 | 4,159 | 0.009 |
| `llm-context-deepseek` | 0.74 | 0.86 | 0.90 | 0.92 | 0.93 | 0.68 | 0.81 | 0.84 | 0.87 | 0.88 | 0.83 | 0.89 | 0.92 | 0.92 | 0.92 | 0.93 | 0.87 | 218 | 640 | 1,055 | 2,083 | 4,106 | 0.009 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.92 | ≈ 10 |
| `book-chapter-dense` | 0.65 | 0.76 | 0.83 | 0.85 | 0.89 | 0.93 | ≈ 10 |
| `llm-context-deepseek-dense` | 0.63 | 0.75 | 0.81 | 0.85 | 0.90 | 0.93 | ≈ 10 |
| `none` | 0.82 | 0.88 | 0.90 | 0.91 | 0.91 | 0.92 | ≈ 10 |
| `llm-context-deepseek` | **0.83** | **0.89** | **0.92** | **0.92** | **0.92** | **0.93** | ≈ 10 |

## Paired comparison with `none-dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `book-chapter-dense` | +0.02 [-0.02, +0.06] no difference | 0.00 [-0.02, +0.03] no difference | 0.00 [-0.03, +0.03] no difference | +0.01 [-0.03, +0.05] no difference | +0.03 [0.00, +0.06] better | -0.03 [-0.07, +0.01] no difference |
| `llm-context-deepseek-dense` | -0.01 [-0.05, +0.04] no difference | +0.01 [-0.02, +0.05] no difference | 0.00 [-0.03, +0.04] no difference | 0.00 [-0.05, +0.05] no difference | +0.03 [-0.01, +0.07] no difference | -0.01 [-0.05, +0.03] no difference |
| `none` | +0.13 [+0.08, +0.20] better | +0.05 [+0.03, +0.09] better | +0.05 [+0.01, +0.08] better | +0.14 [+0.08, +0.20] better | +0.09 [+0.04, +0.14] better | +0.15 [+0.09, +0.22] better |
| `llm-context-deepseek` | +0.13 [+0.08, +0.20] better | +0.07 [+0.03, +0.12] better | +0.06 [+0.02, +0.11] better | +0.14 [+0.08, +0.22] better | +0.10 [+0.05, +0.16] better | +0.16 [+0.10, +0.24] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none-dense` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.86 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `none-dense` | ru | 0.72 [0.63, 0.82] | 0.83 [0.75, 0.91] | 0.78 [0.68, 0.88] | 0.72 [0.62, 0.82] | 0.81 [0.73, 0.89] | 0.69 [0.61, 0.78] |
| `none-dense` | sv | 0.77 [0.68, 0.86] | 0.83 [0.75, 0.90] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.79 [0.71, 0.87] | 0.71 [0.63, 0.79] |
| `book-chapter-dense` | en | 0.84 [0.76, 0.91] | 0.87 [0.80, 0.94] | 0.84 [0.75, 0.91] | 0.81 [0.72, 0.89] | 0.87 [0.80, 0.94] | 0.69 [0.61, 0.76] |
| `book-chapter-dense` | ru | 0.77 [0.67, 0.86] | 0.85 [0.78, 0.92] | 0.80 [0.71, 0.89] | 0.74 [0.63, 0.83] | 0.85 [0.77, 0.92] | 0.65 [0.57, 0.74] |
| `book-chapter-dense` | sv | 0.75 [0.66, 0.84] | 0.83 [0.75, 0.91] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.83 [0.75, 0.91] | 0.69 [0.61, 0.77] |
| `llm-context-deepseek-dense` | en | 0.80 [0.72, 0.89] | 0.89 [0.83, 0.95] | 0.85 [0.76, 0.93] | 0.80 [0.72, 0.88] | 0.88 [0.80, 0.94] | 0.71 [0.64, 0.80] |
| `llm-context-deepseek-dense` | ru | 0.74 [0.65, 0.83] | 0.85 [0.77, 0.91] | 0.79 [0.69, 0.88] | 0.72 [0.62, 0.81] | 0.82 [0.74, 0.90] | 0.67 [0.59, 0.76] |
| `llm-context-deepseek-dense` | sv | 0.74 [0.64, 0.83] | 0.85 [0.77, 0.91] | 0.80 [0.70, 0.89] | 0.72 [0.63, 0.82] | 0.84 [0.76, 0.91] | 0.69 [0.62, 0.78] |
| `none` | en | 0.93 [0.88, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.95] |
| `none` | ru | 0.89 [0.82, 0.94] | 0.89 [0.83, 0.95] | 0.84 [0.74, 0.93] | 0.87 [0.80, 0.93] | 0.89 [0.83, 0.95] | 0.85 [0.77, 0.91] |
| `none` | sv | 0.87 [0.81, 0.94] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.93] | 0.86 [0.78, 0.93] | 0.89 [0.82, 0.95] | 0.83 [0.75, 0.89] |
| `llm-context-deepseek` | en | 0.90 [0.84, 0.95] | 0.93 [0.88, 0.97] | 0.88 [0.79, 0.94] | 0.90 [0.83, 0.95] | 0.93 [0.88, 0.97] | 0.89 [0.83, 0.94] |
| `llm-context-deepseek` | ru | 0.91 [0.85, 0.96] | 0.93 [0.88, 0.97] | 0.88 [0.79, 0.94] | 0.90 [0.84, 0.95] | 0.93 [0.88, 0.97] | 0.88 [0.82, 0.94] |
| `llm-context-deepseek` | sv | 0.89 [0.82, 0.94] | 0.91 [0.85, 0.96] | 0.85 [0.76, 0.93] | 0.87 [0.80, 0.93] | 0.90 [0.84, 0.96] | 0.84 [0.77, 0.91] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.69 [0.50, 0.88] | 0.76 [0.57, 0.93] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.89 [0.79, 0.96] | 0.87 [0.69, 1.00] | 0.72 [0.54, 0.89] | 0.78 [0.59, 0.94] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.93 [0.85, 0.98] | 0.87 [0.69, 1.00] | 0.69 [0.50, 0.88] | 0.81 [0.67, 0.94] | 0.85 [0.63, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.99 [0.97, 1.00] | 0.97 [0.92, 1.00] | 0.78 [0.64, 0.90] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.89 [0.79, 0.96] | 0.87 [0.69, 1.00] | 0.54 [0.31, 0.77] | 0.63 [0.33, 0.89] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.93 [0.85, 0.98] | 0.87 [0.69, 1.00] | 0.51 [0.26, 0.77] | 0.63 [0.33, 0.89] | 0.85 [0.63, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.51 [0.26, 0.77] | 0.70 [0.41, 0.93] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.99 [0.97, 1.00] | 0.97 [0.92, 1.00] | 0.54 [0.31, 0.77] | 0.67 [0.33, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.69 [0.49, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.84 [0.72, 0.94] | 0.92 [0.77, 1.00] | 0.72 [0.54, 0.90] | 0.78 [0.61, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.91 [0.81, 1.00] | 0.85 [0.62, 1.00] | 0.67 [0.47, 0.85] | 0.78 [0.61, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.70 [0.52, 0.87] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.87] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.74 [0.59, 0.90] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.91 [0.81, 1.00] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.90] | 0.83 [0.67, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.77 [0.62, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.79 [0.67, 0.92] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.83 [0.70, 0.94] | 0.82 [0.62, 1.00] | 0.56 [0.34, 0.78] | 0.69 [0.46, 0.89] | 0.67 [0.41, 0.93] | 0.75 [0.25, 1.00] |
| `book-chapter-dense` | 0.79 [0.65, 0.91] | 0.85 [0.62, 1.00] | 0.57 [0.36, 0.77] | 0.69 [0.46, 0.89] | 0.81 [0.67, 0.96] | 0.92 [0.75, 1.00] |
| `llm-context-deepseek-dense` | 0.82 [0.68, 0.93] | 0.74 [0.54, 0.92] | 0.56 [0.34, 0.78] | 0.72 [0.56, 0.89] | 0.74 [0.48, 0.96] | 0.83 [0.50, 1.00] |
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.63 [0.44, 0.81] | 0.83 [0.67, 0.96] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.99 [0.97, 1.00] | 0.97 [0.92, 1.00] | 0.63 [0.44, 0.81] | 0.83 [0.67, 0.94] | 0.78 [0.56, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `none-dense` | 0.85 [0.74, 0.95] | 0.90 [0.72, 1.00] | 0.67 [0.46, 0.86] | 0.74 [0.56, 0.91] | 0.81 [0.63, 0.96] | 1.00 [1.00, 1.00] |
| `book-chapter-dense` | 0.89 [0.79, 0.96] | 0.87 [0.69, 1.00] | 0.70 [0.51, 0.88] | 0.78 [0.59, 0.94] | 0.93 [0.81, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek-dense` | 0.90 [0.79, 0.98] | 0.87 [0.69, 1.00] | 0.67 [0.47, 0.86] | 0.81 [0.67, 0.94] | 0.85 [0.63, 1.00] | 1.00 [1.00, 1.00] |
| `none` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.75 [0.59, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.99 [0.97, 1.00] | 0.97 [0.92, 1.00] | 0.76 [0.61, 0.88] | 0.83 [0.67, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none-dense` | 0.86 [0.75, 0.95] | 0.94 [0.87, 0.99] | 0.75 [0.61, 0.88] |
| `book-chapter-dense` | 0.83 [0.72, 0.93] | 0.96 [0.92, 1.00] | 0.78 [0.64, 0.89] |
| `llm-context-deepseek-dense` | 0.86 [0.75, 0.95] | 0.95 [0.88, 1.00] | 0.78 [0.65, 0.90] |
| `none` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `llm-context-deepseek` | 0.92 [0.86, 0.97] | 1.00 [1.00, 1.00] | 0.85 [0.74, 0.95] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none-dense` | 0.73 [0.58, 0.86] | 0.86 [0.76, 0.95] | 0.65 [0.49, 0.82] |
| `book-chapter-dense` | 0.75 [0.62, 0.87] | 0.89 [0.81, 0.96] | 0.64 [0.47, 0.79] |
| `llm-context-deepseek-dense` | 0.76 [0.63, 0.88] | 0.85 [0.75, 0.94] | 0.62 [0.45, 0.77] |
| `none` | 0.87 [0.78, 0.95] | 0.92 [0.84, 0.99] | 0.86 [0.74, 0.97] |
| `llm-context-deepseek` | 0.90 [0.82, 0.96] | 0.93 [0.83, 1.00] | 0.83 [0.70, 0.94] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `none-dense` | 0.83 [0.71, 0.93] | 0.90 [0.82, 0.97] | 0.73 [0.59, 0.86] |
| `book-chapter-dense` | 0.83 [0.71, 0.93] | 0.95 [0.91, 1.00] | 0.78 [0.64, 0.89] |
| `llm-context-deepseek-dense` | 0.82 [0.71, 0.93] | 0.95 [0.88, 1.00] | 0.77 [0.63, 0.89] |
| `none` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.78, 0.97] |
| `llm-context-deepseek` | 0.92 [0.86, 0.97] | 0.99 [0.98, 1.00] | 0.85 [0.73, 0.95] |

## Latency per stage

Milliseconds per query, median / p95 over 267 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | total |
|---|---:|---:|---:|---:|
| `none-dense` | 1.23 / 2.52 | 5.69 / 6.86 | — | 6.88 / 9.04 |
| `book-chapter-dense` | 0.67 / 0.94 | 0.83 / 1.27 | — | 1.50 / 2.22 |
| `llm-context-deepseek-dense` | 0.61 / 0.85 | 0.68 / 1.00 | — | 1.31 / 1.72 |
| `none` | 0.65 / 1.21 | 0.70 / 1.19 | 2.80 / 4.88 | 4.30 / 7.12 |
| `llm-context-deepseek` | 0.54 / 1.27 | 0.63 / 1.05 | 770 / 1375 | 772 / 1376 |

## Failures

### Worst questions of `none-dense`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00; first hit: en 11, ru 22, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00; first hit: en 17, ru 15, sv 17  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.11; first hit: en 15, ru 28, sv 7  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c07#009` “So once more the little company set off upon the journey, the Lion walking with stately strides at Dorothy’s side. Toto did not approve of this new comrade at f…”
- `oz/en/c19#007` ““I have,” said the Scarecrow.  “I shall go with Dorothy,” declared the Lion, “for I am tired of your city and long for the woods and the country again. I am rea…”
- `oz/en/c07#008` ““Or send me back to Kansas,” said Dorothy.  “Then, if you don’t mind, I’ll go with you,” said the Lion, “for my life is simply unbearable without a bit of coura…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.17; first hit: en 25, ru 7, sv 12  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.22; first hit: en 12, ru 10, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22; first hit: en 9, ru 12, sv 5  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.33; first hit: en 6, ru 1, sv 1  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#037` ““It was most firmly driven into him,” said Bagheera. “But I am proud of him, and now we must go to the Cold Lairs.”  They all knew where that place was, but few…”
- `jungle-book/en/c03#040` “In the Cold Lairs the Monkey-People were not thinking of Mowgli’s friends at all. They had brought the boy to the Lost City, and were very much pleased with the…”
- `jungle-book/en/c03#043` “Mowgli, who had been trained under the Law of the Jungle, did not like or understand this kind of life. The monkeys dragged him into the Cold Lairs late in the …”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.33; first hit: en 10, ru 11, sv 20  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**jungle-book-013** (fact) Where did the great review take place, and whom was the Viceroy receiving there?  
recall@10 0.33; first hit: en 5, ru 23, sv 22  
Evidence: “at a place called Rawal Pindi, to be reviewed by the Viceroy of India” · “He was receiving a visit from the Amir of Afghanistan”  
Top 3 (en):

- `jungle-book/en/c13#044` “The big parade of all the thirty thousand men was held that afternoon, and Vixen and I had a good place close to the Viceroy and the Amir of Afghanistan, with h…”
- `jungle-book/en/c13#046` “The rain began to fall again, and for a while it was too misty to see what the troops were doing. They had made a big half circle across the plain, and were spr…”
- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33; first hit: en 4, ru 24, sv 39  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”

### Largest losses of `book-chapter-dense` against `none-dense`

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 13, sv 9  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c09#011` “But the Tin Woodman would not let her do this.  “We must hurry and get back to the road of yellow brick before dark,” he said; and the Scarecrow agreed with him…”
- `oz/en/c10#007` ““Permit me to introduce to you her Majesty, the Queen.”  Dorothy nodded gravely and the Queen made a curtsy, after which she became quite friendly with the litt…”

**jungle-book-010** (fact) Who gave Rikki-tikki advice in the house before his fight with Nag?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 6, ru 11, sv 7  
Evidence: “Chuchundra, the muskrat, who never comes out into the middle of the floor”  
Top 3 (en):

- `jungle-book/en/c09#024` ““That’s Nag or Nagaina,” he said to himself, “and he is crawling into the bath-room sluice. You’re right, Chuchundra; I should have talked to Chua.”  He stole o…”
- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#026` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 12, ru 9, sv 46  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”

### Largest losses of `llm-context-deepseek-dense` against `none-dense`

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 11, ru 12, sv 26  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c16#011` ““But how about the voice?” she inquired.  “Oh, I am a ventriloquist,” said the little man. “I can throw the sound of my voice wherever I wish, so that you thoug…”
- `oz/en/c16#012` ““I was born in Omaha—”  “Why, that isn’t very far from Kansas!” cried Dorothy.  “No, but it’s farther from here,” he said, shaking his head at her sadly. “When …”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 18, ru 10, sv 31  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#020` “Sick and giddy as Mowgli was he could not help enjoying the wild rush, though the glimpses of earth far down below frightened him, and the terrible check and je…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#016` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 22, ru 23, sv 38  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”
- `jungle-book/en/c05#044` ““Hum!” said Mowgli, half to himself as he ripped back the skin of a forepaw. “So thou wilt take the hide to Khanhiwara for the reward, and perhaps give me one r…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 18, ru 11, sv 11  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c07#009` “So once more the little company set off upon the journey, the Lion walking with stately strides at Dorothy’s side. Toto did not approve of this new comrade at f…”
- `oz/en/c07#008` ““Or send me back to Kansas,” said Dorothy.  “Then, if you don’t mind, I’ll go with you,” said the Lion, “for my life is simply unbearable without a bit of coura…”
- `oz/en/c04#013` ““Who are you?” asked the Scarecrow when he had stretched himself and yawned. “And where are you going?”  “My name is Dorothy,” said the girl, “and I am going to…”

**alice-028** (aggregation) What did Alice eat or drink in Wonderland that changed her size?  
recall@10 0.92, baseline 1.00 (−0.08); first hit: en 2, ru 1, sv 2  
Evidence: “a very small cake, on which the words “EAT ME” were beautifully marked in currants” · “her eye fell upon a little bottle that stood near the looking-glass” · “the pebbles were all turning into little cakes” · “One side will make you grow taller”  
Top 3 (en):

- `alice/en/c04#023` “This seemed to Alice a good opportunity for making her escape; so she set off at once, and ran till she was quite tired and out of breath, and till the puppy’s …”
- `alice/en/c05#007` ““You’ll get used to it in time,” said the Caterpillar; and it put the hookah into its mouth and began smoking again.  This time Alice waited patiently until it …”
- `alice/en/c04#005` “By this time she had found her way into a tidy little room with a table in the window, and on it (as she had hoped) a fan and two or three pairs of tiny white k…”

### Largest losses of `none` against `none-dense`

**alice-028** (aggregation) What did Alice eat or drink in Wonderland that changed her size?  
recall@10 0.92, baseline 1.00 (−0.08); first hit: en 1, ru 1, sv 2  
Evidence: “a very small cake, on which the words “EAT ME” were beautifully marked in currants” · “her eye fell upon a little bottle that stood near the looking-glass” · “the pebbles were all turning into little cakes” · “One side will make you grow taller”  
Top 3 (en):

- `alice/en/c01#019` “Soon her eye fell on a little glass box that was lying under the table: she opened it, and found in it a very small cake, on which the words “EAT ME” were beaut…”
- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”

### Largest losses of `llm-context-deepseek` against `none-dense`

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 22, ru 23, sv 38  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#044` ““Hum!” said Mowgli, half to himself as he ripped back the skin of a forepaw. “So thou wilt take the hide to Khanhiwara for the reward, and perhaps give me one r…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `llm-context-deepseek-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 930 | 930 | 0 | 0 | 0 | local | 0.0 s |
| `llm-context-deepseek-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `none` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 268 | 268 | 0 | 0 | 0 | local | 0.0 s |
| `llm-context-deepseek` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 1,197 | 930 | 267 | 1,268,748 (128 cached) | 17,008 | 0.054176 | 238.2 s |
| `llm-context-deepseek` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>none</code></summary>

```json
{
  "name": "none",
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
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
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

<details><summary><code>llm-context-deepseek</code></summary>

```json
{
  "name": "llm-context-deepseek",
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
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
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

Test (conclusion).

- Dense only: `book-chapter` recall@B2000 +0.03 [0.00, +0.06] and `llm-context` +0.03 [−0.01, +0.07], MRR −0.03 / −0.01:
  at most a small gain at the budget, not seen on dev.
- With the reranker: `llm-context` − none +0.01 [−0.03, +0.06] on recall@B2000, MRR +0.01: no difference.
- The EXP-08 hypotheses are refuted: no enrichment becomes a default.
