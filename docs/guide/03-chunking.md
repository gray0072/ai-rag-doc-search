# 3. Chunking

> [Docs](../README.md) › [Guide](README.md) › 3. Chunking

Before a document can be searched, it is cut into chunks; each chunk gets one vector. How you cut decides what the
search can find and how much useless text the answer model reads. This chapter compares seven strategies and many
sizes at equal token budgets (EXP-02 and EXP-03, iteration [I05](../plan/iterations/I05-chunking-study.md)).

## The question

Which chunking gives the answer model the most evidence for a fixed number of tokens? Fixed windows or the document's
own structure (sentences, paragraphs)? Which size? Does overlap help?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-02--chunking-strategy) and the I05 plan:

- `paragraph-pack` beats `fixed` by a few points at the same budget.
- `paragraph` (one paragraph per chunk) is worst on *Alice*, with its many short dialogue lines.
- `parent-child` (search small pieces, return the larger parent) is best at recall@B2000.
- `semantic` splitting does not justify its cost (one embedding per sentence).
- Smaller chunks win at a small budget; size matters little at 4000 tokens; overlap helps `fixed` and is useless for
  paragraph-aligned chunks.

## Setup

EmbeddingGemma (local), dense search, no reranker; the test split has 80 answerable questions × en/ru/sv. The
strategies ([spec 04](../spec/04-chunking.md)):

| Strategy | How it cuts |
|---|---|
| `fixed-N` | windows of N tokens, anywhere in the text |
| `sentence-pack-N` | whole sentences packed up to N tokens |
| `paragraph-pack-N` | whole paragraphs packed up to N tokens (long paragraphs split at sentences) |
| `paragraph-64-512` | one paragraph per chunk; paragraphs under 64 tokens merged with the next, longer than 512 split by sentences |
| `sentence-window-W` | one sentence is embedded, the sentence with W neighbors on each side is returned |
| `parent-child-C-P` | children of C tokens are embedded, their parent of P tokens is returned |
| `semantic-p95` | a new chunk where the distance between neighbor sentence vectors is in the top 5% of the chapter |

## Results

Test, mean [95% CI] ([EXP-02 test](../../evals/reports/2026-12-10_EXP-02_strategies-test.md),
[EXP-03 test](../../evals/reports/2026-12-10_EXP-03_sizes-test.md),
[I05 Result](../plan/iterations/I05-chunking-study.md#result)):

| Run | recall@10 | recall@B1000 | recall@B2000 | MRR | tokens@10 |
|---|---|---|---|---|---:|
| `fixed-512` (old default) | 0.76 [0.68, 0.83] | 0.41 [0.33, 0.51] | 0.59 [0.50, 0.67] | 0.53 | 4,757 |
| `fixed-256` | 0.70 | 0.53 | 0.64 | 0.48 | 2,479 |
| `sentence-pack-256` | 0.71 | 0.57 | 0.68 | 0.50 | 2,247 |
| `paragraph-pack-128` | 0.67 | 0.66 | 0.75 [0.68, 0.82] | 0.51 | 979 |
| **`paragraph-pack-256-o1`** (new default) | 0.73 [0.65, 0.80] | 0.64 [0.56, 0.71] | 0.71 [0.63, 0.78] | 0.55 | 2,053 |
| `paragraph-64-512` | 0.66 | 0.63 | 0.73 | 0.49 | 1,181 |
| `sentence-window-2` | 0.52 | 0.48 | 0.57 | 0.39 | 1,355 |
| `parent-child-128-1024` | 0.88 [0.83, 0.93] | 0.48 | 0.66 | 0.70 | 8,855 |
| `semantic-p95` | 0.75 | 0.50 | 0.66 | 0.51 | 3,277 |

The new default against `fixed-512`: recall@B1000 **+0.22 [+0.13, +0.31]**, recall@B2000 **+0.12 [+0.05, +0.20]**,
recall@10 −0.03 [−0.10, +0.04] (no difference), with less than half the tokens in the top 10. The gain is largest for
Russian and Swedish questions (B2000 +0.13 and +0.16; English +0.07 [−0.01, +0.16])
([findings, EXP-03](../research/findings.md)).

The recall@B curve shows why big chunks lose at a budget: `fixed-512` has 0.05 at B500 and 0.41 at B1000, because only
0 or 1 such chunk fits ([EXP-02 test, recall@B curve](../../evals/reports/2026-12-10_EXP-02_strategies-test.md#recallb-curve)).

**Structure against size.** At the same 256 tokens, `paragraph-pack` − `fixed` is +0.08 [+0.00, +0.16] at B1000 and
+0.05 [−0.01, +0.11] at B2000: respecting paragraphs adds a few points, at the edge of the interval.

**Overlap.** One paragraph of overlap at 256 tokens adds +0.03 [−0.01, +0.07] (no difference); two paragraphs are worse
than one; 20% overlap lifts `fixed-256` from 0.64 to 0.70 at B2000 and does nothing for `fixed-512`.

**Hypotheses.** `paragraph-pack` beats `fixed`: met at B1000. `paragraph` worst on *Alice*: refuted (merging short
lines up to 64 tokens made it the best at the budgets). `parent-child` best at B2000: refuted (best at recall@k with
1024-token parents, but those parents are too big for a budget). `semantic` not worth it: met (equal to
`sentence-pack-512`, 0.66 vs 0.67). Overlap: roughly met, both effects small.

## What failed and why

- **Chunk boundaries.** `alice-010` ("Where was Alice when she woke up from her dream?"): with `fixed-512` the evidence
  "found herself lying on the bank, with her head in the lap of her sister" ends up in a chunk ranked 55th; the chunk
  ranked first is the one just before it, which has "Wake up, Alice dear!"
  ([EXP-02 test, worst questions](../../evals/reports/2026-12-10_EXP-02_strategies-test.md#worst-questions-of-fixed-512)).
- **Lists across scenes.** Aggregation questions need every span; dense `fixed-512` found all of them in the top 10
  for only 46% of aggregation questions (full@10) ([I04 Result](../plan/iterations/I04-retrieval-eval-baselines.md#result)).
- **One sentence is a poor unit.** `sentence-window` is the worst strategy (recall@10 0.52, MRR 0.39). The evidence
  sentence often lacks the names the question uses: "Rule Forty-two. All persons more than a mile high to leave the
  court" does not say "King" or "Alice", and "she was now only ten inches high" does not say "bottle"
  (`alice-011`, `alice-035`; [EXP-02 test](../../evals/reports/2026-12-10_EXP-02_strategies-test.md#largest-losses-of-sentence-window-2-against-fixed-512)).

## Decision

**`paragraph-pack`, 256 tokens, one paragraph of overlap**, chosen on dev and confirmed on test. On dev it tied with
`paragraph-pack-128` and `parent-child-128-256` at the budgets, with better top ranks than 128 and less machinery than
parent-child. On test `paragraph-pack-128` had a higher B2000 point estimate (+0.04, inside the CI) but worse recall@5
and full@10 (−0.08, outside); the default was not changed after seeing test
([I05 Result](../plan/iterations/I05-chunking-study.md#result)).

Later checks kept it: with the better embedding of EXP-04, 128-token chunks lost recall@10 −0.13 [−0.22, −0.05]
([chunk size re-check](../../evals/reports/2026-12-11_EXP-04_chunk-size-dev.md)); in the EXP-13 factorial chunking had
no main effect on test, and the reranker gave 128-token chunks nothing at a 2000-token budget
([ch. 13](13-final-combination.md)).

## Takeaways

- Compare chunkings at a **token budget**, not at k. At k the biggest chunks always win.
- Cut along the document's own structure (paragraphs, sections) and keep chunks small: 128–256 tokens here.
- Do not embed single sentences. A unit needs enough context to carry the names a question uses.
- Overlap is a small effect; one unit of overlap is enough.
- Chunk size interacts with later stages: a reranker can only help if it reorders more chunks than the budget holds.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- chunks inspect -c evals/configs/exp-02/paragraph-pack-256.json --chapter oz/en/c05
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-02/fixed-512.json -c evals/configs/exp-03/paragraph-pack-256-o1.json -c evals/configs/exp-03/paragraph-pack-128.json -s dev
dotnet run --project src/DocSearch.Lab -- index build -c evals/configs/baseline.json --set index.chunking.maxTokens=128
```

The EXP-02/03 configurations pin EmbeddingGemma, so they run locally in LM Studio (or from the cache).

---

**Previous:** [2. The evaluation method](02-evaluation-method.md) · **Next:** [4. Embedding models](04-embeddings.md) ·
**See also:** [Spec 04: chunking](../spec/04-chunking.md) · [I05 plan](../plan/iterations/I05-chunking-study.md) ·
[Findings](../research/findings.md)
