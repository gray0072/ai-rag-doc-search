# EXP-11 — embeddinggemma-dev

| | |
|---|---|
| Date | 2026-12-21 |
| Commit | `3ed22c9+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Matching | span: a chunk covers a quote when it holds at least half of its characters |
| Baseline | `gemma-dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: model calls that were cached take a fraction of a millisecond (see Cost for how many) |

## Configurations

| Run | Retrieval | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Indexed (entries / tokens) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---|---:|---|
| `gemma-dense` | dense | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 2.4 s | 3.63 / 5.05 ms |
| `gemma-translate-dense` | dense; query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 1.0 s | 4.02 / 52 ms |
| `gemma-translate-hybrid-dense` | hybrid rrf k60 w0.5 n50 (bm25 k1 1.2, b 0.75); query translate-to-en deepseek-flash query-translate-to-en.v1 | paragraph-pack-256-o1 | embeddinggemma (`text-embedding-embeddinggemma-300m`), 768 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 2.16 / 3.39 ms |
| `en-dense` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.5 s | 1.32 / 1.67 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes writing chunk contexts and embedding (sentences too for `semantic`); with a warm cache it is a read. Indexed tokens include the enrichment (header, context).

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `gemma-dense` | 0.68 [0.58, 0.78] | 0.73 [0.64, 0.81] | 0.68 [0.57, 0.78] | 0.65 [0.54, 0.75] | 0.73 [0.64, 0.82] | 0.57 [0.48, 0.66] | 2,070 |
| `gemma-translate-dense` | 0.70 [0.59, 0.80] | 0.76 [0.66, 0.85] | 0.72 [0.60, 0.82] | 0.68 [0.57, 0.78] | 0.76 [0.66, 0.85] | 0.64 [0.54, 0.73] | 2,109 |
| `gemma-translate-hybrid-dense` | 0.67 [0.56, 0.77] | 0.79 [0.68, 0.88] | 0.75 [0.63, 0.85] | 0.63 [0.52, 0.73] | 0.77 [0.67, 0.86] | 0.62 [0.52, 0.73] | 2,160 |
| `en-dense` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,101 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `gemma-dense` | 0.40 | 0.58 | 0.68 | 0.73 | 0.81 | 0.36 | 0.52 | 0.63 | 0.68 | 0.77 | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | 0.57 | 205 | 614 | 1,033 | 2,070 | 4,150 | 0.007 |
| `gemma-translate-dense` | 0.46 | 0.63 | 0.70 | 0.76 | 0.86 | 0.41 | 0.55 | 0.64 | 0.72 | 0.82 | 0.58 | 0.68 | 0.72 | 0.76 | 0.80 | 0.85 | 0.64 | 209 | 621 | 1,058 | 2,109 | 4,212 | 0.007 |
| `gemma-translate-hybrid-dense` | 0.45 | 0.58 | 0.67 | 0.79 | 0.86 | 0.38 | 0.50 | 0.59 | 0.75 | 0.82 | 0.55 | 0.63 | 0.71 | 0.77 | 0.82 | 0.86 | 0.62 | 211 | 638 | 1,082 | 2,160 | 4,266 | 0.007 |
| `en-dense` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `gemma-dense` | 0.54 | 0.65 | 0.69 | 0.73 | 0.77 | 0.81 | ≈ 10 |
| `gemma-translate-dense` | 0.58 | 0.68 | 0.72 | 0.76 | 0.80 | 0.85 | ≈ 10 |
| `gemma-translate-hybrid-dense` | 0.55 | 0.63 | 0.71 | 0.77 | 0.82 | 0.86 | ≈ 10 |
| `en-dense` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |

## Paired comparison with `gemma-dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `gemma-translate-dense` | +0.02 [-0.01, +0.05] no difference | +0.03 [-0.01, +0.07] no difference | +0.04 [-0.01, +0.08] no difference | +0.03 [-0.01, +0.07] no difference | +0.03 [-0.01, +0.07] no difference | +0.06 [+0.02, +0.11] better |
| `gemma-translate-hybrid-dense` | -0.01 [-0.09, +0.06] no difference | +0.06 [-0.02, +0.14] no difference | +0.07 [-0.01, +0.15] no difference | -0.02 [-0.09, +0.06] no difference | +0.04 [-0.04, +0.11] no difference | +0.05 [-0.02, +0.11] no difference |
| `en-dense` | +0.13 [+0.06, +0.19] better | +0.18 [+0.11, +0.26] better | +0.19 [+0.10, +0.29] better | +0.15 [+0.08, +0.23] better | +0.16 [+0.09, +0.24] better | +0.14 [+0.07, +0.21] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `gemma-dense` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `gemma-dense` | ru | 0.70 [0.59, 0.81] | 0.78 [0.67, 0.87] | 0.73 [0.60, 0.84] | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.87] | 0.61 [0.50, 0.71] |
| `gemma-dense` | sv | 0.62 [0.51, 0.74] | 0.65 [0.52, 0.76] | 0.60 [0.47, 0.73] | 0.60 [0.48, 0.72] | 0.66 [0.54, 0.77] | 0.47 [0.37, 0.58] |
| `gemma-translate-dense` | en | 0.72 [0.60, 0.82] | 0.76 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.56, 0.78] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.74] |
| `gemma-translate-dense` | ru | 0.73 [0.62, 0.83] | 0.77 [0.66, 0.86] | 0.73 [0.62, 0.84] | 0.72 [0.62, 0.82] | 0.77 [0.66, 0.86] | 0.64 [0.54, 0.73] |
| `gemma-translate-dense` | sv | 0.67 [0.55, 0.78] | 0.75 [0.65, 0.85] | 0.71 [0.58, 0.82] | 0.63 [0.52, 0.74] | 0.75 [0.65, 0.85] | 0.64 [0.54, 0.73] |
| `gemma-translate-hybrid-dense` | en | 0.68 [0.56, 0.78] | 0.80 [0.70, 0.89] | 0.76 [0.65, 0.87] | 0.64 [0.53, 0.75] | 0.78 [0.68, 0.88] | 0.63 [0.52, 0.74] |
| `gemma-translate-hybrid-dense` | ru | 0.67 [0.55, 0.77] | 0.78 [0.68, 0.88] | 0.75 [0.64, 0.85] | 0.65 [0.54, 0.75] | 0.78 [0.68, 0.88] | 0.63 [0.54, 0.74] |
| `gemma-translate-hybrid-dense` | sv | 0.66 [0.55, 0.76] | 0.78 [0.68, 0.87] | 0.73 [0.62, 0.84] | 0.60 [0.49, 0.72] | 0.75 [0.65, 0.85] | 0.60 [0.50, 0.71] |
| `en-dense` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `en-dense` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `en-dense` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.52 [0.30, 0.76] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `gemma-translate-dense` | 0.82 [0.65, 0.95] | 0.77 [0.50, 1.00] | 0.57 [0.33, 0.81] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.93 [0.83, 1.00] | 0.70 [0.40, 1.00] | 0.45 [0.20, 0.70] | 0.86 [0.69, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.78 [0.62, 0.92] | 0.70 [0.43, 0.90] | 0.40 [0.13, 0.67] | 0.56 [0.22, 0.89] | 1.00 [1.00, 1.00] | 0.44 [0.00, 1.00] |
| `gemma-translate-dense` | 0.82 [0.65, 0.95] | 0.77 [0.50, 1.00] | 0.47 [0.20, 0.73] | 0.61 [0.22, 0.94] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.93 [0.83, 1.00] | 0.70 [0.40, 1.00] | 0.30 [0.00, 0.60] | 0.72 [0.39, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-dense` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.63 [0.38, 0.85] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.47 [0.20, 0.72] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.80 [0.65, 0.95] | 0.80 [0.50, 1.00] | 0.52 [0.27, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `gemma-translate-dense` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.48 [0.23, 0.77] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.95 [0.85, 1.00] | 0.70 [0.40, 1.00] | 0.42 [0.17, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.75 [0.55, 0.95] | 0.60 [0.30, 0.90] | 0.41 [0.17, 0.68] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-dense` | 0.80 [0.60, 0.95] | 0.80 [0.50, 1.00] | 0.60 [0.35, 0.85] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.90 [0.75, 1.00] | 0.70 [0.40, 1.00] | 0.47 [0.20, 0.72] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.73 [0.57, 0.87] | 0.63 [0.37, 0.87] | 0.33 [0.11, 0.59] | 0.67 [0.47, 0.86] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-dense` | 0.73 [0.53, 0.88] | 0.67 [0.40, 0.93] | 0.42 [0.18, 0.68] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.74 [0.55, 0.92] | 0.63 [0.33, 0.90] | 0.33 [0.13, 0.56] | 0.64 [0.47, 0.81] | 1.00 [1.00, 1.00] | 0.17 [0.00, 0.50] |
| `en-dense` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `gemma-dense` | 0.79 [0.63, 0.93] | 0.70 [0.43, 0.90] | 0.54 [0.32, 0.77] | 0.72 [0.53, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 1.00] |
| `gemma-translate-dense` | 0.82 [0.65, 0.95] | 0.77 [0.50, 1.00] | 0.59 [0.34, 0.82] | 0.78 [0.58, 0.94] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |
| `gemma-translate-hybrid-dense` | 0.92 [0.80, 1.00] | 0.70 [0.40, 1.00] | 0.42 [0.17, 0.70] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `en-dense` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `gemma-dense` | 0.74 [0.58, 0.87] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `gemma-translate-dense` | 0.76 [0.57, 0.90] | 0.94 [0.82, 1.00] | 0.59 [0.39, 0.77] |
| `gemma-translate-hybrid-dense` | 0.82 [0.65, 0.95] | 0.91 [0.76, 1.00] | 0.63 [0.43, 0.82] |
| `en-dense` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `gemma-dense` | 0.69 [0.53, 0.84] | 0.83 [0.70, 0.95] | 0.41 [0.22, 0.63] |
| `gemma-translate-dense` | 0.70 [0.52, 0.87] | 0.87 [0.73, 1.00] | 0.45 [0.25, 0.65] |
| `gemma-translate-hybrid-dense` | 0.67 [0.48, 0.82] | 0.84 [0.69, 0.96] | 0.38 [0.19, 0.61] |
| `en-dense` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `gemma-dense` | 0.76 [0.60, 0.88] | 0.93 [0.84, 1.00] | 0.52 [0.33, 0.70] |
| `gemma-translate-dense` | 0.77 [0.58, 0.91] | 0.94 [0.81, 1.00] | 0.59 [0.39, 0.77] |
| `gemma-translate-hybrid-dense` | 0.82 [0.65, 0.95] | 0.91 [0.76, 1.00] | 0.58 [0.36, 0.78] |
| `en-dense` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Warm cache: stages whose model calls were cached are not real latencies; run with `--cold` for those. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | bm25 | fusion | transform | total |
|---|---:|---:|---:|---:|---:|---:|
| `gemma-dense` | 1.41 / 2.36 | 2.30 / 2.88 | — | — | — | 3.63 / 5.05 |
| `gemma-translate-dense` | 0.72 / 50 | 0.56 / 3.12 | — | — | 1.17 / 2.04 | 4.02 / 52 |
| `gemma-translate-hybrid-dense` | 0.46 / 1.12 | 0.38 / 0.46 | 0.16 / 0.25 | 0.18 / 0.24 | 1.03 / 1.51 | 2.16 / 3.39 |
| `en-dense` | 0.55 / 0.85 | 0.77 / 0.89 | — | — | — | 1.32 / 1.67 |

## Failures

### Worst questions of `gemma-dense`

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

### Largest losses of `gemma-translate-dense` against `gemma-dense`

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 15, ru 15, sv 15  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 22, ru 20, sv 22  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#020` “The Queen’s argument was, that if something wasn’t done about it in less than no time she’d have everybody executed, all round. (It was this last remark that ha…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 13, ru 13, sv 13  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#050` ““He saved our lives and Teddy’s life,” she said to her husband. “Just think, he saved all our lives.”  Rikki-tikki woke up with a jump, for the mongooses are li…”

### Largest losses of `gemma-translate-hybrid-dense` against `gemma-dense`

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 18, ru 11, sv 16  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”
- `jungle-book/en/c13#009` ““It’s disgraceful,” he said, blowing out his nostrils. “Those camels have racketed through our lines again--the third time this week. How’s a horse to keep his …”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 30, ru 19, sv 35  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#064` “Kotick roared in answer, and old Sea Catch waddled in with his mustache on end, blowing like a locomotive, while Matkah and the seal that was going to marry Kot…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.00, baseline 0.50 (−0.50); first hit: en 37, ru 35, sv 35  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#005` “All this will show you how much Mowgli had to learn by heart, and he grew very tired of saying the same thing over a hundred times. But, as Baloo said to Baghee…”
- `jungle-book/en/c03#007` ““I will call Mowgli and he shall say them--if he will. Come, Little Brother!”  “My head is ringing like a bee tree,” said a sullen little voice over their heads…”
- `jungle-book/en/c03#009` ““No one then is to be feared,” Baloo wound up, patting his big furry stomach with pride.  “Except his own tribe,” said Bagheera, under his breath; and then alou…”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 40, ru 35, sv 40  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c08#009` ““Their heads are gone, if it please your Majesty!” the soldiers shouted in reply.  “That’s right!” shouted the Queen. “Can you play croquet?”  The soldiers were…”
- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 0.33 (−0.33); first hit: en 24, ru 29, sv 29  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”
- `oz/en/c12#010` “The next morning, after breakfast, the green maiden came to fetch Dorothy, and she dressed her in one of the prettiest gowns, made of green brocaded satin. Doro…”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.50, baseline 0.75 (−0.25); first hit: en 1, ru 1, sv 1  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#008` “The Knave did so, very carefully, with one foot.  “Get up!” said the Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowi…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”
- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”

**jungle-book-026** (aggregation) Which snakes did Rikki-tikki fight in the garden and the house?  
recall@10 0.00, baseline 0.11 (−0.11); first hit: en 11, ru 11, sv 11  
Evidence: “It was Karait, the dusty brown snakeling” · “fired both barrels of a shotgun into Nag” · “Tell the Coppersmith, Darzee, and he will tell the garden that Nagaina is dead”  
Top 3 (en):

- `jungle-book/en/c09#015` “Rikki-tikki felt his eyes growing red and hot (when a mongoose’s eyes grow red, he is angry), and he sat back on his tail and hind legs like a little kangaroo, …”
- `jungle-book/en/c09#014` ““Wicked, wicked Darzee!” said Nag, lashing up as high as he could reach toward the nest in the thorn-bush. But Darzee had built it out of reach of snakes, and i…”
- `jungle-book/en/c09#022` ““Don’t kill me,” said Chuchundra, almost weeping. “Rikki-tikki, don’t kill me!”  “Do you think a snake-killer kills muskrats?” said Rikki-tikki scornfully.  “Th…”

### Largest losses of `en-dense` against `gemma-dense`

**oz-039** (aggregation) What colours are typical of the Munchkin country, the Emerald City and the Quadling country?  
recall@10 0.89, baseline 1.00 (−0.11); first hit: en 1, ru 1, sv 1  
Evidence: “All were painted blue, for in this country of the East” · “Everything is green here” · “The fences and houses and bridges were all painted bright red”  
Top 3 (en):

- `oz/en/c11#003` “The road was smooth and well paved, now, and the country about was beautiful, so that the travelers rejoiced in leaving the forest far behind, and with it the m…”
- `oz/en/c23#005` ““Good-bye, and thank you very much,” returned the girl; and the Monkeys rose into the air and were out of sight in a twinkling.  The country of the Quadlings se…”
- `oz/en/c03#011` ““I am anxious to get back to my aunt and uncle, for I am sure they will worry about me. Can you help me find my way?”  The Munchkins and the Witch first looked …”

**alice-030** (aggregation) Whom did the Queen of Hearts order to be beheaded during Alice's visit?  
recall@10 0.67, baseline 0.75 (−0.08); first hit: en 1, ru 2, sv 3  
Evidence: “three of the soldiers remaining behind to execute the unfortunate gardeners” · “The Queen had only one way of settling all difficulties, great or small” · “She’s under sentence of execution” · “the Queen shouted at the top of her voice”  
Top 3 (en):

- `alice/en/c08#016` ““It’s a friend of mine—a Cheshire Cat,” said Alice: “allow me to introduce it.”  “I don’t like the look of it at all,” said the King: “however, it may kiss my h…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”
- `alice/en/c09#008` “The other guests had taken advantage of the Queen’s absence, and were resting in the shade: however, the moment they saw her, they hurried back to the game, the…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `gemma-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `gemma-translate-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,030 | 83 | 0 | 0 | local | 3.3 s |
| `gemma-translate-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |
| `gemma-translate-hybrid-dense` | embedding | embeddinggemma | `text-embedding-embeddinggemma-300m` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |
| `gemma-translate-hybrid-dense` | chat | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | 122 | 122 | 0 | 0 | 0 | local | 0.0 s |
| `en-dense` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 1,113 | 0 | 0 | 0 | local | 0.0 s |

## Effective configurations

<details><summary><code>gemma-dense</code></summary>

```json
{
  "name": "gemma-dense",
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

<details><summary><code>gemma-translate-dense</code></summary>

```json
{
  "name": "gemma-translate-dense",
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

<details><summary><code>gemma-translate-hybrid-dense</code></summary>

```json
{
  "name": "gemma-translate-hybrid-dense",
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

## Conclusion

- With a weaker multilingual embedding (local EmbeddingGemma 300M, no reranker), translating the question closes the Swedish gap: sv recall@10 0.65 → 0.75 (English 0.76), MRR 0.47 → 0.64; Russian, already at the English level, does not change. Over all queries MRR +0.06 [+0.02, +0.11].
- Hybrid on the translated query is equal to dense with EmbeddingGemma (not worse, unlike Gemini).
- So `translate-to-en` pays where the embedding model is weak in the question's language; with Gemini it is not needed. Hypothesis "good multilingual embeddings close most of the gap without translation": met (Gemini: en, ru, sv equal).
