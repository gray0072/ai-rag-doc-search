# ADR-0002 — A console research lab with in-memory indexes first, the service later

> [Docs](../README.md) › [ADRs](README.md) › ADR-0002

- **Status:** Accepted
- **Date:** 2026-12-09
- **Iteration:** I00

## Context
The owner wants the research part first (how to chunk, which models) and the production wrapping later. Experiments
compare many index configurations: every chunking strategy × size × embedding model is a separate index. The English
corpus is about 160k tokens, i.e. a few thousand chunks per index.

## Options
1. **Service first** (API + PostgreSQL/pgvector + UI, like FilmSearch), experiments through the service. Cons: every
   index variant needs tables or a reindex; slow iteration; much code before the first measurement.
2. **Console lab, in-memory exact search, embeddings cached on disk.** An index is rebuilt from the cache in seconds;
   any number of variants side by side; no infrastructure. Cons: not a product; the service has to be built later.
3. **A vector database in Docker (pgvector, Qdrant) from the start.** Realistic storage, but brings no research value
   at this scale (exact search is exact) and slows iteration.

## Decision
Option 2. `DocSearch.Lab` with in-memory dense and BM25 indexes and a disk cache of embeddings and LLM outputs.
The service (M5) is built when the research has chosen a pipeline.

## Consequences
- No ANN index research: at ≤ 20k vectors an exact scan is fast and exact (FilmSearch measured HNSW recall ≈ 1.0 at
  this scale).
- Interfaces (`IChunker`, `IRetriever`, `IReranker`, `IAnswerer`) are kept clean, so M5 can put them behind an API and
  replace the in-memory store with pgvector.
- Production concerns (access rights, incremental re-indexing, observability) are deliberately postponed and listed in
  the roadmap so they are not forgotten.

---

**Previous:** [ADR-0001](0001-dotnet-and-meai.md) · **Next:** [ADR-0003](0003-corpus-public-domain-editions.md) ·
**See also:** [Spec 08: research plan](../spec/08-research-plan.md) · [Roadmap](../plan/roadmap.md) · [Research summary](../research/summary.md) · [All ADRs](README.md)
