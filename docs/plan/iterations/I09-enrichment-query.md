# I09 — Enrichment and query transformations

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I09

| | |
|---|---|
| **Status** | done |
| **Depends on** | I08 |
| **Experiments** | [EXP-08](../../spec/08-research-plan.md#exp-08--enrichment-and-contextual-retrieval), [EXP-09](../../spec/08-research-plan.md#exp-09--query-transformations) |
| **Spec** | [04 §3](../../spec/04-chunking.md#3-enrichment-orthogonal-to-the-strategy), [05 §6](../../spec/05-retrieval.md#6-query-transformations) |
| **Requirements** | FR-I4, FR-R2 |

## Goal
Know whether chunk headers, LLM-written chunk contexts (contextual retrieval) and query transformations pay off.

## You will learn
Contextual retrieval and its index-time cost; prompt caching of a long document for many small calls; HyDE and multi-query.

## Tasks
- [x] Enrichment `book-chapter`, `llm-context` (prompt `chunk-context.v1.md`, cached), `neighbors`.
- [x] Query transformations `rewrite`, `multi-query`, `hyde`, `step-back` (prompts versioned, outputs cached).
- [x] Run EXP-08 and EXP-09; index cost (time, tokens, USD) in the report.
- [x] Update defaults if a gain is outside the confidence interval.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally (CI runs on the next push).

## Open questions
- Is a local model good enough to write chunk contexts, or only a cloud one?

## Result
Session S10 (2026-12-15), one session. Only cheap models (the owner's budget: $10 of OpenRouter credit, DeepSeek V4.1
Flash level): DeepSeek V4.1 Flash wrote contexts and query texts and reranked, Claude Haiku 5.5 (same price tier, the
calibrated judge) judged answers, Gemini embedded. **About $1.3 spent** (logged calls), most of it on the answer
judge ($0.49) and rerank calls of new candidate lists.

**Built**
- Enrichment as an *index prefix* of a chunk (`Chunk.IndexPrefix`, `IndexText`): embedded and scored by BM25 before
  the chunk, never shown to the answer model. `index.headers: book-chapter` (`ChunkHeaders`) and `index.context`
  (contextual retrieval, `ChunkContextWriter`, prompt `chunk-context.v1`): the chapter first, the chunk last, chapters in
  parallel and the chunks of a chapter in sequence, so the provider's prompt cache serves the chapter prefix. Index
  stats carry the enrichment, its time and the chunks left without a context.
- Query transformations: `retrieval.query` (`rewrite`, `multi-query`, `hyde`, `step-back`; prompts `query-*.v1`,
  structured output with one retry, fallback to the question). `RetrievalPipeline` searches every text (in parallel)
  and fuses the lists with RRF; the router and the reranker read the question as asked; stage `transform` in the
  latency table.
- `answer.neighbors`: whole paragraphs of the chapter around each passage (`ContextAssembler`).
- Provider-side prompt caching in the cost accounting: `UsageDetails.CachedInputTokenCount` goes into the ledger and
  the reports ("(n cached)"), priced with the new `AI:Pricing:<model>:CachedInputPerMTokUsd`. Prices of DeepSeek V4.1
  Flash and Claude Haiku updated to OpenRouter's list of 2026-12-15 (DeepSeek $0.036 / $0.01 cached / $0.5 per M).
- `lab search` prints the index prefix of a hit. 17 new unit tests (320 → 337).

**Numbers** (details in [findings](../../research/findings.md) and the reports `evals/reports/2026-12-15_EXP-08_*`,
`2026-12-15_EXP-09_*`)
- EXP-08: no enrichment changes retrieval on dev or test, with Gemini or EmbeddingGemma, with or without the reranker
  (dev recall@B2000 − none within ±0.02; test with reranker, `llm-context` +0.01 [−0.03, +0.06]). Contexts make the
  chunks of one scene alike and crowd the top 10 (aggregation full@10 0.57 → 0.43 on dev). Neighbors: answer
  correctness unchanged. 930 contexts cost $0.13 with DeepSeek (68% of the input from its prompt cache); local
  Gemma 4 E4B writes one in 1.1 s, usable but vaguer.
- EXP-09: on dev no transformation helps with the reranker, step-back hurts without it, each adds 1–3 s per query.
  On test `multi-query` 5 + the question with the reranker is better (recall@B2000 +0.04 [+0.01, +0.08], MRR +0.07
  [+0.03, +0.11]); dev, at its ceiling, did not show it. `rewrite` (into English) helps Swedish only.

**Decisions**
- Defaults unchanged: no enrichment, no query transformation, no neighbors. `multi-query` 5 is not adopted on test
  evidence alone (research rule: tune on dev); it is the candidate to re-check in I13.
- Transformations write English (the language of the index), so for ru/sv questions they also translate; the
  per-language rows separate the effects. A Swedish gain of `rewrite` points to `translate-to-en` (EXP-11).
- The local context writer was run on *Alice* only (208 chunks): with no gain from the cloud writer's contexts, a full
  local build and its retrieval run were not worth 20 minutes. Open question answered: a local model is good enough
  to write contexts (1.1 s each with prefix reuse), but contexts do not pay off on this corpus.
- No ADR: no default changed and no new package.

**Deviations from the plan**
- `neighbors` is an answer option (`answer.neighbors`), not an index option, and was measured on answers only.
- The reranker still reads the chunk text without its context (a possible follow-up: show the context to the
  listwise reranker).

**Follow-ups**
- I11: test `translate-to-en` against the Swedish gain of `rewrite`.
- I13: re-check `multi-query` 5 + the question with the reranker on a fresh or larger dev set before adopting it.
- The dev split is near its ceiling with the reranker (recall@B2000 0.94, MRR 0.91 on 55 questions): differences of a
  few points cannot show on it; golden set v2 could add harder dev questions.

---

**Previous:** [I08](I08-grounded-answers.md) · **Next:** [I10](I10-rag-vs-long-context.md) ·
**See also:** [Journal: M3](../../journal/m3-answer-research.md) · [Guide: enrichment](../../guide/08-enrichment.md) · [Guide: query transformations](../../guide/09-query-transformations.md) · [Roadmap](../roadmap.md)
