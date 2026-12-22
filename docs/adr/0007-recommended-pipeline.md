# ADR-0007 — Recommended pipeline: baseline retrieval with agent answers; single-shot RAG stays the research baseline

> [Docs](../README.md) › [ADRs](README.md) › ADR-0007

- **Status:** Accepted
- **Date:** 2026-12-21
- **Iteration:** I13

## Context
I13 (EXP-13) has to name one recommended pipeline, all choices together. Three answer methods beat or matched
single-shot RAG in I10–I12, each measured alone: the whole book in context (EXP-10, with the book taken from the golden
set), translating ru/sv questions first (EXP-11, only with a weak embedding) and an agent with `search` / `read` tools
(EXP-12, on three question types). The retrieval choices (chunking, embedding, enrichment, reranker) were made one at a
time in I05–I09 and could interact.

EXP-13 measured both sides on the test split ([factorial dev](../../evals/reports/2026-12-21_EXP-13_factorial-dev.md),
[factorial test](../../evals/reports/2026-12-21_EXP-13_factorial-test.md),
[answers test](../../evals/reports/2026-12-21_EXP-13_answers-test.md)):
- **Retrieval, 2⁴ factorial** (chunking 256 / 128, Gemini / local Qwen3-8B, no enrichment / LLM chunk contexts,
  DeepSeek listwise reranker / none): the baseline is the best of 16 on dev and no
  combination beats it on test (best: chunk contexts, +0.02 [−0.02, +0.06] recall@B2000). Only the reranker has a large
  effect (MRR +0.21 on dev and test); with it, local Qwen3-8B equals Gemini on test (0.90 / 0.90 recall@B2000).
- **Answers, all 89 test questions × en/ru/sv**, against RAG (correctness 0.92): `agent-6` +0.03 [0.00, +0.06] (0.95;
  aggregation 0.82 → 0.90, multi-hop 0.87 → 0.94, paraphrase 0.85 → 0.90, fact at the ceiling, refused unanswerable
  0.96 → 0.93 inside the CI); `routed-book` (an LLM router picks the book, the answer reads all of it) +0.01 [−0.02,
  +0.05]: the router is right on 97% of queries, and the 3 % it sends to a wrong book all fail.

## Options
1. **Single-shot RAG** (the research baseline): one search, one answer. The cheapest (~$0.035 per 100 questions end to
   end), the fastest (2.5–2.8 s median, p95 4.5–4.8 s cold), no routing risk, works for any corpus size.
2. **Baseline retrieval + agent answers** (`agent-6`): the model searches 1–5 times (2.1 on average) and then answers.
   Best correctness on test in two experiments (EXP-12 +0.04 [+0.02, +0.07] on three types, EXP-13 +0.03 [0.00, +0.06]
   on all types; dev +0.02 inside the CI), mostly on list and multi-part questions. ~2.5× the cost (~$0.09 per 100
   questions) and 1.5× the latency (3.7 s median, p95 7.4 s cold in EXP-12).
3. **Whole book in context with a book router** (`routed-book`): as good as the agent with the right book, but a wrong
   route loses the answer, and the cost grows with the document size (6× RAG without the provider cache). Only for a
   small corpus where each question has one known document.
4. **Change a retrieval stage** (128-token chunks, Qwen3, chunk contexts): no combination beats the baseline on dev or
   test.

## Decision
Option 2 as the recommended pipeline, `evals/configs/recommended.json`: the baseline retrieval
(`paragraph-pack` 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10) and the
agent of EXP-12 (DeepSeek V4.1 Flash, `agent.v2`, up to 6 rounds, 2000 new tokens per search). The absolute cost
(~$0.001 per question) is small next to the value of a complete answer to a list question, and the gain held on test
twice.

`evals/configs/baseline.json` stays single-shot RAG: experiments compare against it, it is cheaper and simpler to
reason about, and it is the fallback when latency matters more than list questions. Long context with a router is not
recommended unless the user names the document.

## Consequences
- The recommended pipeline makes 2–6 chat calls per question (agent rounds and one rerank per search); a service (M5)
  must stream the answer and show progress, and cap the rounds.
- The agent refuses unanswerable questions slightly less often (inside the CI): it searches hardest when the answer is
  not there. A service should log refusals and their searches.
- Offline (no OpenRouter): Qwen3-Embedding-8B without its instruction, LLM chunk contexts written once at indexing (they
  help the local embedding, EXP-13; a local Gemma 4 E4B can write them, EXP-08), no reranker or a local LLM reranker, Gemma 4 12B QAT for answers (EXP-07); measured as
  separate stages, not as one pipeline.
- Reversal: set `answer` in `recommended.json` to the RAG answer of `baseline.json`; all answers are cached.

---

**Previous:** [ADR-0006](0006-llm-listwise-reranking.md) · **Next:** [ADR-0008](0008-service-architecture.md) ·
**See also:** [Research summary](../research/summary.md) · [Guide: the final combination](../guide/13-final-combination.md) · [I13 plan](../plan/iterations/I13-final.md) · [All ADRs](README.md)
