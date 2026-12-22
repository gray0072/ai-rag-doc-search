# 8. Enrichment and contextual retrieval

> [Docs](../README.md) › [Guide](README.md) › 8. Enrichment

A chunk cut out of a chapter loses its context: "He shook his head sadly" does not say who. Enrichment adds context to
each chunk before it is embedded: a header with the book and chapter, or a sentence written by an LLM that places the
chunk in its chapter ("contextual retrieval"). A related idea adds neighbor paragraphs to the passages the answer model
reads. This chapter shows that none of them helped on these books, and why (EXP-08, iteration
[I09](../plan/iterations/I09-enrichment-query.md)).

## The question

Does a header or an LLM-written context per chunk make retrieval better? Do neighbor paragraphs make answers better?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-08--enrichment-and-contextual-retrieval):

- A `book-chapter` header is a free gain for `cross-book` questions.
- `llm-context` (contextual retrieval) gives the largest retrieval gain of the project.

## Setup

- **Index prefix, not answer text.** The header or context is put before the chunk for embedding and BM25 only
  (`Chunk.IndexPrefix`); the answer model and the reranker never see it.
- **Contexts**: DeepSeek V4.1 Flash writes one per chunk (prompt `chunk-context.v1`), with the whole chapter first and the
  chunk last, so the provider's prompt cache serves the chapter for every chunk of it.
- **Runs**: with Gemini and with EmbeddingGemma, with and without the reranker, on dev; the best candidates on test.
  Neighbors: ±1 or ±2 paragraphs around each passage, at 2000 and 4000 tokens, judged answers on dev.

## Results

Recall@B2000, difference to no enrichment, [95% CI] ([findings, EXP-08](../research/findings.md),
[enrichment dev](../../evals/reports/2026-12-15_EXP-08_enrichment-dev.md),
[dense dev](../../evals/reports/2026-12-15_EXP-08_enrichment-dense-dev.md#conclusion),
[EmbeddingGemma dev](../../evals/reports/2026-12-15_EXP-08_embeddinggemma-dense-dev.md),
[test](../../evals/reports/2026-12-15_EXP-08_enrichment-test.md#conclusion)):

| Setup | `book-chapter` header | `llm-context` |
|---|---|---|
| dev, Gemini, dense only | 0.00 [−0.04, +0.03] | −0.01 [−0.03, +0.02] |
| dev, Gemini + reranker | −0.02 | 0.00 [−0.03, +0.02] |
| dev, EmbeddingGemma, dense only | −0.02 | +0.01 [−0.03, +0.06] |
| test, Gemini, dense only | +0.03 [0.00, +0.06] | +0.03 [−0.01, +0.07] |
| test, Gemini + reranker | | +0.01 [−0.03, +0.06] |

No change on dev or test, with either embedding, with or without the reranker. Both hypotheses: refuted. In the EXP-13
factorial, contexts had a main effect of +0.02 [0.00, +0.03] over all 16 runs, inside the CI for the baseline
([ch. 13](13-final-combination.md)).

**Neighbors** (answers, correctness − 2000 tokens without neighbors, 0.94;
[neighbors dev](../../evals/reports/2026-12-15_EXP-08_neighbors-dev.md#conclusion)): ±1 paragraph 0.00 [−0.02, +0.02],
±2 −0.01 [−0.03, +0.02] (fewer passages fit the budget); 4000 tokens alone 0.00; ±1 at 4000 tokens +0.02 [0.00, +0.04]
at 1.3× the answer cost.

**Cost of contexts**: 930 contexts of the English corpus cost $0.13 with DeepSeek, about 1 minute with 8 chapters in
parallel; the provider's cache served 68% of the input (4.9M input tokens, 3.3M from the cache). Re-embedding an
enriched corpus with Gemini: $0.03. A local Gemma 4 E4B writes a context in 1.1 s median (p95 1.7 s), usable but
vaguer (fewer names, some mistakes).

## What failed and why

**Contexts make the chunks of one scene alike.** A context names the scene, so every chunk of that scene gets similar
words and a similar vector. They then fill the top 10 together:

- `oz-035`: four chunks each of chapters 19 and 24 in the top 10;
- `jungle-book-023`: all ten from chapter 1.

An aggregation question needs evidence from several scenes, and the second scene is pushed out: aggregation full@10
fell from 0.57 to 0.43 on dev ([dense dev](../../evals/reports/2026-12-15_EXP-08_enrichment-dense-dev.md#conclusion)).

Why contexts do not add more: in a novel, a chunk already carries its context in the story (names, places, the
action). The text the context would add is already there.

## Decision

**No enrichment**: no header, no LLM context, no neighbor paragraphs ([findings, current defaults](../research/findings.md#current-defaults)).

## Takeaways: why your result may differ

- **Test contextual retrieval on your documents; do not assume it.** It was a measured non-effect here.
- A chunk of a policy or a contract ("the limit is 5 days") may need its section title much more than a chunk of a
  novel. Section-title headers are the first thing to re-check on documents at work
  ([summary](../research/summary.md#what-transfers-to-documents-at-work)).
- Watch diversity in the top k: anything that makes chunks of one section alike (contexts, long shared headers) can
  push out evidence from other sections.
- If you do write contexts, put the long shared text (the chapter) first and the chunk last: the provider's prompt
  cache then cuts the cost.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-08/none-dense.json -c evals/configs/exp-08/book-chapter-dense.json -c evals/configs/exp-08/llm-context-dense.json -s dev
dotnet run --project src/DocSearch.Lab -- search "Who is the Queen of the Field Mice?" -c evals/configs/exp-08/llm-context.json -k 5   # shows the index prefix of each hit
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-08/neighbors-0-b2000.json -c evals/configs/exp-08/neighbors-1-b2000.json -s dev -j claude-haiku
```

Changing the chunking writes all contexts again (~$0.13 with DeepSeek for the English corpus).

---

**Previous:** [7. Grounded answers](07-grounded-answers.md) · **Next:** [9. Query transformations](09-query-transformations.md) ·
**See also:** [Spec 04: chunking](../spec/04-chunking.md) · [I09 plan](../plan/iterations/I09-enrichment-query.md) ·
[Findings](../research/findings.md)
