# EXP-09 — query-dev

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
| `none` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.3 s | 7.88 / 9.49 ms |
| `rewrite` | dense; query rewrite deepseek-flash query-rewrite.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.9 s | 702 / 1308 ms |
| `multi-query-3` | dense; query multi-query 3 deepseek-flash query-multi.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 738 / 1251 ms |
| `multi-query-5` | dense; query multi-query 5 deepseek-flash query-multi.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 719 / 1375 ms |
| `hyde` | dense; query hyde deepseek-flash query-hyde.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 713 / 1152 ms |
| `hyde+original` | dense; query hyde deepseek-flash query-hyde.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 733 / 1367 ms |
| `step-back` | dense; query step-back deepseek-flash query-step-back.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.3 s | 708 / 1190 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | **0.92 [0.86, 0.97]** | **0.95 [0.90, 0.98]** | 0.92 [0.84, 0.97] | 0.91 [0.85, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.96] | 2,129 |
| `rewrite` | 0.91 [0.84, 0.96] | 0.93 [0.87, 0.98] | 0.88 [0.80, 0.96] | 0.90 [0.83, 0.95] | 0.93 [0.87, 0.98] | 0.91 [0.85, 0.96] | 2,120 |
| `multi-query-3` | 0.91 [0.84, 0.97] | 0.93 [0.87, 0.98] | 0.91 [0.83, 0.97] | **0.91 [0.84, 0.96]** | 0.92 [0.86, 0.97] | 0.91 [0.84, 0.97] | 2,127 |
| `multi-query-5` | 0.91 [0.85, 0.96] | 0.95 [0.89, 0.99] | **0.92 [0.85, 0.98]** | 0.90 [0.83, 0.96] | 0.93 [0.88, 0.98] | **0.92 [0.85, 0.97]** | 2,124 |
| `hyde` | 0.88 [0.82, 0.94] | 0.92 [0.86, 0.96] | 0.89 [0.82, 0.96] | 0.87 [0.80, 0.93] | 0.91 [0.86, 0.96] | 0.88 [0.82, 0.94] | 2,131 |
| `hyde+original` | 0.90 [0.85, 0.95] | 0.95 [0.90, 0.98] | 0.92 [0.84, 0.97] | 0.90 [0.84, 0.95] | **0.94 [0.90, 0.98]** | 0.91 [0.85, 0.96] | 2,123 |
| `step-back` | 0.88 [0.81, 0.95] | 0.92 [0.84, 0.97] | 0.90 [0.82, 0.97] | 0.88 [0.80, 0.95] | 0.91 [0.84, 0.97] | 0.89 [0.82, 0.95] | 2,136 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.77 | 0.89 | 0.92 | 0.95 | 0.97 | 0.67 | 0.84 | 0.87 | 0.92 | 0.95 | 0.84 | 0.91 | 0.93 | 0.94 | 0.96 | 0.97 | 0.91 | 216 | 640 | 1,059 | 2,129 | 4,224 | 0.009 |
| `rewrite` | 0.77 | 0.88 | 0.91 | 0.93 | 0.94 | 0.67 | 0.81 | 0.85 | 0.88 | 0.90 | 0.85 | 0.90 | 0.92 | 0.93 | 0.93 | 0.94 | 0.91 | 215 | 643 | 1,053 | 2,120 | 4,197 | 0.009 |
| `multi-query-3` | 0.78 | 0.87 | 0.91 | 0.93 | 0.95 | 0.68 | 0.81 | 0.87 | 0.91 | 0.93 | 0.84 | 0.91 | 0.91 | 0.92 | 0.94 | 0.95 | 0.91 | 215 | 646 | 1,053 | 2,127 | 4,229 | 0.009 |
| `multi-query-5` | 0.78 | 0.88 | 0.91 | 0.95 | 0.95 | 0.68 | 0.81 | 0.86 | 0.92 | 0.94 | 0.85 | 0.90 | 0.92 | 0.93 | 0.95 | 0.95 | 0.92 | 216 | 647 | 1,064 | 2,124 | 4,239 | 0.009 |
| `hyde` | 0.73 | 0.84 | 0.88 | 0.92 | 0.93 | 0.64 | 0.78 | 0.84 | 0.89 | 0.91 | 0.82 | 0.87 | 0.89 | 0.91 | 0.92 | 0.93 | 0.88 | 214 | 641 | 1,055 | 2,131 | 4,278 | 0.009 |
| `hyde+original` | 0.77 | 0.87 | 0.90 | 0.95 | 0.96 | 0.67 | 0.79 | 0.85 | 0.92 | 0.94 | 0.84 | 0.90 | 0.92 | 0.94 | 0.95 | 0.96 | 0.91 | 216 | 647 | 1,050 | 2,123 | 4,288 | 0.009 |
| `step-back` | 0.77 | 0.86 | 0.88 | 0.92 | 0.93 | 0.67 | 0.81 | 0.85 | 0.90 | 0.92 | 0.84 | 0.88 | 0.91 | 0.91 | 0.92 | 0.93 | 0.89 | 216 | 645 | 1,055 | 2,136 | 4,266 | 0.009 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.84 | 0.91 | **0.93** | 0.94 | **0.96** | **0.97** | ≈ 10 |
| `rewrite` | **0.85** | 0.90 | 0.92 | 0.93 | 0.93 | 0.94 | ≈ 10 |
| `multi-query-3` | 0.84 | **0.91** | 0.91 | 0.92 | 0.94 | 0.95 | ≈ 10 |
| `multi-query-5` | 0.85 | 0.90 | 0.92 | 0.93 | 0.95 | 0.95 | ≈ 10 |
| `hyde` | 0.82 | 0.87 | 0.89 | 0.91 | 0.92 | 0.93 | ≈ 10 |
| `hyde+original` | 0.84 | 0.90 | 0.92 | **0.94** | 0.95 | 0.96 | ≈ 10 |
| `step-back` | 0.84 | 0.88 | 0.91 | 0.91 | 0.92 | 0.93 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `rewrite` | -0.01 [-0.05, +0.01] no difference | -0.02 [-0.05, +0.01] no difference | -0.03 [-0.07, 0.00] no difference | -0.01 [-0.05, +0.02] no difference | -0.01 [-0.05, +0.01] no difference | 0.00 [-0.03, +0.03] no difference |
| `multi-query-3` | -0.01 [-0.03, +0.02] no difference | -0.01 [-0.04, +0.01] no difference | -0.01 [-0.02, +0.01] no difference | 0.00 [-0.03, +0.03] no difference | -0.02 [-0.05, 0.00] no difference | 0.00 [-0.02, +0.01] no difference |
| `multi-query-5` | -0.01 [-0.03, +0.01] no difference | 0.00 [-0.03, +0.03] no difference | +0.01 [-0.02, +0.03] no difference | -0.01 [-0.03, +0.01] no difference | -0.01 [-0.04, +0.02] no difference | 0.00 [-0.01, +0.02] no difference |
| `hyde` | -0.04 [-0.08, 0.00] no difference | -0.03 [-0.06, 0.00] no difference | -0.02 [-0.07, +0.01] no difference | -0.04 [-0.08, 0.00] no difference | -0.03 [-0.07, 0.00] worse | -0.03 [-0.07, 0.00] worse |
| `hyde+original` | -0.02 [-0.05, +0.01] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.02, +0.02] no difference | -0.01 [-0.03, +0.01] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.02, +0.02] no difference |
| `step-back` | -0.04 [-0.08, 0.00] worse | -0.03 [-0.07, 0.00] no difference | -0.01 [-0.05, +0.02] no difference | -0.03 [-0.06, +0.01] no difference | -0.03 [-0.07, 0.00] worse | -0.02 [-0.05, 0.00] no difference |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.93 [0.86, 0.97] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `none` | ru | 0.91 [0.84, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.91 [0.84, 0.96] | 0.94 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `none` | sv | 0.92 [0.86, 0.97] | 0.95 [0.89, 0.99] | 0.91 [0.84, 0.96] | 0.90 [0.82, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.84, 0.97] |
| `rewrite` | en | 0.92 [0.86, 0.97] | 0.93 [0.88, 0.98] | 0.89 [0.80, 0.96] | 0.92 [0.85, 0.96] | 0.93 [0.88, 0.98] | 0.92 [0.86, 0.97] |
| `rewrite` | ru | 0.90 [0.82, 0.96] | 0.93 [0.86, 0.98] | 0.87 [0.78, 0.96] | 0.89 [0.82, 0.95] | 0.93 [0.86, 0.98] | 0.92 [0.85, 0.97] |
| `rewrite` | sv | 0.90 [0.83, 0.96] | 0.93 [0.86, 0.98] | 0.89 [0.80, 0.96] | 0.89 [0.82, 0.95] | 0.93 [0.86, 0.98] | 0.90 [0.83, 0.97] |
| `multi-query-3` | en | 0.91 [0.84, 0.97] | 0.94 [0.87, 1.00] | 0.93 [0.85, 0.98] | 0.91 [0.84, 0.97] | 0.94 [0.87, 1.00] | 0.91 [0.83, 0.97] |
| `multi-query-3` | ru | 0.90 [0.82, 0.96] | 0.93 [0.86, 0.99] | 0.91 [0.82, 0.98] | 0.90 [0.81, 0.96] | 0.90 [0.82, 0.96] | 0.90 [0.82, 0.96] |
| `multi-query-3` | sv | 0.92 [0.86, 0.97] | 0.93 [0.86, 0.98] | 0.89 [0.80, 0.96] | 0.92 [0.85, 0.97] | 0.92 [0.86, 0.97] | 0.92 [0.85, 0.97] |
| `multi-query-5` | en | 0.91 [0.85, 0.96] | 0.94 [0.88, 0.99] | 0.91 [0.84, 0.98] | 0.91 [0.85, 0.96] | 0.93 [0.87, 0.98] | 0.92 [0.85, 0.97] |
| `multi-query-5` | ru | 0.91 [0.84, 0.97] | 0.95 [0.89, 1.00] | 0.93 [0.85, 0.98] | 0.89 [0.82, 0.96] | 0.94 [0.88, 0.99] | 0.92 [0.85, 0.98] |
| `multi-query-5` | sv | 0.91 [0.85, 0.97] | 0.95 [0.88, 1.00] | 0.93 [0.85, 0.98] | 0.88 [0.80, 0.95] | 0.94 [0.87, 0.99] | 0.92 [0.85, 0.97] |
| `hyde` | en | 0.91 [0.84, 0.97] | 0.94 [0.88, 0.99] | 0.91 [0.84, 0.98] | 0.88 [0.80, 0.95] | 0.93 [0.87, 0.98] | 0.92 [0.85, 0.98] |
| `hyde` | ru | 0.85 [0.77, 0.93] | 0.90 [0.81, 0.96] | 0.87 [0.78, 0.95] | 0.85 [0.77, 0.93] | 0.89 [0.81, 0.96] | 0.85 [0.76, 0.92] |
| `hyde` | sv | 0.89 [0.81, 0.95] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.87 [0.78, 0.95] | 0.92 [0.84, 0.98] | 0.87 [0.79, 0.94] |
| `hyde+original` | en | 0.92 [0.85, 0.96] | 0.96 [0.91, 1.00] | 0.93 [0.85, 0.98] | 0.92 [0.85, 0.96] | 0.96 [0.91, 1.00] | 0.93 [0.87, 0.98] |
| `hyde+original` | ru | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.91 [0.84, 0.98] | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.90 [0.83, 0.96] |
| `hyde+original` | sv | 0.91 [0.84, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.90 [0.83, 0.95] | 0.95 [0.89, 0.99] | 0.90 [0.83, 0.96] |
| `step-back` | en | 0.90 [0.82, 0.96] | 0.92 [0.85, 0.98] | 0.91 [0.84, 0.98] | 0.90 [0.82, 0.96] | 0.92 [0.85, 0.98] | 0.89 [0.81, 0.96] |
| `step-back` | ru | 0.88 [0.79, 0.95] | 0.90 [0.82, 0.96] | 0.89 [0.80, 0.96] | 0.88 [0.79, 0.95] | 0.90 [0.82, 0.96] | 0.89 [0.81, 0.96] |
| `step-back` | sv | 0.87 [0.78, 0.95] | 0.92 [0.85, 0.98] | 0.91 [0.84, 0.98] | 0.87 [0.78, 0.95] | 0.91 [0.84, 0.98] | 0.90 [0.81, 0.96] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.62, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.93 [0.80, 1.00] | 0.81 [0.67, 0.93] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `multi-query-3` | 0.93 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.55, 0.97] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.62, 0.97] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde` | 0.95 [0.87, 1.00] | 0.93 [0.83, 1.00] | 0.86 [0.68, 0.97] | 0.83 [0.61, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.87 [0.70, 0.97] | 0.94 [0.83, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.77 [0.50, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.37, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.93 [0.80, 1.00] | 0.60 [0.30, 0.87] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `multi-query-3` | 0.93 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.37, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.70 [0.40, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde` | 0.95 [0.87, 1.00] | 0.93 [0.83, 1.00] | 0.70 [0.40, 0.90] | 0.83 [0.61, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.70 [0.40, 0.90] | 0.94 [0.83, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.70 [0.40, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.60, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.50, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.61, 0.95] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.86 [0.70, 0.98] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.86 [0.70, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.50, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.79 [0.66, 0.93] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-3` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.60, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.84 [0.62, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde` | 0.90 [0.75, 1.00] | 0.80 [0.50, 1.00] | 0.83 [0.60, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.83 [0.60, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.65, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.75 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.58, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `hyde` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.88 [0.74, 0.98] | 0.67 [0.33, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.92 [0.83, 0.98] | 0.83 [0.50, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.50, 0.98] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.52, 0.93] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.93 [0.80, 1.00] | 0.76 [0.57, 0.92] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `multi-query-3` | 0.93 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.71 [0.46, 0.92] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.71 [0.48, 0.91] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `hyde` | 0.95 [0.87, 1.00] | 0.93 [0.83, 1.00] | 0.72 [0.50, 0.92] | 0.67 [0.47, 0.86] | 0.94 [0.83, 1.00] | 0.89 [0.67, 1.00] |
| `hyde+original` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.75 [0.56, 0.94] | 0.78 [0.58, 0.94] | 0.94 [0.83, 1.00] | 0.83 [0.67, 1.00] |
| `step-back` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.70 [0.43, 0.92] | 0.86 [0.69, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.60, 0.96] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `rewrite` | 0.95 [0.85, 1.00] | 0.93 [0.80, 1.00] | 0.81 [0.67, 0.93] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `multi-query-3` | 0.93 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.75 [0.52, 0.93] | 0.94 [0.89, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `multi-query-5` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.60, 0.96] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `hyde` | 0.95 [0.87, 1.00] | 0.93 [0.83, 1.00] | 0.82 [0.65, 0.97] | 0.83 [0.61, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `hyde+original` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.86 [0.70, 0.97] | 0.94 [0.83, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] |
| `step-back` | 0.93 [0.83, 1.00] | 0.93 [0.80, 1.00] | 0.77 [0.50, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.97 [0.92, 1.00] | 0.98 [0.94, 1.00] | 0.88 [0.74, 0.99] |
| `rewrite` | 0.93 [0.85, 1.00] | 0.98 [0.94, 1.00] | 0.87 [0.74, 0.99] |
| `multi-query-3` | 0.96 [0.87, 1.00] | 0.97 [0.92, 1.00] | 0.87 [0.70, 1.00] |
| `multi-query-5` | 0.95 [0.86, 1.00] | 0.98 [0.94, 1.00] | 0.90 [0.76, 1.00] |
| `hyde` | 0.97 [0.92, 1.00] | 0.90 [0.80, 0.98] | 0.88 [0.75, 0.98] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.96 [0.90, 1.00] | 0.88 [0.76, 0.98] |
| `step-back` | 0.94 [0.81, 1.00] | 0.98 [0.94, 1.00] | 0.82 [0.65, 0.96] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.93 [0.84, 1.00] | 0.95 [0.86, 1.00] | 0.84 [0.71, 0.96] |
| `rewrite` | 0.90 [0.79, 0.98] | 0.97 [0.91, 1.00] | 0.83 [0.68, 0.97] |
| `multi-query-3` | 0.94 [0.84, 1.00] | 0.95 [0.86, 1.00] | 0.83 [0.68, 0.98] |
| `multi-query-5` | 0.91 [0.80, 0.98] | 0.95 [0.86, 1.00] | 0.83 [0.67, 0.97] |
| `hyde` | 0.92 [0.84, 0.99] | 0.86 [0.75, 0.96] | 0.81 [0.68, 0.93] |
| `hyde+original` | 0.94 [0.86, 0.99] | 0.93 [0.85, 1.00] | 0.82 [0.69, 0.93] |
| `step-back` | 0.89 [0.77, 0.98] | 0.95 [0.86, 1.00] | 0.80 [0.63, 0.94] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.97 [0.92, 1.00] | 0.97 [0.91, 1.00] | 0.88 [0.74, 0.99] |
| `rewrite` | 0.93 [0.85, 1.00] | 0.98 [0.94, 1.00] | 0.87 [0.74, 0.99] |
| `multi-query-3` | 0.95 [0.87, 1.00] | 0.96 [0.89, 1.00] | 0.85 [0.69, 0.99] |
| `multi-query-5` | 0.93 [0.83, 0.99] | 0.98 [0.93, 1.00] | 0.90 [0.76, 1.00] |
| `hyde` | 0.97 [0.92, 1.00] | 0.89 [0.78, 0.98] | 0.87 [0.74, 0.97] |
| `hyde+original` | 0.98 [0.95, 1.00] | 0.96 [0.89, 1.00] | 0.88 [0.76, 0.98] |
| `step-back` | 0.93 [0.81, 1.00] | 0.98 [0.94, 1.00] | 0.82 [0.65, 0.96] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | transform | total |
|---|---:|---:|---:|---:|---:|
| `none` | 0.46 / 0.67 | 5.46 / 6.78 | 1.94 / 2.73 | — | 7.88 / 9.49 |
| `rewrite` | 0.41 / 1.42 | 0.72 / 0.92 | 700 / 1306 | 0.76 / 2.74 | 702 / 1308 |
| `multi-query-3` | 0.65 / 2.85 | 0.72 / 1.37 | 736 / 1248 | 0.75 / 2.55 | 738 / 1251 |
| `multi-query-5` | 0.93 / 2.66 | 0.73 / 1.28 | 717 / 1372 | 0.75 / 2.63 | 719 / 1375 |
| `hyde` | 0.36 / 0.65 | 0.65 / 0.82 | 711 / 1150 | 0.70 / 1.50 | 713 / 1152 |
| `hyde+original` | 0.38 / 0.70 | 0.65 / 0.90 | 732 / 1365 | 0.64 / 1.11 | 733 / 1367 |
| `step-back` | 0.44 / 2.49 | 0.69 / 0.96 | 706 / 1188 | 0.70 / 1.68 | 708 / 1190 |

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

### Largest losses of `rewrite` against `none`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 35, sv 35  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c24#002` “Dorothy told the Witch all her story: how the cyclone had brought her to the Land of Oz, how she had found her companions, and of the wonderful adventures they …”
- `oz/en/c12#013` “It was not such an awful voice as she had expected to come from the big Head; so she took courage and answered:  “I am Dorothy, the Small and Meek. I have come …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 33, ru —, sv 33  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c03#002` “The little girl gave a cry of amazement and looked about her, her eyes growing bigger and bigger at the wonderful sights she saw.  The cyclone had set the house…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#025` ““Good! Good!” said the young wolves, who are always hungry. “Listen to Bagheera. The cub can be bought for a price. It is the Law.”  “Knowing that I have no rig…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

### Largest losses of `multi-query-3` against `none`

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 82, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.25, baseline 0.58 (−0.33); first hit: en 34, ru 3, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c21#005` ““How shall we get down?” asked Dorothy.  They found the ladder so heavy they could not pull it up, so the Scarecrow fell off the wall and the others jumped down…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 43, ru —, sv 27  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#014` “When Matkah came back from her deep-sea fishing she would go straight to their playground and call as a sheep calls for a lamb, and wait until she heard Kotick …”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 16, ru 17, sv 19  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#042` “Nagaina spun clear round, forgetting everything for the sake of the one egg. Rikki-tikki saw Teddy’s father shoot out a big hand, catch Teddy by the shoulder, a…”
- `jungle-book/en/c09#026` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”

### Largest losses of `multi-query-5` against `none`

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.17, baseline 0.58 (−0.42); first hit: en 4, ru 23, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c20#006` ““Let me try it first,” said the Scarecrow, “for it doesn’t hurt me to get thrown about.” He walked up to another tree, as he spoke, but its branches immediately…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 31, ru —, sv 39  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 3, ru 1, sv 1  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”

### Largest losses of `hyde` against `none`

**alice-033** (multi-hop) Which juror ended up writing with a finger instead of a pencil, and why?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en —, ru 1, sv —  
Evidence: “(it was Bill, the Lizard)” · “he was obliged to write with one finger for the rest of the day”  
Top 3 (en):

- `oz/en/c11#012` ““Why?” asked Dorothy.  “Because if you did not wear spectacles the brightness and glory of the Emerald City would blind you. Even those who live in the City mus…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”
- `oz/en/c11#013` “Then the green man fitted spectacles for the Scarecrow and the Tin Woodman and the Lion, and even on little Toto; and all were locked fast with the key.  Then t…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `alice/en/c03#002` “The first question of course was, how to get dry again: they had a consultation about this, and after a few minutes it seemed quite natural to Alice to find her…”

**alice-039** (detail) What were the names of the three sisters in the Dormouse's story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv —  
Evidence: “their names were Elsie, Lacie, and Tillie”  
Top 3 (en):

- `alice/en/c07#010` ““Then the Dormouse shall!” they both cried. “Wake up, Dormouse!” And they pinched it on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asle…”
- `alice/en/c07#012` “The Dormouse again took a minute or two to think about it, and then said, “It was a treacle-well.”  “There’s no such thing!” Alice was beginning very angrily, b…”
- `alice/en/c07#011` ““So they were,” said the Dormouse; “very ill.”  Alice tried to fancy to herself what such an extraordinary way of living would be like, but it puzzled her too m…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 1  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#007` “Sea Catch had just finished his forty-fifth fight one spring when Matkah, his soft, sleek, gentle-eyed wife, came up out of the sea, and he caught her by the sc…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**oz-026** (paraphrase) What made the companions go astray when they walked back from the west?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru —, sv 1  
Evidence: “they did not know which was east and which was west”  
Top 3 (en):

- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”
- `oz/en/c15#002` ““If we walk far enough,” said Dorothy, “I am sure we shall sometime come to some place.”  But day by day passed away, and they still saw nothing before them but…”
- `oz/en/c15#003` “Then Dorothy lost heart. She sat down on the grass and looked at her companions, and they sat down and looked at her, and Toto found that for the first time in …”

### Largest losses of `hyde+original` against `none`

**alice-039** (detail) What were the names of the three sisters in the Dormouse's story?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 24  
Evidence: “their names were Elsie, Lacie, and Tillie”  
Top 3 (en):

- `alice/en/c07#010` ““Then the Dormouse shall!” they both cried. “Wake up, Dormouse!” And they pinched it on both sides at once.  The Dormouse slowly opened his eyes. “I wasn’t asle…”
- `alice/en/c07#012` “The Dormouse again took a minute or two to think about it, and then said, “It was a treacle-well.”  “There’s no such thing!” Alice was beginning very angrily, b…”
- `alice/en/c07#014` “This answer so confused poor Alice, that she let the Dormouse go on for some time without interrupting it.  “They were learning to draw,” the Dormouse went on, …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 28, sv 1  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#007` “Sea Catch had just finished his forty-fifth fight one spring when Matkah, his soft, sleek, gentle-eyed wife, came up out of the sea, and he caught her by the sc…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

### Largest losses of `step-back` against `none`

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 21, ru 34, sv 1  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#066` “Then Kotick dropped his head between his shoulders and shut his eyes proudly. He was not a white seal any more, but red from head to tail. All the same he would…”
- `jungle-book/en/c07#065` ““Hear you, fat pigs of the sea. Who comes with me to the Sea Cow’s tunnel? Answer, or I shall teach you again,” roared Kotick.  There was a murmur like the ripp…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.58 (−0.58); first hit: en 35, ru 59, sv 40  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c20#004` ““Oz was not such a bad Wizard, after all,” said the Tin Woodman, as he felt his heart rattling around in his breast.  “He knew how to give me brains, and very g…”
- `oz/en/c21#005` ““How shall we get down?” asked Dorothy.  They found the ladder so heavy they could not pull it up, so the Scarecrow fell off the wall and the others jumped down…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 54, sv 1  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#005` “When it was all ready, Oz sent word to his people that he was going to make a visit to a great brother Wizard who lived in the clouds. The news spread rapidly t…”
- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 78, ru —, sv 45  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 11, ru 18, sv 16  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#031` “Rikki-tikki held on with his eyes shut, for now he was quite sure he was dead. But the head did not move, and the big man picked him up and said, “It’s the mong…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `none` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |
| `rewrite` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `rewrite` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 184 | 182 | 882,607 (4,864 cached) | 11,628 | 0.037461 | 143.6 s |
| `multi-query-3` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,662 | 1,662 | 0 | 0 | 0 | local | 0.0 s |
| `multi-query-3` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 183 | 183 | 894,524 (15,360 cached) | 11,652 | 0.03763 | 143.9 s |
| `multi-query-5` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,027 | 2,027 | 0 | 0 | 0 | local | 0.0 s |
| `multi-query-5` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 183 | 183 | 894,799 (16,256 cached) | 11,652 | 0.037616 | 145.8 s |
| `hyde` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `hyde` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 183 | 183 | 904,709 (9,152 cached) | 11,672 | 0.038168 | 147.0 s |
| `hyde+original` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `hyde+original` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 183 | 183 | 905,633 (12,800 cached) | 11,672 | 0.038106 | 155.4 s |
| `step-back` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,296 | 1,296 | 0 | 0 | 0 | local | 0.0 s |
| `step-back` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 366 | 183 | 183 | 900,598 (19,250 cached) | 11,652 | 0.037747 | 140.7 s |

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

<details><summary><code>rewrite</code></summary>

```json
{
  "name": "rewrite",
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
    "query": {
      "method": "rewrite",
      "profile": "deepseek-flash",
      "prompt": "query-rewrite.v1",
      "count": 1,
      "original": false,
      "fusionK": 60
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

<details><summary><code>multi-query-3</code></summary>

```json
{
  "name": "multi-query-3",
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
    "query": {
      "method": "multi-query",
      "profile": "deepseek-flash",
      "prompt": "query-multi.v1",
      "count": 3,
      "original": true,
      "fusionK": 60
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

<details><summary><code>multi-query-5</code></summary>

```json
{
  "name": "multi-query-5",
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
    "query": {
      "method": "multi-query",
      "profile": "deepseek-flash",
      "prompt": "query-multi.v1",
      "count": 5,
      "original": true,
      "fusionK": 60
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

<details><summary><code>hyde</code></summary>

```json
{
  "name": "hyde",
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
    "query": {
      "method": "hyde",
      "profile": "deepseek-flash",
      "prompt": "query-hyde.v1",
      "count": 1,
      "original": false,
      "fusionK": 60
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

<details><summary><code>hyde+original</code></summary>

```json
{
  "name": "hyde+original",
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
    "query": {
      "method": "hyde",
      "profile": "deepseek-flash",
      "prompt": "query-hyde.v1",
      "count": 1,
      "original": true,
      "fusionK": 60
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

<details><summary><code>step-back</code></summary>

```json
{
  "name": "step-back",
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
    "query": {
      "method": "step-back",
      "profile": "deepseek-flash",
      "prompt": "query-step-back.v1",
      "count": 1,
      "original": true,
      "fusionK": 60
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

- No transformation helps: recall@B2000 − none between −0.03 (HyDE, step-back: worse at the edge of the CI) and 0.00
  (HyDE + the question); MRR equal. Dev is near its ceiling here (0.94 recall@B2000, MRR 0.91).
- Default stays: the question as asked.
