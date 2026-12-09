# I04 — Retrieval evaluation runner and baselines

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I04

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I03 |
| **Experiments** | [EXP-01](../../spec/08-research-plan.md#exp-01--baselines-and-sanity) |
| **Spec** | [04 §1, §5](../../spec/04-chunking.md), [05 §1–3](../../spec/05-retrieval.md), [07 §2–7](../../spec/07-evaluation.md) |
| **Requirements** | FR-I1, FR-I2, FR-I5, FR-R1 (dense, keyword), FR-R3, FR-R4, FR-E2, FR-E4, FR-E5, NFR-1, NFR-2, NFR-4 |

## Goal
`lab eval retrieval` scores any index configuration against the golden set with confidence intervals, and the first
baselines are measured.

## You will learn
Retrieval metrics that are fair across chunkings (recall at a token budget); bootstrap confidence intervals; reading
failures instead of averages.

## Tasks
- [ ] Pipeline configuration files with `base` and `--set` overrides ([02 §4](../../spec/02-architecture.md#4-configuration)).
- [ ] Chunk model with paragraph ids and spans; the `fixed` strategy (size, overlap) as the first `IChunker`.
- [ ] In-memory dense index (exact cosine, `TensorPrimitives`) over the cached embeddings; `lab index build`, `lab search`.
- [ ] Simple BM25 over English tokens with a stemmer (library or own; I07 revisits it).
- [ ] Evidence span resolution and chunk coverage ([07 §3](../../spec/07-evaluation.md#3-matching-chunks-to-evidence)).
- [ ] Metrics: recall@k, full@k, recall@B, MRR, tokens@k, evidence density; per language, type, book.
- [ ] Bootstrap CIs and paired comparison; `lab eval diff`.
- [ ] Report writer (Markdown + JSON) as in [07 §7](../../spec/07-evaluation.md#7-reports); `evals/README.md` with commands.
- [ ] Run EXP-01: random, BM25, dense `fixed-512` EmbeddingGemma, oracle; closed-book answers on a sample of 30 questions
      (a minimal answer call; the real answerer comes in I08).
- [ ] Write the EXP-01 report and the first rows of [findings](../../research/findings.md).

## Acceptance criteria
- [ ] A retrieval evaluation of one configuration over all 450 queries finishes in under a minute with a warm cache.
- [ ] The oracle configuration scores recall 1.0 (harness check); random scores near zero.
- [ ] EXP-01 report committed; findings updated.

## Result
_Filled in at the end of the iteration._
