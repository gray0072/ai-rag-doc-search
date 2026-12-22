# 6. Rerankers

> [Docs](../README.md) › [Guide](README.md) › 6. Rerankers

A reranker reads the question together with each candidate passage and orders the candidates again. It is slower than
vector search, so it runs only on the top few. This chapter compares local and cloud cross-encoders with a cheap chat
model that orders the top 20 in one call (EXP-06, iteration [I07](../plan/iterations/I07-hybrid-rerank.md)). The LLM
won clearly: it is the second largest gain of the research, after the embedding model.

## The question

Which reranker on top of dense Gemini retrieval puts the evidence higher, at what latency and cost? How many
candidates should it see?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-06--rerankers):

- A local cross-encoder raises MRR and recall@B1000 by 5+ points at 100–300 ms.
- LLM listwise reranking is as good as a cross-encoder but seconds slower.
- Depth 50 adds little over depth 20.

## Background

- **Cross-encoder**: a model that takes (question, passage) and returns a score; one pass per passage. Tried: local
  bge-reranker-v2-m3 and Qwen3-Reranker-0.6B (in llama.cpp's server), cloud Cohere Rerank 5 fast and
  Qwen3-Reranker-8B (OpenRouter's `/rerank`).
- **LLM listwise**: one chat call gets the question and the 20 numbered passages and returns the order as JSON
  (prompt `rerank-listwise.v1`; JSON Schema, one retry, then the usable part of the ranking). Tried: DeepSeek V4.1
  Flash, Claude Haiku 5.5, local Gemma 4 E4B.

## Results

Dev (55 answerable questions × en/ru/sv) and test (80 × en/ru/sv); latency is cold, the whole query including the
Gemini query embedding ([I07 Result](../plan/iterations/I07-hybrid-rerank.md#result)):

| Reranker | dev recall@B2000 | dev MRR | test recall@B2000 | test MRR | Query latency median / p95 | USD / 1000 queries |
|---|---|---|---|---|---|---:|
| none (dense Gemini) | 0.89 [0.82, 0.96] | 0.71 | 0.82 [0.75, 0.89] | 0.71 [0.63, 0.78] | 331 / 978 ms | 0.003 |
| bge-reranker-v2-m3, top 20 (local) | 0.79 | 0.63 | | | 617 / 1204 ms | local |
| Qwen3-Reranker-0.6B, top 20 (local) | 0.80 | 0.59 | | | 769 / 1359 ms | local |
| Cohere Rerank 5 fast, top 20 | 0.86 | 0.75 | | | 666 / 1340 ms | 0.09 |
| Qwen3-Reranker-8B, top 20 (cloud) | 0.91 | 0.79 | 0.85 | 0.78 | 832 / 1622 ms | 1.2 |
| **LLM listwise DeepSeek, top 20** | 0.94 [0.89, 0.98] | 0.91 | 0.91 [0.86, 0.95] | 0.86 [0.80, 0.91] | 1090 / 2108 ms | 0.24 |
| LLM listwise DeepSeek, top 50 | 0.95 | 0.92 | | | 1757 / 3595 ms | 0.59 |
| LLM listwise Claude Haiku 5.5, top 20 | 0.94 | 0.89 | | | 2217 / 3725 ms | 0.79 |
| LLM listwise Gemma 4 E4B, top 20 (local) | 0.91 | 0.80 | | | 4714 / 28607 ms | local |

**DeepSeek listwise against no reranker, test**: recall@5 +0.13 [+0.08, +0.20], recall@B1000 +0.14 [+0.08, +0.20],
recall@B2000 +0.09 [+0.04, +0.14], MRR +0.15 [+0.09, +0.22]; about equal in every language (B2000 en +0.08, ru +0.08,
sv +0.10) and on `detail` questions 0.81 → 0.96 ([EXP-06 test](../../evals/reports/2026-12-11_EXP-06_final-test.md#conclusion)).
On dev it lost no question, and Swedish MRR went from 0.66 to 0.91 ([cloud dev](../../evals/reports/2026-12-11_EXP-06_cloud-dev.md#conclusion)).
The rerank stage alone took 752 / 1749 ms (median / p95).

**Hypotheses.** Local cross-encoder +5 points at 100–300 ms: refuted (both local ones are worse, at 0.3–0.45 s for 20
passages). LLM listwise as good but seconds slower: it is better, and under a second slower. Depth 50 adds little: met
for every reranker.

Later, the EXP-13 factorial confirmed it: **the reranker is the only factor with a large effect**, MRR +0.21 [+0.17,
+0.26] on test ([ch. 13](13-final-combination.md)). And without it, answer correctness fell by 0.07 on dev
([ch. 7](07-grounded-answers.md)).

## What failed and why

- **Local cross-encoders ranked worse than the embedding.** bge-reranker-v2-m3 lost in en, ru and sv alike, so it is not
  a language problem: the 568M cross-encoder orders narrative passages worse than Gemini's 3072-dimension vectors
  ([bge dev](../../evals/reports/2026-12-11_EXP-06_bge-reranker-dev.md#conclusion),
  [Qwen3-0.6B dev](../../evals/reports/2026-12-11_EXP-06_qwen3-reranker-dev.md)).
- **Part of the loss is the measurement.** A reranker may put first a passage that answers the question but is not the
  quoted evidence: `jungle-book-003`, where "entered into the Pack for the price of a bull" was ranked first. Retrieval
  metrics count this as a miss; chapter [7](07-grounded-answers.md) checks the effect on answers.
- **A small local LLM is not reliable as a reranker.** Gemma 4 E4B returned incomplete rankings for 44% of queries and
  had a p95 of 28 s ([Gemma dev](../../evals/reports/2026-12-11_EXP-06_gemma-e4b-dev.md)).
- **Claude Haiku** was as good as DeepSeek, but twice as slow and more than three times dearer
  ([Haiku dev](../../evals/reports/2026-12-11_EXP-06_claude-haiku-dev.md)).

## Decision

**LLM listwise reranking of the top 20 with DeepSeek V4.1 Flash** ([ADR-0006](../adr/0006-llm-listwise-reranking.md)):

```json
"rerank": { "method": "llm", "profile": "deepseek-flash", "depth": 20, "prompt": "rerank-listwise.v1" }
```

Depth 20, not 50: equal quality at 40% of the tokens and latency. The costs: a cloud chat call per uncached question
(~0.75 s, $0.24 per 1000 queries), and the network. Offline, set `"rerank": { "method": "none" }`; every local reranker
measured was worse than none.

## Takeaways

- **Measure a reranker before you add it.** A cross-encoder is not automatically better than a strong embedding.
- A cheap chat model that orders 20 passages in one call can beat dedicated cross-encoders, at under a second and a
  fraction of a cent per query.
- Rerank more candidates than the context budget holds. In EXP-13, with 128-token chunks about 20 fit into 2000 tokens,
  so reordering the top 20 changed nothing that was sent ([ch. 13](13-final-combination.md)).
- Validate the LLM's ranking (JSON Schema, retry once, keep the usable part) and count the failures.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-06/none.json -c evals/configs/exp-06/llm-deepseek-20.json -c evals/configs/exp-06/qwen3-8b-cloud-20.json -s dev
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-06/llm-deepseek-20.json -s dev --cold   # real latency: query-time calls skip the cache
dotnet run --project src/DocSearch.Lab -- search "Who gave Dorothy the silver shoes?" -c evals/configs/baseline.json -k 5
```

Local cross-encoders run in llama.cpp's server: `llama-server -m <reranker.gguf> --reranking --port 8012 -ngl 99 -c 8192 -ub 8192 -b 8192`
([AGENTS.md](../../AGENTS.md#local-environment-notes)).

---

**Previous:** [5. Hybrid search and book routing](05-hybrid-search-and-routing.md) · **Next:** [7. Grounded answers](07-grounded-answers.md) ·
**See also:** [ADR-0006](../adr/0006-llm-listwise-reranking.md) · [Spec 05: retrieval](../spec/05-retrieval.md) ·
[I07 plan](../plan/iterations/I07-hybrid-rerank.md) · [Findings](../research/findings.md)
