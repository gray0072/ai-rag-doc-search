# EXP-06 — qwen3-reranker-dev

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
| `none` | dense | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.7 s | 315 / 569 ms |
| `qwen3-reranker-0.6b-20` | dense; rerank cross-encoder qwen3-reranker-0.6b @20 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.6 s | 769 / 1359 ms |
| `qwen3-reranker-0.6b-50` | dense; rerank cross-encoder qwen3-reranker-0.6b @50 | paragraph-pack-256-o1 | gemini-embedding (`google/gemini-embedding-001`), 3072 d | 930 | 12 / 201 / 256 | 930 / 186,875 | 0.4 s | 1464 / 1696 ms |

Chunks: distinct returned chunks (a parent of `parent-child` counts once). Indexed: entries that were embedded or scored and their tokens; `sentence-window` and `parent-child` index sentences or children and return windows or parents. Index build includes embedding (sentences too for `semantic`); with a warm cache it is a read.

Query time is per query, all stages (see Latency per stage). A stage that calls a model includes its cache: a cached answer takes a fraction of a millisecond, a call to the model tens of milliseconds or more (see Cost for how many came from the cache).

With chunks of at most 256 tokens, the budgets 500 / 1000 / 1500 / 2000 / 3000 / 4000 fit at least 1 / 3 / 5 / 7 / 11 / 15 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---|---:|
| `none` | **0.81 [0.72, 0.89]** | **0.91 [0.84, 0.96]** | **0.87 [0.79, 0.95]** | **0.80 [0.72, 0.88]** | **0.89 [0.82, 0.96]** | **0.71 [0.63, 0.80]** | 2,101 |
| `qwen3-reranker-0.6b-20` | 0.72 [0.63, 0.80] | 0.81 [0.73, 0.88] | 0.75 [0.64, 0.84] | 0.71 [0.62, 0.79] | 0.80 [0.71, 0.87] | 0.59 [0.51, 0.67] | 2,112 |
| `qwen3-reranker-0.6b-50` | 0.67 [0.58, 0.75] | 0.77 [0.68, 0.84] | 0.72 [0.61, 0.81] | 0.64 [0.55, 0.73] | 0.75 [0.67, 0.83] | 0.56 [0.47, 0.64] | 2,098 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B1500 | recall@B2000 | recall@B3000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `none` | 0.52 | 0.71 | 0.81 | 0.91 | 0.97 | 0.45 | 0.63 | 0.75 | 0.87 | 0.95 | 0.65 | 0.80 | 0.84 | 0.89 | 0.94 | 0.96 | 0.71 | 210 | 637 | 1,048 | 2,101 | 4,224 | 0.008 |
| `qwen3-reranker-0.6b-20` | 0.40 | 0.63 | 0.72 | 0.81 | 0.97 | 0.38 | 0.58 | 0.67 | 0.75 | 0.95 | 0.55 | 0.71 | 0.77 | 0.80 | 0.88 | 0.94 | 0.59 | 203 | 615 | 1,042 | 2,112 | 4,224 | 0.008 |
| `qwen3-reranker-0.6b-50` | 0.38 | 0.60 | 0.67 | 0.77 | 0.84 | 0.36 | 0.55 | 0.62 | 0.72 | 0.79 | 0.52 | 0.64 | 0.71 | 0.75 | 0.79 | 0.82 | 0.56 | 202 | 611 | 1,031 | 2,098 | 4,199 | 0.007 |

## Recall@B curve

Share of evidence spans covered by the chunks that fit into B tokens (taken in rank order while they fit). Mean over questions; bold: the best candidate at that budget.

| Run | B500 | B1000 | B1500 | B2000 | B3000 | B4000 | chunks in B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | **0.65** | **0.80** | **0.84** | **0.89** | **0.94** | **0.96** | ≈ 10 |
| `qwen3-reranker-0.6b-20` | 0.55 | 0.71 | 0.77 | 0.80 | 0.88 | 0.94 | ≈ 10 |
| `qwen3-reranker-0.6b-50` | 0.52 | 0.64 | 0.71 | 0.75 | 0.79 | 0.82 | ≈ 10 |

## Paired comparison with `none`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B1000 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|---|
| `qwen3-reranker-0.6b-20` | -0.08 [-0.18, 0.00] worse | -0.10 [-0.18, -0.04] worse | -0.12 [-0.22, -0.03] worse | -0.09 [-0.18, -0.01] worse | -0.09 [-0.18, -0.01] worse | -0.12 [-0.21, -0.04] worse |
| `qwen3-reranker-0.6b-50` | -0.14 [-0.24, -0.04] worse | -0.14 [-0.22, -0.07] worse | -0.16 [-0.26, -0.06] worse | -0.16 [-0.25, -0.07] worse | -0.14 [-0.23, -0.06] worse | -0.15 [-0.25, -0.07] worse |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B1000 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|---|
| `none` | en | 0.83 [0.74, 0.91] | 0.91 [0.84, 0.97] | 0.87 [0.78, 0.95] | 0.85 [0.76, 0.93] | 0.91 [0.84, 0.97] | 0.73 [0.64, 0.83] |
| `none` | ru | 0.82 [0.72, 0.90] | 0.92 [0.85, 0.98] | 0.89 [0.80, 0.96] | 0.80 [0.70, 0.89] | 0.90 [0.82, 0.97] | 0.74 [0.64, 0.83] |
| `none` | sv | 0.77 [0.67, 0.87] | 0.90 [0.82, 0.96] | 0.85 [0.76, 0.95] | 0.76 [0.64, 0.86] | 0.87 [0.79, 0.94] | 0.66 [0.56, 0.76] |
| `qwen3-reranker-0.6b-20` | en | 0.80 [0.69, 0.88] | 0.86 [0.78, 0.94] | 0.82 [0.71, 0.91] | 0.77 [0.67, 0.87] | 0.86 [0.78, 0.94] | 0.66 [0.57, 0.75] |
| `qwen3-reranker-0.6b-20` | ru | 0.69 [0.57, 0.79] | 0.81 [0.72, 0.90] | 0.75 [0.62, 0.85] | 0.69 [0.57, 0.79] | 0.79 [0.68, 0.88] | 0.56 [0.46, 0.64] |
| `qwen3-reranker-0.6b-20` | sv | 0.68 [0.56, 0.78] | 0.75 [0.63, 0.85] | 0.69 [0.56, 0.80] | 0.65 [0.54, 0.76] | 0.75 [0.63, 0.85] | 0.55 [0.45, 0.65] |
| `qwen3-reranker-0.6b-50` | en | 0.77 [0.67, 0.87] | 0.85 [0.77, 0.93] | 0.80 [0.69, 0.89] | 0.76 [0.65, 0.85] | 0.83 [0.74, 0.91] | 0.65 [0.55, 0.73] |
| `qwen3-reranker-0.6b-50` | ru | 0.66 [0.54, 0.76] | 0.76 [0.66, 0.85] | 0.69 [0.56, 0.80] | 0.64 [0.52, 0.75] | 0.75 [0.64, 0.84] | 0.52 [0.42, 0.61] |
| `qwen3-reranker-0.6b-50` | sv | 0.57 [0.44, 0.70] | 0.69 [0.57, 0.80] | 0.65 [0.51, 0.76] | 0.54 [0.41, 0.66] | 0.67 [0.55, 0.78] | 0.50 [0.40, 0.61] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.72 [0.48, 0.92] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.82 [0.68, 0.93] | 0.83 [0.67, 1.00] | 0.66 [0.45, 0.86] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.77 [0.65, 0.88] | 0.73 [0.53, 0.90] | 0.69 [0.48, 0.89] | 0.72 [0.50, 0.92] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.97 [0.90, 1.00] | 0.57 [0.30, 0.83] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.80 [0.65, 0.93] | 0.83 [0.67, 1.00] | 0.50 [0.23, 0.77] | 0.61 [0.28, 0.94] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.75 [0.62, 0.88] | 0.73 [0.53, 0.90] | 0.53 [0.23, 0.83] | 0.56 [0.17, 0.89] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.76 [0.53, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.93 [0.80, 1.00] | 0.80 [0.60, 1.00] | 0.70 [0.45, 0.93] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.88 [0.73, 1.00] | 0.80 [0.60, 1.00] | 0.73 [0.52, 0.93] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.72 [0.45, 0.95] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.83 [0.68, 0.95] | 0.80 [0.50, 1.00] | 0.73 [0.51, 0.92] | 0.83 [0.67, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.78 [0.60, 0.93] | 0.70 [0.40, 1.00] | 0.73 [0.51, 0.92] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 1.00 [1.00, 1.00] | 0.68 [0.43, 0.90] | 0.83 [0.50, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.56 [0.29, 0.80] | 0.75 [0.58, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.65 [0.45, 0.85] | 0.70 [0.40, 1.00] | 0.61 [0.32, 0.88] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |

## Per type: recall@B1000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.92 [0.82, 1.00] | 0.77 [0.53, 1.00] | 0.49 [0.26, 0.72] | 0.78 [0.64, 0.92] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.73 [0.60, 0.85] | 0.70 [0.50, 0.87] | 0.49 [0.29, 0.69] | 0.72 [0.50, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.65 [0.50, 0.78] | 0.67 [0.47, 0.87] | 0.46 [0.22, 0.70] | 0.58 [0.33, 0.83] | 1.00 [1.00, 1.00] | 0.56 [0.00, 1.00] |

## Per type: recall@B2000

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `none` | 0.95 [0.85, 1.00] | 0.90 [0.70, 1.00] | 0.71 [0.48, 0.91] | 0.94 [0.83, 1.00] | 1.00 [1.00, 1.00] | 0.83 [0.50, 1.00] |
| `qwen3-reranker-0.6b-20` | 0.82 [0.68, 0.93] | 0.80 [0.57, 1.00] | 0.65 [0.42, 0.86] | 0.81 [0.64, 0.97] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |
| `qwen3-reranker-0.6b-50` | 0.75 [0.63, 0.87] | 0.70 [0.50, 0.87] | 0.66 [0.43, 0.88] | 0.72 [0.50, 0.92] | 1.00 [1.00, 1.00] | 0.78 [0.33, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.91 [0.79, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `qwen3-reranker-0.6b-20` | 0.83 [0.73, 0.93] | 0.90 [0.78, 1.00] | 0.69 [0.52, 0.85] |
| `qwen3-reranker-0.6b-50` | 0.77 [0.66, 0.87] | 0.88 [0.76, 0.98] | 0.66 [0.48, 0.83] |

## Per book: recall@B1000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.78 [0.61, 0.92] | 0.95 [0.87, 1.00] | 0.68 [0.49, 0.84] |
| `qwen3-reranker-0.6b-20` | 0.68 [0.56, 0.80] | 0.81 [0.67, 0.94] | 0.63 [0.46, 0.81] |
| `qwen3-reranker-0.6b-50` | 0.58 [0.43, 0.72] | 0.80 [0.67, 0.94] | 0.57 [0.40, 0.75] |

## Per book: recall@B2000

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `none` | 0.87 [0.73, 0.99] | 0.98 [0.94, 1.00] | 0.84 [0.69, 0.97] |
| `qwen3-reranker-0.6b-20` | 0.83 [0.73, 0.93] | 0.90 [0.78, 1.00] | 0.66 [0.48, 0.84] |
| `qwen3-reranker-0.6b-50` | 0.73 [0.62, 0.83] | 0.87 [0.75, 0.97] | 0.66 [0.48, 0.83] |

## Latency per stage

Milliseconds per query, median / p95 over 183 queries. Cold: every model call was made. route: book filter (a vote searches once more); embed: query embedding; search: dense scan; bm25: keyword search; fusion: merge; rerank: reranker.

| Run | embed | search | rerank | total |
|---|---:|---:|---:|---:|
| `none` | 314 / 568 | 0.69 / 0.93 | — | 315 / 569 |
| `qwen3-reranker-0.6b-20` | 321 / 904 | 0.68 / 0.83 | 439 / 478 | 769 / 1359 |
| `qwen3-reranker-0.6b-50` | 317 / 559 | 0.70 / 0.85 | 1131 / 1210 | 1464 / 1696 |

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

### Largest losses of `qwen3-reranker-0.6b-20` against `none`

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 20, sv 15  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 8, ru 12, sv 12  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c11#009` ““Don’t talk nonsense,” said Alice more boldly: “you know you’re growing too.”  “Yes, but I grow at a reasonable pace,” said the Dormouse: “not in that ridiculou…”
- `alice/en/c08#019` “When she got back to the Cheshire Cat, she was surprised to find quite a large crowd collected round it: there was a dispute going on between the executioner, t…”

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 14, ru 9, sv 15  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 13, ru 15, sv 3  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”
- `jungle-book/en/c07#010` “Sea Catch sunk his head proudly between his fat shoulders and pretended to go to sleep for a few minutes, but all the time he was keeping a sharp lookout for a …”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 3, ru 16, sv 19  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 2, sv 14  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 4, ru 7, sv 2  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#035` “Kotick thought that that was good advice, so he swam round to his own beach, hauled out, and slept for half an hour, twitching all over, as seals will. Then he …”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3, ru 4, sv 3  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 3, ru 2, sv 14  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#006` ““But then I should not have had my wonderful brains!” cried the Scarecrow. “I might have passed my whole life in the farmer’s cornfield.”  “And I should not hav…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

**jungle-book-003** (fact) What price did Bagheera pay to have Mowgli accepted into the Pack?  
recall@10 0.67, baseline 1.00 (−0.33); first hit: en 5, ru 20, sv 4  
Evidence: “I will add one bull, and a fat one, newly killed”  
Top 3 (en):

- `jungle-book/en/c01#028` “And that is how Mowgli was entered into the Seeonee Wolf Pack for the price of a bull and on Baloo’s good word.”
- `jungle-book/en/c01#031` “Bagheera killed right and left as he felt hungry, and so did Mowgli--with one exception. As soon as he was old enough to understand things, Bagheera told him th…”
- `jungle-book/en/c01#053` “Akela lifted his head again and said, “He has eaten our food. He has slept with us. He has driven game for us. He has broken no word of the Law of the Jungle.” …”

### Largest losses of `qwen3-reranker-0.6b-50` against `none`

**jungle-book-019** (paraphrase) What excuse did the camel give for stampeding through the tents at night?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 19, ru 20, sv 18  
Evidence: “They were such very bad dreams”  
Top 3 (en):

- `jungle-book/en/c13#008` ““Oh, it was you,” said the mule, “you and your friends, that have been disturbing the camp? All right. You’ll be beaten for this in the morning. But I may as we…”
- `jungle-book/en/c13#003` “It had been raining heavily for one whole month--raining on a camp of thirty thousand men and thousands of camels, elephants, horses, bullocks, and mules all ga…”
- `jungle-book/en/c13#007` “Behind the mule there was a camel, with his big soft feet squelching and slipping in the mud, and his neck bobbing to and fro like a strayed hen’s. Luckily, I k…”

**alice-012** (fact) What was done to the guinea-pig that cheered during the trial?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru 50, sv 41  
Evidence: “into this they slipped the guinea-pig, head first, and then sat upon it”  
Top 3 (en):

- `alice/en/c11#011` ““You must remember,” remarked the King, “or I’ll have you executed.”  The miserable Hatter dropped his teacup and bread-and-butter, and went down on one knee. “…”
- `alice/en/c11#012` ““Then you may sit down,” the King replied.  Here the other guinea-pig cheered, and was suppressed.  “Come, that finished the guinea-pigs!” thought Alice. “Now w…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 9, ru 23, sv 30  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c09#009` ““Come on, then,” said the Queen, “and he shall tell you his history.”  As they walked off together, Alice heard the King say in a low voice, to the company gene…”
- `alice/en/c12#014` “The long grass rustled at her feet as the White Rabbit hurried by—the frightened Mouse splashed his way through the neighbouring pool—she could hear the rattle …”
- `alice/en/c11#009` ““Don’t talk nonsense,” said Alice more boldly: “you know you’re growing too.”  “Yes, but I grow at a reasonable pace,” said the Dormouse: “not in that ridiculou…”

**jungle-book-021** (paraphrase) What state was the huge old bull seal in after his fights on the beach?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 17, ru 31, sv 3  
Evidence: “He was scratched and bleeding in twenty places”  
Top 3 (en):

- `jungle-book/en/c07#040` ““What you must do,” said old Sea Catch, after he had heard his son’s adventures, “is to grow up and be a big seal like your father, and have a nursery on the be…”
- `jungle-book/en/c07#004` “Sea Catch knew that, and every spring would swim from whatever place he happened to be in--would swim like a torpedo-boat straight for Novastoshnah and spend a …”
- `jungle-book/en/c07#023` “Kotick’s fur was almost pure white now, and though he felt very proud of it, he only said, “Swim quickly! My bones are aching for the land.” And so they all cam…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17, baseline 0.83 (−0.67); first hit: en 3, ru 37, sv 43  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#054` ““Little Brother, it is well done,” said a deep voice in the thicket. “We were lonely in the jungle without thee,” and Bagheera came running to Mowgli’s bare fee…”
- `jungle-book/en/c01#065` ““Never while we can follow a trail,” said the cubs. “Come to the foot of the hill when thou art a man, and we will talk to thee; and we will come into the cropl…”
- `jungle-book/en/c01#023` ““Who speaks for this cub?” said Akela. “Among the Free People who speaks?” There was no answer and Mother Wolf got ready for what she knew would be her last fig…”

**jungle-book-031** (multi-hop) Which sea creature finally led Kotick to the safe island, and how does it talk?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 5, ru 14, sv 3  
Evidence: “Go and ask Sea Cow,” said Sea Vitch” · “he makes what answers to a sort of clumsy telegraphic code”  
Top 3 (en):

- `jungle-book/en/c07#062` “He had no time to change his mind, for Kotick’s head was out and his teeth sunk in the blubber of the young seal’s neck. Then he threw himself back on his haunc…”
- `jungle-book/en/c07#045` “That nearly broke his heart, and he headed round the Horn back to his own beaches; and on his way north he hauled out on an island full of green trees, where he…”
- `jungle-book/en/c07#043` “He picked up with an old stumpy-tailed albatross, who told him that Kerguelen Island was the very place for peace and quiet, and when Kotick went down there he …”

**oz-002** (fact) Why did the Tin Woodman's own axe keep cutting off parts of his body?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru 2, sv 37  
Evidence: “Thereupon the Wicked Witch enchanted my axe” · “for she had promised the old woman I should not marry the pretty Munchkin girl”  
Top 3 (en):

- `oz/en/c06#013` ““My body shone so brightly in the sun that I felt very proud of it and it did not matter now if my axe slipped, for it could not cut me. There was only one dang…”
- `oz/en/c06#012` ““I thought I had beaten the Wicked Witch then, and I worked harder than ever; but I little knew how cruel my enemy could be. She thought of a new way to kill my…”
- `oz/en/c06#011` ““This at first seemed a great misfortune, for I knew a one-legged man could not do very well as a wood-chopper. So I went to a tinsmith and had him make me a ne…”

**oz-040** (multi-hop) Who killed the witch that had enslaved the Winkies, and with what?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 3, ru 9, sv 8  
Evidence: “she called a dozen of her slaves, who were the Winkies” · “picked up the bucket of water that stood near”  
Top 3 (en):

- `oz/en/c15#013` ““And what became of them?” asked Dorothy, who had been greatly interested in the story.  “Quelala being the first owner of the Golden Cap,” replied the Monkey, …”
- `oz/en/c14#001` “Chapter XIII. The Rescue  The Cowardly Lion was much pleased to hear that the Wicked Witch had been melted by a bucket of water, and Dorothy at once unlocked th…”
- `oz/en/c13#009` “Then Dorothy and the Lion got up, and the girl helped the Tin Woodman put the straw back into the Scarecrow again, until he was as good as ever. So they started…”

**oz-043** (multi-hop) Who threw the Tin Woodman onto the rocks, and who mended him afterwards?  
recall@10 0.50, baseline 1.00 (−0.50); first hit: en 1, ru 6, sv 12  
Evidence: “Some of the Monkeys seized the Tin Woodman and carried him through the air” · “bringing with them all their tools in baskets”  
Top 3 (en):

- `oz/en/c14#003` ““Oh, yes. Some of us are very good tinsmiths,” they told her.  “Then bring them to me,” she said. And when the tinsmiths came, bringing with them all their tool…”
- `oz/en/c14#004` “The tinsmiths looked the Woodman over carefully and then answered that they thought they could mend him so he would be as good as ever. So they set to work in o…”
- `oz/en/c14#006` “So she called the Winkies to help her, and they walked all that day and part of the next until they came to the tall tree in the branches of which the Winged Mo…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.56, baseline 1.00 (−0.44); first hit: en 3, ru 2, sv 37  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c24#006` ““But then I should not have had my wonderful brains!” cried the Scarecrow. “I might have passed my whole life in the farmer’s cornfield.”  “And I should not hav…”
- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c24#003` “Dorothy then gave her the Golden Cap, and the Witch said to the Scarecrow, “What will you do when Dorothy has left us?”  “I will return to the Emerald City,” he…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded, router and reranker calls; items: texts embedded, chat calls, documents reranked; a cache hit costs nothing; USD is the cost of the calls made in this run, so a warm run shows less than a cold one):

| Run | Operation | Profile | Model | Items | From cache | Requests | Input tokens | Output tokens | USD | Provider time |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|
| `none` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 63.2 s |
| `qwen3-reranker-0.6b-20` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 70.5 s |
| `qwen3-reranker-0.6b-20` | rerank | qwen3-reranker-0.6b | `qwen3-reranker-0.6b` | 3,660 | 0 | 183 | 1,108,782 | 0 | local | 80.1 s |
| `qwen3-reranker-0.6b-50` | embedding | gemini-embedding | `google/gemini-embedding-001` | 1,113 | 930 | 183 | 3,057 | 0 | 0.000459 | 66.0 s |
| `qwen3-reranker-0.6b-50` | rerank | qwen3-reranker-0.6b | `qwen3-reranker-0.6b` | 9,150 | 0 | 183 | 2,754,170 | 0 | local | 206.6 s |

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

<details><summary><code>qwen3-reranker-0.6b-20</code></summary>

```json
{
  "name": "qwen3-reranker-0.6b-20",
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
      "profile": "qwen3-reranker-0.6b",
      "depth": 20
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>qwen3-reranker-0.6b-50</code></summary>

```json
{
  "name": "qwen3-reranker-0.6b-50",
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
      "profile": "qwen3-reranker-0.6b",
      "depth": 50
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

Dev, cold; llama-server with Vulkan.

- **Qwen3-Reranker-0.6B makes retrieval worse** too: top 20 recall@B2000 0.80 vs 0.89, MRR 0.59 vs 0.71; top 50
  worse (0.75, 0.56). Latency 439 / 478 ms for 20 passages, 1131 / 1210 ms for 50.
- Hypothesis "a local cross-encoder raises MRR and recall@1000 by 5+ points at 100–300 ms": refuted for both local
  models; they are slower than assumed and harmful on top of a strong embedding.
