# I09 — Enrichment and query transformations

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I09

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I08 |
| **Experiments** | [EXP-08](../../spec/08-research-plan.md#exp-08--enrichment-and-contextual-retrieval), [EXP-09](../../spec/08-research-plan.md#exp-09--query-transformations) |
| **Spec** | [04 §3](../../spec/04-chunking.md#3-enrichment-orthogonal-to-the-strategy), [05 §6](../../spec/05-retrieval.md#6-query-transformations) |
| **Requirements** | FR-I4, FR-R2 |

## Goal
Know whether chunk headers, LLM-written chunk contexts (contextual retrieval) and query transformations pay off.

## You will learn
Contextual retrieval and its index-time cost; prompt caching of a long document for many small calls; HyDE and multi-query.

## Tasks
- [ ] Enrichment `book-chapter`, `llm-context` (prompt `chunk-context.v1.md`, cached), `neighbors`.
- [ ] Query transformations `rewrite`, `multi-query`, `hyde`, `step-back` (prompts versioned, outputs cached).
- [ ] Run EXP-08 and EXP-09; index cost (time, tokens, USD) in the report.
- [ ] Update defaults if a gain is outside the confidence interval.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Open questions
- Is a local model good enough to write chunk contexts, or only a cloud one?

## Result
_Filled in at the end of the iteration._
