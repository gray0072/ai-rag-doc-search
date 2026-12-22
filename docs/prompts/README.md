# Prompt history

> [Docs](../README.md) › Prompt history

Every prompt the owner sends to an AI agent in this repo is saved here **verbatim**, one file per session.
Agents do this themselves; see the "Prompt logging" rule in [AGENTS.md](../../AGENTS.md).

## Why

- To see how the project was built and which prompts worked.
- To review and improve prompting over time. This is part of the learning goal.

## Format

File name: `sessions/YYYY-MM-DD_SNN_<short-topic>.md`. `SNN` is a session number that runs across the whole project (S01, S02, …).

````markdown
# Session SNN — YYYY-MM-DD — <topic>

- **Iteration:** I05 (Chunking study)
- **Agent:** Claude Code / Codex / …
- **Outcome:** <one or two lines, filled in at the end of the session>

---

## Prompt 1

English:

```text
<the prompt in English: a faithful translation, or the prompt itself if it was written in English>
```

Original (ru):

```text
<verbatim prompt, including typos, in the original language>
```

## Prompt 2
...
````

Rules:
- English comes first: a faithful, complete translation (no summarizing). Then the original, copied exactly: no fixes of typos or formatting. The heading names the language: `Original (ru):`, `Original (sv):`, ….
- A prompt written in English is saved once, under `English:`, without an original block.
- Messages sent mid-turn count as separate prompts.
- Never save secrets (API keys etc.). Replace them with `<redacted>`.
- If several agents work in parallel (worktrees), each session gets its own file.

## Index

| Session | Date | Iteration | Topic |
|---|---|---|---|
| [S01](sessions/2026-12-09_S01_preparation.md) | 2026-12-09 | I00 | Idea, spec, research plan, corpus, repository |
| [S02](sessions/2026-12-09_S02_skeleton-corpus.md) | 2026-12-09 | I01 | Solution skeleton and corpus model |
| [S03](sessions/2026-12-10_S03_ai-providers-caches.md) | 2026-12-10 | I02 | AI providers, caches, model inventory |
| [S04](sessions/2026-12-10_S04_golden-set.md) | 2026-12-10 | I03 | Golden set v1 (owner review open) |
| [S05](sessions/2026-12-10_S05_retrieval-eval-baselines.md) | 2026-12-10 | I04 | Retrieval evaluation runner and baselines |
| [S06](sessions/2026-12-10_S06_chunking-study.md) | 2026-12-10 | I05 | Chunking study |
| [S07](sessions/2026-12-11_S07_embedding-study.md) | 2026-12-11 | I06 | Embedding model study |
| [S08](sessions/2026-12-11_S08_hybrid-rerank.md) | 2026-12-11 | I07 | Hybrid search, book routing, rerankers |
| [S09](sessions/2026-12-11_S09_grounded-answers.md) | 2026-12-11 | I08 | Grounded answers and answer evaluation |
| [S10](sessions/2026-12-15_S10_enrichment-query.md) | 2026-12-15 | I09 | Enrichment and query transformations |
| [S11](sessions/2026-12-21_S11_rag-vs-long-context.md) | 2026-12-21 | I10 | RAG versus long context |
| [S12](sessions/2026-12-21_S12_cross-lingual.md) | 2026-12-21 | I11 | Cross-lingual retrieval |
| [S13](sessions/2026-12-21_S13_agentic.md) | 2026-12-21 | I12 | Agentic multi-hop retrieval |
| [S14](sessions/2026-12-21_S14_final.md) | 2026-12-21 | I13 | Final combination and write-up |
| [S15](sessions/2026-12-21_S15_m5-plan.md) | 2026-12-21 | M5 | M5 plan: the service, first iteration |
| [S16](sessions/2026-12-21_S16_service-skeleton.md) | 2026-12-21 | I14 | Service skeleton, pgvector, ingestion, search API |
| [S17](sessions/2026-12-22_S17_answers-api.md) | 2026-12-22 | I15 | Answers API: RAG and the agent, streaming, citations |
| [S18](sessions/2026-12-22_S18_service-to-showcase.md) | 2026-12-22 | I16–I22 | The rest of M5 and the showcase |
