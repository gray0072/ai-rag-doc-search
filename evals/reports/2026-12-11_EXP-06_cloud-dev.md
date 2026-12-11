# EXP-06 — cloud-dev

| | |
|---|---|
| Date | 2026-12-11 |
| Commit | `7488af1+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `none` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | cold: query embeddings, routers and rerankers were called for every query (`--cold`, after a warm-up) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `none` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.8 s | 331 / 978 ms |
| `cohere-rerank-5-fast-20` | dense; rerank cross-encoder cohere-rerank-5-fast @20 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 666 / 1340 ms |
| `cohere-rerank-5-fast-50` | dense; rerank cross-encoder cohere-rerank-5-fast @50 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 772 / 1448 ms |
| `qwen3-reranker-8b-cloud-20` | dense; rerank cross-encoder qwen3-reranker-8b-cloud @20 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 832 / 1622 ms |
| `qwen3-reranker-8b-cloud-50` | dense; rerank cross-encoder qwen3-reranker-8b-cloud @50 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 895 / 1638 ms |
| `llm-deepseek-flash-20` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1090 / 2108 ms |
| `llm-deepseek-flash-50` | dense; rerank llm deepseek-flash @50 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1757 / 3595 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | 0.81 [0.72, 0.89] | 0.91 [0.84, 0.96] | 0.87 [0.79, 0.95] | 0.80 [0.72, 0.88] | 0.89 [0.82, 0.96] | 0.71 [0.63, 0.80] | 2,102 |
| `cohere-rerank-5-fast-20` | 0.78 [0.69, 0.86] | 0.87 [0.80, 0.94] | 0.84 [0.74, 0.92] | 0.78 [0.69, 0.87] | 0.86 [0.78, 0.93] | 0.75 [0.66, 0.82] | 2,142 |
| `cohere-rerank-5-fast-50` | 0.79 [0.69, 0.87] | 0.85 [0.77, 0.92] | 0.81 [0.72, 0.90] | 0.78 [0.69, 0.86] | 0.84 [0.76, 0.91] | 0.73 [0.64, 0.81] | 2,132 |
| `qwen3-reranker-8b-cloud-20` | 0.89 [0.81, 0.95] | 0.93 [0.86, 0.98] | 0.88 [0.80, 0.96] | 0.88 [0.80, 0.94] | 0.91 [0.85, 0.97] | 0.79 [0.71, 0.86] | 2,143 |
| `qwen3-reranker-8b-cloud-50` | 0.87 [0.80, 0.94] | 0.91 [0.85, 0.97] | 0.87 [0.78, 0.94] | 0.86 [0.78, 0.92] | 0.91 [0.85, 0.97] | 0.77 [0.68, 0.84] | 2,138 |
| `llm-deepseek-flash-20` | 0.92 [0.86, 0.97] | 0.95 [0.90, 0.98] | 0.92 [0.84, 0.97] | 0.91 [0.85, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.96] | 2,128 |
| `llm-deepseek-flash-50` | **0.93 [0.88, 0.97]** | **0.96 [0.93, 0.99]** | **0.92 [0.85, 0.98]** | **0.92 [0.87, 0.97]** | **0.95 [0.91, 0.98]** | **0.92 [0.86, 0.97]** | 2,115 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.64 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,102 | 4,224 | 0.008 |
| `cohere-rerank-5-fast-20` | 0.59 | 0.73 | 0.78 | 0.87 | 0.97 | 0.53 | 0.65 | 0.72 | 0.84 | 0.95 | 0.70 | 0.78 | 0.84 | 0.86 | 0.91 | 0.96 | 0.75 | 212 | 649 | 1,067 | 2,142 | 4,224 | 0.008 |
| `cohere-rerank-5-fast-50` | 0.58 | 0.72 | 0.79 | 0.85 | 0.91 | 0.52 | 0.65 | 0.73 | 0.81 | 0.88 | 0.69 | 0.78 | 0.80 | 0.84 | 0.87 | 0.90 | 0.73 | 213 | 645 | 1,063 | 2,132 | 4,278 | 0.008 |
| `qwen3-reranker-8b-cloud-20` | 0.62 | 0.81 | 0.89 | 0.93 | 0.97 | 0.57 | 0.75 | 0.82 | 0.88 | 0.95 | 0.75 | 0.88 | 0.91 | 0.91 | 0.94 | 0.97 | 0.79 | 213 | 640 | 1,073 | 2,143 | 4,224 | 0.009 |
| `qwen3-reranker-8b-cloud-50` | 0.61 | 0.80 | 0.87 | 0.91 | 0.95 | 0.56 | 0.73 | 0.81 | 0.87 | 0.92 | 0.73 | 0.86 | 0.91 | 0.91 | 0.93 | 0.94 | 0.77 | 214 | 639 | 1,064 | 2,138 | 4,254 | 0.009 |
| `llm-deepseek-flash-20` | 0.77 | 0.89 | 0.92 | 0.95 | 0.97 | 0.67 | 0.83 | 0.87 | 0.92 | 0.95 | 0.84 | 0.91 | 0.93 | 0.94 | 0.96 | 0.97 | 0.91 | 215 | 640 | 1,058 | 2,128 | 4,224 | 0.009 |
| `llm-deepseek-flash-50` | 0.77 | 0.90 | 0.93 | 0.96 | 0.98 | 0.67 | 0.83 | 0.87 | 0.92 | 0.95 | 0.84 | 0.92 | 0.93 | 0.95 | 0.97 | 0.97 | 0.92 | 215 | 647 | 1,052 | 2,115 | 4,236 | 0.009 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | ≈ 10 |
| `cohere-rerank-5-fast-20` | 0.70 | 0.78 | 0.84 | 0.86 | 0.91 | 0.96 | ≈ 10 |
| `cohere-rerank-5-fast-50` | 0.69 | 0.78 | 0.80 | 0.84 | 0.87 | 0.90 | ≈ 10 |
| `qwen3-reranker-8b-cloud-20` | 0.75 | 0.88 | 0.91 | 0.91 | 0.94 | 0.97 | ≈ 10 |
| `qwen3-reranker-8b-cloud-50` | 0.73 | 0.86 | 0.91 | 0.91 | 0.93 | 0.94 | ≈ 10 |
| `llm-deepseek-flash-20` | **0.84** | 0.91 | 0.93 | 0.94 | 0.96 | 0.97 | ≈ 10 |
| `llm-deepseek-flash-50` | 0.84 | **0.92** | **0.93** | **0.95** | **0.97** | **0.97** | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `cohere-rerank-5-fast-20` | -0.02 [-0.10, +0.05] no difference | -0.04 [-0.09, +0.02] no difference | -0.04 [-0.12, +0.04] no difference | -0.02 [-0.10, +0.06] no difference | -0.03 [-0.10, +0.03] no difference | +0.04 [-0.05, +0.11] no difference |
| `cohere-rerank-5-fast-50` | -0.02 [-0.10, +0.05] no difference | -0.06 [-0.13, 0.00] no difference | -0.06 [-0.15, +0.02] no difference | -0.02 [-0.11, +0.06] no difference | -0.06 [-0.14, +0.03] no difference | +0.02 [-0.06, +0.10] no difference |
| `qwen3-reranker-8b-cloud-20` | +0.08 [+0.02, +0.15] better | +0.02 [-0.02, +0.05] no difference | +0.01 [-0.04, +0.07] no difference | +0.08 [+0.01, +0.15] better | +0.02 [-0.03, +0.07] no difference | +0.08 [0.00, +0.16] no difference |
| `qwen3-reranker-8b-cloud-50` | +0.07 [0.00, +0.14] better | +0.01 [-0.04, +0.05] no difference | -0.01 [-0.07, +0.07] no difference | +0.06 [-0.02, +0.13] no difference | +0.02 [-0.03, +0.07] no difference | +0.06 [-0.02, +0.14] no difference |
| `llm-deepseek-flash-20` | +0.11 [+0.05, +0.19] better | +0.04 [+0.01, +0.07] better | +0.04 [+0.01, +0.08] better | +0.11 [+0.05, +0.17] better | +0.05 [+0.01, +0.10] better | +0.20 [+0.13, +0.28] better |
| `llm-deepseek-flash-50` | +0.12 [+0.05, +0.20] better | +0.05 [+0.01, +0.10] better | +0.05 [0.00, +0.11] no difference | +0.12 [+0.06, +0.20] better | +0.06 [0.00, +0.12] better | +0.21 [+0.13, +0.29] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `none` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `none` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `cohere-rerank-5-fast-20` | en | 0.83 [0.74, 0.91] | 0.87 [0.79, 0.95] | 0.84 [0.73, 0.93] | 0.82 [0.73, 0.90] | 0.86 [0.78, 0.94] | 0.79 [0.70, 0.87] |
| `cohere-rerank-5-fast-20` | ru | 0.75 [0.65, 0.84] | 0.87 [0.78, 0.94] | 0.84 [0.73, 0.93] | 0.74 [0.64, 0.83] | 0.85 [0.76, 0.93] | 0.73 [0.63, 0.82] |
| `cohere-rerank-5-fast-20` | sv | 0.77 [0.67, 0.87] | 0.88 [0.79, 0.95] | 0.84 [0.73, 0.93] | 0.79 [0.69, 0.88] | 0.87 [0.79, 0.95] | 0.72 [0.63, 0.81] |
| `cohere-rerank-5-fast-50` | en | 0.83 [0.74, 0.91] | 0.86 [0.78, 0.94] | 0.82 [0.71, 0.91] | 0.82 [0.73, 0.90] | 0.84 [0.75, 0.92] | 0.79 [0.70, 0.87] |
| `cohere-rerank-5-fast-50` | ru | 0.75 [0.65, 0.84] | 0.85 [0.76, 0.93] | 0.82 [0.71, 0.91] | 0.73 [0.62, 0.82] | 0.84 [0.75, 0.92] | 0.69 [0.60, 0.79] |
| `cohere-rerank-5-fast-50` | sv | 0.78 [0.68, 0.87] | 0.83 [0.74, 0.92] | 0.80 [0.69, 0.89] | 0.79 [0.69, 0.88] | 0.83 [0.74, 0.92] | 0.71 [0.61, 0.80] |
| `qwen3-reranker-8b-cloud-20` | en | 0.89 [0.81, 0.95] | 0.91 [0.85, 0.97] | 0.87 [0.78, 0.95] | 0.88 [0.79, 0.95] | 0.91 [0.84, 0.97] | 0.80 [0.71, 0.88] |
| `qwen3-reranker-8b-cloud-20` | ru | 0.88 [0.81, 0.95] | 0.94 [0.87, 0.99] | 0.91 [0.82, 0.98] | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.79 [0.70, 0.87] |
| `qwen3-reranker-8b-cloud-20` | sv | 0.88 [0.80, 0.95] | 0.93 [0.86, 0.98] | 0.87 [0.78, 0.96] | 0.88 [0.80, 0.94] | 0.91 [0.84, 0.97] | 0.77 [0.69, 0.85] |
| `qwen3-reranker-8b-cloud-50` | en | 0.88 [0.80, 0.95] | 0.91 [0.85, 0.97] | 0.87 [0.78, 0.95] | 0.86 [0.77, 0.93] | 0.91 [0.84, 0.97] | 0.78 [0.69, 0.85] |
| `qwen3-reranker-8b-cloud-50` | ru | 0.87 [0.79, 0.94] | 0.92 [0.85, 0.97] | 0.87 [0.78, 0.95] | 0.86 [0.78, 0.93] | 0.92 [0.85, 0.97] | 0.78 [0.68, 0.86] |
| `qwen3-reranker-8b-cloud-50` | sv | 0.88 [0.79, 0.94] | 0.91 [0.85, 0.97] | 0.85 [0.75, 0.95] | 0.85 [0.76, 0.92] | 0.91 [0.85, 0.97] | 0.75 [0.66, 0.84] |
| `llm-deepseek-flash-20` | en | 0.93 [0.86, 0.97] | 0.95 [0.90, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `llm-deepseek-flash-20` | ru | 0.91 [0.84, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.91 [0.84, 0.96] | 0.94 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `llm-deepseek-flash-20` | sv | 0.92 [0.86, 0.97] | 0.95 [0.89, 0.99] | 0.91 [0.84, 0.96] | 0.90 [0.82, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.84, 0.97] |
| `llm-deepseek-flash-50` | en | 0.95 [0.91, 0.98] | 0.98 [0.95, 1.00] | 0.95 [0.87, 1.00] | 0.94 [0.89, 0.98] | 0.98 [0.95, 1.00] | 0.92 [0.87, 0.97] |
| `llm-deepseek-flash-50` | ru | 0.92 [0.85, 0.96] | 0.95 [0.90, 0.99] | 0.91 [0.82, 0.98] | 0.92 [0.85, 0.96] | 0.94 [0.88, 0.98] | 0.92 [0.85, 0.97] |
| `llm-deepseek-flash-50` | sv | 0.92 [0.85, 0.97] | 0.96 [0.91, 0.99] | 0.91 [0.82, 0.98] | 0.92 [0.85, 0.97] | 0.94 [0.88, 0.98] | 0.92 [0.84, 0.97] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.92 [0.80, 1.00] | 0.97 [0.90, 1.00] | 0.60 [0.37, 0.83] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.91 [0.78, 1.00] | 0.93 [0.80, 1.00] | 0.58 [0.33, 0.83] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.79 [0.58, 0.95] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.78 [0.57, 0.95] | 0.81 [0.64, 0.94] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `llm-deepseek-flash-20` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.66, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `llm-deepseek-flash-50` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.90 [0.79, 0.98] | 0.89 [0.78, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `cohere-rerank-5-fast-20` | 0.92 [0.80, 1.00] | 0.97 [0.90, 1.00] | 0.50 [0.23, 0.77] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.90 [0.78, 1.00] | 0.93 [0.80, 1.00] | 0.50 [0.20, 0.77] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.63 [0.37, 0.87] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.63 [0.37, 0.87] | 0.61 [0.28, 0.89] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `llm-deepseek-flash-20` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.37, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `llm-deepseek-flash-50` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.70 [0.40, 0.90] | 0.83 [0.61, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.90 [0.75, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.45, 0.95] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.88 [0.73, 1.00] | 0.90 [0.70, 1.00] | 0.68 [0.40, 0.93] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.60, 0.98] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.60, 0.98] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `llm-deepseek-flash-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.67, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-50` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.78, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.58 [0.30, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.90 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.58 [0.30, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `llm-deepseek-flash-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.88 [0.74, 0.98] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.53 [0.28, 0.78] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.48 [0.22, 0.75] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.54, 0.92] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.50, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-20` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.65, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `llm-deepseek-flash-50` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.92 [0.83, 0.98] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.89 [0.77, 0.98] | 0.83 [0.63, 1.00] | 0.44 [0.23, 0.66] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `cohere-rerank-5-fast-50` | 0.88 [0.77, 0.98] | 0.83 [0.63, 1.00] | 0.45 [0.24, 0.67] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.93 [0.82, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.47, 0.88] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.93 [0.82, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.46, 0.87] | 0.69 [0.44, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.33, 0.67] |
| `llm-deepseek-flash-20` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.52, 0.93] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `llm-deepseek-flash-50` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.58, 0.94] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `cohere-rerank-5-fast-20` | 0.91 [0.78, 1.00] | 0.97 [0.90, 1.00] | 0.59 [0.34, 0.83] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `cohere-rerank-5-fast-50` | 0.91 [0.78, 1.00] | 0.93 [0.80, 1.00] | 0.58 [0.33, 0.83] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-8b-cloud-20` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.76 [0.54, 0.94] | 0.83 [0.67, 0.97] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `qwen3-reranker-8b-cloud-50` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.54, 0.95] | 0.81 [0.64, 0.94] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `llm-deepseek-flash-20` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.60, 0.96] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `llm-deepseek-flash-50` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.87 [0.73, 0.98] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `cohere-rerank-5-fast-20` | 0.91 [0.80, 0.98] | 0.97 [0.91, 1.00] | 0.73 [0.54, 0.90] |
| `cohere-rerank-5-fast-50` | 0.89 [0.77, 0.98] | 0.91 [0.79, 1.00] | 0.73 [0.54, 0.90] |
| `qwen3-reranker-8b-cloud-20` | 0.96 [0.90, 1.00] | 0.98 [0.94, 1.00] | 0.82 [0.66, 0.97] |
| `qwen3-reranker-8b-cloud-50` | 0.94 [0.87, 0.99] | 0.98 [0.93, 1.00] | 0.82 [0.66, 0.97] |
| `llm-deepseek-flash-20` | 0.97 [0.92, 1.00] | 0.98 [0.94, 1.00] | 0.89 [0.76, 0.99] |
| `llm-deepseek-flash-50` | 0.99 [0.96, 1.00] | 0.98 [0.94, 1.00] | 0.92 [0.84, 0.98] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `cohere-rerank-5-fast-20` | 0.85 [0.72, 0.95] | 0.85 [0.69, 0.97] | 0.63 [0.43, 0.82] |
| `cohere-rerank-5-fast-50` | 0.83 [0.69, 0.94] | 0.85 [0.69, 0.97] | 0.64 [0.44, 0.83] |
| `qwen3-reranker-8b-cloud-20` | 0.86 [0.76, 0.95] | 0.97 [0.90, 1.00] | 0.80 [0.64, 0.95] |
| `qwen3-reranker-8b-cloud-50` | 0.85 [0.74, 0.94] | 0.93 [0.81, 1.00] | 0.79 [0.63, 0.95] |
| `llm-deepseek-flash-20` | 0.93 [0.84, 1.00] | 0.95 [0.86, 1.00] | 0.84 [0.71, 0.96] |
| `llm-deepseek-flash-50` | 0.94 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.87 [0.77, 0.96] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `cohere-rerank-5-fast-20` | 0.90 [0.79, 0.98] | 0.95 [0.86, 1.00] | 0.73 [0.54, 0.90] |
| `cohere-rerank-5-fast-50` | 0.88 [0.76, 0.98] | 0.89 [0.75, 1.00] | 0.73 [0.54, 0.90] |
| `qwen3-reranker-8b-cloud-20` | 0.94 [0.87, 0.99] | 0.97 [0.91, 1.00] | 0.82 [0.66, 0.97] |
| `qwen3-reranker-8b-cloud-50` | 0.94 [0.86, 0.99] | 0.98 [0.93, 1.00] | 0.82 [0.66, 0.97] |
| `llm-deepseek-flash-20` | 0.97 [0.92, 1.00] | 0.97 [0.91, 1.00] | 0.88 [0.74, 0.99] |
| `llm-deepseek-flash-50` | 0.97 [0.93, 1.00] | 0.97 [0.91, 1.00] | 0.91 [0.82, 0.98] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Cold: every model call was made. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | total |
|---|---:|---:|---:|---:|
| `none` | 330 / 977 | 0.71 / 0.98 | — | 331 / 978 |
| `cohere-rerank-5-fast-20` | 325 / 991 | 0.70 / 0.86 | 335 / 404 | 666 / 1340 |
| `cohere-rerank-5-fast-50` | 320 / 972 | 0.75 / 0.96 | 442 / 631 | 772 / 1448 |
| `qwen3-reranker-8b-cloud-20` | 324 / 979 | 0.72 / 0.87 | 375 / 903 | 832 / 1622 |
| `qwen3-reranker-8b-cloud-50` | 322 / 903 | 0.71 / 0.95 | 529 / 1040 | 895 / 1638 |
| `llm-deepseek-flash-20` | 317 / 556 | 0.73 / 1.16 | 752 / 1749 | 1090 / 2108 |
| `llm-deepseek-flash-50` | 357 / 1014 | 0.65 / 0.79 | 1109 / 3055 | 1757 / 3595 |

## Failures

### Worst questions of `none`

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

### Largest losses of `cohere-rerank-5-fast-20` against `none`

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 16, ru 16, sv 18  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 12, ru 18, sv 6  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 15, sv 16  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#008` ““I am Oz, the Great and Terrible,” said the little man, in a trembling voice. “But don’t strike me—please don’t—and I’ll do anything you want me to.”  Our frien…”
- `oz/en/c12#017` “Sorrowfully Dorothy left the Throne Room and went back where the Lion and the Scarecrow and the Tin Woodman were waiting to hear what Oz had said to her. “There…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 15, ru 8, sv 10  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 4, sv 4  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 2, sv 8  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#007` ““A fine day, your Majesty!” the Duchess began in a low, weak voice.  “Now, I give you fair warning,” shouted the Queen, stamping on the ground as she spoke; “ei…”
- `alice/en/c07#008` ““Is that the way you manage?” Alice asked.  The Hatter shook his head mournfully. “Not I!” he replied. “We quarrelled last March—just before he went mad, you kn…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 3  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c13#013` ““Go to the strangers who are within my land and destroy them all except the Lion,” said the Wicked Witch. “Bring that beast to me, for I have a mind to harness …”
- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”
- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”

### Largest losses of `cohere-rerank-5-fast-50` against `none`

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 39, ru 37, sv 42  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 14, sv 13  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 16, ru 33, sv 6  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 23, ru 10, sv 11  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru 20, sv 32  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#008` ““I am Oz, the Great and Terrible,” said the little man, in a trembling voice. “But don’t strike me—please don’t—and I’ll do anything you want me to.”  Our frien…”
- `oz/en/c12#017` “Sorrowfully Dorothy left the Throne Room and went back where the Lion and the Scarecrow and the Tin Woodman were waiting to hear what Oz had said to her. “There…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 3, ru 5, sv 4  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.33, baseline 0.67 (−0.33); first hit: en 1, ru 2, sv 14  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#007` ““A fine day, your Majesty!” the Duchess began in a low, weak voice.  “Now, I give you fair warning,” shouted the Queen, stamping on the ground as she spoke; “ei…”
- `alice/en/c07#008` ““Is that the way you manage?” Alice asked.  The Hatter shook his head mournfully. “Not I!” he replied. “We quarrelled last March—just before he went mad, you kn…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 2, sv 2  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#012` ““I wish I hadn’t cried so much!” said Alice, as she swam about, trying to find her way out. “I shall be punished for it now, I suppose, by being drowned in my o…”
- `alice/en/c02#019` “So she called softly after it, “Mouse dear! Do come back again, and we won’t talk about cats or dogs either, if you don’t like them!” When the Mouse heard this,…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 3, sv 1  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

### Largest losses of `qwen3-reranker-8b-cloud-20` against `none`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 4  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”
- `jungle-book/en/c07#020` ““In a little time,” she said, “you’ll know where to swim to, but just now we’ll follow Sea Pig, the Porpoise, for he is very wise.” A school of porpoises were d…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 1, sv 1  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `jungle-book/en/c05#009` “She gave him a long drink of milk and some bread, and then she laid her hand on his head and looked into his eyes; for she thought perhaps that he might be her …”
- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c05#006` ““What is there to be afraid of?” said the priest. “Look at the marks on his arms and legs. They are the bites of wolves. He is but a wolf-child run away from th…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 4, sv 2  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c13#013` ““Go to the strangers who are within my land and destroy them all except the Lion,” said the Wicked Witch. “Bring that beast to me, for I have a mind to harness …”
- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”
- `oz/en/c07#003` ““We must protect him ourselves if he is in danger,” replied the Tin Woodman.  Just as he spoke there came from the forest a terrible roar, and the next moment a…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 17, ru 18, sv 16  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#010` ““H’m!” said Rikki-tikki, “that is very sad--but I am a stranger here. Who is Nag?”  Darzee and his wife only cowered down in the nest without answering, for fro…”
- `jungle-book/en/c09#050` ““He saved our lives and Teddy’s life,” she said to her husband. “Just think, he saved all our lives.”  Rikki-tikki woke up with a jump, for the mongooses are li…”
- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 2, ru 2, sv 1  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”

### Largest losses of `qwen3-reranker-8b-cloud-50` against `none`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 4, ru 3, sv 7  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#059` “He began to think of the seal he had left behind him, but though he was in a hurry to go back to Novastoshnah, he thoroughly explored the new country, so that h…”
- `jungle-book/en/c07#061` ““I’ve no nursery to fight for,” said Kotick. “I only want to show you all a place where you will be safe. What’s the use of fighting?”  “Oh, if you’re trying to…”
- `jungle-book/en/c07#043` “He picked up with an old stumpy-tailed albatross, who told him that Kerguelen Island was the very place for peace and quiet, and when Kotick went down there he …”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 14, ru 1, sv 3  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `jungle-book/en/c05#009` “She gave him a long drink of milk and some bread, and then she laid her hand on his head and looked into his eyes; for she thought perhaps that he might be her …”
- `jungle-book/en/c05#052` “When the moon rose over the plain, making it look all milky, the horrified villagers saw Mowgli, with two wolves at his heels and a bundle on his head, trotting…”
- `jungle-book/en/c05#006` ““What is there to be afraid of?” said the priest. “Look at the marks on his arms and legs. They are the bites of wolves. He is but a wolf-child run away from th…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 5, sv 4  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#025` ““You are a wicked creature!” cried Dorothy. “You have no right to take my shoe from me.”  “I shall keep it, just the same,” said the Witch, laughing at her, “an…”
- `oz/en/c13#026` ““Of course not,” answered Dorothy. “How should I?”  “Well, in a few minutes I shall be all melted, and you will have the castle to yourself. I have been wicked …”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 4, sv 4  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c13#013` ““Go to the strangers who are within my land and destroy them all except the Lion,” said the Wicked Witch. “Bring that beast to me, for I have a mind to harness …”
- `oz/en/c08#011` ““We are lost, for they will surely tear us to pieces with their sharp claws. But stand close behind me, and I will fight them as long as I am alive.”  “Wait a m…”
- `oz/en/c14#002` ““We can try,” answered the Lion.  So they called the yellow Winkies and asked them if they would help to rescue their friends, and the Winkies said that they wo…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 27, ru 27, sv 20  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#049` “The Coppersmith is a bird who makes a noise exactly like the beating of a little hammer on a copper pot; and the reason he is always making it is because he is …”
- `jungle-book/en/c09#010` ““H’m!” said Rikki-tikki, “that is very sad--but I am a stranger here. Who is Nag?”  Darzee and his wife only cowered down in the nest without answering, for fro…”
- `jungle-book/en/c09#026` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 2, ru 2, sv 1  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”
- `oz/en/c24#004` “He leaned on his axe and thought a moment. Then he said, “The Winkies were very kind to me, and wanted me to rule over them after the Wicked Witch died. I am fo…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.58, baseline 0.67 (−0.08); first hit: en 1, ru 1, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c11#013` “The King looked anxiously at the White Rabbit, who said in a low voice, “Your Majesty must cross-examine this witness.”  “Well, if I must, I must,” the King sai…”

### Largest losses of `llm-deepseek-flash-20` against `none`

None: no question has a lower recall@10.

### Largest losses of `llm-deepseek-flash-50` against `none`

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”
- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#053` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 85.4 s |
| `cohere-rerank-5-fast-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 78.5 s |
| `cohere-rerank-5-fast-20` | rerank | cohere-rerank-5-fast | `cohere/rerank-5-fast` | 3,660 | 0 | 183 | 854,484 | 0 | 0.01709 | 63.6 s |
| `cohere-rerank-5-fast-50` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 76.2 s |
| `cohere-rerank-5-fast-50` | rerank | cohere-rerank-5-fast | `cohere/rerank-5-fast` | 9,150 | 0 | 183 | 2,117,690 | 0 | 0.042354 | 88.2 s |
| `qwen3-reranker-8b-cloud-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 79.5 s |
| `qwen3-reranker-8b-cloud-20` | rerank | qwen3-reranker-8b-cloud | `qwen/qwen3-reranker-8b` | 3,660 | 0 | 183 | 1,110,763 | 0 | 0.222153 | 88.9 s |
| `qwen3-reranker-8b-cloud-50` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 68.9 s |
| `qwen3-reranker-8b-cloud-50` | rerank | qwen3-reranker-8b-cloud | `qwen/qwen3-reranker-8b` | 9,150 | 0 | 183 | 2,758,002 | 0 | 0.5516 | 121.1 s |
| `llm-deepseek-flash-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 63.9 s |
| `llm-deepseek-flash-20` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 0 | 183 | 892,032 | 11,712 | 0.043069 | 162.5 s |
| `llm-deepseek-flash-50` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 99.7 s |
| `llm-deepseek-flash-50` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 190 | 0 | 190 | 2,237,455 | 29,114 | 0.107964 | 257.3 s |

## Effective configurations

<details><summary><code>none</code></summary>

```json
{
  "name": "none",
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

<details><summary><code>cohere-rerank-5-fast-20</code></summary>

```json
{
  "name": "cohere-rerank-5-fast-20",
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
    "rerank": {
      "method": "cross-encoder",
      "profile": "cohere-rerank-5-fast",
      "depth": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>cohere-rerank-5-fast-50</code></summary>

```json
{
  "name": "cohere-rerank-5-fast-50",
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
    "rerank": {
      "method": "cross-encoder",
      "profile": "cohere-rerank-5-fast",
      "depth": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>qwen3-reranker-8b-cloud-20</code></summary>

```json
{
  "name": "qwen3-reranker-8b-cloud-20",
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
    "rerank": {
      "method": "cross-encoder",
      "profile": "qwen3-reranker-8b-cloud",
      "depth": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>qwen3-reranker-8b-cloud-50</code></summary>

```json
{
  "name": "qwen3-reranker-8b-cloud-50",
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
    "rerank": {
      "method": "cross-encoder",
      "profile": "qwen3-reranker-8b-cloud",
      "depth": 50
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>llm-deepseek-flash-20</code></summary>

```json
{
  "name": "llm-deepseek-flash-20",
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
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>llm-deepseek-flash-50</code></summary>

```json
{
  "name": "llm-deepseek-flash-50",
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
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 50,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

Dev, cold (every embedding and rerank call made, after a warm-up of three queries).

- **LLM listwise reranking with DeepSeek V4.1 Flash is better on every metric**: top 20 recall@5 +0.11 [+0.05, +0.19],
  recall@B1000 +0.11, recall@B2000 +0.05 [+0.01, +0.10], MRR +0.20 [+0.13, +0.28] (0.91 vs 0.71). It loses no question;
  Swedish MRR goes from 0.66 to 0.91. Top 50 is equal to top 20 (MRR 0.92) at 2.5× the tokens and 1.5× the latency.
- **Qwen3-Reranker-8B** (OpenRouter) helps the top ranks a little (recall@5 +0.08 [+0.02, +0.15], MRR +0.08 [0.00,
  +0.16]) and nothing at the budgets; **Cohere Rerank 5 fast** is equal to no reranker.
- Rerank stage, median / p95: Cohere 335 / 404 ms, Qwen3-8B 375 / 903 ms, DeepSeek 752 / 1749 ms (top 20). Cost per
  1000 queries: Cohere $0.09, DeepSeek $0.24, Qwen3-8B $1.2. DeepSeek needed a retry for 7 of 183 queries at depth 50,
  none at 20; no fallbacks.
- Hypothesis "LLM listwise is as good as a cross-encoder but seconds slower": it is better, and under a second slower.
  "Depth 50 adds little over 20": met for every reranker.
