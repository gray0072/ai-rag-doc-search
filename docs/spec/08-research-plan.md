# 08 — Research plan

> [Docs](../README.md) › [Spec](00-overview.md) › 08

The experiments of the project, in the order they run. Each one has a question, what changes, what stays fixed, the
metrics that decide, and a hypothesis written **before** the run (so that a surprise is visible). The iteration that
runs it is in the [roadmap](../plan/roadmap.md). Conclusions go to [findings](../research/findings.md), and a decision
that changes a default updates the spec section it belongs to.

## Method

- One variable group per experiment; everything else is the current best configuration ("baseline", starting as
  `fixed-512 + EmbeddingGemma + dense, k=10`; since I05 `paragraph-pack-256` with one paragraph of overlap).
- Tune on `dev`, conclude on `test` with paired confidence intervals ([07 §6](07-evaluation.md#6-statistics)).
- Report quality **and** cost: tokens sent to the answer model, index build time, query latency, USD.
- Choices made early (chunking, embedding) can interact with later ones (reranker, enrichment). EXP-13 re-checks the
  top combinations together at the end.
- Write down failures: a reranker that does not help is a result.

## Experiments

### EXP-01 — Baselines and sanity
- **Question:** Do the harness and the golden set behave? Where do simple methods stand?
- **Configurations:** random chunks; BM25 on `fixed-512`; dense `fixed-512` + EmbeddingGemma; an oracle (the chunks
  that contain the evidence) as the upper bound; closed-book answers of one chat model (no retrieval).
- **Metrics:** recall@k, full@k, recall@B, MRR; closed-book correctness on a sample.
- **Hypothesis:** dense ≈ 0.6–0.7 recall@5 on English; BM25 close to dense on `detail` questions with rare names and far
  behind on `paraphrase`; closed-book correctness is high (≥ 60%) because models know these books — which is why
  faithfulness and `detail` questions matter.

### EXP-02 — Chunking strategy
- **Question:** Which way of cutting the text retrieves the evidence best at a fixed token budget?
- **Changes:** `fixed`, `sentence-pack`, `paragraph-pack`, `paragraph`, `sentence-window`, `parent-child`, `semantic`
  ([04](04-chunking.md)), each at one or two reasonable sizes.
- **Fixed:** EmbeddingGemma, dense, no enrichment.
- **Metrics:** recall@B for B = 1000 and 2000 (main), full@B for aggregation, tokens, index build time.
- **Hypothesis:** structure-aware packing (`paragraph-pack`) beats `fixed` by a few points at the same budget;
  `paragraph` alone is worst on dialogue-heavy *Alice* (tiny chunks without speakers); `parent-child` is best on
  recall@2000; `semantic` does not justify its cost on narrative text.

### EXP-03 — Chunk size and overlap
- **Question:** For the two best strategies of EXP-02, which size and overlap?
- **Changes:** sizes 128 / 256 / 512 / 1024 (parent sizes for `parent-child`), overlap 0 / 10% / 20%.
- **Metrics:** recall@B curves over B; evidence density; MRR.
- **Hypothesis:** at a small budget (1000) smaller chunks win; at a large budget (4000) size matters little; overlap
  helps `fixed` and is useless for paragraph-aligned chunks.

### EXP-04 — Embedding models
- **Question:** Which embedding model, with which prefixes and dimensions?
- **Changes:** the candidates of [05 §8](05-retrieval.md#8-embedding-model-candidates); prefixes on/off; Matryoshka
  truncation (e.g. 768 → 256) for models that support it.
- **Fixed:** the best chunking of EXP-03, dense.
- **Metrics:** recall@B and MRR **per language** (en, ru, sv questions against English text); index time on the laptop;
  query latency; cost per 1M tokens.
- **Hypothesis:** larger Qwen3-Embedding beats EmbeddingGemma on English by a small margin and on ru/sv by more;
  nomic fails ru/sv; truncation to 256 dims loses less than 2 points; prefixes matter more for small models.

### EXP-05 — Keyword, hybrid and book routing
- **Question:** Does BM25 add anything to good embeddings? Should search be limited to one book?
- **Changes:** BM25 `k1`, `b`; RRF `k` and candidate depth; weighted fusion; book filter none / oracle / LLM-routed /
  top-hit vote.
- **Metrics:** recall@B, per type (`detail`, `paraphrase`, `cross-book`), routing accuracy.
- **Hypothesis:** hybrid helps `detail` questions with rare names by a few points and does not hurt elsewhere;
  routing gains little on English (the books' vocabularies barely overlap) but matters for `cross-book`.

### EXP-06 — Rerankers
- **Question:** Is a reranker worth its latency and cost here?
- **Changes:** none / local cross-encoders (`bge-reranker-v2-m3`, `Qwen3-Reranker`) / LLM listwise (local and cloud) /
  a cloud rerank API; rerank depth 20 / 50.
- **Metrics:** recall@B, MRR, latency p50/p95, cost.
- **Hypothesis:** a cross-encoder raises MRR and recall@1000 clearly (5+ points) at ~100–300 ms locally; LLM listwise
  is as good but seconds slower; depth 50 adds little over 20.

### EXP-07 — Answers: prompt, context budget, chat model
- **Question:** Which answer model and context budget give correct, faithful, cited answers, and how good is the judge?
- **Changes:** prompt versions; context budget 1000 / 2000 / 4000 / 8000; passage order (rank vs book order); chat
  models of [06 §4](06-answering.md#4-chat-models); thinking on/off for multi-hop.
- **Includes:** judge calibration against 40 hand-labeled answers; closed-book baseline for each model.
- **Metrics:** correctness, faithfulness, citation precision/recall, refusal pair, language, latency, cost.
- **Hypothesis:** small local models answer facts well but cite poorly and refuse badly; budget beyond 4000 hurts small
  models (noise) and helps large ones on aggregation; refusal on unanswerable questions is the weakest point of all models.

### EXP-08 — Enrichment and contextual retrieval
- **Question:** Do chunk headers or LLM-written chunk contexts help enough to pay for them?
- **Changes:** `none`, `book-chapter`, `llm-context` (local and cloud writer), `neighbors` expansion.
- **Metrics:** recall@B per type; index build cost and time; answer correctness on a subset.
- **Hypothesis:** `book-chapter` is a free gain for `cross-book`; `llm-context` gives the largest single retrieval gain
  of the project on `paraphrase` and pronoun-heavy chunks (literature on contextual retrieval reports large drops in
  failed retrievals), at a one-time cost of minutes locally.

### EXP-09 — Query transformations
- **Question:** Does rewriting the question help retrieval of narrative text?
- **Changes:** none / rewrite / multi-query (3, 5) / HyDE / step-back.
- **Metrics:** recall@B per type; added latency and tokens.
- **Hypothesis:** HyDE helps most (question style vs narrative style); multi-query helps `aggregation`; rewrite does
  little for already clear questions.

### EXP-10 — RAG versus long context
- **Question:** If a book fits into the context window, is RAG still better, cheaper or faster?
- **Changes:** best RAG pipeline / oracle chapter in context / whole book / all three books; cloud models with 128k+
  context; with and without prompt caching.
- **Metrics:** correctness, faithfulness, citation precision, refusal; latency; USD per 100 questions.
- **Hypothesis:** whole-book context matches or beats RAG on `aggregation` and `multi-hop` and loses on `detail`
  (lost in the middle); it costs 20–100× more per question without caching and much less with it; RAG wins clearly
  on latency and on local models.

### EXP-11 — Cross-lingual retrieval and answers
- **Question:** For Russian and Swedish questions, search the English original with a multilingual model, translate
  the question to English first, or search the translation in the question's language?
- **Changes:** multilingual embedding on `en` text / `translate-to-en` + hybrid / the ru or sv edition as the index
  (*Alice* and *Jungle Book* only) / both editions fused.
- **Metrics:** recall@B per language (evidence stays English; for translated editions a chapter-level match is used,
  since paragraphs are not aligned), answer correctness and language.
- **Hypothesis:** `translate-to-en` + hybrid is the most robust; searching the ru *Alice* fails often because the
  adaptation changed content; good multilingual embeddings close most of the gap without translation.

### EXP-12 — Multi-hop and agentic retrieval
- **Question:** Does an agent that searches several times beat single-shot retrieval on hard questions?
- **Changes:** single-shot best pipeline / multi-query / agent with `search` and `read` tools, step limit 3 / 6.
- **Metrics:** full@B-like coverage of all evidence, correctness on `aggregation` and `multi-hop`, steps, tokens, latency.
- **Hypothesis:** the agent wins on `multi-hop` and `aggregation` with a 3–5× latency cost and does not help `fact`.

### EXP-13 — Final combination
- **Question:** What is the recommended pipeline, all choices together?
- **Changes:** a small factorial of the top two options of chunking, embedding, reranker and enrichment, on `test`.
- **Output:** the recommended configuration with its numbers and cost, and a short write-up of what transferred from
  this corpus to "documents at work" and what probably does not.
- **Done in I13:** a 2⁴ retrieval factorial (chunking 256 / 128, Gemini / Qwen3-8B, chunk contexts or not, reranker or
  not) on dev and test, and the answer methods RAG / agent / whole book with a book router on test. Result: the
  baseline retrieval with agent answers ([ADR-0007](../adr/0007-recommended-pipeline.md)); write-up:
  [research summary](../research/summary.md).

---

**Previous:** [07 — Evaluation](07-evaluation.md) · **Next:** [09 — Service](09-service.md) ·
**See also:** [Roadmap](../plan/roadmap.md) · [Findings](../research/findings.md)
