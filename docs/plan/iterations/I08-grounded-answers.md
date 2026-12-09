# I08 — Grounded answers and answer evaluation

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I08

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I07 |
| **Experiments** | [EXP-07](../../spec/08-research-plan.md#exp-07--answers-prompt-context-budget-chat-model) |
| **Spec** | [06 Answering](../../spec/06-answering.md), [07 §5](../../spec/07-evaluation.md#5-answer-metrics) |
| **Requirements** | FR-A1, FR-A2, FR-A3, FR-A5, FR-E3 |

## Goal
`lab ask` answers with citations and refusal, `lab eval answers` scores answers with a calibrated judge, and the answer model and context budget are chosen.

## You will learn
Grounded generation with structured output and citations; LLM-as-judge and its calibration against human labels; closed-book baselines; cost of answer quality.

## Tasks
- [ ] Answerer with JSON Schema output, citation check, refusal ([06 §1](../../spec/06-answering.md#1-contract)); prompt `answer.v1.md`.
- [ ] Context assembly with budget and passage order.
- [ ] Judge prompts (correctness, faithfulness), citation metrics, refusal pair, language check.
- [ ] Owner labels 40 answers; judge agreement in the report.
- [ ] Run EXP-07 incl. closed-book baselines; choose the default answer model (local and cloud).
- [ ] `lab ask` prints the answer with rendered citations (book, chapter, first words).

## Out of scope
- Chat history, follow-up questions (a later conversation feature).

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
