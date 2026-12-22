# 9. Query transformations

> [Docs](../README.md) › [Guide](README.md) › 9. Query transformations

A user's question is not always the best search query. Query transformations ask an LLM to write better search texts
first: a cleaner rewrite, several variants, a hypothetical answer, or a more general question. This chapter measures
four of them (EXP-09, iteration [I09](../plan/iterations/I09-enrichment-query.md)). None became a default.

## The question

Does an LLM-written query find more evidence than the question as asked, with and without the reranker? At what
latency and cost?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-09--query-transformations):

- HyDE helps most.
- Multi-query helps aggregation questions.
- A plain rewrite does little.

## The transformations

All are written by DeepSeek V4.1 Flash (prompts `query-*.v1`, structured output, one retry, fallback to the question).
Each text is searched, and the result lists are fused with RRF; the reranker reads the question as asked.

| Method | What the LLM writes |
|---|---|
| `rewrite` | one clean search query |
| `multi-query` | 3 or 5 different queries (optionally plus the original question) |
| `hyde` | a short hypothetical passage that would answer the question (Hypothetical Document Embeddings) |
| `step-back` | a more general question about the episode |

The texts are in English, the language of the index. So for a Russian or Swedish question a transformation also
translates; the per-language rows separate the two effects.

## Results

**Dev, with the reranker** (the baseline pipeline), recall@B2000 − none ([query dev](../../evals/reports/2026-12-15_EXP-09_query-dev.md#conclusion)):

| Method | Change |
|---|---|
| `rewrite` | −0.01 |
| `multi-query` 3 | −0.02 |
| `multi-query` 5 | −0.01 [−0.04, +0.02] |
| `hyde` | −0.03 [−0.07, 0.00] |
| `hyde` + the question | 0.00 [−0.02, +0.02] |
| `step-back` | −0.03 |

Dev is near its ceiling here (recall@B2000 0.94, MRR 0.91). Without the reranker, step-back is clearly worse: recall@10
−0.07 [−0.12, −0.02], MRR −0.11 ([dense dev](../../evals/reports/2026-12-15_EXP-09_query-dense-dev.md)).

**Test** (the dev-best candidates, chosen before the run; [query test](../../evals/reports/2026-12-15_EXP-09_query-test.md#conclusion)):

- With the reranker, `multi-query` 5 + the question: recall@B2000 +0.04 [+0.01, +0.08] (0.95 vs 0.91), MRR +0.07
  [+0.03, +0.11]; HyDE + the question MRR +0.04 [+0.01, +0.08].
- Dense only, HyDE + the question: recall@B2000 +0.06 [+0.02, +0.11].

**Rewrite helps Swedish only**: dense recall@B2000 sv +0.05 [+0.01, +0.10] on dev, +0.06 [+0.01, +0.12] on test; en
−0.01 on dev, −0.06 [−0.13, +0.01] on test. Swedish is the weak language of the embedding, and an English rewrite is a
translation. This led to `translate-to-en` in chapter [11](11-cross-lingual.md).

**Cost and latency**: query time with the reranker 2.6 s (`multi-query` 5) and 3.0 s (HyDE + the question) against
0.75 s; USD per 1000 queries: rewrite 0.02, `multi-query` 5 0.04, HyDE 0.07 ([findings, EXP-09](../research/findings.md)).

**Hypotheses.** "HyDE helps most" and "multi-query helps aggregation": not shown on dev. "Rewrite does little": met,
except for Swedish.

## What failed and why

- **Step-back loses the detail.** A general question finds the episode, not the sentence with the answer
  ([findings, EXP-09](../research/findings.md)).
- **HyDE alone can drift.** The hypothetical passage is searched instead of the question. For `alice-033` ("Which juror
  ended up writing with a finger instead of a pencil, and why?") the English top 3 of `hyde` were passages about the
  spectacles of the Emerald City, in *Oz*; the question as asked found the evidence
  ([dense dev, largest losses](../../evals/reports/2026-12-15_EXP-09_query-dense-dev.md#largest-losses-of-hyde-dense-against-none-dense)).
  With the question added to the fusion, HyDE was equal or better.
- **A test-only gain is not adopted.** `multi-query` was better on test but not on dev. The research rule is "tune on
  dev", so it was left as a candidate. In EXP-12 it was measured on answers: −0.01 [−0.04, +0.02] correctness against
  plain RAG, while context recall rose a little (0.88 → 0.90). The agent of chapter [12](12-agents.md), which writes
  one query per part of the question, did better
  ([EXP-12 test](../../evals/reports/2026-12-21_EXP-12_agent-test.md#conclusion)).

## Decision

**The question as asked**, no transformation ([findings, current defaults](../research/findings.md#current-defaults)).
Each transformation adds 1–3 s per query and gave no answer gain.

## Takeaways

- With a strong embedding and a reranker, the original question is a good query. Transformations add a chat call and
  1–3 s.
- If you use HyDE or multi-query, keep the original question in the fusion.
- A rewrite into the documents' language is a translation: it helps languages where the embedding is weak, and may hurt
  where it is strong.
- Paraphrasing the whole question (multi-query) is not decomposition. For list and multi-part questions, search for each
  part (chapter [12](12-agents.md)).

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-09/none.json -c evals/configs/exp-09/multi-query-5.json -c evals/configs/exp-09/hyde-original.json -s dev
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-09/none-dense.json -c evals/configs/exp-09/rewrite-dense.json -s dev -l sv
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-09/multi-query-5.json -s dev --cold   # real query time
```

A run that reuses another run's cached texts (`hyde` then `hyde+original`) shows cache-read latency; time it with `--cold`.

---

**Previous:** [8. Enrichment](08-enrichment.md) · **Next:** [10. RAG versus long context](10-long-context.md) ·
**See also:** [Spec 05: retrieval](../spec/05-retrieval.md) · [I09 plan](../plan/iterations/I09-enrichment-query.md) ·
[Findings](../research/findings.md)
