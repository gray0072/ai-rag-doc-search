# EXP-01 — baselines-dev

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `48c1d1c+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions, 55 answerable (scored), 183 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---:|---|
| `random` | random | fixed-512 | — | 312 | 34 / 474 / 513 | 0.4 s | — |
| `bm25` | bm25 | fixed-512 | — | 312 | 34 / 474 / 513 | 0.2 s | search 0.03 / 0.07 ms |
| `dense` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 0.2 s | embed 0.06 / 0.18 ms, search 0.25 / 0.29 ms |
| `oracle` | oracle | fixed-512 | — | 312 | 34 / 474 / 513 | 0.1 s | — |

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 2000 / 4000 fit at least 0 / 1 / 3 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---:|
| `random` | 0.01 [0.00, 0.02] | 0.01 [0.00, 0.03] | 0.01 [0.00, 0.02] | 0.01 [0.00, 0.02] | 0.02 [0.01, 0.03] | 4,763 |
| `bm25` | 0.29 [0.24, 0.35] | 0.32 [0.26, 0.38] | 0.30 [0.24, 0.36] | 0.27 [0.22, 0.33] | 0.25 [0.21, 0.31] | 2,823 |
| `dense` | **0.69 [0.58, 0.79]** | **0.79 [0.69, 0.87]** | **0.75 [0.65, 0.85]** | **0.62 [0.50, 0.73]** | **0.58 [0.48, 0.67]** | 4,812 |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 659 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B2000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `random` | 0.00 | 0.01 | 0.01 | 0.01 | 0.06 | 0.00 | 0.01 | 0.01 | 0.01 | 0.04 | 0.00 | 0.00 | 0.01 | 0.01 | 0.02 | 474 | 1,423 | 2,371 | 4,763 | 9,496 | 0.000 |
| `bm25` | 0.18 | 0.26 | 0.29 | 0.32 | 0.40 | 0.16 | 0.25 | 0.27 | 0.30 | 0.38 | 0.02 | 0.18 | 0.27 | 0.32 | 0.25 | 296 | 868 | 1,433 | 2,823 | 5,467 | 0.003 |
| `dense` | 0.39 | 0.59 | 0.69 | 0.79 | 0.87 | 0.35 | 0.55 | 0.62 | 0.75 | 0.84 | 0.06 | 0.42 | 0.62 | 0.74 | 0.58 | 470 | 1,430 | 2,389 | 4,812 | 9,574 | 0.006 |
| `oracle` | 0.87 | 1.00 | 1.00 | 1.00 | 1.00 | 0.76 | 0.98 | 1.00 | 1.00 | 1.00 | 0.05 | 0.89 | 1.00 | 1.00 | 1.00 | 506 | 650 | 659 | 659 | 659 | 0.028 |

## Paired comparison with `dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|
| `random` | -0.68 [-0.78, -0.58] worse | -0.77 [-0.86, -0.68] worse | -0.75 [-0.84, -0.64] worse | -0.61 [-0.72, -0.51] worse | -0.56 [-0.65, -0.47] worse |
| `bm25` | -0.39 [-0.47, -0.32] worse | -0.46 [-0.54, -0.39] worse | -0.45 [-0.53, -0.37] worse | -0.35 [-0.43, -0.26] worse | -0.32 [-0.40, -0.25] worse |
| `oracle` | +0.31 [+0.22, +0.42] better | +0.21 [+0.12, +0.31] better | +0.25 [+0.15, +0.36] better | +0.38 [+0.27, +0.49] better | +0.42 [+0.33, +0.51] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|
| `random` | en | 0.01 [0.00, 0.02] | 0.01 [0.00, 0.02] | 0.00 [0.00, 0.00] | 0.01 [0.00, 0.02] | 0.02 [0.00, 0.06] |
| `random` | ru | 0.02 [0.00, 0.05] | 0.04 [0.00, 0.08] | 0.02 [0.00, 0.05] | 0.02 [0.00, 0.05] | 0.02 [0.01, 0.03] |
| `random` | sv | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.01 [0.00, 0.01] |
| `bm25` | en | 0.72 [0.59, 0.82] | 0.75 [0.64, 0.85] | 0.71 [0.58, 0.82] | 0.67 [0.54, 0.78] | 0.63 [0.51, 0.74] |
| `bm25` | ru | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | sv | 0.16 [0.07, 0.26] | 0.22 [0.12, 0.32] | 0.20 [0.11, 0.31] | 0.15 [0.06, 0.24] | 0.13 [0.07, 0.21] |
| `dense` | en | 0.77 [0.66, 0.86] | 0.83 [0.72, 0.92] | 0.78 [0.65, 0.87] | 0.72 [0.60, 0.82] | 0.69 [0.59, 0.79] |
| `dense` | ru | 0.68 [0.56, 0.79] | 0.78 [0.67, 0.88] | 0.75 [0.62, 0.85] | 0.62 [0.50, 0.74] | 0.59 [0.47, 0.70] |
| `dense` | sv | 0.62 [0.48, 0.74] | 0.75 [0.63, 0.87] | 0.73 [0.60, 0.85] | 0.52 [0.38, 0.64] | 0.45 [0.35, 0.55] |
| `oracle` | en | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `oracle` | ru | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |
| `oracle` | sv | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.04 [0.00, 0.09] | 0.00 [0.00, 0.00] | 0.06 [0.00, 0.17] | 0.00 [0.00, 0.00] |
| `bm25` | 0.33 [0.25, 0.42] | 0.33 [0.23, 0.43] | 0.19 [0.11, 0.27] | 0.47 [0.28, 0.64] | 0.44 [0.33, 0.56] | 0.11 [0.00, 0.33] |
| `dense` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.66 [0.46, 0.85] | 0.78 [0.56, 0.97] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.06 [0.00, 0.17] | 0.00 [0.00, 0.00] |
| `bm25` | 0.33 [0.25, 0.42] | 0.33 [0.23, 0.43] | 0.10 [0.00, 0.20] | 0.44 [0.22, 0.61] | 0.44 [0.33, 0.56] | 0.11 [0.00, 0.33] |
| `dense` | 0.77 [0.60, 0.90] | 0.87 [0.63, 1.00] | 0.53 [0.27, 0.80] | 0.67 [0.33, 0.94] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.03 [0.00, 0.10] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | 0.80 [0.60, 0.95] | 0.90 [0.70, 1.00] | 0.50 [0.27, 0.75] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.33 [0.00, 1.00] |
| `dense` | 0.85 [0.70, 1.00] | 0.90 [0.70, 1.00] | 0.75 [0.53, 0.93] | 0.67 [0.33, 0.92] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.10 [0.00, 0.23] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.50] | 0.00 [0.00, 0.00] |
| `bm25` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `dense` | 0.70 [0.50, 0.90] | 0.90 [0.70, 1.00] | 0.65 [0.38, 0.88] | 0.92 [0.75, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=20) | paraphrase (n=10) | aggregation (n=10) | multi-hop (n=6) | detail (n=6) | cross-book (n=3) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | 0.20 [0.05, 0.40] | 0.10 [0.00, 0.30] | 0.08 [0.00, 0.20] | 0.67 [0.33, 1.00] | 0.33 [0.00, 0.67] | 0.00 [0.00, 0.00] |
| `dense` | 0.75 [0.55, 0.95] | 0.80 [0.50, 1.00] | 0.58 [0.33, 0.85] | 0.75 [0.42, 1.00] | 1.00 [1.00, 1.00] | 0.67 [0.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per book: recall@10

| Run | oz (n=21) | alice (n=17) | jungle-book (n=17) |
|---|---|---|---|
| `random` | 0.02 [0.00, 0.04] | 0.02 [0.00, 0.06] | 0.01 [0.00, 0.02] |
| `bm25` | 0.28 [0.21, 0.34] | 0.37 [0.27, 0.47] | 0.33 [0.21, 0.45] |
| `dense` | 0.69 [0.52, 0.83] | 0.87 [0.73, 0.98] | 0.83 [0.67, 0.97] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Failures

### Worst questions of `dense`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-044** (cross-book) Who orders executions in the story?  
recall@10 0.00; first hit: en —, ru —, sv —  
Evidence: “The Queen had only one way of settling all difficulties”  
Top 3 (en):

- `alice/en/c08#006` “’ll fetch the executioner myself,” said the King eagerly, and he hurried off.  Alice thought she might as well go back, and see how the game was going on, as sh…”
- `alice/en/c08#007` “: you’d better ask her about it.”  “She’s in prison,” the Queen said to the executioner: “fetch her here.” And the executioner went off like an arrow.  The Cat’…”
- `alice/en/c08#003` “Queen, in a shrill, loud voice, and the three gardeners instantly jumped up, and began bowing to the King, the Queen, the royal children, and everybody else.  “…”

**oz-025** (paraphrase) Why did Dorothy fear that her disappearance would cost her family money?  
recall@10 0.00; first hit: en —, ru —, sv —  
Evidence: “unless the crops are better this year than they were last, I am sure Uncle Henry cannot afford it”  
Top 3 (en):

- `oz/en/c02#003` “but Dorothy found she was riding quite easily. After the first few whirls around, and one other time when the house tipped badly, she felt as if she were being …”
- `oz/en/c02#002` “and rarely spoke.  It was Toto that made Dorothy laugh, and saved her from growing as gray as her other surroundings. Toto was not gray; he was a little black d…”
- `oz/en/c02#001` “Chapter I. The Cyclone  Dorothy lived in the midst of the great Kansas prairies, with Uncle Henry, who was a farmer, and Aunt Em, who was the farmer’s wife. The…”

**jungle-book-009** (fact) What was the name of the white seal's mother?  
recall@10 0.00; first hit: en 12, ru —, sv 16  
Evidence: “Matkah, his soft, sleek, gentle-eyed wife”  
Top 3 (en):

- `jungle-book/en/c07#001` “The White Seal  Oh! hush thee, my baby, the night is behind us, And black are the waters that sparkled so green. The moon, o’er the combers, looks downward to f…”
- `jungle-book/en/c07#013` “more.”  And Kotick curled up his mustache (it was a beauty) and said, “I am the only white seal that has ever been born on the beaches, and I am the only seal, …”
- `jungle-book/en/c07#003` “Beach, house hunting. Why can’t people stay where they belong?”  “I’ve often thought we should be much happier if we hauled out at Otter Island instead of this …”

**oz-011** (fact) Whom did the Wizard leave to rule the Emerald City when he flew away?  
recall@10 0.00; first hit: en 17, ru 19, sv 23  
Evidence: “While I am gone the Scarecrow will rule over you”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c03#005` “you must go to the City of Emeralds. Perhaps Oz will help you.”  “Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled…”
- `oz/en/c18#003` “I command you to obey him as you would me.”  The balloon was by this time tugging hard at the rope that held it to the ground, for the air within it was hot, an…”

**jungle-book-023** (aggregation) Who spoke for Mowgli at the Council Rock when he was a cub, and how?  
recall@10 0.17; first hit: en 4, ru 37, sv 40  
Evidence: “I speak for the man’s cub” · “I will add one bull, and a fat one”  
Top 3 (en):

- `jungle-book/en/c05#016` “ed up the Council Rock together, and Mowgli spread the skin out on the flat stone where Akela used to sit, and pegged it down with four slivers of bamboo, and A…”
- `jungle-book/en/c01#006` “said Father Wolf.  The Law of the Jungle lays down very clearly that any wolf may, when he marries, withdraw from the Pack he belongs to. But as soon as his cub…”
- `jungle-book/en/c01#019` “cried as though his heart would break; and he had never cried in all his life before.  “Now,” he said, “I will go to men. But first I must say farewell to my mo…”

**oz-036** (aggregation) What obstacles did the travellers meet on the way south to Glinda?  
recall@10 0.25; first hit: en 15, ru 5, sv 10  
Evidence: “they bent down and twined around him” · “a high wall which seemed to be made of white china” · “Where is this great spider of yours now” · “hundreds of the armless Hammer-Heads upon the hillside”  
Top 3 (en):

- `oz/en/c19#003` “inda is a Good Witch, isn’t she?” asked the child.  “The Quadlings think she is good,” said the soldier, “and she is kind to everyone. I have heard that Glinda …”
- `oz/en/c23#003` “by the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red…”
- `oz/en/c15#001` “Chapter XIV. The Winged Monkeys  You will remember there was no road—not even a pathway—between the castle of the Wicked Witch and the Emerald City. When the fo…”

**oz-035** (aggregation) Where did each of Dorothy's three companions end up as a ruler?  
recall@10 0.33; first hit: en 1, ru 4, sv 2  
Evidence: “command the Winged Monkeys to carry you to the gates of the Emerald City” · “I should like nothing better than to rule over them forever” · “Then the beasts bowed down to the Lion as their King”  
Top 3 (en):

- `oz/en/c22#003` “him and said proudly:  “You need fear your enemy no longer.”  Then the beasts bowed down to the Lion as their King, and he promised to come back and rule over t…”
- `oz/en/c14#003` “as good as ever, thanking them over and over again for saving him.  Now that they were reunited, Dorothy and her friends spent a few happy days at the Yellow Ca…”
- `oz/en/c24#003` “good word to say to me.”  “This is all true,” said Dorothy, “and I am glad I was of use to these good friends. But now that each of them has had what he most de…”

**oz-020** (fact) Why did the Wizard decide to let Dorothy see him?  
recall@10 0.33; first hit: en 23, ru 22, sv 10  
Evidence: “when I mentioned your silver shoes he was very much interested” · “I told him about the mark upon your forehead”  
Top 3 (en):

- `oz/en/c12#004` “. In the center of the chair was an enormous Head, without a body to support it or any arms or legs whatever. There was no hair upon this head, but it had eyes …”
- `oz/en/c03#005` “you must go to the City of Emeralds. Perhaps Oz will help you.”  “Where is this city?” asked Dorothy.  “It is exactly in the center of the country, and is ruled…”
- `oz/en/c11#002` “something to eat besides fruit,” said the girl, “and I’m sure Toto is nearly starved. Let us stop at the next house and talk to the people.”  So, when they came…”

**jungle-book-006** (fact) Whom did Mowgli ask to tell Baloo and Bagheera where the monkeys were taking him?  
recall@10 0.33; first hit: en 10, ru 16, sv 32  
Evidence: “Tell Baloo of the Seeonee Pack and Bagheera of the Council Rock”  
Top 3 (en):

- `jungle-book/en/c03#004` “my own, and lead them through the branches all day long.”  “What is this new folly, little dreamer of dreams?” said Bagheera.  “Yes, and throw branches and dirt…”
- `jungle-book/en/c03#005` “leaders. They have no remembrance. They boast and chatter and pretend that they are a great people about to do great affairs in the jungle, but the falling of a…”
- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”

**oz-033** (aggregation) In which forms did Oz appear to Dorothy and each of her three companions?  
recall@10 0.33; first hit: en 4, ru 48, sv —  
Evidence: “I thought Oz was a great Head” · “And I thought Oz was a lovely Lady” · “And I thought Oz was a terrible Beast” · “And I thought Oz was a Ball of Fire”  
Top 3 (en):

- `oz/en/c11#003` “other form that pleases him. But who the real Oz is, when he is in his own form, no living person can tell.”  “That is very strange,” said Dorothy, “but we must…”
- `oz/en/c16#002` “. He had once met the Winged Monkeys in the Land of the West, and he did not wish to meet them again.  The four travelers passed a sleepless night, each thinkin…”
- `oz/en/c11#002` “something to eat besides fruit,” said the girl, “and I’m sure Toto is nearly starved. Let us stop at the next house and talk to the people.”  So, when they came…”

### Largest losses of `bm25` against `dense`

**alice-006** (fact) What did the Duchess's baby turn into after Alice carried it out of the house?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 11, ru —, sv 37  
Evidence: “it was neither more nor less than a pig”  
Top 3 (en):

- `alice/en/c06#004` “as she did so, and giving it a violent shake at the end of every line:  “Speak roughly to your little boy, And beat him when he sneezes: He only does it to anno…”
- `alice/en/c06#003` “a Cheshire cat,” said the Duchess, “and that’s why. Pig!”  She said the last word with such sudden violence that Alice quite jumped; but she saw in another mome…”
- `alice/en/c06#002` “perhaps he can’t help it,” she said to herself; “his eyes are so very nearly at the top of his head. But at any rate he might answer questions.—How am I to get …”

**jungle-book-004** (fact) What did Mowgli bring to the Council Rock to drive off Shere Khan and the wolves who turned against him?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 15, ru —, sv 19  
Evidence: “Mowgli stood upright--the fire pot in his hands”  
Top 3 (en):

- `jungle-book/en/c05#012` “will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, softly! It is all over.”  Akela and Gray Brother ran to…”
- `jungle-book/en/c01#018` “. “There shall be no war between any of us in the Pack. But here is a debt to pay before I go.” He strode forward to where Shere Khan sat blinking stupidly at t…”
- `jungle-book/en/c06#001` “Mowgli’s Song  THAT HE SANG AT THE COUNCIL ROCK WHEN HE DANCED ON SHERE KHAN’S HIDE  The Song of Mowgli—I, Mowgli, am singing. Let the jungle listen to the thin…”

**jungle-book-044** (cross-book) In which story is a human baby raised by wolves?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 31, ru —, sv —  
Evidence: “stood a naked brown baby who could just walk”  
Top 3 (en):

- `oz/en/c01#001` “Introduction  Folklore, legends, myths and fairy tales have followed childhood through the ages, for every healthy youngster has a wholesome and instinctive lov…”
- `oz/en/c13#002` “blew upon a silver whistle that hung around her neck.  At once there came running to her from all directions a pack of great wolves. They had long legs and fier…”
- `jungle-book/en/c01#006` “said Father Wolf.  The Law of the Jungle lays down very clearly that any wolf may, when he marries, withdraw from the Pack he belongs to. But as soon as his cub…”

**jungle-book-024** (aggregation) What did Baloo and Bagheera each teach Mowgli?  
recall@10 0.17, baseline 1.00 (−0.83); first hit: en 7, ru —, sv 13  
Evidence: “Baloo, the Teacher of the Law, taught him the Wood and Water Laws” · “he climbed up for it, and that Bagheera showed him how to do”  
Top 3 (en):

- `jungle-book/en/c03#003` “he reached the ground: “I come for Bagheera and not for thee, fat old Baloo!”  “That is all one to me,” said Baloo, though he was hurt and grieved. “Tell Baghee…”
- `jungle-book/en/c03#002` “an intruder. Then, too, Mowgli was taught the Strangers’ Hunting Call, which must be repeated aloud till it is answered, whenever one of the Jungle-People hunts…”
- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”

**alice-001** (fact) What was written on the label of the bottle Alice found on the glass table?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru —, sv 30  
Evidence: “with the words “DRINK ME,” beautifully printed on it in large letters”  
Top 3 (en):

- `alice/en/c04#002` “a fan and two or three pairs of tiny white kid gloves: she took up the fan and a pair of the gloves, and was just going to leave the room, when her eye fell upo…”
- `alice/en/c01#004` “the loveliest garden you ever saw. How she longed to get out of that dark hall, and wander about among those beds of bright flowers and those cool fountains, bu…”
- `alice/en/c01#005` “indeed: she was now only ten inches high, and her face brightened up at the thought that she was now the right size for going through the little door into that …”

**alice-004** (fact) What did the pebbles thrown in through the window of the White Rabbit's house turn into?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “the pebbles were all turning into little cakes as they lay on the floor”  
Top 3 (en):

- `alice/en/c04#005` “then, saying to herself “This is Bill,” she gave one sharp kick, and waited to see what would happen next.  The first thing she heard was a general chorus of “T…”
- `alice/en/c04#001` “Chapter IV. The Rabbit Sends in a Little Bill  It was the White Rabbit, trotting slowly back again, and looking anxiously about as it went, as if it had lost so…”
- `alice/en/c04#003` “ought! And when I grow up, I’ll write one—but I’m grown up now,” she added in a sorrowful tone; “at least there’s no room to grow up any more here.”  “But then,…”

**alice-021** (paraphrase) Why were the card gardeners colouring the flowers?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 3, ru —, sv —  
Evidence: “this here ought to have been a red rose-tree, and we put a white one in by mistake”  
Top 3 (en):

- `alice/en/c08#002` “ars came jumping merrily along hand in hand, in couples: they were all ornamented with hearts. Next came the guests, mostly Kings and Queens, and among them Ali…”
- `alice/en/c07#007` “high: then she walked down the little passage: and then—she found herself at last in the beautiful garden, among the bright flower-beds and the cool fountains.”
- `alice/en/c08#001` “Chapter VIII. The Queen’s Croquet-Ground  A large rose-tree stood near the entrance of the garden: the roses growing on it were white, but there were three gard…”

**alice-022** (paraphrase) Why did the twelve creatures in the jury box write down who they were?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “for fear they should forget them before the end of the trial”  
Top 3 (en):

- `alice/en/c11#001` “Chapter XI. Who Stole the Tarts?  The King and Queen of Hearts were seated on their throne when they arrived, with a great crowd assembled about them—all sorts …”
- `alice/en/c12#001` “Chapter XII. Alice’s Evidence  “Here!” cried Alice, quite forgetting in the flurry of the moment how large she had grown in the last few minutes, and she jumped…”
- `alice/en/c11#002` “make out who was talking.  Alice could see, as well as if she were looking over their shoulders, that all the jurors were writing down “stupid things!” on their…”

**alice-026** (aggregation) What lessons did the Mock Turtle have at school in the sea?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv —  
Evidence: “Reeling and Writhing, of course, to begin with” · “Ambition, Distraction, Uglification, and Derision” · “Mystery, ancient and modern, with Seaography”  
Top 3 (en):

- `alice/en/c09#005` “getting up and saying, “Thank you, sir, for your interesting story,” but she could not help thinking there must be more to come, so she sat still and said nothi…”
- `alice/en/c09#006` “Gryphon lifted up both its paws in surprise. “What! Never heard of uglifying!” it exclaimed. “You know what to beautify is, I suppose?”  “Yes,” said Alice doubt…”
- `alice/en/c10#004` “mean ‘purpose’?” said Alice.  “I mean what I say,” the Mock Turtle replied in an offended tone. And the Gryphon added “Come, let’s hear some of your adventures.…”

**alice-027** (aggregation) Which creatures were swimming in the pool of tears with Alice?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 30  
Evidence: “it was only a mouse that had slipped in like herself” · “There were a Duck and a Dodo, a Lory and an Eaglet”  
Top 3 (en):

- `alice/en/c02#004` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”
- `alice/en/c06#005` “baby: altogether Alice did not like the look of the thing at all. “But perhaps it was only sobbing,” she thought, and looked into its eyes again, to see if ther…”
- `alice/en/c02#006` “trembling voice, “Let us get to the shore, and then I’ll tell you my history, and you’ll understand why it is I hate cats and dogs.”  It was high time to go, fo…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `dense` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 495 | 495 | 0 | 0 | local | 0.0 s |

## Effective configurations

<details><summary><code>random</code></summary>

```json
{
  "name": "random",
  "description": "Random chunks: the floor of every metric.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 0
    },
    "headers": "none",
    "embedding": "embeddinggemma"
  },
  "retrieval": {
    "mode": "random",
    "k": 10,
    "depth": 50,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>bm25</code></summary>

```json
{
  "name": "bm25",
  "description": "BM25 (k1 1.2, b 0.75, English Porter stemmer) over the same fixed-512 chunks.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 0
    },
    "headers": "none",
    "embedding": "embeddinggemma"
  },
  "retrieval": {
    "mode": "bm25",
    "k": 10,
    "depth": 50,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>dense</code></summary>

```json
{
  "name": "dense",
  "description": "Dense retrieval with EmbeddingGemma over fixed-512 chunks: the baseline.",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 0
    },
    "headers": "none",
    "embedding": "embeddinggemma"
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 50,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  }
}
```

</details>

<details><summary><code>oracle</code></summary>

```json
{
  "name": "oracle",
  "description": "The chunks that hold the evidence: the ceiling of fixed-512 and a check of the harness (recall@20 must be 1.0).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "fixed",
      "size": 512,
      "overlap": 0
    },
    "headers": "none",
    "embedding": "embeddinggemma"
  },
  "retrieval": {
    "mode": "oracle",
    "k": 10,
    "depth": 50,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "seed": 1
  }
}
```

</details>

## Conclusion

The dev numbers of the EXP-01 baselines, the reference for tuning in I05 and later (`lab eval diff` against
`2026-12-10_EXP-01_baselines-dev.json#dense`). Conclusions are drawn on test: see
[2026-12-10_EXP-01_baselines-test.md](2026-12-10_EXP-01_baselines-test.md). The dev picture is the same: dense 0.69
recall@5 over the three languages, BM25 0.29, random 0.01, oracle 1.00.
