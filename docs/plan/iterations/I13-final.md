# I13 — Final combination and write-up

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I13

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I09, I10, I11, I12 |
| **Experiments** | [EXP-13](../../spec/08-research-plan.md#exp-13--final-combination) |
| **Spec** | [08](../../spec/08-research-plan.md) |
| **Requirements** | — |

## Goal
A recommended pipeline with numbers, and a short write-up of what was learned and what transfers to documents at work.

## You will learn
Interactions between choices; summarizing research honestly (what is known, what is noise, what was not tested).

## Tasks
- [ ] Small factorial of the top options (chunking × embedding × reranker × enrichment) on test.

Candidates from I10–I12 (findings): the whole book in context with a book router (`long-book`, EXP-10), `translate-to-en`
for ru/sv questions with a weaker embedding (EXP-11), the agent with `search` / `read` tools (`agent-6`, EXP-12: +0.04
on test, 1.9× the cost). Multi-query (EXP-09) gave no answer gain in EXP-12.
- [ ] Recommended configuration as `evals/configs/recommended.json`.
- [ ] Write-up `docs/research/summary.md`: decisions with numbers, cost table, open questions; update README.
- [ ] Decide whether to start M5 (service) and which parts first.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
