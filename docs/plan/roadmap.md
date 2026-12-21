# Roadmap

> [Docs](../README.md) › Roadmap

Work goes in **iterations** (`Ixx`), as in FilmSearch. One iteration = one or more sessions with an AI agent, committed
directly to `main`. Each iteration has a plan file in [iterations/](iterations/) with tasks, acceptance criteria and a
"Result" section filled in at the end.

Status values: `todo`, `in progress`, `done`, `skipped`. **This table is the single source of truth for status.**

## Milestones

| Milestone | Meaning | Iterations |
|---|---|---|
| **M1 Foundation** | Solution, corpus model, AI providers with caches, golden set | I01–I03 |
| **M2 Retrieval research** | Evaluation runner, chunking, embedding models, hybrid, rerankers | I04–I07 |
| **M3 Answer research** | Grounded answers with citations, enrichment, query transformations, RAG vs long context | I08–I10 |
| **M4 Beyond the basics** | Cross-lingual retrieval, agentic multi-hop, final recommended pipeline | I11–I13 |
| **M5 Service** (later, not planned in detail) | HTTP API, PostgreSQL + pgvector, chat UI with citations, Aspire, access rights per document, incremental re-indexing, observability, deployment | — |

## Iterations

| ID | Iteration | Experiments | Depends on | Sessions (est.) | Status |
|---|---|---|---|---|---|
| I00 | [Preparation: idea, spec, plan, corpus](iterations/I00-preparation.md) | — | — | 1 | done |
| I01 | [Solution skeleton and corpus model](iterations/I01-skeleton-corpus.md) | — | I00 | 1 | done |
| I02 | [AI providers, caches, model inventory](iterations/I02-ai-providers-caches.md) | — | I01 | 1 | done |
| I03 | [Golden set v1](iterations/I03-golden-set.md) | — | I01, I02 | 2 (owner review) | in progress |
| I04 | [Retrieval evaluation runner and baselines](iterations/I04-retrieval-eval-baselines.md) | EXP-01 | I03 | 1–2 | done |
| I05 | [Chunking study](iterations/I05-chunking-study.md) | EXP-02, EXP-03 | I04 | 2 | done |
| I06 | [Embedding model study](iterations/I06-embedding-study.md) | EXP-04 | I05 | 1–2 | done |
| I07 | [Hybrid search, book routing, rerankers](iterations/I07-hybrid-rerank.md) | EXP-05, EXP-06 | I06 | 2 | done |
| I08 | [Grounded answers and answer evaluation](iterations/I08-grounded-answers.md) | EXP-07 | I07 | 2 | done |
| I09 | [Enrichment and query transformations](iterations/I09-enrichment-query.md) | EXP-08, EXP-09 | I08 | 1–2 | done |
| I10 | [RAG versus long context](iterations/I10-rag-vs-long-context.md) | EXP-10 | I08 | 1 | done |
| I11 | [Cross-lingual retrieval](iterations/I11-cross-lingual.md) | EXP-11 | I08 | 1–2 | done |
| I12 | [Agentic multi-hop retrieval](iterations/I12-agentic.md) | EXP-12 | I09 | 1–2 | done |
| I13 | [Final combination and write-up](iterations/I13-final.md) | EXP-13 | I09–I12 | 1 | todo |

I09, I10 and I11 depend only on I08 and can run in any order or in parallel sessions.

```mermaid
flowchart TD
    I00[I00 Preparation] --> I01[I01 Skeleton + corpus]
    I01 --> I02[I02 AI providers + caches]
    I01 --> I03[I03 Golden set]
    I02 --> I03
    I03 --> I04[I04 Eval runner + baselines]
    I04 --> I05[I05 Chunking]
    I05 --> I06[I06 Embeddings]
    I06 --> I07[I07 Hybrid + rerank]
    I07 --> I08[I08 Grounded answers]
    I08 --> I09[I09 Enrichment + query]
    I08 --> I10[I10 RAG vs long context]
    I08 --> I11[I11 Cross-lingual]
    I09 --> I12[I12 Agentic]
    I09 --> I13[I13 Final]
    I10 --> I13
    I11 --> I13
    I12 --> I13
```

---

**See also:** [Spec](../spec/00-overview.md) · [Research plan](../spec/08-research-plan.md) · [Findings](../research/findings.md)
