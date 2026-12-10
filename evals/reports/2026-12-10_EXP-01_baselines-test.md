# EXP-01 — baselines-test

| | |
|---|---|
| Date | 2026-12-10 |
| Commit | `48c1d1c+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `test`: 89 questions, 80 answerable (scored), 267 queries in en, ru, sv |
| Tokens | `o200k_base` (chunk sizes, budgets, tokens@k) |
| Baseline | `dense` |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |

## Configurations

| Run | Mode | Chunking | Embedding | Chunks | Tokens per chunk (min / avg / max) | Index build | Query time (median / p95) |
|---|---|---|---|---:|---|---:|---|
| `random` | random | fixed-512 | — | 312 | 34 / 474 / 513 | 0.3 s | — |
| `bm25` | bm25 | fixed-512 | — | 312 | 34 / 474 / 513 | 0.2 s | search 0.03 / 0.07 ms |
| `dense` | dense | fixed-512 | embeddinggemma (`text-embedding-embeddinggemma-300m`) | 312 | 34 / 474 / 513 | 0.2 s | embed 0.07 / 0.36 ms, search 0.30 / 0.46 ms |
| `oracle` | oracle | fixed-512 | — | 312 | 34 / 474 / 513 | 0.2 s | — |

Query time is per query and stage. The embed stage includes the embedding cache: a cached query vector takes a fraction of a millisecond, a call to the model tens of milliseconds (see Cost for how many came from the cache).

With chunks of at most 513 tokens, the budgets 500 / 1000 / 2000 / 4000 fit at least 0 / 1 / 3 / 7 chunks of the baseline (chunks are taken in rank order while they fit, so a budget smaller than one chunk retrieves nothing).

## Main results

All languages, answerable questions. Mean [95% CI]. Bold: the best candidate run (random and oracle excluded).

| Run | recall@5 | recall@10 | full@10 | recall@B2000 | mrr | tokens@10 |
|---|---|---|---|---|---|---:|
| `random` | 0.01 [0.00, 0.03] | 0.03 [0.01, 0.05] | 0.03 [0.01, 0.05] | 0.01 [0.00, 0.03] | 0.02 [0.01, 0.03] | 4,749 |
| `bm25` | 0.28 [0.24, 0.32] | 0.32 [0.28, 0.36] | 0.30 [0.25, 0.34] | 0.27 [0.23, 0.31] | 0.23 [0.19, 0.26] | 2,864 |
| `dense` | **0.67 [0.59, 0.75]** | **0.76 [0.68, 0.83]** | **0.71 [0.62, 0.79]** | **0.59 [0.50, 0.67]** | **0.53 [0.46, 0.61]** | 4,757 |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] | 626 |

### All metrics

Point estimates. recall@k: share of evidence spans covered by the top k; full@k: all spans covered; recall@Bn: within n tokens; tokens@k: tokens of the top k; density: evidence characters / retrieved characters at 2000 tokens.

| Run | recall@1 | recall@3 | recall@5 | recall@10 | recall@20 | full@1 | full@3 | full@5 | full@10 | full@20 | recall@B500 | recall@B1000 | recall@B2000 | recall@B4000 | mrr | tokens@1 | tokens@3 | tokens@5 | tokens@10 | tokens@20 | density@B2000 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `random` | 0.01 | 0.01 | 0.01 | 0.03 | 0.06 | 0.01 | 0.01 | 0.01 | 0.03 | 0.05 | 0.00 | 0.01 | 0.01 | 0.02 | 0.02 | 480 | 1,415 | 2,375 | 4,749 | 9,502 | 0.000 |
| `bm25` | 0.15 | 0.26 | 0.28 | 0.32 | 0.39 | 0.15 | 0.25 | 0.26 | 0.30 | 0.38 | 0.01 | 0.17 | 0.27 | 0.31 | 0.23 | 300 | 887 | 1,462 | 2,864 | 5,628 | 0.003 |
| `dense` | 0.38 | 0.56 | 0.67 | 0.76 | 0.84 | 0.36 | 0.54 | 0.63 | 0.71 | 0.81 | 0.05 | 0.41 | 0.59 | 0.74 | 0.53 | 468 | 1,419 | 2,375 | 4,757 | 9,525 | 0.006 |
| `oracle` | 0.90 | 1.00 | 1.00 | 1.00 | 1.00 | 0.83 | 0.99 | 1.00 | 1.00 | 1.00 | 0.08 | 0.91 | 1.00 | 1.00 | 1.00 | 501 | 620 | 626 | 626 | 626 | 0.031 |

## Paired comparison with `dense`

Run − baseline on the same questions, 95% CI. "no difference" when the interval contains 0.

| Run | Δ recall@5 | Δ recall@10 | Δ full@10 | Δ recall@B2000 | Δ mrr |
|---|---|---|---|---|---|
| `random` | -0.66 [-0.73, -0.58] worse | -0.73 [-0.80, -0.65] worse | -0.68 [-0.76, -0.60] worse | -0.58 [-0.65, -0.49] worse | -0.51 [-0.59, -0.44] worse |
| `bm25` | -0.39 [-0.46, -0.32] worse | -0.44 [-0.51, -0.37] worse | -0.41 [-0.49, -0.34] worse | -0.32 [-0.39, -0.25] worse | -0.31 [-0.37, -0.24] worse |
| `oracle` | +0.33 [+0.25, +0.41] better | +0.24 [+0.17, +0.31] better | +0.29 [+0.21, +0.38] better | +0.41 [+0.33, +0.49] better | +0.47 [+0.39, +0.54] better |

## Per language

| Run | Language | recall@5 | recall@10 | full@10 | recall@B2000 | mrr |
|---|---|---|---|---|---|---|
| `random` | en | 0.00 [0.00, 0.00] | 0.03 [0.00, 0.07] | 0.03 [0.00, 0.06] | 0.00 [0.00, 0.00] | 0.01 [0.01, 0.02] |
| `random` | ru | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.01 [0.00, 0.01] |
| `random` | sv | 0.04 [0.01, 0.09] | 0.06 [0.02, 0.12] | 0.05 [0.01, 0.10] | 0.04 [0.00, 0.09] | 0.04 [0.01, 0.09] |
| `bm25` | en | 0.72 [0.63, 0.82] | 0.80 [0.71, 0.88] | 0.74 [0.64, 0.84] | 0.70 [0.61, 0.79] | 0.58 [0.50, 0.67] |
| `bm25` | ru | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | sv | 0.12 [0.06, 0.19] | 0.16 [0.09, 0.24] | 0.15 [0.08, 0.24] | 0.11 [0.05, 0.18] | 0.10 [0.06, 0.15] |
| `dense` | en | 0.73 [0.64, 0.82] | 0.82 [0.74, 0.89] | 0.76 [0.66, 0.85] | 0.71 [0.61, 0.81] | 0.60 [0.52, 0.68] |
| `dense` | ru | 0.76 [0.66, 0.84] | 0.79 [0.70, 0.87] | 0.75 [0.65, 0.84] | 0.64 [0.53, 0.74] | 0.58 [0.49, 0.68] |
| `dense` | sv | 0.52 [0.41, 0.63] | 0.67 [0.56, 0.77] | 0.61 [0.50, 0.73] | 0.42 [0.32, 0.53] | 0.41 [0.33, 0.51] |
| `oracle` | en | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] |
| `oracle` | ru | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] |
| `oracle` | sv | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [0.99, 1.00] | 1.00 [1.00, 1.00] |

## Per type: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `random` | 0.05 [0.01, 0.09] | 0.00 [0.00, 0.00] | 0.01 [0.00, 0.03] | 0.06 [0.00, 0.13] | 0.04 [0.00, 0.11] | 0.00 [0.00, 0.00] |
| `bm25` | 0.34 [0.29, 0.40] | 0.31 [0.23, 0.38] | 0.26 [0.16, 0.37] | 0.39 [0.30, 0.48] | 0.30 [0.19, 0.41] | 0.25 [0.08, 0.33] |
| `dense` | 0.75 [0.61, 0.88] | 0.77 [0.62, 0.90] | 0.65 [0.46, 0.83] | 0.83 [0.67, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type: full@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `random` | 0.04 [0.01, 0.08] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.04 [0.00, 0.11] | 0.04 [0.00, 0.11] | 0.00 [0.00, 0.00] |
| `bm25` | 0.33 [0.28, 0.39] | 0.31 [0.23, 0.38] | 0.18 [0.08, 0.31] | 0.33 [0.19, 0.48] | 0.30 [0.19, 0.41] | 0.25 [0.08, 0.33] |
| `dense` | 0.73 [0.59, 0.86] | 0.77 [0.62, 0.90] | 0.46 [0.21, 0.72] | 0.74 [0.48, 0.96] | 0.81 [0.59, 0.96] | 0.83 [0.50, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, en only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `random` | 0.03 [0.00, 0.09] | 0.00 [0.00, 0.00] | 0.03 [0.00, 0.08] | 0.00 [0.00, 0.00] | 0.11 [0.00, 0.33] | 0.00 [0.00, 0.00] |
| `bm25` | 0.83 [0.70, 0.94] | 0.85 [0.62, 1.00] | 0.63 [0.42, 0.83] | 0.89 [0.78, 1.00] | 0.78 [0.56, 1.00] | 0.75 [0.25, 1.00] |
| `dense` | 0.78 [0.64, 0.92] | 0.92 [0.77, 1.00] | 0.74 [0.56, 0.90] | 0.89 [0.78, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, ru only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `random` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `dense` | 0.80 [0.66, 0.94] | 0.85 [0.62, 1.00] | 0.62 [0.40, 0.85] | 0.83 [0.61, 1.00] | 0.89 [0.67, 1.00] | 0.75 [0.25, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per type, sv only: recall@10

| Run | fact (n=32) | paraphrase (n=13) | aggregation (n=13) | multi-hop (n=9) | detail (n=9) | cross-book (n=4) |
|---|---|---|---|---|---|---|
| `random` | 0.11 [0.03, 0.23] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.17 [0.00, 0.39] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |
| `bm25` | 0.19 [0.06, 0.34] | 0.08 [0.00, 0.23] | 0.15 [0.00, 0.31] | 0.28 [0.00, 0.56] | 0.11 [0.00, 0.33] | 0.00 [0.00, 0.00] |
| `dense` | 0.67 [0.52, 0.83] | 0.54 [0.31, 0.77] | 0.60 [0.37, 0.80] | 0.78 [0.56, 0.94] | 0.67 [0.33, 0.89] | 1.00 [1.00, 1.00] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Per book: recall@10

| Run | oz (n=33) | alice (n=24) | jungle-book (n=23) |
|---|---|---|---|
| `random` | 0.03 [0.01, 0.06] | 0.04 [0.00, 0.08] | 0.02 [0.00, 0.05] |
| `bm25` | 0.30 [0.25, 0.36] | 0.33 [0.27, 0.39] | 0.33 [0.25, 0.43] |
| `dense` | 0.77 [0.66, 0.88] | 0.83 [0.71, 0.91] | 0.67 [0.51, 0.83] |
| `oracle` | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] | 1.00 [1.00, 1.00] |

## Failures

### Worst questions of `dense`

Lowest recall@10 over the languages (ties: lowest MRR). First hit: rank of the first chunk that covers evidence, per language (— = not in the list).

**alice-010** (fact) Where was Alice when she woke up from her dream?  
recall@10 0.00; first hit: en —, ru —, sv —  
Evidence: “found herself lying on the bank, with her head in the lap of her sister”  
Top 3 (en):

- `alice/en/c12#005` “from the trees upon her face.  “Wake up, Alice dear!” said her sister; “Why, what a long sleep you’ve had!”  “Oh, I’ve had such a curious dream!” said Alice, an…”
- `alice/en/c01#003` “, you know. But do cats eat bats, I wonder?” And here Alice began to get rather sleepy, and went on saying to herself, in a dreamy sort of way, “Do cats eat bat…”
- `alice/en/c02#004` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”

**jungle-book-036** (detail) How much reward had the Government set on Shere Khan's life?  
recall@10 0.00; first hit: en 45, ru —, sv 44  
Evidence: “the Government has set a hundred rupees on his life”  
Top 3 (en):

- `jungle-book/en/c01#015` “Shere Khan with his following of scrap-fed wolves walked to and fro openly being flattered. Bagheera lay close to Mowgli, and the fire pot was between Mowgli’s …”
- `jungle-book/en/c01#016` “bone. He is a man, a man’s child, and from the marrow of my bones I hate him!”  Then more than half the Pack yelled: “A man! A man! What has a man to do with us…”
- `jungle-book/en/c05#012` “will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, softly! It is all over.”  Akela and Gray Brother ran to…”

**jungle-book-005** (fact) Where did the Bandar-log carry Mowgli?  
recall@10 0.00; first hit: en 32, ru 32, sv 50  
Evidence: “The Bandar-log have taken him beyond the river to the monkey city--to the Cold Lairs”  
Top 3 (en):

- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”
- `jungle-book/en/c03#015` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”
- `jungle-book/en/c03#007` “Had they been alone they could have gone twice as fast, but the boy’s weight held them back. Sick and giddy as Mowgli was he could not help enjoying the wild ru…”

**oz-024** (paraphrase) Why was the little old man from Omaha glad to give up his throne and leave?  
recall@10 0.00; first hit: en 25, ru 24, sv 33  
Evidence: “I am tired of being such a humbug” · “I’d much rather go back to Kansas with you and be in a circus again”  
Top 3 (en):

- `oz/en/c19#001` “Chapter XVIII. Away to the South  Dorothy wept bitterly at the passing of her hope to get home to Kansas again; but when she thought it all over she was glad sh…”
- `oz/en/c16#007` “.  “Why, as for that,” answered Oz, “I think you are wrong to want a heart. It makes most people unhappy. If you only knew it, you are in luck not to have a hea…”
- `oz/en/c24#003` “good word to say to me.”  “This is all true,” said Dorothy, “and I am glad I was of use to these good friends. But now that each of them has had what he most de…”

**oz-008** (fact) What did the Wizard demand from Dorothy before he would send her back to Kansas?  
recall@10 0.00; first hit: en 20, ru 30, sv 16  
Evidence: “Kill the Wicked Witch of the West,” answered Oz”  
Top 3 (en):

- `oz/en/c12#004` “. In the center of the chair was an enormous Head, without a body to support it or any arms or legs whatever. There was no hair upon this head, but it had eyes …”
- `oz/en/c16#007` “.  “Why, as for that,” answered Oz, “I think you are wrong to want a heart. It makes most people unhappy. If you only knew it, you are in luck not to have a hea…”
- `oz/en/c11#003` “other form that pleases him. But who the real Oz is, when he is in his own form, no living person can tell.”  “That is very strange,” said Dorothy, “but we must…”

**jungle-book-015** (fact) What did Mowgli do with Shere Khan's skin?  
recall@10 0.00; first hit: en 19, ru 16, sv 19  
Evidence: “pegged it down with four slivers of bamboo”  
Top 3 (en):

- `jungle-book/en/c05#012` “will be fighting one another. Drive them away, Akela. Hai, Rama! Hai, hai, hai! my children. Softly now, softly! It is all over.”  Akela and Gray Brother ran to…”
- `jungle-book/en/c01#018` “. “There shall be no war between any of us in the Pack. But here is a debt to pay before I go.” He strode forward to where Shere Khan sat blinking stupidly at t…”
- `jungle-book/en/c01#015` “Shere Khan with his following of scrap-fed wolves walked to and fro openly being flattered. Bagheera lay close to Mowgli, and the fire pot was between Mowgli’s …”

**oz-031** (aggregation) What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?  
recall@10 0.00; first hit: en 11, ru 12, sv 35  
Evidence: “took up a measure of bran, which he mixed with a great many pins and needles” · “a pretty heart, made entirely of silk and stuffed with sawdust” · “poured into a green-gold dish, beautifully carved”  
Top 3 (en):

- `oz/en/c20#002` “and very good brains, too,” said the Scarecrow.  “If Oz had taken a dose of the same courage he gave me,” added the Lion, “he would have been a brave man.”  Dor…”
- `oz/en/c14#002` “soldering and polishing and pounding at the legs and body and head of the Tin Woodman, until at last he was straightened out into his old form, and his joints w…”
- `oz/en/c16#003` “The Lion thought it might be as well to frighten the Wizard, so he gave a large, loud roar, which was so fierce and dreadful that Toto jumped away from him in a…”

**jungle-book-010** (fact) Who gave Rikki-tikki advice in the house before his fight with Nag?  
recall@10 0.00; first hit: en 14, ru 12, sv 14  
Evidence: “Chuchundra, the muskrat, who never comes out into the middle of the floor”  
Top 3 (en):

- `jungle-book/en/c09#008` “bottom of the smooth plaster wall there was a brick pulled out to make a sluice for the bath water, and as Rikki-tikki stole in by the masonry curb where the ba…”
- `jungle-book/en/c09#004` “the ground, he stayed balancing to and fro exactly as a dandelion tuft balances in the wind, and he looked at Rikki-tikki with the wicked snake’s eyes that neve…”
- `jungle-book/en/c09#009` “cool till daytime.”  There was no answer from outside, so Rikki-tikki knew Nagaina had gone away. Nag coiled himself down, coil by coil, round the bulge at the …”

**oz-038** (aggregation) In what order did Dorothy meet her three companions?  
recall@10 0.22; first hit: en 7, ru 11, sv 10  
Evidence: “Its head was a small sack stuffed with straw” · “a man made entirely of tin” · “a great Lion bounded into the road”  
Top 3 (en):

- `oz/en/c14#003` “as good as ever, thanking them over and over again for saving him.  Now that they were reunited, Dorothy and her friends spent a few happy days at the Yellow Ca…”
- `oz/en/c23#003` “by the fields and across the pretty bridges until they saw before them a very beautiful Castle. Before the gates were three young girls, dressed in handsome red…”
- `oz/en/c04#001` “Chapter III. How Dorothy Saved the Scarecrow  When Dorothy was left alone she began to feel hungry. So she went to the cupboard and cut herself some bread, whic…”

**jungle-book-025** (aggregation) Which three animals came to the Cold Lairs to rescue Mowgli from the monkeys?  
recall@10 0.33; first hit: en 5, ru 4, sv 4  
Evidence: “Bagheera had fought his way to the tank where the monkeys could not follow” · “they, the Bandar-log, fear Kaa the Rock Snake” · “Begins now the dance--the Dance of the Hunger of Kaa”  
Top 3 (en):

- `jungle-book/en/c03#013` “of pride. “To think of one so young remembering the Master Word for the birds too while he was being pulled across trees!”  “It was most firmly driven into him,…”
- `jungle-book/en/c03#015` “all would begin again till they grew tired of the city and went back to the tree-tops, hoping the Jungle-People would notice them.  Mowgli, who had been trained…”
- `jungle-book/en/c03#006` “Bandar-log think now the jungle will think later,” and that comforted them a great deal. None of the beasts could reach them, but on the other hand none of the …”

### Largest losses of `bm25` against `dense`

**alice-035** (detail) How tall was Alice after she drank from the first bottle?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 31, ru —, sv 48  
Evidence: “she was now only ten inches high”  
Top 3 (en):

- `alice/en/c01#004` “the loveliest garden you ever saw. How she longed to get out of that dark hall, and wander about among those beds of bright flowers and those cool fountains, bu…”
- `alice/en/c04#002` “a fan and two or three pairs of tiny white kid gloves: she took up the fan and a pair of the gloves, and was just going to leave the room, when her eye fell upo…”
- `alice/en/c04#006` “-pigs, who were giving it something out of a bottle. They all made a rush at Alice the moment she appeared; but she ran off as hard as she could, and soon found…”

**jungle-book-018** (paraphrase) What lesson did the old elephant's mother teach him while he was still a calf?  
recall@10 0.00, baseline 1.00 (−1.00); first hit: en 12, ru —, sv —  
Evidence: “elephants who were afraid always got hurt”  
Top 3 (en):

- `jungle-book/en/c11#007` “things--the wild elephant. He turned where he was lying all along on Pudmini’s back and said, “What is that? I did not know of a man among the plains-drivers wh…”
- `jungle-book/en/c03#001` “Kaa’s Hunting  His spots are the joy of the Leopard: his horns are the Buffalo’s pride. Be clean, for the strength of the hunter is known by the gloss of his hi…”
- `jungle-book/en/c11#005` “re! Arre! Hai! Yai! Kya-a-ah!” he would shout, and the big fight between Kala Nag and the wild elephant would sway to and fro across the Keddah, and the old ele…”

**oz-010** (fact) What two trades did the Wizard follow before he came to Oz?  
recall@10 0.00, baseline 0.83 (−0.83); first hit: en 19, ru —, sv 36  
Evidence: “When I grew up I became a ventriloquist” · “I tired of that, and became a balloonist”  
Top 3 (en):

- `oz/en/c16#001` “Chapter XV. The Discovery of Oz, the Terrible  The four travelers walked up to the great gate of Emerald City and rang the bell. After ringing several times, it…”
- `oz/en/c03#003` “Witch of the North.”  “Oh, gracious!” cried Dorothy. “Are you a real witch?”  “Yes, indeed,” answered the little woman. “But I am a good witch, and the people l…”
- `oz/en/c12#006` “are you, and why do you seek me?”  Now the Scarecrow, who had expected to see the great Head Dorothy had told him of, was much astonished; but he answered her b…”

**oz-032** (aggregation) What did the Wicked Witch of the West send against the travellers, one after another?  
recall@10 0.27, baseline 1.00 (−0.73); first hit: en 5, ru —, sv —  
Evidence: “there came running to her from all directions a pack of great wolves” · “a great flock of wild crows came flying toward her” · “a swarm of black bees came flying toward her” · “gave them sharp spears, telling them to go to the strangers and destroy them” · “So the Wicked Witch took the Golden Cap from her cupboard”  
Top 3 (en):

- `oz/en/c16#001` “Chapter XV. The Discovery of Oz, the Terrible  The four travelers walked up to the great gate of Emerald City and rang the bell. After ringing several times, it…”
- `oz/en/c16#002` “. He had once met the Winged Monkeys in the Land of the West, and he did not wish to meet them again.  The four travelers passed a sleepless night, each thinkin…”
- `oz/en/c12#005` “Help me and I will help you.”  “What must I do?” asked the girl.  “Kill the Wicked Witch of the West,” answered Oz.  “But I cannot!” exclaimed Dorothy, greatly …”

**alice-002** (fact) What did Alice first take the Mouse in the pool for?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 30  
Evidence: “at first she thought it must be a walrus or hippopotamus”  
Top 3 (en):

- `alice/en/c02#004` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”
- `alice/en/c02#005` “’t like cats.”  “Not like cats!” cried the Mouse, in a shrill, passionate voice. “Would you like cats if you were me?”  “Well, perhaps not,” said Alice in a soo…”
- `alice/en/c12#005` “from the trees upon her face.  “Wake up, Alice dear!” said her sister; “Why, what a long sleep you’ve had!”  “Oh, I’ve had such a curious dream!” said Alice, an…”

**alice-005** (fact) What did the Caterpillar tell Alice about the two sides of the mushroom?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 31  
Evidence: “One side will make you grow taller, and the other side will make you grow shorter”  
Top 3 (en):

- `alice/en/c05#003` “.  “Not quite right, I’m afraid,” said Alice, timidly; “some of the words have got altered.”  “It is wrong from beginning to end,” said the Caterpillar decidedl…”
- `alice/en/c04#007` “a dear little puppy it was!” said Alice, as she leant against a buttercup to rest herself, and fanned herself with one of the leaves: “I should have liked teach…”
- `alice/en/c10#004` “mean ‘purpose’?” said Alice.  “I mean what I say,” the Mock Turtle replied in an offended tone. And the Gryphon added “Come, let’s hear some of your adventures.…”

**alice-007** (fact) What riddle did the Hatter ask Alice at the tea-party?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 18  
Evidence: “Why is a raven like a writing-desk?”  
Top 3 (en):

- `alice/en/c07#001` “Chapter VII. A Mad Tea-Party  There was a table set out under a tree in front of the house, and the March Hare and the Hatter were having tea at it: a Dormouse …”
- `alice/en/c07#003` “I was going to remark myself.”  “Have you guessed the riddle yet?” the Hatter said, turning to Alice again.  “No, I give it up,” Alice replied: “what’s the answ…”
- `alice/en/c07#002` “Hare, “that ‘I like what I get’ is the same thing as ‘I get what I like’!”  “You might just as well say,” added the Dormouse, who seemed to be talking in his sl…”

**alice-009** (fact) Who was on trial in the court of the King and Queen of Hearts, and for what?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru —, sv —  
Evidence: “The Knave of Hearts, he stole those tarts”  
Top 3 (en):

- `alice/en/c11#001` “Chapter XI. Who Stole the Tarts?  The King and Queen of Hearts were seated on their throne when they arrived, with a great crowd assembled about them—all sorts …”
- `alice/en/c11#002` “make out who was talking.  Alice could see, as well as if she were looking over their shoulders, that all the jurors were writing down “stupid things!” on their…”
- `alice/en/c11#005` “, with an anxious look at the Queen, who was reading the list of singers.  “You may go,” said the King, and the Hatter hurriedly left the court, without even wa…”

**alice-011** (fact) What rule did the King read out to send Alice out of the court?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 1, ru —, sv 40  
Evidence: “Rule Forty-two. All persons more than a mile high to leave the court”  
Top 3 (en):

- `alice/en/c12#002` “important—” as if he were trying which word sounded best.  Some of the jury wrote it down “important,” and some “unimportant.” Alice could see this, as she was …”
- `alice/en/c11#005` “, with an anxious look at the Queen, who was reading the list of singers.  “You may go,” said the King, and the Hatter hurriedly left the court, without even wa…”
- `alice/en/c11#002` “make out who was talking.  Alice could see, as well as if she were looking over their shoulders, that all the jurors were writing down “stupid things!” on their…”

**alice-015** (fact) How did the pool of tears come about?  
recall@10 0.33, baseline 1.00 (−0.67); first hit: en 2, ru —, sv —  
Evidence: “she went on all the same, shedding gallons of tears”  
Top 3 (en):

- `alice/en/c02#004` “to the seaside once in her life, and had come to the general conclusion, that wherever you go to on the English coast you find a number of bathing machines in t…”
- `alice/en/c02#001` “Chapter II. The Pool of Tears  “Curiouser and curiouser!” cried Alice (she was so much surprised, that for the moment she quite forgot how to speak good English…”
- `alice/en/c02#005` “’t like cats.”  “Not like cats!” cried the Mouse, in a shrill, passionate voice. “Would you like cats if you were me?”  “Well, perhaps not,” said Alice in a soo…”

## Cost

Tokens sent to an answer model are the tokens@k above. AI calls of the runs (chunks and queries embedded; a cache hit costs nothing):

| Run | Profile | Model | Texts | From cache | Requests | Input tokens | USD | Provider time |
|---|---|---|---:|---:|---:|---:|---:|---:|
| `dense` | embeddinggemma | `text-embedding-embeddinggemma-300m` | 579 | 579 | 0 | 0 | local | 0.0 s |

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

The harness behaves: the oracle covers every evidence span at k ≥ 3 (recall@20 1.00 at every chunk size the unit
tests try) and random chunks score 0.01–0.03. Against the hypotheses written before the run (research plan EXP-01):

- **Dense on English: as expected, slightly above.** EmbeddingGemma over fixed-512 reaches recall@5 0.73 [0.64, 0.82]
  and recall@10 0.82 [0.74, 0.89] on the English questions. Over all three languages it is 0.67 / 0.76.
- **BM25 is not behind dense on English; it is useless across languages.** On English questions the paired difference
  bm25 − dense is −0.02 [−0.10, +0.05] for recall@10 and −0.01 [−0.10, +0.07] for recall@5: no difference. Even on
  `paraphrase` questions BM25 finds 0.85 (dense 0.92, n = 13, intervals overlap), so the expected gap on paraphrases
  did not show: the questions still share rare content words (names, objects) with the text. Russian questions get
  nothing (0.00), Swedish ones only what names share (0.16). Hybrid (EXP-05) therefore needs the query in English, or
  only helps English questions.
- **Cross-lingual dense works for Russian, less for Swedish**: recall@10 en 0.82, ru 0.79, sv 0.67; recall@B2000
  en 0.71, ru 0.64, sv 0.42. Swedish is the weak language of EmbeddingGemma here (input for EXP-04 and EXP-11).
- **Closed-book correctness is far below the hypothesized ≥ 60%** (separate sheets, 30 English test questions, graded
  by the agent): deepseek-flash 43% [27%, 61%] correct, gemma-e4b 13% [5%, 30%]; 37% and 30% of the answers are
  refusals. The golden questions are mostly about details the models do not remember, so a correct RAG answer mostly
  proves retrieval; the confident wrong answers (sorrel for camomile, the Lion carried out of the poppies) show why
  faithfulness has to be measured.
- **Cost of the token budget**: with 512-token chunks a budget of 2000 tokens holds 3 chunks and loses a quarter of
  the evidence (dense recall@B2000 0.59 vs recall@10 0.76 at 4,757 tokens). The worst failures are chunk boundaries
  (alice-010: the evidence ends in the chunk before the retrieved one) and multi-span aggregation questions
  (full@10 0.46). Both are the subject of the chunking study (EXP-02).

Cost: building the dense index cold took 8.4 s (312 chunks embedded locally), a cold query ≈ 20 ms, a warm one well
under 1 ms; a warm evaluation of all 450 queries takes < 10 s. Note: the test split was run three times with the same
configurations while the report format was finished (see test-runs.md); nothing was tuned.
