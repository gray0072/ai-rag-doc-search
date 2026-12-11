# EXP-06 — bge-reranker-dev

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
| `none` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 328 / 968 ms |
| `bge-reranker-v2-m3-20` | dense; rerank cross-encoder bge-reranker-v2-m3 @20 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 617 / 1204 ms |
| `bge-reranker-v2-m3-50` | dense; rerank cross-encoder bge-reranker-v2-m3 @50 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 1127 / 1788 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,101 |
| `bge-reranker-v2-m3-20` | 0.69 [0.59, 0.79] | 0.82 [0.75, 0.90] | 0.77 [0.67, 0.86] | 0.68 [0.58, 0.78] | 0.79 [0.71, 0.87] | 0.63 [0.54, 0.71] | 2,144 |
| `bge-reranker-v2-m3-50` | 0.67 [0.56, 0.77] | 0.75 [0.65, 0.83] | 0.70 [0.59, 0.79] | 0.66 [0.55, 0.75] | 0.73 [0.63, 0.82] | 0.60 [0.51, 0.69] | 2,143 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |
| `bge-reranker-v2-m3-20` | 0.45 | 0.64 | 0.69 | 0.82 | 0.97 | 0.41 | 0.58 | 0.65 | 0.77 | 0.95 | 0.59 | 0.68 | 0.73 | 0.79 | 0.89 | 0.96 | 0.63 | 208 | 634 | 1,069 | 2,144 | 4,224 | 0.007 |
| `bge-reranker-v2-m3-50` | 0.44 | 0.62 | 0.67 | 0.75 | 0.86 | 0.41 | 0.56 | 0.63 | 0.70 | 0.80 | 0.54 | 0.66 | 0.70 | 0.73 | 0.78 | 0.84 | 0.60 | 205 | 632 | 1,065 | 2,143 | 4,280 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `bge-reranker-v2-m3-20` | 0.59 | 0.68 | 0.73 | 0.79 | 0.89 | 0.96 | ≈ 10 |
| `bge-reranker-v2-m3-50` | 0.54 | 0.66 | 0.70 | 0.73 | 0.78 | 0.84 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `bge-reranker-v2-m3-20` | -0.11 [-0.19, -0.04] worse | -0.09 [-0.16, -0.02] worse | -0.10 [-0.19, -0.02] worse | -0.12 [-0.21, -0.04] worse | -0.10 [-0.18, -0.02] worse | -0.08 [-0.17, -0.01] worse |
| `bge-reranker-v2-m3-50` | -0.13 [-0.22, -0.06] worse | -0.16 [-0.25, -0.08] worse | -0.18 [-0.27, -0.08] worse | -0.14 [-0.23, -0.06] worse | -0.17 [-0.26, -0.08] worse | -0.11 [-0.21, -0.03] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `none` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `none` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `bge-reranker-v2-m3-20` | en | 0.73 [0.62, 0.83] | 0.84 [0.75, 0.91] | 0.78 [0.67, 0.87] | 0.73 [0.61, 0.83] | 0.80 [0.70, 0.88] | 0.67 [0.57, 0.76] |
| `bge-reranker-v2-m3-20` | ru | 0.70 [0.59, 0.80] | 0.84 [0.75, 0.92] | 0.80 [0.69, 0.89] | 0.67 [0.55, 0.77] | 0.83 [0.74, 0.91] | 0.65 [0.54, 0.75] |
| `bge-reranker-v2-m3-20` | sv | 0.65 [0.53, 0.76] | 0.80 [0.71, 0.88] | 0.73 [0.62, 0.84] | 0.65 [0.53, 0.76] | 0.75 [0.65, 0.85] | 0.57 [0.47, 0.67] |
| `bge-reranker-v2-m3-50` | en | 0.73 [0.61, 0.83] | 0.79 [0.69, 0.88] | 0.75 [0.62, 0.85] | 0.71 [0.60, 0.81] | 0.75 [0.64, 0.84] | 0.67 [0.56, 0.76] |
| `bge-reranker-v2-m3-50` | ru | 0.63 [0.52, 0.75] | 0.74 [0.64, 0.84] | 0.69 [0.56, 0.80] | 0.63 [0.51, 0.74] | 0.73 [0.62, 0.83] | 0.61 [0.50, 0.71] |
| `bge-reranker-v2-m3-50` | sv | 0.65 [0.53, 0.77] | 0.70 [0.58, 0.81] | 0.65 [0.53, 0.78] | 0.63 [0.51, 0.74] | 0.70 [0.58, 0.81] | 0.52 [0.42, 0.62] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.86 [0.71, 1.00] | 0.83 [0.63, 1.00] | 0.65 [0.44, 0.84] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.83 [0.67, 1.00] |
| `bge-reranker-v2-m3-50` | 0.81 [0.64, 0.95] | 0.70 [0.47, 0.90] | 0.57 [0.32, 0.82] | 0.72 [0.56, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 0.83] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `bge-reranker-v2-m3-20` | 0.85 [0.70, 1.00] | 0.83 [0.63, 1.00] | 0.50 [0.23, 0.77] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.67, 1.00] |
| `bge-reranker-v2-m3-50` | 0.80 [0.63, 0.95] | 0.70 [0.47, 0.90] | 0.47 [0.17, 0.77] | 0.50 [0.17, 0.83] | 1.00 [1.00, 1.00] | 0.56 [0.33, 0.67] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.88 [0.73, 1.00] | 0.90 [0.70, 1.00] | 0.65 [0.40, 0.90] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `bge-reranker-v2-m3-50` | 0.88 [0.73, 1.00] | 0.80 [0.50, 1.00] | 0.61 [0.35, 0.86] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.70 [0.43, 0.93] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `bge-reranker-v2-m3-50` | 0.75 [0.55, 0.90] | 0.60 [0.30, 0.90] | 0.63 [0.37, 0.88] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.85 [0.70, 1.00] | 0.80 [0.50, 1.00] | 0.59 [0.37, 0.82] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-50` | 0.80 [0.60, 0.95] | 0.70 [0.40, 1.00] | 0.46 [0.18, 0.73] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.50 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.77 [0.58, 0.93] | 0.63 [0.37, 0.90] | 0.45 [0.21, 0.70] | 0.72 [0.56, 0.89] | 1.00 [1.00, 1.00] | 0.33 [0.00, 0.67] |
| `bge-reranker-v2-m3-50` | 0.73 [0.55, 0.90] | 0.63 [0.37, 0.90] | 0.43 [0.19, 0.68] | 0.69 [0.53, 0.86] | 1.00 [1.00, 1.00] | 0.22 [0.00, 0.33] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `bge-reranker-v2-m3-20` | 0.86 [0.71, 1.00] | 0.80 [0.60, 0.97] | 0.61 [0.38, 0.82] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.61 [0.33, 0.83] |
| `bge-reranker-v2-m3-50` | 0.78 [0.60, 0.95] | 0.67 [0.43, 0.90] | 0.55 [0.29, 0.81] | 0.72 [0.56, 0.89] | 1.00 [1.00, 1.00] | 0.61 [0.33, 0.83] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `bge-reranker-v2-m3-20` | 0.85 [0.73, 0.94] | 0.98 [0.93, 1.00] | 0.64 [0.43, 0.82] |
| `bge-reranker-v2-m3-50` | 0.72 [0.56, 0.86] | 0.91 [0.81, 0.98] | 0.61 [0.41, 0.81] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `bge-reranker-v2-m3-20` | 0.66 [0.48, 0.83] | 0.90 [0.80, 0.97] | 0.50 [0.28, 0.73] |
| `bge-reranker-v2-m3-50` | 0.61 [0.44, 0.77] | 0.86 [0.75, 0.95] | 0.51 [0.29, 0.74] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `bge-reranker-v2-m3-20` | 0.84 [0.72, 0.94] | 0.93 [0.84, 1.00] | 0.60 [0.40, 0.79] |
| `bge-reranker-v2-m3-50` | 0.70 [0.52, 0.85] | 0.90 [0.80, 0.98] | 0.58 [0.38, 0.78] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Cold: every model call was made. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | total |
|---|---:|---:|---:|---:|
| `none` | 328 / 967 | 0.70 / 0.94 | — | 328 / 968 |
| `bge-reranker-v2-m3-20` | 322 / 931 | 0.67 / 0.78 | 293 / 327 | 617 / 1204 |
| `bge-reranker-v2-m3-50` | 331 / 988 | 0.68 / 0.84 | 767 / 834 | 1127 / 1788 |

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

### Largest losses of `bge-reranker-v2-m3-20` against `none`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 18, ru 13, sv 19  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 14, ru 18, sv 16  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#063` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#009` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”
- `jungle-book/en/c07#022` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 8, ru 11, sv 13  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”
- `oz/en/c08#011` ““We are lost, for they will surely tear us to pieces with their sharp claws. But stand close behind me, and I will fight them as long as I am alive.”  “Wait a m…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 10, ru 16, sv 19  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c05#053` ““I told him on that day, when he crammed his head and shoulders into this cave, hunting for thy life, Little Frog--I told him that the hunter would be the hunte…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3, ru 1, sv 2  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”
- `jungle-book/en/c07#051` ““Well!” said Kotick. “You’re the only people I’ve ever met uglier than Sea Vitch--and with worse manners.”  Then he remembered in a flash what the Burgomaster g…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 3  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

**jungle-book-017** (paraphrase) What name did the panther give to the flame that every beast fears?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 1, ru 1, sv 13  
Evidence: “By Red Flower Bagheera meant fire”  
Top 3 (en):

- `jungle-book/en/c01#041` ““I did not know these things,” said Mowgli sullenly, and he frowned under his heavy black eyebrows.  “What is the Law of the Jungle? Strike first and then give …”
- `jungle-book/en/c01#046` ““Is that all?” said Mowgli. “If a cub can do it, there is nothing to fear.” So he strode round the corner and met the boy, took the pot from his hand, and disap…”
- `jungle-book/en/c03#055` “The Panther lay gasping for breath, his head just out of the water, while the monkeys stood three deep on the red steps, dancing up and down with rage, ready to…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 15, ru 5, sv 10  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#029` “Now you must be content to skip ten or eleven whole years, and only guess at all the wonderful life that Mowgli led among the wolves, because if it were written…”
- `jungle-book/en/c05#006` ““What is there to be afraid of?” said the priest. “Look at the marks on his arms and legs. They are the bites of wolves. He is but a wolf-child run away from th…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 11, ru 8, sv 8  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#009` ““You’re more than that,” said the Scarecrow, in a grieved tone; “you’re a humbug.”  “Exactly so!” declared the little man, rubbing his hands together as if it p…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.78, baseline 1.00 (−0.22); first hit: en 2, ru 1, sv 2  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c22#006` ““You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over them as soon as Dorothy …”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

### Largest losses of `bge-reranker-v2-m3-50` against `none`

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 30, ru 21, sv 42  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#027` ““It was well done,” said Akela. “Men and their cubs are very wise. He may be a help in time.”  “Truly, a help in time of need; for none can hope to lead the Pac…”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 25, ru 34, sv 32  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#063` “Limmershin told me that never in his life--and Limmershin sees ten thousand big seals fighting every year--never in all his little life did he see anything like…”
- `jungle-book/en/c07#009` ““Bah! Only the holluschickie go to Otter Island. If we went there they would say we were afraid. We must preserve appearances, my dear.”  Sea Catch sunk his hea…”
- `jungle-book/en/c07#022` “One day, however, as he was lying half asleep in the warm water somewhere off the Island of Juan Fernandez, he felt faint and lazy all over, just as human peopl…”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 13, ru 16, sv 15  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#006` ““Why, it is said that he never lets anyone come into his presence. I have been to the Emerald City many times, and it is a beautiful and wonderful place; but I …”
- `oz/en/c16#010` ““But, I don’t understand,” said Dorothy, in bewilderment. “How was it that you appeared to me as a great Head?”  “That was one of my tricks,” answered Oz. “Step…”
- `oz/en/c16#005` “The four travelers passed a sleepless night, each thinking of the gift Oz had promised to bestow on him. Dorothy fell asleep only once, and then she dreamed she…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 20, ru 36, sv 44  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#019` “Father Wolf waited till his cubs could run a little, and then on the night of the Pack Meeting took them and Mowgli and Mother Wolf to the Council Rock--a hillt…”
- `jungle-book/en/c01#047` ““Good! Now, I have seen men thrust a dry branch into that stuff, and presently the Red Flower blossomed at the end of it. Art thou not afraid?”  “No. Why should…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 10, ru 17, sv 31  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c13#004` ““Are you not going to make them your slaves?” asked the leader of the wolves.  “No,” she answered, “one is of tin, and one of straw; one is a girl and another a…”
- `oz/en/c10#001` “Chapter IX. The Queen of the Field Mice  “We cannot be far from the road of yellow brick, now,” remarked the Scarecrow, as he stood beside the girl, “for we hav…”
- `oz/en/c13#005` “He seized his axe, which he had made very sharp, and as the leader of the wolves came on the Tin Woodman swung his arm and chopped the wolf’s head from its body…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 30, ru 8, sv 20  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `jungle-book/en/c03#003` “All that is told here happened some time before Mowgli was turned out of the Seeonee Wolf Pack, or revenged himself on Shere Khan the tiger. It was in the days …”
- `jungle-book/en/c01#022` “Akela never raised his head from his paws, but went on with the monotonous cry: “Look well!” A muffled roar came up from behind the rocks--the voice of Shere Kh…”
- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 10, ru 11, sv 13  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c18#007` ““Good-bye!” shouted everyone, and all eyes were turned upward to where the Wizard was riding in the basket, rising every moment farther and farther into the sky…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c19#002` “The Scarecrow was now the ruler of the Emerald City, and although he was not a Wizard the people were proud of him. “For,” they said, “there is not another city…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00, baseline 0.67 (−0.67); first hit: en 16, ru 20, sv 17  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c04#010` “This worried Dorothy a little, but she knew that only the Great Oz could help her get to Kansas again, so she bravely resolved not to turn back.  She bade her f…”
- `oz/en/c03#014` “She came close to Dorothy and kissed her gently on the forehead. Where her lips touched the girl they left a round, shining mark, as Dorothy found out soon afte…”
- `oz/en/c06#014` “Both Dorothy and the Scarecrow had been greatly interested in the story of the Tin Woodman, and now they knew why he was so anxious to get a new heart.  “All th…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 4, ru 4, sv 3  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#059` “He began to think of the seal he had left behind him, but though he was in a hurry to go back to Novastoshnah, he thoroughly explored the new country, so that h…”
- `jungle-book/en/c07#060` “He was six days going home, though he was not swimming slowly; and when he hauled out just above Sea Lion’s Neck the first person he met was the seal who had be…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 1, sv 3  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 79.4 s |
| `bge-reranker-v2-m3-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 68.4 s |
| `bge-reranker-v2-m3-20` | rerank | bge-reranker-v2-m3 | `bge-reranker-v2-m3` | 3,660 | 0 | 183 | 948,953 | 0 | local | 53.4 s |
| `bge-reranker-v2-m3-50` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 93.4 s |
| `bge-reranker-v2-m3-50` | rerank | bge-reranker-v2-m3 | `bge-reranker-v2-m3` | 9,150 | 0 | 183 | 2,349,321 | 0 | local | 141.2 s |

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

<details><summary><code>bge-reranker-v2-m3-20</code></summary>

```json
{
  "name": "bge-reranker-v2-m3-20",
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
      "profile": "bge-reranker-v2-m3",
      "depth": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>bge-reranker-v2-m3-50</code></summary>

```json
{
  "name": "bge-reranker-v2-m3-50",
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
      "profile": "bge-reranker-v2-m3",
      "depth": 50
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

Dev, cold (every rerank call made, after a warm-up); llama-server with Vulkan on the RTX 4070 laptop GPU.

- **bge-reranker-v2-m3 makes retrieval worse**: top 20 recall@B2000 0.79 vs 0.89, MRR 0.63 vs 0.71; top 50 worse again
  (0.73, 0.60). The loss is the same in en, ru and sv, so it is not a cross-lingual problem: the 568M cross-encoder
  ranks worse than Gemini's 3072-dim embedding on narrative passages.
- Part of the loss is in the measurement: a reranker may put first a passage that answers the question but is not the
  quoted evidence (`jungle-book-003`: "entered into the Pack for the price of a bull").
- Latency of the rerank stage: 293 / 327 ms (median / p95) for 20 passages, 767 / 834 ms for 50.
