# I05 — Chunking study

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I05

| | |
|---|---|
| **Status** | done |
| **Depends on** | I04 |
| **Experiments** | [EXP-02](../../spec/08-research-plan.md#exp-02--chunking-strategy), [EXP-03](../../spec/08-research-plan.md#exp-03--chunk-size-and-overlap) |
| **Spec** | [04 Chunking](../../spec/04-chunking.md) |
| **Requirements** | FR-I1, FR-I2 |

## Goal
Know which chunking strategy, size and overlap retrieve the evidence best at a fixed token budget, and make it the default.

## You will learn
Chunking trade-offs measured, not guessed; fair comparison at equal token budgets; reading retrieval failures by question type.

## Tasks
- [x] Strategies `sentence-pack`, `paragraph-pack`, `paragraph`, `sentence-window`, `parent-child`, `semantic` behind `IChunker`, with unit tests (spans, ids, no chapter crossing, determinism).
- [x] `lab chunks inspect --config x --chapter oz/en/c05`: prints the chunks of a chapter with token counts, to look at them before measuring.
- [x] Experiment configs in `evals/configs/exp-02/` and `exp-03/`; run on dev, choose, confirm on test.
- [x] Recall@B curves (B = 500…4000) in the report as a table; per type and per book.
- [x] Update the baseline configuration and [spec 04](../../spec/04-chunking.md) with the chosen default.

## Out of scope
- `scene`, `proposition` and `late` strategies (stretch; only if time is left and EXP-02 suggests structure matters).

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result

Done in one session (S06). Seven chunking strategies are measured at equal token budgets, and the default changed:
**`paragraph-pack`, 256 tokens, one paragraph of overlap**. Reports: EXP-02
[dev](../../../evals/reports/2026-12-10_EXP-02_strategies-dev.md) /
[test](../../../evals/reports/2026-12-10_EXP-02_strategies-test.md), EXP-03 dev
([fixed](../../../evals/reports/2026-12-10_EXP-03_fixed-dev.md),
[paragraph-pack](../../../evals/reports/2026-12-10_EXP-03_paragraph-pack-dev.md),
[parent-child](../../../evals/reports/2026-12-10_EXP-03_parent-child-dev.md)) /
[test](../../../evals/reports/2026-12-10_EXP-03_sizes-test.md); four rows in [findings](../../research/findings.md).

**What was built**
- **Core/Chunking**: `ChapterLayout` (a chapter as blocks — heading, paragraphs — of sentences with spans and tokens;
  greedy packing on the real text), `SentencePackChunker`, `ParagraphPackChunker`, `ParagraphChunker`,
  `SentenceWindowChunker`, `ParentChildChunker`, `SemanticChunker` (sentence vectors passed in, per-chapter
  percentile of neighbor distances). `Chunk` got an indexed piece (`MatchStart/End/Text/Tokens`, `WithMatch`): for
  `sentence-window` and `parent-child` the piece is embedded and the larger chunk returned.
- **Core/Retrieval**: `Ranking` collapses expanded hits (a hit whose piece lies inside a returned chunk is dropped:
  a parent comes back once, at its best child's rank); dense, BM25 (scores the piece) and random use it; the oracle
  deduplicates by span.
- **Lab**: strategy parameters in `ChunkingConfig` with per-strategy defaults and validation (a parameter of another
  strategy is an error; a chunking object with another `strategy` replaces the base object); `semantic` embeds the
  sentences through the cache before chunking; `lab chunks inspect -c <config> --chapter oz/en/c05`; `search` shows
  the matched piece; index statistics count distinct returned chunks and indexed tokens.
- **Report**: recall@B at 500 / 1000 / 1500 / 2000 / 3000 / 4000 (new 1500, 3000), a "Recall@B curve" table, recall@B1000
  in the headline metrics, per type and per book at B1000 and B2000, indexed entries and tokens per run, and a warning
  when the search depth cannot fill the largest budget.
- **Configs**: `evals/configs/exp-02/` (12) and `exp-03/` (17); `baseline.json` now `paragraph-pack-256-o1`, depth 100;
  `exp-01/*` and the `paragraph-pack` configs pin the values they were run with, so they stay reproducible.
- **Tests**: 35 new (264 in all): every strategy on the real Oz text (spans, tokens, paragraphs, unique ids, chapter
  bounds, determinism), packing rules, overlap, sentence windows, children inside parents, semantic breakpoints with
  scripted vectors, collapsing of expanded hits, BM25 on the piece, the oracle at recall 1.0 for the structured
  chunkers, per-strategy configuration checks, `chunks inspect` and a cached `semantic` build against the fake
  provider.

**Numbers** (test, 80 answerable questions × en/ru/sv; mean [95% CI])

| Run | recall@5 | recall@10 | recall@B1000 | recall@B2000 | MRR | tokens@10 |
|---|---|---|---|---|---|---:|
| fixed-512 (old default) | 0.67 [0.59, 0.75] | 0.76 [0.68, 0.83] | 0.41 [0.33, 0.51] | 0.59 [0.50, 0.67] | 0.53 | 4,757 |
| fixed-256 | 0.58 | 0.70 | 0.53 | 0.64 | 0.48 | 2,479 |
| sentence-pack-256 | 0.61 | 0.71 | 0.57 | 0.68 | 0.50 | 2,247 |
| paragraph-pack-128 | 0.57 | 0.67 | 0.66 | 0.75 [0.68, 0.82] | 0.51 | 979 |
| paragraph-pack-256 | 0.62 | 0.70 | 0.61 | 0.68 | 0.50 | 2,060 |
| **paragraph-pack-256-o1 (new default)** | 0.65 [0.57, 0.73] | 0.73 [0.65, 0.80] | 0.64 [0.56, 0.71] | 0.71 [0.63, 0.78] | 0.55 | 2,053 |
| paragraph-64-512 | 0.58 | 0.66 | 0.63 | 0.73 | 0.49 | 1,181 |
| sentence-window-2 | 0.46 | 0.52 | 0.48 | 0.57 | 0.39 | 1,355 |
| parent-child-128-256 | 0.59 | 0.66 | 0.56 | 0.66 | 0.54 | 2,115 |
| parent-child-128-1024 | 0.76 | 0.88 [0.83, 0.93] | 0.48 | 0.66 | 0.70 | 8,855 |
| semantic-p95 | 0.64 | 0.75 | 0.50 | 0.66 | 0.51 | 3,277 |

New default − `fixed-512`: recall@B1000 +0.22 [+0.13, +0.31], recall@B2000 +0.12 [+0.05, +0.20] (en +0.07, ru +0.13,
sv +0.16), recall@10 −0.03 [−0.10, +0.04]. Cost: a warm evaluation of 12 configurations over 183 dev queries takes
seconds; cold, the sentence-level indexes cost ~60 s of embedding (6,645 sentences of the three English books),
packs 7–20 s each.

**Hypotheses** (research plan): `paragraph-pack` beats `fixed` by a few points at the same budget — met at B1000
(+0.08 [+0.00, +0.16] at 256 tokens), inside the CI at B2000; `paragraph` worst on *Alice* — refuted (min 64 merges
the dialogue lines; it is the best at the budgets); `parent-child` best on recall@B2000 — refuted (best at recall@k
with parents of 1024, equal to the packs at a budget with parents of 256–512); `semantic` does not justify its cost —
met. EXP-03: smaller chunks win at B1000 — met; size matters little at B4000 — met (0.74–0.82 except `fixed-1024`);
overlap helps `fixed` and is useless for paragraph chunks — roughly met, both effects small.

**Deviations and decisions**
- **Chosen on dev, not on test**: `paragraph-pack-256-o1` ties with `paragraph-pack-128` and `parent-child-128-256` at
  the budgets on dev, with better top ranks than 128 and less machinery than parent-child. On test `paragraph-pack-128`
  has a higher B2000 point estimate (+0.04, inside the CI) and worse recall@5 / full@10 (−0.08, outside); the default
  was not changed after seeing test. I06 can re-check 128 vs 256 with the new embedding model.
- **Configuration names** follow spec 04 (`maxTokens`, `overlapSentences`, …) instead of one shared `size`; parameters
  are nullable and filled with the strategy's defaults, so the effective configuration shows only what applies. A
  chunking object with another `strategy` replaces the base object (spec 02 §4 and evals/README updated).
- **Expanded chunks**: one index entry per piece with the returned span as the chunk; dropped when its piece is inside a
  chunk already returned. Partly overlapping windows are both returned and their tokens counted twice (spec 04 §2.1).
- **`semantic`** uses single sentences (not sentence groups) for the distances, so its embeddings are the same texts
  as `sentence-window` and come from the cache; the percentile is per chapter.
- **Budgets 1500 and 3000** added for the curve; **depth 100** (was 50) so that B4000 of small chunks is not cut by the
  depth. The EXP-01 configs pin depth 50 and `fixed-512`.
- The chapter heading is the first unit of every structured strategy, so the first chunk carries the chapter title.
- No new packages.

**Follow-ups**
- I06: compare embedding models on the new default (and re-check 128 vs 256, since size interacts with the model).
- I07: rerankers may change the picture: `parent-child-128-1024` has the best recall@10 (0.88) and could feed a
  reranker that cuts to a budget.
- I09: the `sentence-window` failures are names missing from the evidence sentence: exactly what `book-chapter`
  headers and `llm-context` enrichment target.
- I08: the answer prompt with ~10 chunks of 200 tokens instead of 4 of 500; check that answers do not suffer from
  fragmented context.

Session: S06.

---

**Previous:** [I04](I04-retrieval-eval-baselines.md) · **Next:** [I06](I06-embedding-study.md) ·
**See also:** [Journal: M2](../../journal/m2-retrieval-research.md) · [Spec 04: chunking](../../spec/04-chunking.md) · [Guide: chunking](../../guide/03-chunking.md) · [Roadmap](../roadmap.md)
