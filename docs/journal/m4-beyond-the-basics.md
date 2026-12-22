# M4 — Beyond the basics

> [Docs](../README.md) › [Journal](README.md) › M4 Beyond the basics

**Plan:** cross-lingual retrieval (Russian and Swedish questions over English books), an agent with search tools for
multi-hop questions, and a final combination of the best candidates into a recommended pipeline. **Fact:** done on
2026-12-21 in three sessions (S12–S14). The agent became part of the recommended pipeline
([ADR-0007](../adr/0007-recommended-pipeline.md)); translation of questions and translated indexes were not adopted.
This milestone ended the research: the [summary](../research/summary.md) was written in I13.

| Iteration | Planned sessions | Fact | Commit | Key number (test) |
|---|---|---|---|---|
| [I11 Cross-lingual retrieval](#i11--cross-lingual-retrieval) | 1–2 | S12 | [`9971d88`](https://github.com/gray0072/ai-rag-doc-search/commit/9971d88) | Translations as the index: −0.09 correctness |
| [I12 Agentic multi-hop retrieval](#i12--agentic-multi-hop-retrieval) | 1–2 | S13 | [`d60b401`](https://github.com/gray0072/ai-rag-doc-search/commit/d60b401) | Agent +0.04 correctness (multi-hop 0.87 → 0.96) |
| [I13 Final combination and write-up](#i13--final-combination-and-write-up) | 1 | S14 | [`30f81d0`](https://github.com/gray0072/ai-rag-doc-search/commit/30f81d0) | Recommended pipeline: correctness 0.95 |

```mermaid
flowchart LR
    Q[Question<br/>en / ru / sv] --> A[Agent<br/>DeepSeek V4.1 Flash<br/>up to 6 rounds]
    A -- "search(query, book?)" --> S[Gemini dense search<br/>+ LLM rerank of top 20]
    A -- "read(id, n)" --> P[Paragraphs<br/>of a chapter]
    S --> A
    P --> A
    A --> R[JSON answer<br/>with paragraph citations<br/>or a refusal]
```

The recommended pipeline at the end of M4 ([ADR-0007](../adr/0007-recommended-pipeline.md),
`evals/configs/recommended.json`).

---

## I11 — Cross-lingual retrieval

[Plan](../plan/iterations/I11-cross-lingual.md) · [Session S12](../prompts/sessions/2026-12-21_S12_cross-lingual.md) ·
Commit [`9971d88`](https://github.com/gray0072/ai-rag-doc-search/commit/9971d88) ·
Reports: [translate dev](../../evals/reports/2026-12-21_EXP-11_translate-dev.md) / [test](../../evals/reports/2026-12-21_EXP-11_translate-test.md),
[editions dev](../../evals/reports/2026-12-21_EXP-11_editions-dev.md), [EmbeddingGemma dev](../../evals/reports/2026-12-21_EXP-11_embeddinggemma-dev.md),
[answers dev](../../evals/reports/2026-12-21_EXP-11_answers-dev.md) / [test](../../evals/reports/2026-12-21_EXP-11_answers-test.md)

**Planned:** know the best way to serve Russian and Swedish questions over English documents, and what translated
editions add.

**Built:** BM25 for Russian and Swedish with own Snowball stemmers (about 150 lines each, no package); query method
`translate-to-en`; indexes over the translations with `retrieval.editionLanguages`; chapter-level evaluation with a
chapter map; `--book` filters; the answer metric `names` (glossary names repeated by the answer).

**Deviations:**
- The chapters of the translations do not all correspond (the Russian *Jungle Book* has a preface and 8 stories), so an
  explicit chapter map replaced "map ids by title list".
- Chapter-level matching put every variant at the ceiling, so the translated indexes were compared by answers, and
  name forms became a metric instead of a manual check.
- Added an EmbeddingGemma check (free, local) to test the hypothesis with a weaker model.
- The cheap-models budget rule of the owner was written into AGENTS.md in this session.

| Problem | Cause | Solution |
|---|---|---|
| Answers over translated editions were worse (test −0.09) | Translations change content: in the free Russian *Alice* the Dodo is a parrot and the three sisters are renamed | Translated editions are not indexed |
| With both editions in one ranking the model still preferred the question's language | Seen in the answer runs: both editions − English only, dev −0.07 [−0.15, 0.00] | Only the English originals are indexed |
| Translate + hybrid was worse in every language (dev −0.07) | Fusion with BM25 adds noise, as in EXP-05 | Not adopted |

**Numbers:** with the English index, recall@10 en / ru / sv 0.94 / 0.89 / 0.89 on test; `translate-to-en` +0.04 for
ru and sv on test, 0.00 on dev, and no answer change (−0.01 [−0.05, +0.04]). With EmbeddingGemma, translation helps
Swedish (dev recall@10 0.65 → 0.75). Session spend about $0.55. Tests: 33 new, 379 in all.

**Follow-ups:** `translate-to-en` with the final pipeline and with a local embedding in I13; a translation-specific
golden set is out of scope.

## I12 — Agentic multi-hop retrieval

[Plan](../plan/iterations/I12-agentic.md) · [Session S13](../prompts/sessions/2026-12-21_S13_agentic.md) ·
Commit [`d60b401`](https://github.com/gray0072/ai-rag-doc-search/commit/d60b401) ·
Reports: [test](../../evals/reports/2026-12-21_EXP-12_agent-test.md), [dev](../../evals/reports/2026-12-21_EXP-12_agent-dev.md),
[v1 dev](../../evals/reports/2026-12-21_EXP-12_agent-v1-dev.md)

**Planned:** know whether an agent with search tools beats single-shot retrieval on aggregation and multi-hop
questions, and at what cost.

**Built:** answer method `agent`: an own loop over `IChatClient` (~150 lines, no framework, as FilmSearch ADR-0006)
with tools `search(query, book?)` (the configuration's retrieval pipeline, reranker included) and `read(id, n)`; up to
4 tool calls per round, searches at the same time; everything the tools showed is the answer's context, so citation
checks and the judge work as for RAG; a full trace in the report; the chat cache also caches calls with tools; metric
`context-full`.

**Deviations:**
- Added `multi-query` as the research plan's multi-query arm, and the `context-full` metric.
- `cross-book` questions were left out, as the plan's types say.

| Problem | Cause | Solution |
|---|---|---|
| Retries in the first dev run | Without a response format DeepSeek wrote a line before a fenced JSON answer | `JsonPart` takes the JSON out |
| Swedish questions answered in English | Prompt `agent.v1` after English searches | `agent.v2`: answer in the question's language; the dev run repeated |
| Lists stopped before every item was found | The main remaining aggregation failure | Follow-up: a completeness check |
| "белый котик" searched as "white kitten" | The agent translates ru/sv questions into its own English queries | Follow-up: give it the glossary's English names |

**Numbers** (test, 54 aggregation, multi-hop and fact questions × en/ru/sv): `agent-6` correctness 0.96 vs RAG 0.92
(+0.04 [+0.02, +0.07]); aggregation 0.82 → 0.90, multi-hop 0.87 → 0.96, fact 0.98 → 0.99; 1.22 rounds and 1.7
searches per query; 3.7 s median (RAG 2.5 s); $0.065 per 100 queries (RAG $0.035). The step limit hardly binds.
Session spend about $2.06 (billed above the lab's estimate of ~$0.75 for the test run). Tests: 16 new, 395 in all.

**Follow-ups:** `agent-6` against and with the other candidates in I13; a cheaper search for the agent.

## I13 — Final combination and write-up

[Plan](../plan/iterations/I13-final.md) · [Session S14](../prompts/sessions/2026-12-21_S14_final.md) ·
Commit [`30f81d0`](https://github.com/gray0072/ai-rag-doc-search/commit/30f81d0) ·
[ADR-0007](../adr/0007-recommended-pipeline.md) · [Summary](../research/summary.md) ·
Reports: [factorial dev](../../evals/reports/2026-12-21_EXP-13_factorial-dev.md) / [test](../../evals/reports/2026-12-21_EXP-13_factorial-test.md),
[answers test](../../evals/reports/2026-12-21_EXP-13_answers-test.md)

**Planned:** a recommended pipeline with numbers, and a short write-up of what was learned and what transfers to
documents at work.

**Built:** long-context scope `routed-book` (an LLM book router names the book, the answer reads it whole);
`tools/eval/factorial.py` (main effects and interactions of a 2^4 factorial: chunking × embedding × enrichment ×
reranker); `evals/configs/recommended.json`; the research summary.

**Deviations:**
- The factorial ran on dev first (choice) and then on test (conclusion), not on test only.
- `translate-to-en` and `multi-query` were not in the final combination: neither changed answers with Gemini.
- The answer runs were warm (cached answers of EXP-10/12 reused); latency is quoted from the cold runs.

| Problem | Cause | Solution |
|---|---|---|
| Chunk contexts helped small chunks and Qwen3 on dev (+0.07, +0.06) | The effect did not replicate on test (0.00, −0.01) | The baseline retrieval stays; a lesson in why dev needs a test check |
| The reranker gave 128-token chunks nothing at a 2000-token budget | About 20 such chunks fit, so reordering the top 20 does not change the budget | Follow-up: a deeper rerank for small chunks |
| `routed-book` lost every wrongly routed question (3%) | A wrong book cannot hold the answer | Long context only when the document is known |
| Billing above the configured prices again | OpenRouter spreads calls over providers | Spend about $1.74 against an estimate of ≈ $1.0 |

**Numbers:** retrieval stays the baseline (test recall@B2000 0.90, MRR 0.87); the reranker is the only large effect
(MRR +0.21). Answers on test (89 questions × en/ru/sv): `agent-6` 0.95 vs RAG 0.92 (+0.03 [0.00, +0.06]),
`routed-book` 0.93. Session spend about $1.74; about $1.09 of credit left. Tests: 2 new, 397 in all.

**Follow-ups:** real documents of work (hybrid search and section-title headers for codes and clause ids); an agent
completeness check for lists; M5, the service, in the order the summary recommends.

---

**Previous:** [M3 Answer research](m3-answer-research.md) · **Next:** [M5 Service](m5-service.md) ·
**See also:** [Guide ch. 11 Cross-lingual](../guide/11-cross-lingual.md) · [ch. 12 Agents](../guide/12-agents.md) ·
[ch. 13 Final combination](../guide/13-final-combination.md) · [Research summary](../research/summary.md) ·
[Findings](../research/findings.md)
