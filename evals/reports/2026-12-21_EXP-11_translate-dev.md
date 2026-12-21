# EXP-11 — translate-dev

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Matching | span: a chunk covers a quote when it holds at least half of its characters |
| Baseline | `en` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `en` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.7 s | 11 / 14 ms |
| `translate` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.1 s | 1268 / 3239 ms |
| `translate-hybrid` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 752 / 1974 ms |
| `translate+original` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 +original; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 625 / 1115 ms |
| `en-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.6 s | 1.29 / 1.75 ms |
| `translate-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.83 / 2.89 ms |
| `translate-hybrid-dense` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.91 / 2.96 ms |
| `translate+original-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 +original | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.79 / 2.74 ms |
| `bm25` | bm25 (bm25 k1 1.2, b 0.75) | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.07 / 0.18 ms |
| `bm25-translate` | bm25 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.34 / 0.85 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `en` | **0.92 [0.86, 0.97]** | 0.95 [0.90, 0.98] | 0.92 [0.84, 0.97] | 0.91 [0.85, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.85, 0.96] | 2,129 |
| `translate` | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.92 [0.84, 0.98] | 0.90 [0.83, 0.96] | 0.94 [0.88, 0.99] | **0.92 [0.85, 0.97]** | 2,132 |
| `translate-hybrid` | 0.85 [0.76, 0.92] | 0.88 [0.80, 0.95] | 0.85 [0.75, 0.94] | 0.84 [0.75, 0.92] | 0.88 [0.80, 0.95] | 0.86 [0.78, 0.94] | 2,141 |
| `translate+original` | 0.92 [0.85, 0.97] | **0.95 [0.89, 0.99]** | **0.93 [0.85, 0.98]** | **0.91 [0.84, 0.96]** | **0.95 [0.88, 0.99]** | 0.91 [0.85, 0.96] | 2,142 |
| `en-dense` | 0.81 [0.72, 0.89] | 0.91 [0.84, 0.96] | 0.87 [0.79, 0.95] | 0.80 [0.72, 0.88] | 0.89 [0.82, 0.96] | 0.71 [0.63, 0.80] | 2,101 |
| `translate-dense` | 0.82 [0.73, 0.90] | 0.90 [0.83, 0.96] | 0.86 [0.77, 0.94] | 0.83 [0.74, 0.91] | 0.90 [0.83, 0.96] | 0.73 [0.64, 0.82] | 2,117 |
| `translate-hybrid-dense` | 0.76 [0.66, 0.85] | 0.81 [0.71, 0.89] | 0.75 [0.63, 0.85] | 0.69 [0.57, 0.79] | 0.80 [0.70, 0.89] | 0.65 [0.56, 0.74] | 2,144 |
| `translate+original-dense` | 0.82 [0.74, 0.90] | 0.91 [0.85, 0.97] | 0.88 [0.79, 0.95] | 0.82 [0.73, 0.89] | 0.91 [0.84, 0.97] | 0.72 [0.64, 0.81] | 2,119 |
| `bm25` | 0.26 [0.20, 0.31] | 0.30 [0.25, 0.35] | 0.28 [0.22, 0.34] | 0.25 [0.20, 0.30] | 0.29 [0.24, 0.35] | 0.20 [0.16, 0.25] | 1,204 |
| `bm25-translate` | 0.63 [0.51, 0.73] | 0.73 [0.62, 0.82] | 0.68 [0.56, 0.78] | 0.61 [0.49, 0.71] | 0.72 [0.60, 0.81] | 0.54 [0.44, 0.65] | 2,143 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.77 | 0.89 | 0.92 | 0.95 | 0.97 | 0.67 | 0.84 | 0.87 | 0.92 | 0.95 | 0.84 | 0.91 | 0.93 | 0.94 | 0.96 | 0.97 | 0.91 | 216 | 640 | 1,059 | 2,129 | 4,224 | 0.009 |
| `translate` | 0.78 | 0.89 | 0.91 | 0.95 | 0.96 | 0.68 | 0.84 | 0.88 | 0.92 | 0.95 | 0.86 | 0.90 | 0.92 | 0.94 | 0.95 | 0.96 | 0.92 | 216 | 639 | 1,059 | 2,132 | 4,232 | 0.009 |
| `translate-hybrid` | 0.73 | 0.82 | 0.85 | 0.88 | 0.89 | 0.64 | 0.76 | 0.81 | 0.85 | 0.85 | 0.81 | 0.84 | 0.87 | 0.88 | 0.88 | 0.89 | 0.86 | 216 | 648 | 1,062 | 2,141 | 4,269 | 0.008 |
| `translate+original` | 0.77 | 0.88 | 0.92 | 0.95 | 0.96 | 0.67 | 0.83 | 0.88 | 0.93 | 0.95 | 0.84 | 0.91 | 0.93 | 0.95 | 0.95 | 0.96 | 0.91 | 216 | 641 | 1,058 | 2,142 | 4,227 | 0.009 |
| `en-dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |
| `translate-dense` | 0.53 | 0.73 | 0.82 | 0.90 | 0.96 | 0.44 | 0.64 | 0.76 | 0.86 | 0.95 | 0.65 | 0.83 | 0.85 | 0.90 | 0.95 | 0.96 | 0.73 | 208 | 633 | 1,045 | 2,117 | 4,232 | 0.008 |
| `translate-hybrid-dense` | 0.43 | 0.65 | 0.76 | 0.81 | 0.89 | 0.36 | 0.56 | 0.69 | 0.75 | 0.85 | 0.61 | 0.69 | 0.79 | 0.80 | 0.83 | 0.87 | 0.65 | 214 | 640 | 1,062 | 2,144 | 4,269 | 0.007 |
| `translate+original-dense` | 0.52 | 0.73 | 0.82 | 0.91 | 0.96 | 0.45 | 0.65 | 0.76 | 0.88 | 0.95 | 0.66 | 0.82 | 0.87 | 0.91 | 0.95 | 0.96 | 0.72 | 208 | 634 | 1,057 | 2,119 | 4,227 | 0.008 |
| `bm25` | 0.13 | 0.22 | 0.26 | 0.30 | 0.32 | 0.12 | 0.20 | 0.24 | 0.28 | 0.30 | 0.18 | 0.25 | 0.27 | 0.29 | 0.30 | 0.32 | 0.20 | 127 | 370 | 605 | 1,204 | 2,358 | 0.003 |
| `bm25-translate` | 0.36 | 0.57 | 0.63 | 0.73 | 0.79 | 0.32 | 0.50 | 0.56 | 0.68 | 0.73 | 0.49 | 0.61 | 0.67 | 0.72 | 0.74 | 0.79 | 0.54 | 217 | 639 | 1,069 | 2,143 | 4,270 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.84 | 0.91 | 0.93 | 0.94 | **0.96** | **0.97** | ≈ 10 |
| `translate` | **0.86** | 0.90 | 0.92 | 0.94 | 0.95 | 0.96 | ≈ 10 |
| `translate-hybrid` | 0.81 | 0.84 | 0.87 | 0.88 | 0.88 | 0.89 | ≈ 10 |
| `translate+original` | 0.84 | **0.91** | **0.93** | **0.95** | 0.95 | 0.96 | ≈ 10 |
| `en-dense` | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | ≈ 10 |
| `translate-dense` | 0.65 | 0.83 | 0.85 | 0.90 | 0.95 | 0.96 | ≈ 10 |
| `translate-hybrid-dense` | 0.61 | 0.69 | 0.79 | 0.80 | 0.83 | 0.87 | ≈ 10 |
| `translate+original-dense` | 0.66 | 0.82 | 0.87 | 0.91 | 0.95 | 0.96 | ≈ 10 |
| `bm25` | 0.18 | 0.25 | 0.27 | 0.29 | 0.30 | 0.32 | ≈ 10 |
| `bm25-translate` | 0.49 | 0.61 | 0.67 | 0.72 | 0.74 | 0.79 | ≈ 10 |

## Paired comparison with `en`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `translate` | -0.01 [-0.02, +0.01] no difference | 0.00 [-0.02, +0.02] no difference | +0.01 [-0.01, +0.02] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.01, +0.02] no difference |
| `translate-hybrid` | -0.07 [-0.15, -0.01] worse | -0.07 [-0.14, -0.01] worse | -0.07 [-0.14, -0.01] worse | -0.07 [-0.14, -0.01] worse | -0.06 [-0.14, -0.01] worse | -0.05 [-0.12, 0.00] no difference |
| `translate+original` | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.02, +0.02] no difference | +0.01 [-0.01, +0.04] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.02, +0.02] no difference | 0.00 [-0.01, 0.00] no difference |
| `en-dense` | -0.11 [-0.19, -0.05] worse | -0.04 [-0.07, -0.01] worse | -0.04 [-0.08, -0.01] worse | -0.11 [-0.17, -0.05] worse | -0.05 [-0.10, -0.01] worse | -0.20 [-0.28, -0.13] worse |
| `translate-dense` | -0.10 [-0.18, -0.04] worse | -0.04 [-0.09, -0.01] worse | -0.05 [-0.11, -0.01] worse | -0.08 [-0.14, -0.02] worse | -0.04 [-0.09, 0.00] worse | -0.18 [-0.26, -0.10] worse |
| `translate-hybrid-dense` | -0.16 [-0.26, -0.08] worse | -0.14 [-0.23, -0.07] worse | -0.17 [-0.27, -0.08] worse | -0.22 [-0.32, -0.14] worse | -0.15 [-0.24, -0.07] worse | -0.27 [-0.36, -0.18] worse |
| `translate+original-dense` | -0.10 [-0.17, -0.04] worse | -0.03 [-0.07, -0.01] worse | -0.04 [-0.07, -0.01] worse | -0.09 [-0.16, -0.04] worse | -0.03 [-0.07, -0.01] worse | -0.19 [-0.27, -0.11] worse |
| `bm25` | -0.66 [-0.73, -0.60] worse | -0.65 [-0.71, -0.59] worse | -0.64 [-0.71, -0.57] worse | -0.66 [-0.72, -0.59] worse | -0.65 [-0.71, -0.59] worse | -0.71 [-0.77, -0.64] worse |
| `bm25-translate` | -0.29 [-0.41, -0.19] worse | -0.22 [-0.32, -0.12] worse | -0.24 [-0.36, -0.14] worse | -0.30 [-0.42, -0.20] worse | -0.23 [-0.33, -0.14] worse | -0.37 [-0.47, -0.27] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `en` | en | 0.93 [0.86, 0.97] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `en` | ru | 0.91 [0.84, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.91 [0.84, 0.96] | 0.94 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `en` | sv | 0.92 [0.86, 0.97] | 0.95 [0.89, 0.99] | 0.91 [0.84, 0.96] | 0.90 [0.82, 0.96] | 0.94 [0.89, 0.98] | 0.91 [0.84, 0.97] |
| `translate` | en | 0.93 [0.86, 0.97] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `translate` | ru | 0.92 [0.85, 0.97] | 0.95 [0.88, 1.00] | 0.93 [0.85, 0.98] | 0.91 [0.84, 0.97] | 0.94 [0.88, 0.99] | 0.93 [0.87, 0.98] |
| `translate` | sv | 0.90 [0.82, 0.96] | 0.95 [0.89, 0.99] | 0.91 [0.82, 0.98] | 0.89 [0.81, 0.95] | 0.94 [0.88, 0.99] | 0.90 [0.83, 0.96] |
| `translate-hybrid` | en | 0.85 [0.76, 0.94] | 0.88 [0.80, 0.95] | 0.85 [0.75, 0.95] | 0.85 [0.76, 0.94] | 0.88 [0.80, 0.95] | 0.87 [0.78, 0.95] |
| `translate-hybrid` | ru | 0.85 [0.76, 0.94] | 0.89 [0.80, 0.96] | 0.85 [0.75, 0.95] | 0.85 [0.76, 0.94] | 0.89 [0.80, 0.96] | 0.86 [0.77, 0.94] |
| `translate-hybrid` | sv | 0.83 [0.74, 0.91] | 0.87 [0.78, 0.95] | 0.84 [0.73, 0.93] | 0.81 [0.72, 0.90] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] |
| `translate+original` | en | 0.93 [0.86, 0.97] | 0.95 [0.88, 0.99] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.95 [0.88, 0.99] | 0.91 [0.84, 0.97] |
| `translate+original` | ru | 0.91 [0.85, 0.97] | 0.95 [0.88, 1.00] | 0.93 [0.85, 0.98] | 0.91 [0.85, 0.97] | 0.94 [0.88, 0.99] | 0.91 [0.85, 0.97] |
| `translate+original` | sv | 0.92 [0.85, 0.97] | 0.95 [0.90, 1.00] | 0.93 [0.85, 0.98] | 0.90 [0.82, 0.96] | 0.95 [0.89, 1.00] | 0.91 [0.84, 0.97] |
| `en-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `en-dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `en-dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `translate-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `translate-dense` | ru | 0.84 [0.75, 0.92] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.84 [0.75, 0.92] | 0.90 [0.82, 0.96] | 0.75 [0.66, 0.84] |
| `translate-dense` | sv | 0.78 [0.68, 0.88] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.80 [0.69, 0.89] | 0.89 [0.81, 0.95] | 0.72 [0.62, 0.81] |
| `translate-hybrid-dense` | en | 0.77 [0.66, 0.86] | 0.80 [0.70, 0.89] | 0.73 [0.60, 0.84] | 0.70 [0.58, 0.80] | 0.79 [0.70, 0.88] | 0.64 [0.54, 0.74] |
| `translate-hybrid-dense` | ru | 0.78 [0.67, 0.87] | 0.83 [0.74, 0.91] | 0.78 [0.67, 0.89] | 0.72 [0.61, 0.81] | 0.80 [0.70, 0.89] | 0.66 [0.57, 0.76] |
| `translate-hybrid-dense` | sv | 0.73 [0.61, 0.83] | 0.80 [0.70, 0.89] | 0.73 [0.60, 0.84] | 0.64 [0.52, 0.76] | 0.79 [0.68, 0.88] | 0.64 [0.55, 0.74] |
| `translate+original-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `translate+original-dense` | ru | 0.85 [0.77, 0.93] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.74 [0.65, 0.83] |
| `translate+original-dense` | sv | 0.79 [0.69, 0.88] | 0.90 [0.83, 0.97] | 0.87 [0.78, 0.95] | 0.78 [0.68, 0.88] | 0.90 [0.82, 0.96] | 0.69 [0.60, 0.78] |
| `bm25` | en | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.74] | 0.73 [0.61, 0.82] | 0.53 [0.42, 0.64] |
| `bm25` | ru | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | sv | 0.13 [0.05, 0.22] | 0.15 [0.07, 0.25] | 0.15 [0.05, 0.24] | 0.13 [0.05, 0.22] | 0.15 [0.07, 0.25] | 0.08 [0.03, 0.14] |
| `bm25-translate` | en | 0.64 [0.52, 0.75] | 0.74 [0.63, 0.84] | 0.69 [0.56, 0.80] | 0.62 [0.50, 0.74] | 0.73 [0.61, 0.82] | 0.53 [0.42, 0.64] |
| `bm25-translate` | ru | 0.65 [0.53, 0.75] | 0.72 [0.61, 0.83] | 0.67 [0.55, 0.78] | 0.62 [0.50, 0.73] | 0.71 [0.59, 0.81] | 0.59 [0.48, 0.69] |
| `bm25-translate` | sv | 0.60 [0.48, 0.71] | 0.73 [0.62, 0.82] | 0.67 [0.55, 0.78] | 0.58 [0.47, 0.69] | 0.71 [0.60, 0.81] | 0.51 [0.41, 0.62] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.62, 0.97] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.60, 0.97] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.87 [0.63, 1.00] | 0.57 [0.30, 0.82] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.82 [0.60, 0.97] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.55, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.73 [0.47, 1.00] | 0.49 [0.29, 0.72] | 0.86 [0.69, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.73 [0.49, 0.93] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.37 [0.28, 0.45] | 0.23 [0.13, 0.33] | 0.14 [0.06, 0.22] | 0.44 [0.25, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `bm25-translate` | 0.90 [0.75, 1.00] | 0.67 [0.40, 0.93] | 0.39 [0.16, 0.65] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.37, 0.90] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.70 [0.40, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.87 [0.63, 1.00] | 0.40 [0.10, 0.70] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.70 [0.40, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.73 [0.47, 1.00] | 0.23 [0.00, 0.53] | 0.72 [0.39, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.60 [0.30, 0.87] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `bm25` | 0.37 [0.28, 0.45] | 0.23 [0.13, 0.33] | 0.07 [0.00, 0.17] | 0.39 [0.17, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `bm25-translate` | 0.90 [0.75, 1.00] | 0.67 [0.40, 0.93] | 0.23 [0.00, 0.53] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.55 [0.30, 0.80] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.49 [0.28, 0.71] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `bm25-translate` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.38 [0.16, 0.64] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.58, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.58 [0.30, 0.83] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.58, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.70 [0.48, 0.90] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.50 [0.28, 0.75] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25-translate` | 0.90 [0.75, 1.00] | 0.60 [0.30, 0.90] | 0.42 [0.17, 0.69] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.81 [0.65, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.80 [0.50, 1.00] | 0.58 [0.30, 0.83] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.85 [0.65, 0.98] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.78 [0.59, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.49 [0.28, 0.71] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.73 [0.48, 0.95] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.20 [0.05, 0.40] | 0.00 [0.00, 0.00] | 0.03 [0.00, 0.08] | 0.50 [0.17, 0.83] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `bm25-translate` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.36 [0.13, 0.63] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.74 [0.52, 0.93] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.72 [0.50, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.48, 0.93] | 0.81 [0.64, 0.94] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.87 [0.63, 1.00] | 0.54 [0.29, 0.79] | 0.89 [0.72, 1.00] | 1.00 [1.00, 1.00] | 0.61 [0.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.73 [0.50, 0.93] | 0.86 [0.75, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `en-dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.80 [0.57, 1.00] | 0.52 [0.27, 0.75] | 0.83 [0.72, 0.94] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.82 [0.63, 0.97] | 0.70 [0.40, 1.00] | 0.37 [0.18, 0.58] | 0.69 [0.56, 0.83] | 1.00 [1.00, 1.00] | 0.17 [0.00, 0.50] |
| `translate+original-dense` | 0.92 [0.82, 1.00] | 0.83 [0.63, 1.00] | 0.49 [0.26, 0.72] | 0.81 [0.69, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.31 [0.21, 0.40] | 0.23 [0.13, 0.33] | 0.09 [0.02, 0.18] | 0.33 [0.22, 0.47] | 0.33 [0.17, 0.50] | 0.11 [0.00, 0.33] |
| `bm25-translate` | 0.74 [0.54, 0.92] | 0.67 [0.40, 0.93] | 0.28 [0.09, 0.50] | 0.50 [0.31, 0.64] | 0.83 [0.50, 1.00] | 0.33 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `en` | 0.97 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.60, 0.96] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `translate` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.79 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] |
| `translate-hybrid` | 0.95 [0.85, 1.00] | 0.87 [0.63, 1.00] | 0.57 [0.30, 0.82] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate+original` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.80 [0.55, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.73 [0.52, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.46 [0.25, 0.68] | 0.86 [0.69, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `translate+original-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.49, 0.93] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bm25` | 0.36 [0.28, 0.43] | 0.23 [0.13, 0.33] | 0.13 [0.06, 0.20] | 0.44 [0.25, 0.61] | 0.39 [0.33, 0.50] | 0.11 [0.00, 0.33] |
| `bm25-translate` | 0.88 [0.73, 1.00] | 0.67 [0.40, 0.93] | 0.35 [0.15, 0.57] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `en` | 0.97 [0.92, 1.00] | 0.98 [0.94, 1.00] | 0.88 [0.74, 0.99] |
| `translate` | 0.97 [0.90, 1.00] | 0.98 [0.94, 1.00] | 0.88 [0.71, 1.00] |
| `translate-hybrid` | 0.88 [0.74, 1.00] | 0.98 [0.94, 1.00] | 0.77 [0.57, 0.95] |
| `translate+original` | 0.98 [0.93, 1.00] | 0.98 [0.94, 1.00] | 0.88 [0.71, 1.00] |
| `en-dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `translate-dense` | 0.88 [0.74, 0.99] | 0.98 [0.94, 1.00] | 0.85 [0.72, 0.97] |
| `translate-hybrid-dense` | 0.83 [0.68, 0.95] | 0.91 [0.76, 1.00] | 0.69 [0.49, 0.86] |
| `translate+original-dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.85 [0.69, 0.98] |
| `bm25` | 0.29 [0.23, 0.34] | 0.36 [0.28, 0.44] | 0.25 [0.13, 0.38] |
| `bm25-translate` | 0.78 [0.63, 0.91] | 0.90 [0.74, 1.00] | 0.50 [0.26, 0.74] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `en` | 0.93 [0.84, 1.00] | 0.95 [0.86, 1.00] | 0.84 [0.71, 0.96] |
| `translate` | 0.93 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.80 [0.65, 0.96] |
| `translate-hybrid` | 0.87 [0.72, 0.98] | 0.91 [0.76, 1.00] | 0.75 [0.55, 0.92] |
| `translate+original` | 0.93 [0.84, 1.00] | 0.97 [0.90, 1.00] | 0.82 [0.66, 0.96] |
| `en-dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `translate-dense` | 0.82 [0.63, 0.95] | 0.95 [0.88, 1.00] | 0.73 [0.55, 0.88] |
| `translate-hybrid-dense` | 0.69 [0.50, 0.84] | 0.86 [0.71, 0.98] | 0.51 [0.28, 0.74] |
| `translate+original-dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.73 [0.57, 0.87] |
| `bm25` | 0.23 [0.16, 0.31] | 0.32 [0.24, 0.39] | 0.21 [0.09, 0.33] |
| `bm25-translate` | 0.63 [0.44, 0.80] | 0.76 [0.58, 0.92] | 0.42 [0.21, 0.65] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `en` | 0.97 [0.92, 1.00] | 0.97 [0.91, 1.00] | 0.88 [0.74, 0.99] |
| `translate` | 0.97 [0.90, 1.00] | 0.97 [0.90, 1.00] | 0.88 [0.71, 1.00] |
| `translate-hybrid` | 0.88 [0.74, 1.00] | 0.98 [0.94, 1.00] | 0.77 [0.57, 0.95] |
| `translate+original` | 0.98 [0.93, 1.00] | 0.97 [0.91, 1.00] | 0.88 [0.71, 1.00] |
| `en-dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `translate-dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.85 [0.72, 0.97] |
| `translate-hybrid-dense` | 0.82 [0.67, 0.94] | 0.90 [0.74, 1.00] | 0.67 [0.47, 0.85] |
| `translate+original-dense` | 0.90 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.85 [0.69, 0.98] |
| `bm25` | 0.28 [0.22, 0.34] | 0.36 [0.28, 0.44] | 0.25 [0.13, 0.38] |
| `bm25-translate` | 0.76 [0.61, 0.89] | 0.88 [0.73, 1.00] | 0.50 [0.26, 0.74] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | bm25 | fusion | rerank | transform | total |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 1.40 / 2.60 | 6.60 / 7.77 | — | — | 2.77 / 4.23 | — | 11 / 14 |
| `translate` | 0.83 / 1048 | 0.82 / 1.11 | — | — | 599 / 1291 | 447 / 1168 | 1268 / 3239 |
| `translate-hybrid` | 0.50 / 1.46 | 0.74 / 0.90 | 0.16 / 0.23 | 0.10 / 0.17 | 749 / 1972 | 0.81 / 2.82 | 752 / 1974 |
| `translate+original` | 0.55 / 0.91 | 0.79 / 0.93 | — | — | 622 / 1113 | 0.63 / 1.15 | 625 / 1115 |
| `en-dense` | 0.54 / 0.84 | 0.74 / 0.91 | — | — | — | — | 1.29 / 1.75 |
| `translate-dense` | 0.44 / 0.83 | 0.74 / 0.84 | — | — | — | 0.68 / 1.27 | 1.83 / 2.89 |
| `translate-hybrid-dense` | 0.41 / 0.86 | 0.70 / 0.84 | 0.14 / 0.20 | 0.09 / 0.11 | — | 0.61 / 1.20 | 1.91 / 2.96 |
| `translate+original-dense` | 0.47 / 0.79 | 0.74 / 0.90 | — | — | — | 0.70 / 1.15 | 1.79 / 2.74 |
| `bm25` | — | 0.07 / 0.18 | — | — | — | — | 0.07 / 0.18 |
| `bm25-translate` | — | 0.10 / 0.17 | — | — | — | 0.26 / 0.66 | 0.34 / 0.85 |

## Failures

### Worst questions of `en`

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

### Largest losses of `translate` against `en`

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 39, ru 59, sv 39  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 11, ru 17, sv 11  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#042` “Nagaina spun clear round, forgetting everything for the sake of the one egg. Rikki-tikki saw Teddy’s father shoot out a big hand, catch Teddy by the shoulder, a…”
- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.50, baseline 0.58 (−0.08); first hit: en 3, ru 7, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”

### Largest losses of `translate-hybrid` against `en`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 26, ru 29, sv 26  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”
- `oz/en/c03#010` “Dorothy was going to ask another question, but just then the Munchkins, who had been standing silently by, gave a loud shout and pointed to the corner of the ho…”
- `oz/en/c13#022` “Dorothy’s life became very sad as she grew to understand that it would be harder than ever to get back to Kansas and Aunt Em again. Sometimes she would cry bitt…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 25, ru 24, sv 24  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c12#019` ““I never grant favors without some return,” said Oz; “but this much I will promise. If you will kill for me the Wicked Witch of the West, I will bestow upon you…”
- `oz/en/c12#024` “So the Tin Woodman was forced to return sorrowfully to his friends and tell them of the terrible Beast he had seen. They all wondered greatly at the many forms …”
- `oz/en/c12#012` “She opened a little door and Dorothy walked boldly through and found herself in a wonderful place. It was a big, round room with a high arched roof, and the wal…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 36, ru 36, sv 34  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#006` ““Softly! What dost thou know of softness, old Iron-feet?” Bagheera grunted. “His face is all bruised today by thy--softness. Ugh.”  “Better he should be bruised…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#008` ““Good. Now for the birds.”  Mowgli repeated, with the Kite’s whistle at the end of the sentence.  “Now for the Snake-People,” said Bagheera.  The answer was a p…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”
- `jungle-book/en/c01#039` ““There is no one in the jungle that knows that I, Bagheera, carry that mark--the mark of the collar; and yet, Little Brother, I was born among men, and it was a…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 39  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#007` “Sea Catch had just finished his forty-fifth fight one spring when Matkah, his soft, sleek, gentle-eyed wife, came up out of the sea, and he caught her by the sc…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 52, ru —, sv 52  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 13, ru 14, sv 16  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#019` “Teddy shouted to the house: “Oh, look here! Our mongoose is killing a snake.” And Rikki-tikki heard a scream from Teddy’s mother. His father ran out with a stic…”
- `jungle-book/en/c09#018` “Rikki-tikki’s eyes grew red again, and he danced up to Karait with the peculiar rocking, swaying motion that he had inherited from his family. It looks very fun…”
- `jungle-book/en/c09#026` “Rikki-tikki tingled all over with rage and hatred at this, and then Nag’s head came through the sluice, and his five feet of cold body followed it. Angry as he …”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.50, baseline 0.58 (−0.08); first hit: en 2, ru 2, sv 2  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”

### Largest losses of `translate+original` against `en`

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 39, ru 57, sv 24  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”
- `jungle-book/en/c07#046` “And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, black or…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 11, ru 14, sv 16  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#042` “Nagaina spun clear round, forgetting everything for the sake of the one egg. Rikki-tikki saw Teddy’s father shoot out a big hand, catch Teddy by the shoulder, a…”
- `jungle-book/en/c09#043` “Nagaina saw that she had lost her chance of killing Teddy, and the egg lay between Rikki-tikki’s paws. “Give me the egg, Rikki-tikki. Give me the last of my egg…”
- `jungle-book/en/c09#044` “Rikki-tikki was bounding all round Nagaina, keeping just out of reach of her stroke, his little eyes like hot coals. Nagaina gathered herself together and flung…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.50, baseline 0.58 (−0.08); first hit: en 3, ru 3, sv 3  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#001` “Chapter XXII. The Country of the Quadlings  The four travelers passed through the rest of the forest in safety, and when they came out from its gloom saw before…”
- `oz/en/c20#005` “In the morning they traveled on until they came to a thick wood. There was no way of going around it, for it seemed to extend to the right and left as far as th…”

### Largest losses of `en-dense` against `en`

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.58 (−0.58); first hit: en 18, ru 14, sv 13  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 12, ru 10, sv 10  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 3, ru 2, sv 2  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 39, ru 63, sv 17  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 4  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 2, sv 2  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

### Largest losses of `translate-dense` against `en`

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12, ru 11, sv 12  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.08, baseline 0.58 (−0.50); first hit: en 18, ru 13, sv 10  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 3, ru 3, sv 3  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 39, ru 59, sv 39  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 3  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.83, baseline 1.00 (−0.17); first hit: en 1, ru 1, sv 1  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

### Largest losses of `translate-hybrid-dense` against `en`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 17, ru 17, sv 17  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `jungle-book/en/c13#048` “Then I heard an old grizzled, long-haired Central Asian chief, who had come down with the Amir, asking questions of a native officer.  “Now,” said he, “in what …”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 20, ru 12, sv 39  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#005` “Yet Sea Catch never chased a beaten seal, for that was against the Rules of the Beach. He only wanted room by the sea for his nursery. But as there were forty o…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 26, ru 29, sv 26  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 25, ru 24, sv 24  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c11#011` “When he saw Dorothy and her companions the man asked, “What do you wish in the Emerald City?”  “We came here to see the Great Oz,” said Dorothy.  The man was so…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 36, ru 36, sv 34  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 20, ru 10, sv 18  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 4, ru 5, sv 4  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c06#001` “Mowgli’s Song  THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.25, baseline 0.58 (−0.33); first hit: en 6, ru 4, sv 9  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 1  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

### Largest losses of `translate+original-dense` against `en`

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.00, baseline 0.58 (−0.58); first hit: en 18, ru 12, sv 13  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#006` ““The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda is a beautiful woman, who knows how to keep young in…”
- `oz/en/c23#006` ““How far is it to the Castle of Glinda?” asked the child.  “It is not a great way,” answered the farmer’s wife. “Take the road to the South and you will soon re…”
- `oz/en/c19#005` ““Let us call in the soldier with the green whiskers,” he said, “and ask his advice.”  So the soldier was summoned and entered the Throne Room timidly, for while…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 12, ru 9, sv 10  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c02#008` “Toto did not like it. He ran about the room, now here, now there, barking loudly; but Dorothy sat quite still on the floor and waited to see what would happen. …”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**oz-060** (cross-book) In which story is a girl's house carried away by a cyclone, and where does it land?  
recall@10 0.50, baseline 0.83 (−0.33); first hit: en 3, ru 3, sv 3  
Evidence: “The north and south winds met where the house stood” · “You are welcome, most noble Sorceress, to the land of the Munchkins”  
Top 3 (en):

- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”
- `oz/en/c02#006` ““There’s a cyclone coming, Em,” he called to his wife. “I’ll go look after the stock.” Then he ran toward the sheds where the cows and horses were kept.  Aunt E…”
- `oz/en/c02#007` “The house whirled around two or three times and rose slowly through the air. Dorothy felt as if she were going up in a balloon.  The north and south winds met w…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 39, ru 57, sv 24  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#011` “Kotick, Matkah’s baby, was born in the middle of that confusion, and he was all head and shoulders, with pale, watery blue eyes, as tiny seals must be, but ther…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.67, baseline 0.83 (−0.17); first hit: en 2, ru 2, sv 4  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c03#004` “So Baloo, the Teacher of the Law, taught him the Wood and Water Laws: how to tell a rotten branch from a sound one; how to speak politely to the wild bees when …”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

### Largest losses of `bm25` against `en`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru —, sv 49  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 87, ru —, sv —  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#004` “I knew who “they” were, so I put on my boots and waterproof and scuttled out into the slush. Little Vixen, my fox terrier, went out through the other side; and …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 35, ru —, sv —  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#040` ““What you must do,” said old Sea Catch, after he had heard his son’s adventures, “is to grow up and be a big seal like your father, and have a nursery on the be…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 16, ru —, sv —  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#047` ““Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the end of it. Art thou not afraid?”  “No. Why should…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru —, sv —  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `oz/en/c01#001` “Introduction  Folklore, legends, myths and fairy tales have followed childhood through the ages, for every healthy youngster has a wholesome and instinctive lov…”
- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv 23  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv 34  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 70, ru —, sv 55  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c01#035` ““As many times as there are nuts on that palm,” said Mowgli, who, naturally, could not count. “What of it? I am sleepy, Bagheera, and Shere Khan is all long tai…”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 1, ru —, sv 22  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#053` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

### Largest losses of `bm25-translate` against `en`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 16, sv 20  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#063` ““Pah! Singed jungle cat--go now! But remember when next I come to the Council Rock, as a man should come, it will be with Shere Khan’s hide on my head. For the …”
- `jungle-book/en/c05#040` ““Quick, Akela! Break them up. Scatter them, or they will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, sof…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 87, ru 21, sv 73  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#004` “I knew who “they” were, so I put on my boots and waterproof and scuttled out into the slush. Little Vixen, my fox terrier, went out through the other side; and …”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 35, ru 60, sv 65  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#040` ““What you must do,” said old Sea Catch, after he had heard his son’s adventures, “is to grow up and be a big seal like your father, and have a nursery on the be…”
- `jungle-book/en/c07#039` “Kotick swam back to Novastoshnah, leaving the gulls to scream. There he found that no one sympathized with him in his little attempt to discover a quiet place f…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 16, ru 22, sv 16  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#048` “All that day Mowgli sat in the cave tending his fire pot and dipping dry branches into it to see how they looked. He found a branch that satisfied him, and in t…”
- `jungle-book/en/c01#047` ““Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the end of it. Art thou not afraid?”  “No. Why should…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 42, ru 42, sv 42  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `oz/en/c01#001` “Introduction  Folklore, legends, myths and fairy tales have followed childhood through the ages, for every healthy youngster has a wholesome and instinctive lov…”
- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru —, sv —  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c13#021` “The girl had to work hard during the day, and often the Witch threatened to beat her with the same old umbrella she always carried in her hand. But, in truth, s…”
- `oz/en/c15#012` ““The princess was angry, and she knew, of course, who did it. She had all the Winged Monkeys brought before her, and she said at first that their wings should b…”
- `oz/en/c13#020` “The reason the Lion did not have to do as the Witch wished was that every night, while the woman was asleep, Dorothy carried him food from the cupboard. After h…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en —, ru 61, sv 61  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 70, ru 70, sv 71  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c01#035` ““As many times as there are nuts on that palm,” said Mowgli, who, naturally, could not count. “What of it? I am sleepy, Bagheera, and Shere Khan is all long tai…”
- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 1  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#052` “The sea cows went on schlooping and grazing and chumping in the weed, and Kotick asked them questions in every language that he had picked up in his travels; an…”
- `jungle-book/en/c07#053` “By daylight Kotick’s mane was standing on end and his temper was gone where the dead crabs go. Then the Sea Cow began to travel northward very slowly, stopping …”
- `jungle-book/en/c07#034` ““Isn’t there any such island?” began Kotick.  “I’ve followed the poltoos [the halibut] for twenty years, and I can’t say I’ve found it yet. But look here--you s…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `en` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 183 | 183 | 0 | 0 | 0 | local | 0.0 s |
| `translate` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,044 | 69 | 1,106 | 0 | 0.000166 | 46.2 s |
| `translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 306 | 70 | 236 | 587,366 (7,352 cached) | 9,761 | 0.025835 | 174.2 s |
| `translate-hybrid` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `translate-hybrid` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 309 | 122 | 187 | 919,193 (2,916 cached) | 11,540 | 0.038785 | 164.5 s |
| `translate+original` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,235 | 1,235 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 308 | 183 | 125 | 605,498 (3,840 cached) | 7,612 | 0.025504 | 97.3 s |
| `en-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |
| `translate-hybrid-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `translate-hybrid-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,235 | 1,235 | 0 | 0 | 0 | local | 0.0 s |
| `translate+original-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |
| `bm25-translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>translate-hybrid</code></summary>

```json
{
  "name": "translate-hybrid",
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
    "mode": "hybrid",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "fusion": {
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.5,
      "candidates": 50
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

<details><summary><code>translate-hybrid-dense</code></summary>

```json
{
  "name": "translate-hybrid-dense",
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
    "mode": "hybrid",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "fusion": {
      "method": "rrf",
      "k": 60,
      "denseWeight": 0.5,
      "candidates": 50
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

<details><summary><code>bm25</code></summary>

```json
{
  "name": "bm25",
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

- With Gemini embeddings and the LLM reranker, Russian and Swedish questions already retrieve as well as English ones on dev (recall@10 0.95 in every language), so translating the question first (`translate-to-en`, DeepSeek V4.1 Flash) changes nothing within the CI, with or without the original question fused in.
- Without the reranker, translation helps Swedish a little (MRR 0.66 → 0.72, recall@B1000 0.76 → 0.80) and Russian not at all.
- **Hybrid search with the translated query is worse in every language** (recall@10 −0.07 with the reranker, −0.10 without), as in EXP-05: BM25 adds noise on top of Gemini. Hypothesis "translate-to-en + hybrid is the most robust": refuted.
- BM25 itself works on translated queries: Russian goes from 0.00 to 0.72 recall@10 (English BM25: 0.74), so the translations keep the names and facts of the question.
- Cost: one chat call per ru/sv query, ~0.6–1.3 s and $0.0001; English questions are not sent.
