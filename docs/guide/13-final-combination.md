# 13. The final combination

> [Docs](../README.md) › [Guide](README.md) › 13. The final combination

Each earlier experiment changed one stage with the others fixed. But choices can interact: small chunks might need
contexts, a local embedding might need the reranker more. This chapter tests the candidate stages together in a 2⁴
factorial, compares the three answer methods over all question types, and arrives at the recommended pipeline (EXP-13,
iteration [I13](../plan/iterations/I13-final.md), [ADR-0007](../adr/0007-recommended-pipeline.md)).

## The question

Does any combination of the candidate stages beat the baseline retrieval? Which factors matter, and do they interact?
Which answer method is best over all question types?

## Hypotheses

Written in the I13 plan before the runs ([I13 plan](../plan/iterations/I13-final.md)):

| Id | Hypothesis | Result |
|---|---|---|
| H1 | the reranker is the largest effect and shrinks the other differences | met for MRR |
| H2 | enrichment has no main effect, but helps 128-token chunks more than 256-token ones | not confirmed (the dev interaction did not replicate) |
| H3 | local Qwen3-8B equals Gemini | met on test only |
| H4 | with the reranker, 128-token chunks catch up | refuted |
| H5 | the baseline is the recommended retrieval | met |
| H6 | a book router keeps the long-context gain | refuted ([ch. 10](10-long-context.md)) |
| H7 | the agent +0.02–0.04 over all types, the gain on aggregation and multi-hop | met ([ch. 12](12-agents.md)) |

## Setup

Four factors with two levels each, every combination (16 runs), on dev (choice) and then on test (conclusion):

| Factor | Level 1 | Level 2 |
|---|---|---|
| chunking | `paragraph-pack` 256 | `paragraph-pack` 128 |
| embedding | Gemini (cloud) | Qwen3-Embedding-8B, no instruction (local) |
| enrichment | none | LLM chunk contexts |
| reranker | DeepSeek listwise, top 20 | none |

A main effect is the mean of the 8 runs at one level minus the mean of the 8 runs at the other. An interaction A × B is
the effect of A when B is at level 2 minus the effect of A when B is at level 1. A script computes them with the lab's
statistics (a question's languages averaged first, bootstrap CI over questions): `tools/eval/factorial.py`.

## Results: retrieval

Recall@B2000 / MRR ([factorial test](../../evals/reports/2026-12-21_EXP-13_factorial-test.md#conclusion),
[factorial dev](../../evals/reports/2026-12-21_EXP-13_factorial-dev.md), [I13 Result](../plan/iterations/I13-final.md#result)):

| Run | dev | test | test − baseline recall@B2000 |
|---|---|---|---|
| **`pp256-gemini-none-rerank`** (baseline) | **0.94 / 0.91** | 0.90 / 0.87 | |
| `pp256-gemini-context-rerank` | 0.94 / 0.91 | 0.92 / 0.87 | +0.02 [−0.02, +0.06] |
| `pp256-qwen3-none-rerank` (local embedding) | 0.89 / 0.89 | 0.90 / 0.88 | 0.00 [−0.05, +0.04] |
| `pp256-qwen3-context-rerank` | 0.92 / 0.90 | 0.91 / 0.89 | +0.01 [−0.03, +0.05] |
| `pp128-gemini-context-rerank` | 0.91 / 0.85 | 0.92 / 0.88 | +0.01 [−0.03, +0.06] |
| `pp256-gemini-none-dense` (no reranker) | 0.90 / 0.71 | 0.82 / 0.71 | −0.08 [−0.13, −0.04] |

The baseline is the best of the 16 on dev, and nothing beats it on test.

**Main effects on test** (recall@B2000 / MRR; [factorial analysis](../../evals/reports/2026-12-21_EXP-13_factorial-test.md#factorial-analysis-test)):

| Factor | recall@B2000 | MRR |
|---|---|---|
| reranker (with − without) | +0.03 | **+0.21 [+0.17, +0.26]** |
| enrichment (contexts − none) | +0.02 [0.00, +0.03] | +0.01 |
| chunking (128 − 256) | +0.01 [−0.02, +0.05] | −0.03 |
| embedding (Qwen3 − Gemini) | −0.01 [−0.04, +0.02] | −0.01 |

**Only the reranker has a large effect**, on dev and on test (MRR +0.21 both). Next to it, chunking and embedding are
small, and with the reranker the local Qwen3-8B is as good as Gemini on test (on dev Qwen3 was −0.06 [−0.10, −0.03]).

### Interactions

- **Reranker × chunking replicates**: +0.06 [+0.04, +0.09] on test, +0.07 [+0.04, +0.11] on dev. With 128-token chunks
  the reranker adds nothing at B2000 (0.00), because about 20 such chunks fit into 2000 tokens: reordering the top 20
  does not change what is sent. It still lifts MRR. **A reranker must reorder more candidates than the budget holds.**
- **Two dev interactions did not replicate**: chunk contexts × chunking +0.07 [+0.02, +0.13] on dev, 0.00 [−0.03, +0.03]
  on test; contexts × embedding +0.06 [+0.02, +0.09] on dev, −0.01 [−0.03, +0.01] on test. With 55 dev questions, one
  two-way interaction among twelve is easy to find by chance. This is why dev results need a test check.

## Results: answers

Test, all 89 questions × en/ru/sv ([answers test](../../evals/reports/2026-12-21_EXP-13_answers-test.md#conclusion)):

| Run | Correctness | − RAG | Aggregation | Multi-hop | Refused unanswerable | Answer USD / 100 |
|---|---:|---|---:|---:|---:|---:|
| `rag` | 0.92 | | 0.82 | 0.87 | 0.96 | 0.014 |
| **`agent-6`** | **0.95** | +0.03 [0.00, +0.06] | 0.90 | 0.94 | 0.93 | 0.043 + 2.1 searches |
| `routed-book` | 0.93 | +0.01 [−0.02, +0.05] | 0.90 | 0.89 | 0.96 | 0.071 (cache) / 0.23 |

Details: agents in chapter [12](12-agents.md), the book router in chapter [10](10-long-context.md). Not in the final
combination: `translate-to-en` (no answer change with Gemini, ch. [11](11-cross-lingual.md)) and multi-query (no answer
gain, ch. [9](09-query-transformations.md)).

## Decision: the recommended pipeline

[`evals/configs/recommended.json`](../../evals/configs/recommended.json), [ADR-0007](../adr/0007-recommended-pipeline.md):

```mermaid
flowchart LR
    Q[Question en/ru/sv] --> AG{Agent<br/>DeepSeek V4.1 Flash<br/>up to 6 rounds}
    AG -- "search(query, book?)" --> E[Gemini query embedding]
    E --> D[Dense search over<br/>paragraph-pack 256 + 1 overlap]
    D --> R[DeepSeek listwise rerank<br/>of the top 20]
    R -- "passages, 2000 new tokens" --> AG
    AG -- "read(id, n)" --> P[Paragraphs around an id]
    P --> AG
    AG --> A[JSON answer<br/>+ paragraph citations<br/>or 'the book does not say']
```

| | Test |
|---|---|
| Correctness | 0.95 (RAG 0.92) |
| Faithfulness | 0.98 |
| Citation precision / recall | 0.97 / 0.90 |
| Unanswerable refused | 0.93 |
| Answer in the question's language | 0.99 |
| Retrieval recall@B2000 / MRR | 0.90 / 0.87 |
| Cost | about $0.09 per 100 questions |
| Latency (cold, EXP-12) | 3.7 s median, 7.4 s p95 |

([summary](../research/summary.md#the-recommended-pipeline)). Single-shot RAG with the same retrieval
([`baseline.json`](../../evals/configs/baseline.json)) is the cheaper choice: 0.92 correctness, $0.035 per 100
questions. The offline variant was measured stage by stage only: Qwen3-Embedding-8B, Gemma 4 12B QAT for answers, no
reranker (every local reranker was worse than none).

## What is known, what is noise

From the [summary](../research/summary.md#what-is-known-what-is-noise-what-was-not-tested):

- **Known** (CI clear of zero on test, same direction on dev): small paragraph-aligned chunks beat fixed 512-token
  chunks at a budget; a strong multilingual embedding is the largest retrieval gain, an LLM listwise reranker the
  second; without retrieval correctness falls by a third; the answer model needs the text around the evidence;
  indexing free translations hurts; more context per question helps aggregation and multi-hop questions.
- **Noise or no effect**: hybrid search, book routing, header and LLM-context enrichment, query rewriting, HyDE,
  step-back, neighbor expansion, thinking, a larger context budget, chunk overlap.

## Takeaways: what transfers to documents at work

From the [summary](../research/summary.md#what-transfers-to-documents-at-work):

Probably transfers:

- The method: golden set with evidence spans, recall at a token budget, a calibrated judge, dev/test, confidence
  intervals.
- Chunking along the document's own structure, small chunks, a token budget for the context.
- Spend on the embedding and the reranker first; check that each extra stage pays on your data.
- One multilingual embedding over the original documents; do not index translations.
- Long context for a small, known set of documents per question; an agent for list and comparison questions.

Probably does not transfer:

- "No hybrid search": product codes, error numbers and clause ids are where BM25 should help.
- "No enrichment": a policy chunk may need its section title much more than a chunk of a novel.
- The numbers themselves: the models know these books; your documents are new to them, so faithfulness checks matter
  more.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-13/pp256-gemini-none-rerank.json -c evals/configs/exp-13/pp256-qwen3-none-rerank.json -c evals/configs/exp-13/pp128-gemini-none-rerank.json -s dev
python tools/eval/factorial.py <report.json> --levels a,b,c,d --names ...   # main effects and interactions of a 2^k factorial
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-13/answers/rag.json -c evals/configs/exp-13/answers/agent-6.json -s dev -j claude-haiku
```

---

**Previous:** [12. Agents](12-agents.md) · **Next:** [14. From the lab to a service](14-from-lab-to-service.md) ·
**See also:** [Research summary](../research/summary.md) · [ADR-0007](../adr/0007-recommended-pipeline.md) ·
[I13 plan](../plan/iterations/I13-final.md) · [Findings](../research/findings.md)
