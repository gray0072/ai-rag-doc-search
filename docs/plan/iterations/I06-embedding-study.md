# I06 — Embedding model study

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I06

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I05 |
| **Experiments** | [EXP-04](../../spec/08-research-plan.md#exp-04--embedding-models) |
| **Spec** | [05 §2, §8](../../spec/05-retrieval.md#8-embedding-model-candidates) |
| **Requirements** | FR-I3, NFR-3 |

## Goal
Know which embedding model (local and cloud), prefixes and dimensions to use, per language, with build time and cost.

## You will learn
How embedding models differ in practice: multilingual quality, instruction prefixes, Matryoshka truncation, speed on a laptop GPU, price.

## Tasks
- [ ] Profiles for every available candidate of [docs/research/models.md](../../research/models.md).
- [ ] Matryoshka truncation as an option of the dense index (renormalize after truncation).
- [ ] Run EXP-04: models × prefixes on/off × dims; en, ru and sv questions against the English text.
- [ ] Measure index build time (whole English corpus) and query latency per model; cost for cloud models.
- [ ] Choose the default local and the default cloud model; update spec 05.

## Out of scope
- Fine-tuning an embedding model.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Open questions
- LM Studio may not expose some models through `/v1/embeddings`; note it in models.md and skip.

## Result
_Filled in at the end of the iteration._
