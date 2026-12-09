# I11 — Cross-lingual retrieval

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I11

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I08 |
| **Experiments** | [EXP-11](../../spec/08-research-plan.md#exp-11--cross-lingual-retrieval-and-answers) |
| **Spec** | [00 §3](../../spec/00-overview.md#3-languages), [05 §3, §6](../../spec/05-retrieval.md) |
| **Requirements** | FR-R2 |

## Goal
Know the best way to serve Russian and Swedish questions over English documents, and what translated editions add.

## You will learn
Multilingual embeddings vs query translation; BM25 per language with stemming; evaluation when the evidence is in another language than the index.

## Tasks
- [ ] `translate-to-en` query transformation; BM25 analyzers for ru and sv.
- [ ] Indexes over `alice/ru|sv` and `jungle-book/ru|sv`; chapter-level matching for translated editions (chapters correspond; map ids by title list).
- [ ] Run EXP-11; answer language and name forms checked.
- [ ] Update the default for ru and sv questions.

## Out of scope
- Aligning translations paragraph by paragraph.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
