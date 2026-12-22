# ADR-0001 — .NET 10 and Microsoft.Extensions.AI, the FilmSearch stack

> [Docs](../README.md) › [ADRs](README.md) › ADR-0001

- **Status:** Accepted
- **Date:** 2026-12-09
- **Iteration:** I00

## Context
The project is a learning project about RAG over long documents, research first. The owner is a .NET + React developer
moving to AI engineering and has just finished FilmSearch on .NET 10 with Microsoft.Extensions.AI, LM Studio and
OpenRouter. Most RAG tutorials, libraries and evaluation tools (LlamaIndex, LangChain, RAGAS, sentence-transformers) are
Python.

## Options
1. **.NET 10 + Microsoft.Extensions.AI** (as FilmSearch): reuse of the provider layer, profiles, evaluation report
   style and the owner's skills; every RAG step is written by hand, which is the learning goal; the result moves into a
   .NET service (M5) without a rewrite. Cons: fewer ready-made components (rerankers, semantic chunkers, RAGAS metrics
   must be built or called over HTTP); notebooks are less convenient.
2. **Python (LlamaIndex or plain code + RAGAS)**: the industry's default ecosystem, many components ready, notebooks.
   Cons: a second stack to learn at the same time as the research; ready components hide exactly the decisions the
   project wants to study; no reuse of FilmSearch.
3. **Mixed**: .NET lab, Python sidecars where .NET has no option (e.g. late chunking, a reranker server).

## Decision
Option 1, with option 3 allowed for single components that have no .NET or HTTP alternative (each such sidecar is
recorded in the iteration Result). Rerankers run behind an HTTP endpoint (llama.cpp server or a cloud API), which keeps
the lab in .NET.

## Consequences
- Metrics (recall@B, faithfulness, citation precision) are implemented in the lab; the definitions in spec 07 are ours,
  inspired by RAGAS but not identical; reports say so.
- The provider layer and conventions of FilmSearch are copied, not referenced as a package; both projects can evolve.
- If a Python tool would save a lot of time in one experiment, a sidecar is fine; if that happens often, revisit this ADR.

---

**Next:** [ADR-0002](0002-research-lab-first.md) · **See also:** [Spec 02: architecture](../spec/02-architecture.md) ·
[I00 plan](../plan/iterations/I00-preparation.md) · [I02 plan](../plan/iterations/I02-ai-providers-caches.md) · [All ADRs](README.md)
