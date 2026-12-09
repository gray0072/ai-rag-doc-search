# I07 — Hybrid search, book routing, rerankers

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I07

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I06 |
| **Experiments** | [EXP-05](../../spec/08-research-plan.md#exp-05--keyword-hybrid-and-book-routing), [EXP-06](../../spec/08-research-plan.md#exp-06--rerankers) |
| **Spec** | [05 §3–7](../../spec/05-retrieval.md) |
| **Requirements** | FR-R1, FR-R2 |

## Goal
Know whether BM25, fusion, book routing and a reranker improve retrieval enough to pay for their latency and cost.

## You will learn
Hybrid search and RRF tuning; cross-encoder rerankers and how to serve them locally; LLM listwise reranking with structured output; latency budgets.

## Tasks
- [ ] BM25 with stemming for en (ru, sv for I11); decide library vs own code (ADR if a dependency is added).
- [ ] RRF and weighted fusion; candidate depth.
- [ ] Book filter: none / oracle / LLM router / top-hit vote.
- [ ] `IReranker` with an HTTP cross-encoder implementation (llama.cpp `llama-server --reranking` or a cloud API) and an LLM listwise implementation.
- [ ] Run EXP-05 and EXP-06; latency p50/p95 per stage in the reports.
- [ ] Choose the retrieval default; update spec 05.

## Out of scope
- Training a reranker.

## Acceptance criteria
- [ ] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [ ] Build, format and unit tests pass locally and in CI.

## Open questions
- Which local reranker runs on 8 GB VRAM next to the embedding model? (I02 note)

## Result
_Filled in at the end of the iteration._
