# EXP-08 — enrichment-dev

| | |
|---|---|
| Date | 2026-12-15 |
| Commit | `04b3fe6+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.4 s | 8.79 / 11 ms |
| `book-chapter` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1; enriched: book-chapter | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 198,115 | 1.1 s | 755 / 1370 ms |
| `llm-context-deepseek` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1; enriched: context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 233,075 | 0.6 s | 788 / 1484 ms |
| `book-chapter+llm-context-deepseek` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1; enriched: book-chapter + context deepseek-flash chunk-context.v1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 245,125 | 0.6 s | 767 / 1408 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | **0.92 [0.86, 0.97]** | **0.95 [0.90, 0.98]** | **0.92 [0.84, 0.97]** | **0.91 [0.85, 0.96]** | **0.94 [0.89, 0.98]** | **0.91 [0.85, 0.96]** | 2,129 |
| `book-chapter` | 0.89 [0.82, 0.95] | 0.93 [0.87, 0.98] | **0.92 [0.84, 0.98]** | 0.89 [0.82, 0.95] | 0.92 [0.86, 0.97] | 0.90 [0.83, 0.95] | 2,139 |
| `llm-context-deepseek` | 0.91 [0.86, 0.96] | 0.94 [0.89, 0.98] | 0.90 [0.82, 0.97] | 0.90 [0.84, 0.95] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.96] | 2,119 |
| `book-chapter+llm-context-deepseek` | 0.89 [0.82, 0.95] | 0.92 [0.86, 0.97] | 0.88 [0.80, 0.95] | 0.88 [0.81, 0.95] | 0.92 [0.86, 0.97] | 0.90 [0.83, 0.95] | 2,117 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.77 | 0.89 | 0.92 | 0.95 | 0.97 | 0.67 | 0.84 | 0.87 | 0.92 | 0.95 | 0.84 | 0.91 | 0.93 | 0.94 | 0.96 | 0.97 | 0.91 | 216 | 640 | 1,059 | 2,129 | 4,224 | 0.009 |
| `book-chapter` | 0.76 | 0.88 | 0.89 | 0.93 | 0.95 | 0.66 | 0.82 | 0.85 | 0.92 | 0.94 | 0.84 | 0.89 | 0.90 | 0.92 | 0.94 | 0.95 | 0.90 | 215 | 649 | 1,062 | 2,139 | 4,259 | 0.008 |
| `llm-context-deepseek` | 0.76 | 0.88 | 0.91 | 0.94 | 0.95 | 0.67 | 0.81 | 0.85 | 0.90 | 0.92 | 0.84 | 0.90 | 0.92 | 0.94 | 0.94 | 0.95 | 0.91 | 216 | 648 | 1,061 | 2,119 | 4,206 | 0.009 |
| `book-chapter+llm-context-deepseek` | 0.76 | 0.87 | 0.89 | 0.92 | 0.94 | 0.66 | 0.81 | 0.85 | 0.88 | 0.92 | 0.83 | 0.88 | 0.91 | 0.92 | 0.93 | 0.94 | 0.90 | 216 | 644 | 1,051 | 2,117 | 4,207 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | **0.84** | **0.91** | **0.93** | **0.94** | **0.96** | **0.97** | ≈ 10 |
| `book-chapter` | 0.84 | 0.89 | 0.90 | 0.92 | 0.94 | 0.95 | ≈ 10 |
| `llm-context-deepseek` | 0.84 | 0.90 | 0.92 | 0.94 | 0.94 | 0.95 | ≈ 10 |
| `book-chapter+llm-context-deepseek` | 0.83 | 0.88 | 0.91 | 0.92 | 0.93 | 0.94 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `book-chapter` | -0.03 [-0.07, 0.00] no difference | -0.01 [-0.07, +0.03] no difference | 0.00 [-0.05, +0.04] no difference | -0.02 [-0.06, +0.01] no difference | -0.02 [-0.08, +0.02] no difference | -0.01 [-0.06, +0.01] no difference |
| `llm-context-deepseek` | -0.01 [-0.03, +0.02] no difference | -0.01 [-0.03, +0.02] no difference | -0.01 [-0.05, +0.02] no difference | -0.01 [-0.04, +0.02] no difference | 0.00 [-0.03, +0.02] no difference | 0.00 [-0.02, +0.01] no difference |
| `book-chapter+llm-context-deepseek` | -0.03 [-0.07, 0.00] no difference | -0.03 [-0.07, 0.00] no difference | -0.03 [-0.07, 0.00] no difference | -0.02 [-0.07, +0.01] no difference | -0.02 [-0.07, +0.01] no difference | -0.01 [-0.06, +0.01] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.93 [0.86, 0.97] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `none` | ru | 0.91 [0.84, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.91 [0.84, 0.96] | 0.94 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `none` | sv | 0.92 [0.86, 0.97] | 0.95 [0.89, 0.99] | 0.91 [0.84, 0.96] | 0.90 [0.82, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.84, 0.97] |
| `book-chapter` | en | 0.92 [0.85, 0.97] | 0.94 [0.87, 1.00] | 0.93 [0.85, 0.98] | 0.91 [0.84, 0.96] | 0.94 [0.87, 0.99] | 0.91 [0.84, 0.96] |
| `book-chapter` | ru | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.91 [0.82, 0.98] | 0.88 [0.80, 0.95] | 0.91 [0.84, 0.96] | 0.89 [0.81, 0.96] |
| `book-chapter` | sv | 0.88 [0.81, 0.95] | 0.93 [0.86, 0.98] | 0.91 [0.82, 0.98] | 0.88 [0.80, 0.95] | 0.92 [0.85, 0.98] | 0.89 [0.81, 0.96] |
| `llm-context-deepseek` | en | 0.92 [0.86, 0.97] | 0.94 [0.88, 0.99] | 0.91 [0.84, 0.98] | 0.91 [0.85, 0.97] | 0.94 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `llm-context-deepseek` | ru | 0.92 [0.86, 0.97] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.90 [0.83, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.84, 0.96] |
| `llm-context-deepseek` | sv | 0.90 [0.83, 0.96] | 0.93 [0.87, 0.98] | 0.89 [0.80, 0.96] | 0.89 [0.81, 0.95] | 0.93 [0.87, 0.98] | 0.91 [0.84, 0.97] |
| `book-chapter+llm-context-deepseek` | en | 0.88 [0.80, 0.95] | 0.90 [0.83, 0.96] | 0.85 [0.75, 0.95] | 0.88 [0.80, 0.95] | 0.90 [0.83, 0.96] | 0.89 [0.81, 0.95] |
| `book-chapter+llm-context-deepseek` | ru | 0.90 [0.83, 0.96] | 0.93 [0.87, 0.99] | 0.91 [0.84, 0.98] | 0.90 [0.83, 0.96] | 0.93 [0.87, 0.99] | 0.91 [0.84, 0.97] |
| `book-chapter+llm-context-deepseek` | sv | 0.89 [0.81, 0.95] | 0.92 [0.85, 0.97] | 0.89 [0.80, 0.96] | 0.87 [0.79, 0.94] | 0.92 [0.85, 0.97] | 0.90 [0.82, 0.95] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.62, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.79 [0.52, 0.98] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.84 [0.70, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.97 [0.90, 1.00] | 0.90 [0.70, 1.00] | 0.80 [0.61, 0.96] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.37, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.40, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.63 [0.33, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.97 [0.90, 1.00] | 0.90 [0.70, 1.00] | 0.67 [0.37, 0.90] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.50, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.89 [0.77, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.56, 0.93] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.50, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.63, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.83 [0.63, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.65, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.81 [0.57, 0.98] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.67, 0.97] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.81 [0.61, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.52, 0.93] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `book-chapter` | 0.97 [0.90, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.45, 0.90] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.74 [0.57, 0.91] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.54, 0.93] | 0.75 [0.53, 0.94] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.60, 0.96] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `book-chapter` | 1.00 [1.00, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.50, 0.96] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `llm-context-deepseek` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.83 [0.68, 0.96] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.97 [0.90, 1.00] | 0.90 [0.70, 1.00] | 0.80 [0.61, 0.96] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.97 [0.92, 1.00] | 0.98 [0.94, 1.00] | 0.88 [0.74, 0.99] |
| `book-chapter` | 0.90 [0.75, 1.00] | 0.99 [0.96, 1.00] | 0.93 [0.82, 1.00] |
| `llm-context-deepseek` | 0.95 [0.89, 1.00] | 0.98 [0.94, 1.00] | 0.89 [0.75, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.89 [0.77, 0.98] | 0.98 [0.93, 1.00] | 0.89 [0.78, 0.99] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.93 [0.84, 1.00] | 0.95 [0.86, 1.00] | 0.84 [0.71, 0.96] |
| `book-chapter` | 0.86 [0.72, 0.97] | 0.97 [0.91, 1.00] | 0.84 [0.71, 0.96] |
| `llm-context-deepseek` | 0.91 [0.83, 0.97] | 0.96 [0.88, 1.00] | 0.82 [0.68, 0.96] |
| `book-chapter+llm-context-deepseek` | 0.87 [0.73, 0.97] | 0.97 [0.90, 1.00] | 0.82 [0.68, 0.96] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.97 [0.92, 1.00] | 0.97 [0.91, 1.00] | 0.88 [0.74, 0.99] |
| `book-chapter` | 0.88 [0.74, 0.98] | 0.98 [0.93, 1.00] | 0.92 [0.80, 1.00] |
| `llm-context-deepseek` | 0.95 [0.89, 1.00] | 0.98 [0.93, 1.00] | 0.89 [0.75, 1.00] |
| `book-chapter+llm-context-deepseek` | 0.89 [0.77, 0.98] | 0.98 [0.93, 1.00] | 0.89 [0.78, 0.99] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | total |
|---|---:|---:|---:|---:|
| `none` | 0.51 / 0.82 | 5.48 / 6.13 | 2.89 / 4.38 | 8.79 / 11 |
| `book-chapter` | 0.45 / 0.96 | 0.66 / 1.01 | 754 / 1369 | 755 / 1370 |
| `llm-context-deepseek` | 0.40 / 0.77 | 0.60 / 0.86 | 787 / 1482 | 788 / 1484 |
| `book-chapter+llm-context-deepseek` | 0.40 / 0.73 | 0.60 / 0.90 | 766 / 1407 | 767 / 1408 |

## Failures

### Worst questions of `none`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.11; first hit: en 11, ru 14, sv 3  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#042` “Nagaina spun clear round, forgetting everything for the sake of the one egg. Rikki-tikki saw Teddy’s father shoot out a big hand, catch Teddy by the shoulder, a…”
- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.33; first hit: en 39, ru 63, sv 3  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.58; first hit: en 3, ru 3, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”

**jungle-book-034** (multi-hop) Who got the Snake Word for Mowgli, and why could Baloo not do it himself?  
recall@10 0.67; first hit: en 1, ru 1, sv 14  
Evidence: “how Hathi had taken Mowgli down to a pool to get the Snake Word from a water-snake” · “because Baloo could not pronounce it”  
Top 3 (en):

- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67; first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.83; first hit: en 2, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#002` “The little girl gave a cry of amazement and looked about her, her eyes growing bigger and bigger at the wonderful sights she saw.  The cyclone had set the house…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.83; first hit: en 1, ru 1, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 1.00; first hit: en 4, ru 3, sv 5  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#017` ““I’ll fetch the executioner myself,” said the King eagerly, and he hurried off.  Alice thought she might as well go back, and see how the game was going on, as …”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 1.00; first hit: en 2, ru 2, sv 2  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”
- `jungle-book/en/c13#010` ““Then why didn’t you stay and carry baggage for the 39th Native Infantry, instead of running all round the camp?” said the mule.  “They were such very bad dream…”
- `jungle-book/en/c13#037` ““Not alarmed, exactly,” said the troop-horse, “but it made me feel as though I had hornets where my saddle ought to be. Don’t begin again.”  “I’m frightened of …”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 1.00; first hit: en 2, ru 1, sv 1  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#017` ““I suppose so,” said Alice.  “Well, then,” the Cat went on, “you see, a dog growls when it’s angry, and wags its tail when it’s pleased. Now I growl when I’m pl…”
- `alice/en/c06#014` “Alice was just beginning to think to herself, “Now, what am I to do with this creature when I get it home?” when it grunted again, so violently, that she looked…”
- `alice/en/c06#013` “The baby grunted again, and Alice looked very anxiously into its face to see what was the matter with it. There could be no doubt that it had a very turn-up nos…”

### Largest losses of `book-chapter` against `none`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 37, ru 38, sv 36  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c12#013` “It was not such an awful voice as she had expected to come from the big Head; so she took courage and answered:  “I am Dorothy, the Small and Meek. I have come …”
- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.58 (−0.58); first hit: en 27, ru 23, sv 21  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c20#003` “The sun shone brightly as our friends turned their faces toward the Land of the South. They were all in the best of spirits, and laughed and chatted together. D…”

### Largest losses of `llm-context-deepseek` against `none`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 21, ru 1, sv 1  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c12#013` “It was not such an awful voice as she had expected to come from the big Head; so she took courage and answered:  “I am Dorothy, the Small and Meek. I have come …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c03#010` “Dorothy was going to ask another question, but just then the Munchkins, who had been standing silently by, gave a loud shout and pointed to the corner of the ho…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 45, ru 82, sv 34  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c24#005` ““Over the hill of the Hammer-Heads,” he answered, “lies a grand old forest, and all the beasts that live there have made me their King. If I could only get back…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.50, baseline 0.58 (−0.08); first hit: en 2, ru 2, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”

### Largest losses of `book-chapter+llm-context-deepseek` against `none`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 34, ru 35, sv 31  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c03#010` “Dorothy was going to ask another question, but just then the Munchkins, who had been standing silently by, gave a loud shout and pointed to the corner of the ho…”
- `oz/en/c12#014` ““Send me back to Kansas, where my Aunt Em and Uncle Henry are,” she answered earnestly. “I don’t like your country, although it is so beautiful. And I am sure A…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.25, baseline 0.58 (−0.33); first hit: en 2, ru 2, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#002` “The little girl gave a cry of amazement and looked about her, her eyes growing bigger and bigger at the wonderful sights she saw.  The cyclone had set the house…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 6, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.58, baseline 0.67 (−0.08); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `none` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 899,081 (128 cached) | 11,672 | 0.0382 | 151.9 s |
| `llm-context-deepseek` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 1,114 | 930 | 184 | 892,252 (7,360 cached) | 11,608 | 0.037734 | 188.3 s |
| `llm-context-deepseek` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `book-chapter+llm-context-deepseek` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 1,113 | 930 | 183 | 888,802 (10,944 cached) | 11,652 | 0.037538 | 160.9 s |
| `book-chapter+llm-context-deepseek` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |

## Effective configurations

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

<details><summary><code>book-chapter</code></summary>

```json
{
  "name": "book-chapter",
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

<details><summary><code>book-chapter+llm-context-deepseek</code></summary>

```json
{
  "name": "book-chapter+llm-context-deepseek",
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

Dev, with the DeepSeek listwise reranker (the baseline pipeline).

- No enrichment helps: recall@B2000 − none `book-chapter` −0.02 [−0.08, +0.02], `llm-context` 0.00 [−0.03, +0.02],
  both −0.02. The reranker reads the chunk text without the prefix, so it cannot use the contexts.
- Default stays `none`.
