# I12 — Agentic multi-hop retrieval

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I12

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I09 |
| **Experiments** | [EXP-12](../../spec/08-research-plan.md#exp-12--multi-hop-and-agentic-retrieval) |
| **Spec** | [06 §6](../../spec/06-answering.md#6-agentic-mode-exp-12) |
| **Requirements** | FR-A1 |

## Goal
Know whether an agent with search tools beats single-shot retrieval on aggregation and multi-hop questions, and at what cost.

## You will learn
Tool calling for retrieval; step limits and stopping; measuring agents (steps, tokens, latency) next to quality.

## Tasks
- [ ] Tools `search(query, book?)` and `read(paragraph id, n)`; agent loop with a step limit (own loop, as FilmSearch ADR-0006).
- [ ] Run EXP-12 on `aggregation` and `multi-hop` questions plus a `fact` control group.
- [ ] Trace of every step in the JSON report.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
