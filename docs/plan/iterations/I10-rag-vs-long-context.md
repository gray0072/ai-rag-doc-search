# I10 — RAG versus long context

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I10

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I08 |
| **Experiments** | [EXP-10](../../spec/08-research-plan.md#exp-10--rag-versus-long-context) |
| **Spec** | [06 §5](../../spec/06-answering.md#5-long-context-mode-baseline-for-exp-10) |
| **Requirements** | FR-A4 |

## Goal
A measured answer to "do we need RAG if the book fits into the context window?" in quality, latency and money.

## You will learn
Long-context models and their failure modes (lost in the middle); prompt caching economics; when retrieval is still the right tool.

## Tasks
- [ ] Long-context mode: oracle chapter / whole book / all books, with paragraph ids in the text.
- [ ] Prompt caching where the provider supports it; record cached vs uncached token prices.
- [ ] Run EXP-10 on cloud models with 128k+ context on the test split (or a fixed subset if the cost is high; say so).
- [ ] Write the comparison with a cost table per 100 questions.

## Out of scope
- Local long-context runs (8 GB VRAM).

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
