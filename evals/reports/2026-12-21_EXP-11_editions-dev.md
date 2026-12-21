# EXP-11 — editions-dev

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 38 questions, 34 answerable (scored), 114 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Books | questions of alice, jungle-book only |
| Matching | **chapter level**: a chunk covers a quote when it lies in the quote's chapter (translations mapped by `evals/datasets/chapter-map.json`); density counts only characters of the English evidence |
| Baseline | `en` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `en` | dense; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.9 s | 11 / 14 ms |
| `translate` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.3 s | 12 / 16 ms |
| `native` | dense; editions question; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 2.4 s | 654 / 1492 ms |
| `native-hybrid` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75); editions question; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 1.5 s | 721 / 2126 ms |
| `both` | dense; editions question+en; rerank llm deepseek-flash @20 rerank-listwise.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 1.4 s | 573 / 1287 ms |
| `en-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.06 / 1.49 ms |
| `translate-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.45 / 2.44 ms |
| `native-dense` | dense; editions question | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 1.5 s | 3.12 / 3.45 ms |
| `native-hybrid-dense` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75); editions question | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 1.4 s | 3.65 / 4.53 ms |
| `both-dense` | dense; editions question+en | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 1.5 s | 3.13 / 3.64 ms |
| `bm25-translate` | bm25 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | — | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.2 s | 0.59 / 1.06 ms |
| `bm25-native` | bm25 (bm25 k1 1.2, b 0.75); editions question | paragraph-pack-256-o1 | — | 2,598 | 3 / 196 / 263 | 2,598 / 510,045 | 0.8 s | 0.33 / 0.58 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `en` | 0.98 [0.94, 1.00] | 1.00 [0.99, 1.00] | 0.98 [0.94, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.97, 1.00] | 2,101 |
| `translate` | 0.98 [0.94, 1.00] | 1.00 [0.99, 1.00] | 0.98 [0.94, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.97, 1.00] | 2,114 |
| `native` | 0.99 [0.98, 1.00] | 1.00 [0.99, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | **1.00 [0.99, 1.00]** | 0.99 [0.97, 1.00] | 2,131 |
| `native-hybrid` | 0.99 [0.98, 1.00] | **1.00 [0.99, 1.00]** | **0.99 [0.97, 1.00]** | 0.99 [0.96, 1.00] | **1.00 [0.99, 1.00]** | 0.99 [0.97, 1.00] | 2,127 |
| `both` | 0.99 [0.97, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.97, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.96, 1.00] | 2,130 |
| `en-dense` | 0.99 [0.97, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.97, 1.00] | 0.99 [0.98, 1.00] | **1.00 [0.99, 1.00]** | 2,065 |
| `translate-dense` | **0.99 [0.98, 1.00]** | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | **0.99 [0.98, 1.00]** | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 2,080 |
| `native-dense` | **0.99 [0.98, 1.00]** | 1.00 [0.99, 1.00] | 0.98 [0.94, 1.00] | **0.99 [0.98, 1.00]** | **1.00 [0.99, 1.00]** | 0.98 [0.95, 1.00] | 2,091 |
| `native-hybrid-dense` | 0.99 [0.97, 1.00] | **1.00 [0.99, 1.00]** | **0.99 [0.97, 1.00]** | 0.98 [0.95, 1.00] | **1.00 [0.99, 1.00]** | 0.94 [0.88, 0.99] | 2,116 |
| `both-dense` | **0.99 [0.98, 1.00]** | 1.00 [0.99, 1.00] | 0.98 [0.94, 1.00] | **0.99 [0.98, 1.00]** | **1.00 [0.99, 1.00]** | 0.98 [0.96, 1.00] | 2,082 |
| `bm25-translate` | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.94 [0.85, 1.00] | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.87 [0.77, 0.95] | 2,124 |
| `bm25-native` | 0.91 [0.82, 0.98] | 0.96 [0.89, 1.00] | 0.94 [0.86, 1.00] | 0.89 [0.79, 0.97] | 0.96 [0.89, 1.00] | 0.85 [0.75, 0.92] | 2,072 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.96 | 0.98 | 0.98 | 1.00 | 1.00 | 0.92 | 0.94 | 0.94 | 0.98 | 1.00 | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | 1.00 | 0.99 | 212 | 631 | 1,042 | 2,101 | 4,159 | 0.008 |
| `translate` | 0.96 | 0.98 | 0.98 | 1.00 | 1.00 | 0.92 | 0.94 | 0.94 | 0.98 | 1.00 | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | 1.00 | 0.99 | 213 | 633 | 1,054 | 2,114 | 4,164 | 0.008 |
| `native` | 0.96 | 0.99 | 0.99 | 1.00 | 1.00 | 0.92 | 0.97 | 0.97 | 0.98 | 1.00 | 0.98 | 0.99 | 1.00 | 1.00 | 1.00 | 1.00 | 0.99 | 220 | 652 | 1,078 | 2,131 | 4,205 | 0.003 |
| `native-hybrid` | 0.96 | 0.99 | 0.99 | 1.00 | 1.00 | 0.92 | 0.96 | 0.97 | 0.99 | 0.99 | 0.97 | 0.99 | 0.99 | 1.00 | 1.00 | 1.00 | 0.99 | 220 | 652 | 1,082 | 2,127 | 4,201 | 0.002 |
| `both` | 0.96 | 0.99 | 0.99 | 0.99 | 1.00 | 0.92 | 0.96 | 0.96 | 0.97 | 1.00 | 0.97 | 0.99 | 0.99 | 0.99 | 1.00 | 1.00 | 0.99 | 217 | 645 | 1,068 | 2,130 | 4,195 | 0.007 |
| `en-dense` | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | 0.94 | 0.95 | 0.96 | 0.97 | 1.00 | 0.98 | 0.99 | 0.99 | 0.99 | 1.00 | 1.00 | 1.00 | 203 | 625 | 1,029 | 2,065 | 4,159 | 0.008 |
| `translate-dense` | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | 0.93 | 0.94 | 0.97 | 0.97 | 1.00 | 0.97 | 0.99 | 0.99 | 0.99 | 1.00 | 1.00 | 0.99 | 198 | 619 | 1,028 | 2,080 | 4,164 | 0.008 |
| `native-dense` | 0.94 | 0.98 | 0.99 | 1.00 | 1.00 | 0.91 | 0.95 | 0.97 | 0.98 | 1.00 | 0.97 | 0.99 | 1.00 | 1.00 | 1.00 | 1.00 | 0.98 | 205 | 627 | 1,051 | 2,091 | 4,205 | 0.003 |
| `native-hybrid-dense` | 0.88 | 0.98 | 0.99 | 1.00 | 1.00 | 0.85 | 0.95 | 0.96 | 0.99 | 0.99 | 0.93 | 0.98 | 0.99 | 1.00 | 1.00 | 1.00 | 0.94 | 209 | 640 | 1,053 | 2,116 | 4,201 | 0.002 |
| `both-dense` | 0.95 | 0.98 | 0.99 | 1.00 | 1.00 | 0.92 | 0.95 | 0.97 | 0.98 | 1.00 | 0.97 | 0.99 | 1.00 | 1.00 | 1.00 | 1.00 | 0.98 | 205 | 625 | 1,045 | 2,082 | 4,195 | 0.006 |
| `bm25-translate` | 0.80 | 0.87 | 0.93 | 0.96 | 0.99 | 0.76 | 0.84 | 0.91 | 0.94 | 0.97 | 0.85 | 0.93 | 0.96 | 0.96 | 0.99 | 0.99 | 0.87 | 217 | 633 | 1,058 | 2,124 | 4,227 | 0.006 |
| `bm25-native` | 0.77 | 0.87 | 0.91 | 0.96 | 0.98 | 0.74 | 0.84 | 0.89 | 0.94 | 0.97 | 0.84 | 0.89 | 0.95 | 0.96 | 0.97 | 0.98 | 0.85 | 212 | 622 | 1,031 | 2,072 | 4,106 | 0.002 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | **1.00** | ≈ 10 |
| `translate` | 0.97 | 0.98 | 0.99 | 0.99 | 1.00 | **1.00** | ≈ 10 |
| `native` | **0.98** | 0.99 | **1.00** | **1.00** | 1.00 | 1.00 | ≈ 10 |
| `native-hybrid` | 0.97 | 0.99 | 0.99 | **1.00** | 1.00 | 1.00 | ≈ 10 |
| `both` | 0.97 | 0.99 | 0.99 | 0.99 | 1.00 | 1.00 | ≈ 10 |
| `en-dense` | 0.98 | 0.99 | 0.99 | 0.99 | 1.00 | **1.00** | ≈ 10 |
| `translate-dense` | 0.97 | **0.99** | 0.99 | 0.99 | 1.00 | **1.00** | ≈ 10 |
| `native-dense` | 0.97 | **0.99** | **1.00** | **1.00** | **1.00** | **1.00** | ≈ 10 |
| `native-hybrid-dense` | 0.93 | 0.98 | 0.99 | **1.00** | 1.00 | 1.00 | ≈ 10 |
| `both-dense` | 0.97 | **0.99** | **1.00** | **1.00** | 1.00 | 1.00 | ≈ 10 |
| `bm25-translate` | 0.85 | 0.93 | 0.96 | 0.96 | 0.99 | 0.99 | ≈ 10 |
| `bm25-native` | 0.84 | 0.89 | 0.95 | 0.96 | 0.97 | 0.98 | ≈ 10 |

## Paired comparison with `en`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `translate` | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `native` | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, +0.01] no difference | 0.00 [0.00, 0.00] no difference |
| `native-hybrid` | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, +0.01] no difference | +0.01 [0.00, +0.03] no difference | +0.01 [0.00, +0.02] no difference | 0.00 [0.00, +0.01] no difference | 0.00 [0.00, 0.00] no difference |
| `both` | +0.01 [0.00, +0.03] no difference | 0.00 [-0.01, 0.00] no difference | -0.01 [-0.03, 0.00] no difference | +0.01 [0.00, +0.03] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference |
| `en-dense` | +0.01 [0.00, +0.03] no difference | 0.00 [-0.01, 0.00] no difference | -0.01 [-0.03, 0.00] no difference | +0.01 [0.00, +0.03] no difference | 0.00 [0.00, 0.00] no difference | +0.01 [-0.01, +0.03] no difference |
| `translate-dense` | +0.01 [0.00, +0.04] no difference | 0.00 [-0.01, 0.00] no difference | -0.01 [-0.03, 0.00] no difference | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [-0.01, +0.03] no difference |
| `native-dense` | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, +0.01] no difference | -0.01 [-0.04, +0.02] no difference |
| `native-hybrid-dense` | +0.01 [0.00, +0.03] no difference | 0.00 [0.00, +0.01] no difference | +0.01 [0.00, +0.03] no difference | 0.00 [-0.03, +0.03] no difference | 0.00 [0.00, +0.01] no difference | -0.05 [-0.10, -0.01] worse |
| `both-dense` | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, 0.00] no difference | 0.00 [0.00, 0.00] no difference | +0.01 [0.00, +0.04] no difference | 0.00 [0.00, +0.01] no difference | 0.00 [-0.04, +0.02] no difference |
| `bm25-translate` | -0.04 [-0.15, +0.03] no difference | -0.03 [-0.09, 0.00] no difference | -0.04 [-0.11, 0.00] no difference | -0.04 [-0.15, +0.03] no difference | -0.03 [-0.09, 0.00] no difference | -0.12 [-0.20, -0.05] worse |
| `bm25-native` | -0.07 [-0.15, 0.00] no difference | -0.04 [-0.11, 0.00] no difference | -0.04 [-0.11, 0.00] no difference | -0.09 [-0.19, -0.01] worse | -0.04 [-0.11, 0.00] no difference | -0.14 [-0.22, -0.08] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `en` | en | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `en` | ru | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `en` | sv | 0.98 [0.94, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.96, 1.00] |
| `translate` | en | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `translate` | ru | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | sv | 0.98 [0.94, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.96, 1.00] |
| `native` | en | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `native` | ru | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `native` | sv | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.96, 1.00] |
| `native-hybrid` | en | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `native-hybrid` | ru | 0.98 [0.94, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | sv | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.96, 1.00] |
| `both` | en | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `both` | ru | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `both` | sv | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `en-dense` | en | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | ru | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.96, 1.00] |
| `en-dense` | sv | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | en | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | ru | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | sv | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.98 [0.94, 1.00] |
| `native-dense` | en | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | ru | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.96 [0.91, 1.00] |
| `native-dense` | sv | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 0.98 [0.94, 1.00] |
| `native-hybrid-dense` | en | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.98 [0.94, 1.00] | 0.99 [0.98, 1.00] | 0.95 [0.89, 1.00] |
| `native-hybrid-dense` | ru | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.90, 1.00] | 1.00 [1.00, 1.00] | 0.93 [0.85, 0.99] |
| `native-hybrid-dense` | sv | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.95 [0.88, 1.00] |
| `both-dense` | en | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | ru | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.91, 1.00] | 0.99 [0.98, 1.00] | 0.99 [0.98, 1.00] | 0.97 [0.93, 1.00] |
| `both-dense` | sv | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.98, 1.00] | 1.00 [1.00, 1.00] | 0.98 [0.94, 1.00] |
| `bm25-translate` | en | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.94 [0.85, 1.00] | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.89 [0.79, 0.97] |
| `bm25-translate` | ru | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.94 [0.85, 1.00] | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.86 [0.75, 0.94] |
| `bm25-translate` | sv | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.94 [0.85, 1.00] | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.86 [0.76, 0.95] |
| `bm25-native` | en | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.94 [0.85, 1.00] | 0.93 [0.84, 1.00] | 0.96 [0.90, 1.00] | 0.89 [0.79, 0.97] |
| `bm25-native` | ru | 0.90 [0.78, 0.99] | 0.97 [0.91, 1.00] | 0.97 [0.91, 1.00] | 0.90 [0.78, 0.99] | 0.97 [0.91, 1.00] | 0.85 [0.73, 0.94] |
| `bm25-native` | sv | 0.90 [0.79, 0.99] | 0.93 [0.85, 1.00] | 0.91 [0.82, 1.00] | 0.85 [0.71, 0.96] | 0.93 [0.85, 1.00] | 0.80 [0.67, 0.91] |

## Per type: recall@10

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: full@10

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.89 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.88 [0.71, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.88 [0.71, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.89, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.92 [0.81, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.93 [0.85, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 0.75 [0.25, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 0.92 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.94 [0.89, 1.00] | 0.75 [0.25, 1.00] | 0.92 [0.75, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=12) | paraphrase (n=6) | aggregation (n=6) | multi-hop (n=4) | detail (n=4) | cross-book (n=2) |
|---|---|---|---|---|---|---|
| `en` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.96 [0.88, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `bm25-native` | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 0.97 [0.92, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per book: recall@10

| Run | alice (n=17) | jungle-book (n=17) |
|---|---|---|
| `en` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.93 [0.79, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-native` | 0.91 [0.78, 1.00] | 1.00 [1.00, 1.00] |

## Per book: recall@B1000

| Run | alice (n=17) | jungle-book (n=17) |
|---|---|---|
| `en` | 0.99 [0.96, 1.00] | 0.97 [0.91, 1.00] |
| `translate` | 0.99 [0.96, 1.00] | 0.97 [0.91, 1.00] |
| `native` | 0.99 [0.97, 1.00] | 0.99 [0.97, 1.00] |
| `native-hybrid` | 0.99 [0.97, 1.00] | 0.98 [0.94, 1.00] |
| `both` | 0.99 [0.96, 1.00] | 0.99 [0.97, 1.00] |
| `en-dense` | 0.99 [0.96, 1.00] | 0.99 [0.97, 1.00] |
| `translate-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 0.97 [0.91, 1.00] | 0.99 [0.97, 1.00] |
| `both-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.87 [0.69, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-native` | 0.79 [0.63, 0.93] | 0.99 [0.97, 1.00] |

## Per book: recall@B2000

| Run | alice (n=17) | jungle-book (n=17) |
|---|---|---|
| `en` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `translate` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `native` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `both` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `en-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `translate-dense` | 0.99 [0.96, 1.00] | 1.00 [1.00, 1.00] |
| `native-dense` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `native-hybrid-dense` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `both-dense` | 0.99 [0.97, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-translate` | 0.93 [0.79, 1.00] | 1.00 [1.00, 1.00] |
| `bm25-native` | 0.91 [0.78, 1.00] | 1.00 [1.00, 1.00] |

## Latency per stage

Milliseconds per query, median / p95 over 114 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | bm25 | fusion | rerank | transform | total |
|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | 0.81 / 1.24 | 7.26 / 9.93 | — | — | 3.01 / 4.31 | — | 11 / 14 |
| `translate` | 0.62 / 0.96 | 8.40 / 10 | — | — | 2.53 / 3.64 | 1.10 / 1.52 | 12 / 16 |
| `native` | 0.58 / 0.88 | 2.77 / 3.24 | — | — | 650 / 1489 | — | 654 / 1492 |
| `native-hybrid` | 0.56 / 0.83 | 2.63 / 3.13 | 0.69 / 1.02 | 0.10 / 0.22 | 717 / 2122 | — | 721 / 2126 |
| `both` | 0.50 / 0.77 | 2.58 / 3.01 | — | — | 569 / 1285 | — | 573 / 1287 |
| `en-dense` | 0.41 / 0.77 | 0.63 / 0.79 | — | — | — | — | 1.06 / 1.49 |
| `translate-dense` | 0.36 / 0.59 | 0.66 / 0.82 | — | — | — | 0.56 / 1.04 | 1.45 / 2.44 |
| `native-dense` | 0.55 / 0.76 | 2.57 / 2.77 | — | — | — | — | 3.12 / 3.45 |
| `native-hybrid-dense` | 0.59 / 0.74 | 2.40 / 2.72 | 0.58 / 0.89 | 0.08 / 0.09 | — | — | 3.65 / 4.53 |
| `both-dense` | 0.55 / 0.77 | 2.53 / 2.92 | — | — | — | — | 3.13 / 3.64 |
| `bm25-translate` | — | 0.14 / 0.21 | — | — | — | 0.46 / 0.83 | 0.59 / 1.06 |
| `bm25-native` | — | 0.33 / 0.58 | — | — | — | — | 0.33 / 0.58 |

## Fallbacks

Queries where a model answer was invalid after one retry; the pipeline used what was valid (a ranking) or fell back (all books, the input order).

- `native`: 1 of 114 queries. First: jungle-book-031/ru: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20
- `both`: 1 of 114 queries. First: jungle-book-031/ru: rerank: numbers out of 1..20: -1; numbers missing: 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20

## Failures

### Worst questions of `en`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.83; first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 1.00; first hit: en 3, ru 1, sv 2  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#017` ““I’ll fetch the executioner myself,” said the King eagerly, and he hurried off.  Alice thought she might as well go back, and see how the game was going on, as …”

**alice-001** (fact) What was written on the label of the bottle Alice found on the glass table?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “with the words “DRINK ME,” beautifully printed on it in large letters”  
Top 3 (en):

- `alice/en/c01#013` “There seemed to be no use in waiting by the little door, so she went back to the table, half hoping she might find another key on it, or at any rate a book of r…”
- `alice/en/c01#014` “It was all very well to say “Drink me,” but the wise little Alice was not going to do that in a hurry. “No, I’ll look first,” she said, “and see whether it’s ma…”
- `alice/en/c04#005` “By this time she had found her way into a tidy little room with a table in the window, and on it (as she had hoped) a fan and two or three pairs of tiny white k…”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#018` ““A barrowful of what?” thought Alice; but she had not long to doubt, for the next moment a shower of little pebbles came rattling in at the window, and some of …”
- `alice/en/c04#019` “Alice noticed with some surprise that the pebbles were all turning into little cakes as they lay on the floor, and a bright idea came into her head. “If I eat o…”
- `alice/en/c04#017` ““We must burn the house down!” said the Rabbit’s voice; and Alice called out as loud as she could, “If you do, I’ll set Dinah at you!”  There was a dead silence…”

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#017` ““I suppose so,” said Alice.  “Well, then,” the Cat went on, “you see, a dog growls when it’s angry, and wags its tail when it’s pleased. Now I growl when I’m pl…”
- `alice/en/c06#014` “Alice was just beginning to think to herself, “Now, what am I to do with this creature when I get it home?” when it grunted again, so violently, that she looked…”
- `alice/en/c06#013` “The baby grunted again, and Alice looked very anxiously into its face to see what was the matter with it. There could be no doubt that it had a very turn-up nos…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”

**alice-013** (fact) What message did the Fish-Footman bring to the Duchess?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “For the Duchess. An invitation from the Queen to play croquet”  
Top 3 (en):

- `alice/en/c06#002` “The Fish-Footman began by producing from under his arm a great letter, nearly as large as himself, and this he handed over to the other, saying, in a solemn ton…”
- `alice/en/c06#001` “Chapter VI. Pig and Pepper  For a minute or two she stood looking at the house, and wondering what to do next, when suddenly a footman in livery came running ou…”
- `alice/en/c06#005` ““Are you to get in at all?” said the Footman. “That’s the first question, you know.”  It was, no doubt: only Alice did not like to be told so. “It’s really drea…”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”

**alice-020** (paraphrase) Why could Alice not explain to the smoking insect who she was?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “being so many different sizes in a day is very confusing”  
Top 3 (en):

- `alice/en/c05#001` “Chapter V. Advice from a Caterpillar  The Caterpillar and Alice looked at each other for some time in silence: at last the Caterpillar took the hookah out of it…”
- `alice/en/c05#002` ““It isn’t,” said the Caterpillar.  “Well, perhaps you haven’t found it so yet,” said Alice; “but when you have to turn into a chrysalis—you will some day, you k…”
- `alice/en/c02#005` “Alice took up the fan and gloves, and, as the hall was very hot, she kept fanning herself all the time she went on talking: “Dear, dear! How queer everything is…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 1.00; first hit: en 1, ru 1, sv 1  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#003` ““Would you tell me,” said Alice, a little timidly, “why you are painting those roses?”  Five and Seven said nothing, but looked at Two. Two began in a low voice…”
- `alice/en/c08#004` “Five and Seven said nothing, but looked at Two. Two began in a low voice, “Why the fact is, you see, Miss, this here ought to have been a red rose-tree, and we …”
- `alice/en/c08#002` ““Yes, it is his business!” said Five, “and I’ll tell him—it was for bringing the cook tulip-roots instead of onions.”  Seven flung down his brush, and had just …”

### Largest losses of `translate` against `en`

None: no question has a lower recall@10.

### Largest losses of `native` against `en`

None: no question has a lower recall@10.

### Largest losses of `native-hybrid` against `en`

None: no question has a lower recall@10.

### Largest losses of `both` against `en`

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.75, baseline 0.83 (−0.08); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”

### Largest losses of `en-dense` against `en`

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.75, baseline 0.83 (−0.08); first hit: en 1, ru 2, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

### Largest losses of `translate-dense` against `en`

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.75, baseline 0.83 (−0.08); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

### Largest losses of `native-dense` against `en`

None: no question has a lower recall@10.

### Largest losses of `native-hybrid-dense` against `en`

None: no question has a lower recall@10.

### Largest losses of `both-dense` against `en`

None: no question has a lower recall@10.

### Largest losses of `bm25-translate` against `en`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 11, sv 11  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.75, baseline 0.83 (−0.08); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

### Largest losses of `bm25-native` against `en`

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru 16, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**alice-016** (fact) Who suggested the Caucus-race, and why?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv —  
Evidence: “the best thing to get us dry would be a Caucus-race”  
Top 3 (en):

- `alice/en/c03#005` ““As wet as ever,” said Alice in a melancholy tone: “it doesn’t seem to dry me at all.”  “In that case,” said the Dodo solemnly, rising to its feet, “I move that…”
- `alice/en/c03#001` “Chapter III. A Caucus-Race and a Long Tale  They were indeed a queer-looking party that assembled on the bank—the birds with draggled feathers, the animals with…”
- `alice/en/c03#006` ““Why,” said the Dodo, “the best way to explain it is to do it.” (And, as you might like to try the thing yourself, some winter day, I will tell you how the Dodo…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `en` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,044 | 1,044 | 0 | 0 | 0 | local | 0.0 s |
| `en` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 114 | 114 | 0 | 0 | 0 | local | 0.0 s |
| `translate` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,044 | 1,044 | 0 | 0 | 0 | local | 0.0 s |
| `translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 190 | 190 | 0 | 0 | 0 | local | 0.0 s |
| `native` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `native` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 117 | 38 | 79 | 423,757 (10,816 cached) | 4,687 | 0.017318 | 68.8 s |
| `native-hybrid` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `native-hybrid` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 117 | 40 | 77 | 412,439 (950 cached) | 4,652 | 0.017149 | 90.7 s |
| `both` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `both` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 120 | 49 | 71 | 374,379 (7,102 cached) | 4,146 | 0.015366 | 55.2 s |
| `en-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,044 | 1,044 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,044 | 1,044 | 0 | 0 | 0 | local | 0.0 s |
| `translate-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 76 | 76 | 0 | 0 | 0 | local | 0.0 s |
| `native-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `native-hybrid-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `both-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 2,712 | 2,712 | 0 | 0 | 0 | local | 0.0 s |
| `bm25-translate` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 76 | 76 | 0 | 0 | 0 | local | 0.0 s |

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

<details><summary><code>native</code></summary>

```json
{
  "name": "native",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

<details><summary><code>native-hybrid</code></summary>

```json
{
  "name": "native-hybrid",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

<details><summary><code>both</code></summary>

```json
{
  "name": "both",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question+en",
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

<details><summary><code>native-dense</code></summary>

```json
{
  "name": "native-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

<details><summary><code>native-hybrid-dense</code></summary>

```json
{
  "name": "native-hybrid-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

<details><summary><code>both-dense</code></summary>

```json
{
  "name": "both-dense",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question+en",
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

<details><summary><code>bm25-native</code></summary>

```json
{
  "name": "bm25-native",
  "description": "paragraph-pack 256 tokens, one paragraph of overlap (EXP-02/03) + Gemini embedding via OpenRouter (EXP-04) + dense over all books (EXP-05) + LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash (EXP-06), k = 10 + answers by DeepSeek V4.1 Flash with a 2000-token context (EXP-07).",
  "editions": [
    "oz/en",
    "alice/en",
    "alice/ru",
    "alice/sv",
    "jungle-book/en",
    "jungle-book/ru",
    "jungle-book/sv"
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
    "editionLanguages": "question",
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

- Chapter-level matching (a chunk counts when it lies in the evidence chapter; translations mapped by `evals/datasets/chapter-map.json`) puts every variant at the ceiling: recall@10 0.99–1.00 for ru and sv questions over the English original, the translations (`native`) or both. A chapter is too coarse to separate them; the difference shows in the answers (see the answers reports).
- At chapter level, searching the translations does not fail: hypothesis "searching the ru *Alice* fails often" is refuted for retrieval, but see the answers.
- BM25 with the new Russian and Swedish Snowball analyzers over the translations (`bm25-native`) finds the chapter about as well as BM25 over the English text with a translated query (recall@10 ru 0.97 / 0.96, sv 0.93 / 0.96).
