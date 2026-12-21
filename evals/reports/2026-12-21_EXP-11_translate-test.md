# EXP-11 — translate-test

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Matching | span: a chunk covers a quote when it holds at least half of its characters |
| Baseline | `en` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `en` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.6 s | 9.36 / 12 ms |
| `translate` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.1 s | 1436 / 2978 ms |
| `translate+original` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 660 / 1443 ms |
| `en-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 0.99 / 1.36 ms |
| `translate-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 1.52 / 2.33 ms |
| `translate+original-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.50 / 2.22 ms |
| `bm25-translate` | bm25 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.54 / 0.80 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `en` | 0.89 [0.83, 0.94] | 0.91 [0.85, 0.95] | 0.85 [0.78, 0.93] | 0.88 [0.82, 0.93] | 0.90 [0.85, 0.95] | 0.87 [0.81, 0.92] | 2,115 |
| `translate` | **0.91 [0.86, 0.95]** | **0.93 [0.89, 0.97]** | **0.88 [0.80, 0.95]** | **0.91 [0.86, 0.95]** | **0.93 [0.88, 0.97]** | **0.89 [0.84, 0.94]** | 2,116 |
| `translate+original` | 0.91 [0.85, 0.95] | 0.93 [0.88, 0.97] | 0.88 [0.79, 0.94] | 0.89 [0.84, 0.94] | 0.93 [0.88, 0.97] | 0.89 [0.84, 0.93] | 2,112 |
| `en-dense` | 0.76 [0.68, 0.85] | 0.85 [0.78, 0.91] | 0.81 [0.72, 0.89] | 0.75 [0.66, 0.84] | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 2,101 |
| `translate-dense` | 0.79 [0.70, 0.87] | 0.88 [0.81, 0.94] | 0.84 [0.75, 0.92] | 0.77 [0.69, 0.86] | 0.85 [0.77, 0.91] | 0.70 [0.63, 0.78] | 2,101 |
| `translate+original-dense` | 0.77 [0.69, 0.86] | 0.87 [0.80, 0.93] | 0.83 [0.74, 0.90] | 0.75 [0.66, 0.84] | 0.84 [0.77, 0.90] | 0.71 [0.63, 0.78] | 2,106 |
| `bm25-translate` | 0.62 [0.52, 0.71] | 0.69 [0.60, 0.78] | 0.66 [0.56, 0.76] | 0.58 [0.49, 0.68] | 0.67 [0.58, 0.76] | 0.52 [0.43, 0.61] | 2,143 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.74 | 0.88 | 0.89 | 0.91 | 0.91 | 0.69 | 0.83 | 0.83 | 0.85 | 0.87 | 0.83 | 0.88 | 0.90 | 0.90 | 0.91 | 0.91 | 0.87 | 217 | 642 | 1,069 | 2,115 | 4,157 | 0.009 |
| `translate` | 0.77 | 0.88 | 0.91 | 0.93 | 0.93 | 0.72 | 0.83 | 0.85 | 0.88 | 0.88 | 0.85 | 0.91 | 0.92 | 0.93 | 0.93 | 0.94 | 0.89 | 218 | 645 | 1,066 | 2,116 | 4,191 | 0.009 |
| `translate+original` | 0.77 | 0.87 | 0.91 | 0.93 | 0.93 | 0.71 | 0.83 | 0.85 | 0.88 | 0.88 | 0.84 | 0.89 | 0.92 | 0.93 | 0.93 | 0.93 | 0.89 | 217 | 642 | 1,067 | 2,112 | 4,180 | 0.009 |
| `en-dense` | 0.53 | 0.72 | 0.76 | 0.85 | 0.91 | 0.48 | 0.66 | 0.70 | 0.81 | 0.87 | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.91 | 0.71 | 214 | 641 | 1,063 | 2,101 | 4,157 | 0.008 |
| `translate-dense` | 0.52 | 0.72 | 0.79 | 0.88 | 0.93 | 0.47 | 0.67 | 0.73 | 0.84 | 0.88 | 0.64 | 0.77 | 0.81 | 0.85 | 0.91 | 0.94 | 0.70 | 215 | 639 | 1,066 | 2,101 | 4,191 | 0.008 |
| `translate+original-dense` | 0.53 | 0.72 | 0.77 | 0.87 | 0.93 | 0.47 | 0.67 | 0.72 | 0.83 | 0.88 | 0.66 | 0.75 | 0.79 | 0.84 | 0.90 | 0.93 | 0.71 | 214 | 641 | 1,065 | 2,106 | 4,180 | 0.008 |
| `bm25-translate` | 0.39 | 0.52 | 0.62 | 0.69 | 0.73 | 0.37 | 0.48 | 0.59 | 0.66 | 0.68 | 0.49 | 0.58 | 0.64 | 0.67 | 0.71 | 0.73 | 0.52 | 219 | 635 | 1,073 | 2,143 | 4,262 | 0.006 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.83 | 0.88 | 0.90 | 0.90 | 0.91 | 0.91 | ≈ 10 |
| `translate` | **0.85** | **0.91** | **0.92** | **0.93** | **0.93** | **0.94** | ≈ 10 |
| `translate+original` | 0.84 | 0.89 | 0.92 | 0.93 | 0.93 | 0.93 | ≈ 10 |
| `en-dense` | 0.65 | 0.75 | 0.78 | 0.82 | 0.89 | 0.91 | ≈ 10 |
| `translate-dense` | 0.64 | 0.77 | 0.81 | 0.85 | 0.91 | **0.94** | ≈ 10 |
| `translate+original-dense` | 0.66 | 0.75 | 0.79 | 0.84 | 0.90 | 0.93 | ≈ 10 |
| `bm25-translate` | 0.49 | 0.58 | 0.64 | 0.67 | 0.71 | 0.73 | ≈ 10 |

## Paired comparison with `en`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `translate` | +0.02 [-0.01, +0.06] no difference | +0.03 [0.00, +0.06] better | +0.03 [0.00, +0.06] no difference | +0.03 [0.00, +0.06] no difference | +0.03 [0.00, +0.06] better | +0.02 [0.00, +0.05] no difference |
| `translate+original` | +0.02 [0.00, +0.04] no difference | +0.02 [0.00, +0.05] better | +0.02 [0.00, +0.05] better | +0.01 [-0.01, +0.04] no difference | +0.02 [0.00, +0.05] better | +0.02 [0.00, +0.04] no difference |
| `en-dense` | -0.13 [-0.19, -0.08] worse | -0.05 [-0.09, -0.02] worse | -0.05 [-0.08, -0.01] worse | -0.14 [-0.20, -0.08] worse | -0.08 [-0.13, -0.04] worse | -0.16 [-0.23, -0.11] worse |
| `translate-dense` | -0.10 [-0.17, -0.05] worse | -0.02 [-0.06, 0.00] no difference | -0.01 [-0.05, +0.02] no difference | -0.11 [-0.17, -0.06] worse | -0.06 [-0.12, -0.01] worse | -0.17 [-0.23, -0.11] worse |
| `translate+original-dense` | -0.11 [-0.18, -0.06] worse | -0.04 [-0.07, -0.01] worse | -0.03 [-0.06, 0.00] worse | -0.13 [-0.19, -0.08] worse | -0.07 [-0.12, -0.03] worse | -0.16 [-0.23, -0.10] worse |
| `bm25-translate` | -0.27 [-0.36, -0.18] worse | -0.21 [-0.31, -0.12] worse | -0.20 [-0.29, -0.11] worse | -0.30 [-0.39, -0.21] worse | -0.24 [-0.33, -0.15] worse | -0.35 [-0.44, -0.26] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `en` | en | 0.92 [0.87, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.97] | 0.93 [0.88, 0.98] | 0.91 [0.86, 0.96] |
| `en` | ru | 0.88 [0.80, 0.94] | 0.89 [0.82, 0.95] | 0.84 [0.74, 0.93] | 0.87 [0.80, 0.94] | 0.89 [0.82, 0.95] | 0.85 [0.78, 0.92] |
| `en` | sv | 0.87 [0.80, 0.93] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.93] | 0.85 [0.78, 0.92] | 0.89 [0.82, 0.95] | 0.84 [0.77, 0.90] |
| `translate` | en | 0.92 [0.87, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.97] | 0.93 [0.88, 0.98] | 0.91 [0.86, 0.96] |
| `translate` | ru | 0.91 [0.85, 0.96] | 0.93 [0.87, 0.97] | 0.88 [0.79, 0.94] | 0.91 [0.85, 0.96] | 0.92 [0.87, 0.97] | 0.89 [0.83, 0.94] |
| `translate` | sv | 0.90 [0.84, 0.95] | 0.93 [0.88, 0.97] | 0.88 [0.79, 0.94] | 0.90 [0.83, 0.95] | 0.93 [0.88, 0.97] | 0.87 [0.80, 0.93] |
| `translate+original` | en | 0.92 [0.87, 0.97] | 0.94 [0.89, 0.98] | 0.89 [0.81, 0.95] | 0.92 [0.87, 0.97] | 0.93 [0.88, 0.98] | 0.91 [0.86, 0.96] |
| `translate+original` | ru | 0.90 [0.84, 0.95] | 0.92 [0.87, 0.97] | 0.88 [0.79, 0.94] | 0.87 [0.80, 0.93] | 0.92 [0.87, 0.97] | 0.87 [0.80, 0.93] |
| `translate+original` | sv | 0.90 [0.83, 0.96] | 0.92 [0.86, 0.96] | 0.86 [0.78, 0.94] | 0.89 [0.83, 0.95] | 0.92 [0.86, 0.96] | 0.87 [0.81, 0.94] |
| `en-dense` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.85 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `en-dense` | ru | 0.72 [0.62, 0.82] | 0.83 [0.75, 0.91] | 0.78 [0.68, 0.88] | 0.72 [0.62, 0.82] | 0.81 [0.73, 0.89] | 0.69 [0.61, 0.78] |
| `en-dense` | sv | 0.76 [0.68, 0.85] | 0.83 [0.75, 0.90] | 0.79 [0.70, 0.88] | 0.74 [0.65, 0.83] | 0.79 [0.71, 0.87] | 0.71 [0.63, 0.79] |
| `translate-dense` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.85 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `translate-dense` | ru | 0.78 [0.69, 0.86] | 0.88 [0.80, 0.94] | 0.84 [0.74, 0.91] | 0.77 [0.69, 0.86] | 0.85 [0.76, 0.92] | 0.69 [0.61, 0.77] |
| `translate-dense` | sv | 0.79 [0.70, 0.87] | 0.87 [0.80, 0.93] | 0.83 [0.73, 0.91] | 0.77 [0.68, 0.86] | 0.84 [0.75, 0.91] | 0.70 [0.62, 0.79] |
| `translate+original-dense` | en | 0.80 [0.71, 0.88] | 0.90 [0.82, 0.95] | 0.86 [0.78, 0.94] | 0.78 [0.69, 0.87] | 0.85 [0.78, 0.93] | 0.71 [0.64, 0.80] |
| `translate+original-dense` | ru | 0.76 [0.67, 0.85] | 0.89 [0.82, 0.95] | 0.84 [0.75, 0.91] | 0.72 [0.63, 0.82] | 0.85 [0.78, 0.92] | 0.69 [0.61, 0.77] |
| `translate+original-dense` | sv | 0.76 [0.68, 0.85] | 0.82 [0.74, 0.90] | 0.78 [0.68, 0.88] | 0.76 [0.66, 0.85] | 0.81 [0.72, 0.89] | 0.72 [0.64, 0.80] |
| `bm25-translate` | en | 0.65 [0.55, 0.75] | 0.71 [0.61, 0.80] | 0.68 [0.58, 0.78] | 0.62 [0.52, 0.72] | 0.69 [0.59, 0.78] | 0.53 [0.44, 0.62] |
| `bm25-translate` | ru | 0.61 [0.50, 0.71] | 0.68 [0.58, 0.77] | 0.65 [0.54, 0.75] | 0.57 [0.47, 0.68] | 0.66 [0.56, 0.76] | 0.52 [0.43, 0.62] |
| `bm25-translate` | sv | 0.59 [0.49, 0.70] | 0.68 [0.58, 0.78] | 0.65 [0.54, 0.76] | 0.56 [0.45, 0.66] | 0.65 [0.56, 0.75] | 0.50 [0.42, 0.60] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.74 [0.57, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.76 [0.61, 0.90] | 0.81 [0.63, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.99 [0.97, 1.00] | 0.95 [0.85, 1.00] | 0.75 [0.59, 0.90] | 0.81 [0.63, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.69 [0.50, 0.88] | 0.76 [0.57, 0.93] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.93 [0.84, 0.99] | 0.90 [0.72, 1.00] | 0.68 [0.46, 0.87] | 0.81 [0.63, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.93 [0.84, 0.99] | 0.90 [0.72, 1.00] | 0.69 [0.50, 0.88] | 0.80 [0.61, 0.94] | 0.89 [0.78, 0.96] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.76 [0.61, 0.90] | 0.69 [0.46, 0.90] | 0.43 [0.21, 0.67] | 0.67 [0.39, 0.94] | 0.81 [0.59, 1.00] | 0.75 [0.25, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.51 [0.26, 0.77] | 0.70 [0.41, 0.93] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.54 [0.31, 0.77] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.99 [0.97, 1.00] | 0.95 [0.85, 1.00] | 0.54 [0.31, 0.77] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.90 [0.80, 0.97] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.59 [0.30, 0.85] | 0.89 [0.74, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.93 [0.84, 0.99] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.93 [0.84, 0.99] | 0.90 [0.72, 1.00] | 0.54 [0.31, 0.77] | 0.63 [0.33, 0.89] | 0.89 [0.78, 0.96] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.76 [0.61, 0.90] | 0.69 [0.46, 0.90] | 0.31 [0.08, 0.54] | 0.56 [0.22, 0.89] | 0.81 [0.59, 1.00] | 0.75 [0.25, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.44, 0.87] | 0.78 [0.56, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.75 [0.59, 0.91] | 0.77 [0.54, 1.00] | 0.44 [0.22, 0.69] | 0.67 [0.39, 0.94] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.67 [0.47, 0.86] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.97 [0.91, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.59, 0.90] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 1.00 [1.00, 1.00] | 0.92 [0.77, 1.00] | 0.72 [0.54, 0.90] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.84 [0.72, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.72 [0.56, 0.89] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.67 [0.44, 0.87] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.94 [0.84, 1.00] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.90] | 0.78 [0.61, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.78 [0.63, 0.91] | 0.62 [0.38, 0.85] | 0.39 [0.17, 0.65] | 0.67 [0.39, 0.94] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.94 [0.84, 1.00] | 0.85 [0.62, 1.00] | 0.77 [0.62, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.97 [0.91, 1.00] | 1.00 [1.00, 1.00] | 0.77 [0.62, 0.90] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.97 [0.91, 1.00] | 0.92 [0.77, 1.00] | 0.77 [0.62, 0.90] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.87] | 0.78 [0.56, 0.94] | 0.78 [0.44, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.88 [0.75, 0.97] | 0.92 [0.77, 1.00] | 0.69 [0.49, 0.87] | 0.83 [0.67, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.88 [0.75, 0.97] | 0.85 [0.62, 1.00] | 0.72 [0.54, 0.87] | 0.83 [0.67, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.75 [0.59, 0.91] | 0.69 [0.46, 0.92] | 0.44 [0.22, 0.69] | 0.67 [0.39, 0.94] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |

## Per type: recall@B1000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.65 [0.46, 0.82] | 0.83 [0.67, 0.96] | 0.93 [0.81, 1.00] | 0.92 [0.75, 1.00] |
| `translate` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.64 [0.46, 0.82] | 0.81 [0.63, 0.94] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.98 [0.95, 1.00] | 0.95 [0.85, 1.00] | 0.65 [0.47, 0.81] | 0.80 [0.59, 0.94] | 0.96 [0.89, 1.00] | 0.92 [0.75, 1.00] |
| `en-dense` | 0.83 [0.70, 0.94] | 0.82 [0.62, 1.00] | 0.56 [0.34, 0.78] | 0.69 [0.46, 0.89] | 0.67 [0.41, 0.93] | 0.75 [0.25, 1.00] |
| `translate-dense` | 0.85 [0.72, 0.96] | 0.85 [0.62, 1.00] | 0.56 [0.34, 0.78] | 0.70 [0.52, 0.89] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `translate+original-dense` | 0.83 [0.70, 0.94] | 0.82 [0.62, 1.00] | 0.57 [0.35, 0.78] | 0.69 [0.46, 0.89] | 0.70 [0.44, 0.93] | 0.75 [0.25, 1.00] |
| `bm25-translate` | 0.63 [0.46, 0.79] | 0.54 [0.31, 0.74] | 0.38 [0.15, 0.63] | 0.56 [0.31, 0.80] | 0.81 [0.59, 1.00] | 0.58 [0.17, 1.00] |

## Per type: recall@B2000

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `en` | 0.96 [0.90, 1.00] | 0.92 [0.79, 1.00] | 0.73 [0.56, 0.89] | 0.83 [0.67, 0.96] | 0.96 [0.89, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.98 [0.95, 1.00] | 1.00 [1.00, 1.00] | 0.75 [0.59, 0.89] | 0.81 [0.63, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.99 [0.97, 1.00] | 0.95 [0.85, 1.00] | 0.74 [0.57, 0.90] | 0.81 [0.63, 0.94] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.85 [0.74, 0.95] | 0.90 [0.72, 1.00] | 0.66 [0.45, 0.86] | 0.74 [0.56, 0.91] | 0.81 [0.63, 0.96] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.89 [0.76, 0.97] | 0.90 [0.72, 1.00] | 0.65 [0.42, 0.87] | 0.80 [0.61, 0.94] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original-dense` | 0.90 [0.80, 0.98] | 0.90 [0.72, 1.00] | 0.66 [0.43, 0.87] | 0.76 [0.59, 0.91] | 0.81 [0.59, 0.96] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.74 [0.58, 0.88] | 0.64 [0.44, 0.82] | 0.40 [0.17, 0.66] | 0.65 [0.37, 0.93] | 0.81 [0.59, 1.00] | 0.75 [0.25, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `en` | 0.89 [0.80, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.77, 0.97] |
| `translate` | 0.92 [0.85, 0.98] | 0.99 [0.96, 1.00] | 0.89 [0.80, 0.97] |
| `translate+original` | 0.89 [0.81, 0.97] | 0.99 [0.96, 1.00] | 0.91 [0.82, 0.99] |
| `en-dense` | 0.86 [0.75, 0.95] | 0.94 [0.87, 0.99] | 0.75 [0.61, 0.88] |
| `translate-dense` | 0.86 [0.75, 0.95] | 0.99 [0.96, 1.00] | 0.80 [0.65, 0.92] |
| `translate+original-dense` | 0.86 [0.76, 0.95] | 0.96 [0.92, 1.00] | 0.78 [0.65, 0.90] |
| `bm25-translate` | 0.69 [0.54, 0.84] | 0.82 [0.68, 0.94] | 0.56 [0.38, 0.74] |

## Per book: recall@B1000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `en` | 0.87 [0.78, 0.94] | 0.92 [0.84, 0.99] | 0.86 [0.74, 0.97] |
| `translate` | 0.90 [0.81, 0.97] | 0.95 [0.90, 1.00] | 0.88 [0.78, 0.97] |
| `translate+original` | 0.86 [0.76, 0.94] | 0.95 [0.89, 1.00] | 0.90 [0.79, 0.99] |
| `en-dense` | 0.73 [0.58, 0.86] | 0.86 [0.76, 0.95] | 0.65 [0.49, 0.82] |
| `translate-dense` | 0.76 [0.62, 0.89] | 0.91 [0.81, 0.99] | 0.66 [0.50, 0.83] |
| `translate+original-dense` | 0.74 [0.60, 0.88] | 0.86 [0.76, 0.95] | 0.65 [0.49, 0.82] |
| `bm25-translate` | 0.63 [0.48, 0.79] | 0.68 [0.51, 0.85] | 0.41 [0.23, 0.58] |

## Per book: recall@B2000

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `en` | 0.89 [0.79, 0.96] | 0.95 [0.88, 1.00] | 0.88 [0.77, 0.97] |
| `translate` | 0.92 [0.84, 0.98] | 0.99 [0.96, 1.00] | 0.89 [0.80, 0.97] |
| `translate+original` | 0.89 [0.80, 0.97] | 0.99 [0.96, 1.00] | 0.91 [0.82, 0.99] |
| `en-dense` | 0.82 [0.70, 0.93] | 0.90 [0.82, 0.97] | 0.73 [0.59, 0.86] |
| `translate-dense` | 0.82 [0.70, 0.93] | 0.94 [0.86, 1.00] | 0.77 [0.62, 0.91] |
| `translate+original-dense` | 0.84 [0.72, 0.93] | 0.92 [0.82, 0.99] | 0.76 [0.62, 0.89] |
| `bm25-translate` | 0.66 [0.51, 0.81] | 0.82 [0.68, 0.94] | 0.52 [0.35, 0.71] |

## Latency per stage

Milliseconds per query, median / p95 over 267 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | transform | total |
|---|---:|---:|---:|---:|---:|
| `en` | 0.55 / 1.33 | 6.41 / 7.90 | 2.23 / 3.60 | — | 9.36 / 12 |
| `translate` | 0.81 / 1094 | 0.79 / 1.10 | 646 / 1441 | 433 / 994 | 1436 / 2978 |
| `translate+original` | 0.53 / 1.75 | 0.79 / 0.97 | 657 / 1440 | 0.63 / 2.66 | 660 / 1443 |
| `en-dense` | 0.38 / 0.62 | 0.59 / 0.75 | — | — | 0.99 / 1.36 |
| `translate-dense` | 0.36 / 0.58 | 0.70 / 0.82 | — | 0.55 / 0.92 | 1.52 / 2.33 |
| `translate+original-dense` | 0.39 / 0.66 | 0.65 / 0.82 | — | 0.56 / 0.89 | 1.50 / 2.22 |
| `bm25-translate` | — | 0.15 / 0.20 | — | 0.41 / 0.61 | 0.54 / 0.80 |

## Failures

### Worst questions of `en`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.22; first hit: en 5, ru 11, sv 5  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#048` “That same cloud was being watched by two good friends in the ruined ditch below the city wall, for Bagheera and Kaa, knowing well how dangerous the Monkey-Peopl…”
- `jungle-book/en/c03#037` ““It was most firmly driven into him,” said Bagheera. “But I am proud of him, and now we must go to the Cold Lairs.”  They all knew where that place was, but few…”
- `jungle-book/en/c03#036` ““What is it?” said Baloo.  “I have seen Mowgli among the Bandar-log. He bade me tell you. I watched. The Bandar-log have taken him beyond the river to the monke…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.22; first hit: en 10, ru 28, sv 1  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c04#013` ““Who are you?” asked the Scarecrow when he had stretched himself and yawned. “And where are you going?”  “My name is Dorothy,” said the girl, “and I am going to…”
- `oz/en/c04#012` ““Did you speak?” asked the girl, in wonder.  “Certainly,” answered the Scarecrow. “How do you do?”  “I’m pretty well, thank you,” replied Dorothy politely. “How…”
- `oz/en/c04#014` ““I cannot tell,” she returned, “but you may come with me, if you like. If Oz will not give you any brains you will be no worse off than you are now.”  “That is …”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33; first hit: en 1, ru 24, sv 35  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#002` “And she went on planning to herself how she would manage it. “They must go by the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s ow…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.33; first hit: en 1, ru 23, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c20#003` “The sun shone brightly as our friends turned their faces toward the Land of the South. They were all in the best of spirits, and laughed and chatted together. D…”
- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”

**jungle-book-013** (fact) Where did the great review take place, and whom was the Viceroy receiving there?  
recall@10 0.33; first hit: en 1, ru 23, sv 23  
Evidence: “at a place called Rawal Pindi, to be reviewed by the Viceroy of India” · “He was receiving a visit from the Amir of Afghanistan”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#044` “The big parade of all the thirty thousand men was held that afternoon, and Vixen and I had a good place close to the Viceroy and the Amir of Afghanistan, with h…”
- `jungle-book/en/c13#046` “The rain began to fall again, and for a while it was too misty to see what the troops were doing. They had made a big half circle across the plain, and were spr…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.33; first hit: en 25, ru 1, sv 1  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c10#003` “At that moment several mice were seen running up as fast as their little legs could carry them, and when they saw their Queen they exclaimed:  “Oh, your Majesty…”
- `oz/en/c10#004` “At this the Queen of the Mice stuck her head out from underneath a clump of grass and asked, in a timid voice, “Are you sure he will not bite us?”  “I will not …”
- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.44; first hit: en 3, ru 3, sv 3  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c13#021` ““Oh, no, you wouldn’t. You know that as soon as the guns are in position they’ll do all the charging. That’s scientific and neat. But knives--pah!”  The baggage…”
- `jungle-book/en/c13#023` ““And yet,” said Billy, “you dream bad dreams and upset the camp at night. Well, well! Before I’d lie down, not to speak of sitting down, and let a man fire acro…”
- `jungle-book/en/c13#024` ““What does Two Tails trumpet for?” said the young mule.  “To show that he is not going any nearer to the smoke on the other side. Two Tails is a great coward. T…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.44; first hit: en 1, ru 3, sv 2  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c17#002` ““Oh, yes; sit down in that chair, please,” replied Oz. “You must excuse me for taking your head off, but I shall have to do it in order to put your brains in th…”
- `oz/en/c17#003` “Dorothy looked at him curiously. His head was quite bulged out at the top with brains.  “How do you feel?” she asked.  “I feel wise indeed,” he answered earnest…”
- `oz/en/c17#005` “Then the Tin Woodman went back to his friends, who wished him every joy on account of his good fortune.  The Lion now walked to the Throne Room and knocked at t…”

**jungle-book-030** (multi-hop) Who told Rikki-tikki where Nagaina's eggs were, and where were they hidden?  
recall@10 0.50; first hit: en 1, ru 1, sv 1  
Evidence: “Darzee, the Tailorbird, helped him” · “In the melon bed, on the end nearest the wall”  
Top 3 (en):

- `jungle-book/en/c09#034` ““Bother my white teeth! Have you ever heard where she keeps her eggs?”  “In the melon bed, on the end nearest the wall, where the sun strikes nearly all day. Sh…”
- `jungle-book/en/c09#037` “Darzee’s wife knew better than to do that, for a bird who looks at a snake’s eyes gets so frightened that she cannot move. Darzee’s wife fluttered on, piping so…”
- `jungle-book/en/c09#033` ““Nagaina came to the bathroom sluice and called for Nag,” Darzee went on, “and Nag came out on the end of a stick--the sweeper picked him up on the end of a sti…”

**alice-036** (detail) How deep was the pool of tears?  
recall@10 0.67; first hit: en 1, ru 1, sv 52  
Evidence: “about four inches deep and reaching half down the hall”  
Top 3 (en):

- `alice/en/c02#002` “And she went on planning to herself how she would manage it. “They must go by the carrier,” she thought; “and how funny it’ll seem, sending presents to one’s ow…”
- `alice/en/c02#003` ““You ought to be ashamed of yourself,” said Alice, “a great girl like you,” (she might well say this), “to go on crying in this way! Stop this moment, I tell yo…”
- `alice/en/c02#011` “As she said these words her foot slipped, and in another moment, splash! she was up to her chin in salt water. Her first idea was that she had somehow fallen in…”

### Largest losses of `translate` against `en`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 21, sv 1  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”
- `jungle-book/en/c05#055` “Ever since Akela had been deposed, the Pack had been without a leader, hunting and fighting at their own pleasure. But they answered the call from habit; and so…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.33, baseline 0.44 (−0.11); first hit: en 3, ru 4, sv 3  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c13#021` ““Oh, no, you wouldn’t. You know that as soon as the guns are in position they’ll do all the charging. That’s scientific and neat. But knives--pah!”  The baggage…”
- `jungle-book/en/c13#023` ““And yet,” said Billy, “you dream bad dreams and upset the camp at night. Well, well! Before I’d lie down, not to speak of sitting down, and let a man fire acro…”
- `jungle-book/en/c13#024` ““What does Two Tails trumpet for?” said the young mule.  “To show that he is not going any nearer to the smoke on the other side. Two Tails is a great coward. T…”

### Largest losses of `translate+original` against `en`

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

### Largest losses of `en-dense` against `en`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 15, sv 18  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 11, sv 20  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**alice-009** (fact) Who was on trial in the court of the King and Queen of Hearts, and for what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 11, sv 1  
Evidence: “The Knave of Hearts, he stole those tarts”  
Top 3 (en):

- `alice/en/c11#006` “On this the White Rabbit blew three blasts on the trumpet, and then unrolled the parchment scroll, and read as follows:—  “The Queen of Hearts, she made some ta…”
- `alice/en/c11#001` “Chapter XI. Who Stole the Tarts?  The King and Queen of Hearts were seated on their throne when they arrived, with a great crowd assembled about them—all sorts …”
- `alice/en/c11#013` “The King looked anxiously at the White Rabbit, who said in a low voice, “Your Majesty must cross-examine this witness.”  “Well, if I must, I must,” the King sai…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 7, sv 12  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#020` “Sick and giddy as Mowgli was he could not help enjoying the wild rush, though the glimpses of earth far down below frightened him, and the terrible check and je…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#016` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 2, ru 16, sv 3  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#022` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”
- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 23, sv 25  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.44, baseline 0.67 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#042` “If the beach was good and hard, with a slope behind it for seals to play on, there was always the smoke of a whaler on the horizon, boiling down blubber, and Ko…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 12, ru 10, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 10, ru 12, sv 5  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**oz-045** (multi-hop) Whose life did the Tin Woodman save on the way, and how did she repay the travellers?  
recall@10 0.17, baseline 0.33 (−0.17); first hit: en 25, ru 7, sv 12  
Evidence: “Why, I am a Queen—the Queen of all the Field Mice” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c06#005` “The Tin Woodman gave a sigh of satisfaction and lowered his axe, which he leaned against the tree.  “This is a great comfort,” he said. “I have been holding tha…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”

### Largest losses of `translate-dense` against `en`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 21, sv 17  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 9, sv 11  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#020` “Sick and giddy as Mowgli was he could not help enjoying the wild rush, though the glimpses of earth far down below frightened him, and the terrible check and je…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#016` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.11, baseline 0.44 (−0.33); first hit: en 12, ru 11, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 18, sv 18  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.44, baseline 0.67 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#042` “If the beach was good and hard, with a slope behind it for seals to play on, there was always the smoke of a whaler on the horizon, boiling down blubber, and Ko…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 10, ru 12, sv 10  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.00, baseline 0.22 (−0.22); first hit: en 15, ru 15, sv 15  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c07#009` “So once more the little company set off upon the journey, the Lion walking with stately strides at Dorothy’s side. Toto did not approve of this new comrade at f…”
- `oz/en/c19#007` ““I have,” said the Scarecrow.  “I shall go with Dorothy,” declared the Lion, “for I am tired of your city and long for the woods and the country again. I am rea…”
- `oz/en/c07#008` ““Or send me back to Kansas,” said Dorothy.  “Then, if you don’t mind, I’ll go with you,” said the Lion, “for my life is simply unbearable without a bit of coura…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

### Largest losses of `translate+original-dense` against `en`

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 18, sv 18  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 10, sv 11  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c04#005` “By this time she had found her way into a tidy little room with a table in the window, and on it (as she had hoped) a fan and two or three pairs of tiny white k…”
- `alice/en/c04#006` “It did so indeed, and much sooner than she had expected: before she had drunk half the bottle, she found her head pressing against the ceiling, and had to stoop…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 9, ru 9, sv 11  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#020` “Sick and giddy as Mowgli was he could not help enjoying the wild rush, though the glimpses of earth far down below frightened him, and the terrible check and je…”
- `jungle-book/en/c03#019` “The next thing he remembered was feeling hands on his legs and arms--hard, strong, little hands--and then a swash of branches in his face, and then he was stari…”
- `jungle-book/en/c03#016` “A fresh shower came down on their heads and the two trotted away, taking Mowgli with them. What Baloo had said about the monkeys was perfectly true. They belong…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 10, ru 10, sv 15  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”
- `jungle-book/en/c05#045` ““By the Bull that bought me,” said Mowgli, who was trying to get at the shoulder, “must I stay babbling to an old ape all noon? Here, Akela, this man plagues me…”

**oz-023** (paraphrase) What had happened to the Lion's body while he lived in the green city?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 11, ru 21, sv 22  
Evidence: “I have lost much flesh since I lived there”  
Top 3 (en):

- `oz/en/c12#002` “Even with eyes protected by the green spectacles, Dorothy and her friends were at first dazzled by the brilliancy of the wonderful City. The streets were lined …”
- `oz/en/c12#003` “There were many people—men, women, and children—walking about, and these were all dressed in green clothes and had greenish skins. They looked at Dorothy and he…”
- `oz/en/c16#014` ““But isn’t everything here green?” asked Dorothy.  “No more than in any other city,” replied Oz; “but when you wear green spectacles, why of course everything y…”

**jungle-book-028** (aggregation) Whom did Kotick ask for a safe island before he found one?  
recall@10 0.44, baseline 0.67 (−0.22); first hit: en 1, ru 1, sv 1  
Evidence: ““What’s here?” said a sea lion gruffly” · “suppose you go to Walrus Islet and talk to Sea Vitch” · “Go and ask Sea Cow”  
Top 3 (en):

- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#042` “If the beach was good and hard, with a slope behind it for seals to play on, there was always the smoke of a whaler on the horizon, boiling down blubber, and Ko…”

**jungle-book-029** (aggregation) Which animals of the camp told how they behave in battle?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 12, ru 10, sv 10  
Evidence: “I can see Dick’s lance” · “We go across the level plain, twenty yoke of us” · “It’s Two Tails!” said the troop-horse”  
Top 3 (en):

- `jungle-book/en/c14#001` “Parade Song of the Camp Animals  ELEPHANTS OF THE GUN TEAMS  We lent to Alexander the strength of Hercules, The wisdom of our foreheads, the cunning of our knee…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#006` “Just as I was getting ready to go to sleep I heard a jingle of harness and a grunt, and a mule passed me shaking his wet ears. He belonged to a screw-gun batter…”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.22, baseline 0.44 (−0.22); first hit: en 10, ru 11, sv 5  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c07#007` ““It may be,” said the Lion.  “If you have,” continued the Tin Woodman, “you ought to be glad, for it proves you have a heart. For my part, I have no heart; so I…”
- `oz/en/c12#026` ““Because of all Wizards you are the greatest, and alone have power to grant my request,” answered the Lion.  The Ball of Fire burned fiercely for a time, and th…”
- `oz/en/c11#007` ““That is very strange,” said Dorothy, “but we must try, in some way, to see him, or we shall have made our journey for nothing.”  “Why do you wish to see the te…”

**jungle-book-032** (multi-hop) What did Petersen Sahib say Little Toomai had to see before he could go into the Keddahs, and what was Little Toomai called after he saw it?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 2, sv 1  
Evidence: “Come to me when thou hast seen the elephants dance” · “This little one shall no more be called Little Toomai, but Toomai of the Elephants”  
Top 3 (en):

- `jungle-book/en/c11#027` ““Must I never go there, Sahib?” asked Little Toomai with a big gasp.  “Yes.” Petersen Sahib smiled again. “When thou hast seen the elephants dance. That is the …”
- `jungle-book/en/c11#024` “Big Toomai went up to the clerk with Little Toomai behind him, and Machua Appa, the head tracker, said in an undertone to a friend of his, “There goes one piece…”
- `jungle-book/en/c11#065` “And at last, when the flames died down, and the red light of the logs made the elephants look as though they had been dipped in blood too, Machua Appa, the head…”

**oz-041** (multi-hop) Why must the Winged Monkeys obey whoever owns the Golden Cap?  
recall@10 0.50, baseline 0.67 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “carried him in their arms until they were over the middle of the river, and then dropped him into the water” · “on condition that the Winged Monkeys should ever after do three times the bidding of the owner of the Golden Cap”  
Top 3 (en):

- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c13#011` “There was, in her cupboard, a Golden Cap, with a circle of diamonds and rubies running round it. This Golden Cap had a charm. Whoever owned it could call three …”

### Largest losses of `bm25-translate` against `en`

**alice-019** (paraphrase) Why did the hurrying rabbit fear for his life when he could not find his things?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 94, ru 20, sv 94  
Evidence: “She’ll get me executed, as sure as ferrets are ferrets”  
Top 3 (en):

- `alice/en/c04#002` “Very soon the Rabbit noticed Alice, as she went hunting about, and called out to her in an angry tone, “Why, Mary Ann, what are you doing out here? Run home thi…”
- `alice/en/c04#003` ““He took me for his housemaid,” she said to herself as she ran. “How surprised he’ll be when he finds out who I am! But I’d better take him his fan and gloves—t…”
- `oz/en/c11#001` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 24, ru 43, sv 43  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”
- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `oz/en/c17#005` “Then the Tin Woodman went back to his friends, who wished him every joy on account of his good fortune.  The Lion now walked to the Throne Room and knocked at t…”

**jungle-book-008** (fact) Where were the beaches on which the seals of “The White Seal” gathered every spring?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 45, ru 52, sv 49  
Evidence: “on the Island of St. Paul, away and away in the Bering Sea”  
Top 3 (en):

- `jungle-book/en/c07#066` “Then Kotick dropped his head between his shoulders and shut his eyes proudly. He was not a white seal any more, but red from head to tail. All the same he would…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”
- `jungle-book/en/c07#022` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”

**jungle-book-011** (fact) How did Nag finally die in the bathroom?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “fired both barrels of a shotgun into Nag just behind the hood”  
Top 3 (en):

- `jungle-book/en/c09#025` ““But are you sure that there is anything to be gained by killing the people?” said Nag.  “Everything. When there were no people in the bungalow, did we have any…”
- `jungle-book/en/c09#032` “Without waiting for breakfast, Rikki-tikki ran to the thornbush where Darzee was singing a song of triumph at the top of his voice. The news of Nag’s death was …”
- `jungle-book/en/c09#024` ““That’s Nag or Nagaina,” he said to himself, “and he is crawling into the bath-room sluice. You’re right, Chuchundra; I should have talked to Chua.”  He stole o…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 62, ru —, sv 62  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c01#034` “Bagheera, who had eyes and ears everywhere, knew something of this, and once or twice he told Mowgli in so many words that Shere Khan would kill him some day. M…”
- `jungle-book/en/c05#043` ““What is this folly?” said Buldeo angrily. “To think that thou canst skin a tiger! Where did the buffaloes kill him? It is the Lame Tiger too, and there is a hu…”
- `jungle-book/en/c06#003` “The Song of Mowgli—I, Mowgli, am singing. Let the jungle listen to the things I have done. Shere Khan said he would kill—would kill! At the gates in the twiligh…”

**jungle-book-018** (paraphrase) What lesson did the old elephant's mother teach him while he was still a calf?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 52, ru —, sv 64  
Evidence: “elephants who were afraid always got hurt”  
Top 3 (en):

- `jungle-book/en/c11#024` “Big Toomai went up to the clerk with Little Toomai behind him, and Machua Appa, the head tracker, said in an undertone to a friend of his, “There goes one piece…”
- `jungle-book/en/c11#017` “He did more than wriggle. One night he slid down from the post and slipped in between the elephants and threw up the loose end of a rope, which had dropped, to …”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**jungle-book-027** (aggregation) What did the monkeys do to amuse themselves in the ruined city?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 38, ru 38, sv 38  
Evidence: “They would sit in circles on the hall of the king’s council chamber” · “collect pieces of plaster and old bricks in a corner” · “shake the rose trees and the oranges in sport”  
Top 3 (en):

- `jungle-book/en/c03#048` “That same cloud was being watched by two good friends in the ruined ditch below the city wall, for Bagheera and Kaa, knowing well how dangerous the Monkey-Peopl…”
- `jungle-book/en/c03#040` “In the Cold Lairs the Monkey-People were not thinking of Mowgli’s friends at all. They had brought the boy to the Lost City, and were very much pleased with the…”
- `jungle-book/en/c03#039` ““All one. Let us go on,” and Kaa seemed to pour himself along the ground, finding the shortest road with his steady eyes, and keeping to it.  In the Cold Lairs …”

**oz-006** (fact) How did the travellers get the sleeping Lion out of the poppy field?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 33, ru 33, sv 33  
Evidence: “he soon made a truck out of the limbs of trees” · “each one brought a piece of string in his mouth”  
Top 3 (en):

- `oz/en/c11#001` “Chapter X. The Guardian of the Gate  It was some time before the Cowardly Lion awakened, for he had lain among the poppies a long while, breathing in their dead…”
- `oz/en/c09#012` “So the Lion aroused himself and bounded forward as fast as he could go. In a moment he was out of sight.  “Let us make a chair with our hands and carry her,” sa…”
- `oz/en/c09#013` ““We can do nothing for him,” said the Tin Woodman, sadly; “for he is much too heavy to lift. We must leave him here to sleep on forever, and perhaps he will dre…”

**oz-009** (fact) How did Dorothy destroy the Wicked Witch of the West?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 22, ru 22, sv 22  
Evidence: “she picked up the bucket of water that stood near and dashed it over the Witch”  
Top 3 (en):

- `oz/en/c13#001` “Chapter XII. The Search for the Wicked Witch  The soldier with the green whiskers led them through the streets of the Emerald City until they reached the room w…”
- `oz/en/c16#016` ““One of my greatest fears was the Witches, for while I had no magical powers at all I soon found out that the Witches were really able to do wonderful things. T…”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**oz-010** (fact) What two trades did the Wizard follow before he came to Oz?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “When I grew up I became a ventriloquist” · “I tired of that, and became a balloonist”  
Top 3 (en):

- `oz/en/c12#019` ““I never grant favors without some return,” said Oz; “but this much I will promise. If you will kill for me the Wicked Witch of the West, I will bestow upon you…”
- `oz/en/c12#004` “The Guardian of the Gates led them through the streets until they came to a big building, exactly in the middle of the City, which was the Palace of Oz, the Gre…”
- `oz/en/c12#020` ““Oz has sent for you. Follow me.”  So the Tin Woodman followed him and came to the great Throne Room. He did not know whether he would find Oz a lovely Lady or …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `en` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 269 | 269 | 0 | 0 | 0 | local | 0.0 s |
| `translate` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,087 | 110 | 1,704 | 0 | 0.000256 | 106.2 s |
| `translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 449 | 89 | 360 | 929,532 (23,116 cached) | 15,056 | 0.04039 | 307.7 s |
| `translate+original` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,375 | 1,375 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 452 | 267 | 185 | 892,872 (13,428 cached) | 11,039 | 0.037314 | 155.7 s |
| `en-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,197 | 1,197 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 178 | 178 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,375 | 1,375 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 178 | 178 | 0 | 0 | 0 | local | 0.0 s |
| `bm25-translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 178 | 178 | 0 | 0 | 0 | local | 0.0 s |

## Effective configurations

<details><summary><code>en</code></summary>

```json
{
  "name": "en",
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

<details><summary><code>translate</code></summary>

```json
{
  "name": "translate",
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
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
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

<details><summary><code>translate+original</code></summary>

```json
{
  "name": "translate+original",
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
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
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

<details><summary><code>en-dense</code></summary>

```json
{
  "name": "en-dense",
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

<details><summary><code>translate-dense</code></summary>

```json
{
  "name": "translate-dense",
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
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
      "count": 1,
      "original": false,
      "fusionK": 60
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

<details><summary><code>translate+original-dense</code></summary>

```json
{
  "name": "translate+original-dense",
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
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
      "count": 1,
      "original": true,
      "fusionK": 60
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

<details><summary><code>bm25-translate</code></summary>

```json
{
  "name": "bm25-translate",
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
    "mode": "bm25",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "query": {
      "method": "translate-to-en",
      "profile": "deepseek-flash",
      "prompt": "query-translate-to-en.v1",
      "count": 1,
      "original": false,
      "fusionK": 60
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

- On test, `translate-to-en` is slightly better for ru and sv questions (recall@10 0.89 → 0.93 in both languages, recall@B2000 +0.03 [0.00, +0.06] over all queries; English unchanged), and adding the original question gives the same. Dev (at its ceiling) showed no gain: like multi-query in EXP-09 this is a candidate for I13, not a default (tune on dev).
- Without the reranker the gain is larger at recall@10 (ru 0.83 → 0.88, sv 0.83 → 0.87) and none at MRR.
- The answers do not change with it (see answers-test). Cost: +0.6–1.4 s per ru/sv query.
