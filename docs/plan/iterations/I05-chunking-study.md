# I05 — Chunking study

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I05

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I04 |
| **Experiments** | [EXP-02](../../spec/08-research-plan.md#exp-02--chunking-strategy), [EXP-03](../../spec/08-research-plan.md#exp-03--chunk-size-and-overlap) |
| **Spec** | [04 Chunking](../../spec/04-chunking.md) |
| **Requirements** | FR-I1, FR-I2 |

## Goal
Know which chunking strategy, size and overlap retrieve the evidence best at a fixed token budget, and make it the default.

## You will learn
Chunking trade-offs measured, not guessed; fair comparison at equal token budgets; reading retrieval failures by question type.

## Tasks
- [ ] Strategies `sentence-pack`, `paragraph-pack`, `paragraph`, `sentence-window`, `parent-child`, `semantic` behind `IChunker`, with unit tests (spans, ids, no chapter crossing, determinism).
- [ ] `lab chunks inspect --config x --chapter oz/en/c05`: prints the chunks of a chapter with token counts, to look at them before measuring.
- [ ] Experiment configs in `evals/configs/exp-02/` and `exp-03/`; run on dev, choose, confirm on test.
- [ ] Recall@B curves (B = 500…4000) in the report as a table; per type and per book.
- [ ] Update the baseline configuration and [spec 04](../../spec/04-chunking.md) with the chosen default.

## Out of scope
- `scene`, `proposition` and `late` strategies (stretch; only if time is left and EXP-02 suggests structure matters).

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
