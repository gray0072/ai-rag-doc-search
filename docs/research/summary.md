# Research summary

> [Docs](../README.md) › Summary

What thirteen experiments (EXP-01..13, iterations I04–I13) showed about question answering with citations over long
documents, what the recommended pipeline is, what it costs, and what probably transfers to documents at work. The
details and every number with its report are in [findings](findings.md); the experiments are defined in the
[research plan](../spec/08-research-plan.md).

**Setup in one paragraph.** Three public-domain books (*Oz*, *Alice*, *The Jungle Book*; 190k tokens of English text);
150 golden questions with evidence spans, each in English, Russian and Swedish (dev 61 questions, test 89; 55 and 80
of them answerable; types `fact`, `detail`, `paraphrase`, `multi-hop`, `aggregation`, `cross-book`, `unanswerable`);
retrieval scored by the share
of evidence within a token budget (recall@B2000), answers judged by Claude Haiku 5.5 (calibrated against 40 hand
labels, kappa 0.84). Choices were made on dev and confirmed on test; every difference has a 95% bootstrap CI over
questions, and a difference inside the CI is called "no difference". Only cheap models were used: DeepSeek V4.1 Flash
for answers and reranking, Gemini embedding, and local models in LM Studio.

## The recommended pipeline

[`evals/configs/recommended.json`](../../evals/configs/recommended.json), decided in
[ADR-0007](../adr/0007-recommended-pipeline.md):

| Stage | Choice |
|---|---|
| Chunking | `paragraph-pack`: whole paragraphs packed up to 256 tokens, one paragraph of overlap |
| Embedding | Gemini embedding (`google/gemini-embedding-001`, 3072 dims) over the English originals; ru/sv questions as asked |
| Retrieval | dense over all books, top 20 reranked by an LLM (DeepSeek V4.1 Flash, listwise), k = 10 |
| Answer | an agent: DeepSeek V4.1 Flash with `search(query, book?)` and `read(id, n)` tools over that retrieval, up to 6 rounds, 2000 new tokens per search; JSON answer with paragraph citations, or "the book does not say", in the question's language |

On the test split (89 questions × en/ru/sv, judge Claude Haiku 5.5): correctness **0.95** (single-shot RAG 0.92,
+0.03 [0.00, +0.06]), faithfulness 0.98, citation precision 0.97 / recall 0.90, unanswerable questions refused 0.93,
answer in the question's language 0.99. Retrieval of the same pipeline: recall@B2000 0.90, MRR 0.87. Cost about $0.09
per 100 questions (2.1 searches per question), latency 3.7 s median, 7.4 s p95 (cold, measured in EXP-12).

Single-shot RAG with the same retrieval ([`baseline.json`](../../evals/configs/baseline.json)) is the research baseline
and the cheaper choice: 0.92 correctness, $0.035 per 100 questions, 2.5–2.8 s median. The agent's gain is on list,
multi-part and paraphrased questions; for fact lookups the two are equal.

An offline variant was measured stage by stage, not as one pipeline: Qwen3-Embedding-8B in LM Studio (equal to Gemini
with the reranker on test, EXP-13), Gemma 4 12B QAT for answers (as correct as DeepSeek, refuses less reliably, ~15 s,
EXP-07); every local reranker measured was worse than none (EXP-06).

## Decisions, with the evidence

Each line: the choice, the alternatives measured, and the test-split number that decided it.

| Stage | Decision | Evidence (test) | Experiment |
|---|---|---|---|
| Chunking | `paragraph-pack`, 256 tokens, one paragraph of overlap | recall@B2000 0.71 vs 0.59 for `fixed-512` with half the tokens; `sentence-window` and `semantic` worst | EXP-02/03 |
| Embedding | Gemini embedding (cloud); local: Qwen3-Embedding-8B without its instruction | recall@B2000 0.82 vs 0.71 (EmbeddingGemma); Qwen3-8B 0.85, equal inside the CI | EXP-04 |
| Hybrid (BM25 + dense) | no | worse on dev in every variant, equal at best on test | EXP-05 |
| Book routing before search | no | even the oracle book filter gains nothing with Gemini | EXP-05 |
| Reranker | LLM listwise (DeepSeek) of the top 20 | recall@B2000 0.82 → 0.91, MRR 0.71 → 0.86; cross-encoders do not help on top of Gemini | EXP-06 |
| Answer model and context | DeepSeek V4.1 Flash, 2000 tokens of passages in rank order, no thinking | correctness 0.90, faithfulness 0.99, refused unanswerable 0.96; closed-book −0.32 | EXP-07 |
| Enrichment (headers, contextual retrieval) | no | no change with either embedding, with or without the reranker | EXP-08 |
| Query transformations (HyDE, multi-query, step-back) | no | no change on dev with the reranker; multi-query better on test retrieval, not on answers | EXP-09, EXP-12 |
| RAG or long context | RAG by default; the whole book where the corpus is small and the cache warm | book in context +0.04 correctness at ~2× the end-to-end cost with the provider cache, 6× without | EXP-10 |
| Russian and Swedish questions | search the English original with the multilingual embedding, answer in the question's language | indexing the translations −0.09 correctness; translating the question first helps only weak embeddings | EXP-11 |
| Multi-step retrieval | an agent for list and multi-hop questions | +0.04 correctness (aggregation 0.82 → 0.90, multi-hop 0.87 → 0.96) at 1.9× the cost | EXP-12 |
| All together | baseline retrieval + agent answers ([ADR-0007](../adr/0007-recommended-pipeline.md)) | no retrieval combination beats the baseline; agent +0.03 over all types; book router loses the long-context gain | EXP-13 |

## Do the choices interact? (EXP-13)

A 2⁴ factorial on dev and test (chunking 256 / 128 tokens × Gemini / local Qwen3-8B × no enrichment / LLM chunk
contexts × LLM reranker / none):

- **The baseline is the best of the 16 on dev, and nothing beats it on test** (best +0.02 [−0.02, +0.06]).
- **Only the reranker has a large effect**: MRR +0.21 on dev and on test. Chunking and embedding differences are small
  next to it, and with it the local Qwen3-8B is as good as Gemini on test.
- **Budget and chunk size interact**: the reranker gives 128-token chunks nothing at 2000 tokens, because about 20 of
  them fit, so reordering the top 20 changes nothing that is sent. A reranker must reorder more candidates than the
  budget holds.
- **Two interactions seen on dev did not replicate on test** (chunk contexts helping small chunks and the local model:
  +0.07 / +0.06 on dev, 0.00 / −0.01 on test). With 55 answerable dev questions, a two-way interaction among twelve is
  easy to find by chance.
- **Answer methods**: the agent +0.03 [0.00, +0.06] over RAG over all types; the whole book with an LLM book router
  only +0.01 [−0.02, +0.05], because the 3% of questions it sends to a wrong book all fail (EXP-10 measured +0.04 with
  the book known).

## Cost

Per 100 questions, at the configured OpenRouter prices, without the judge. A cached call costs nothing; the numbers
are for cold calls.

| Pipeline | USD per 100 questions | End-to-end latency median (p95) | Notes |
|---|---:|---|---|
| RAG (baseline): Gemini query embedding, DeepSeek rerank of 20, DeepSeek answer | 0.035 | 2.8 s (4.8) | the reranker is ~60% of the cost and ~0.75 s |
| RAG with multi-query (5 LLM queries) | 0.040 | 3.8 s (5.1) | no answer gain |
| Agent, up to 6 rounds (**recommended**) | 0.065 (3 types) – ~0.09 (all types) | 3.7 s (7.4) | 2.1 searches per question over all types, 5 on unanswerable ones |
| Whole book with an LLM book router, cache warm | 0.071 | as the whole book | 3% wrong routes |
| Whole book in context, provider cache warm | 0.066 | 1.1 s (1.9) | 99% of the input read from the provider's cache |
| Whole book in context, no cache | 0.22 (billed 2–4× more) | first token 1.7 s | uncached calls went to dearer providers |
| All three books in context, cache warm / cold | 0.18 / 0.64 | 1.3 s (2.1) | refuses unanswerable questions less |

One-time cost of the index of the English corpus (190k tokens): Gemini embeddings $0.03 (49 s); LLM chunk contexts
$0.13 for 930 chunks of 256 tokens, $0.20 for 1,591 chunks of 128 tokens; local embeddings are free (2 min with
Qwen3-8B on an 8 GB laptop GPU). The OpenRouter key of the lab showed $18.9 of usage (of a $20 credit) at the end of
I13; judge calls and long-context answers took most of it. Billing was often 1.5–4× the configured price (OpenRouter
spreads calls over providers): budget with a margin.

## What is known, what is noise, what was not tested

**Known** (CI clear of zero on test, and the same direction on dev):
- Small, paragraph-aligned chunks beat fixed 512-token chunks at a token budget.
- A strong multilingual embedding is the largest single retrieval gain; an LLM listwise reranker is the second.
- Retrieval is what makes answers correct: without retrieval (closed-book) correctness falls by a third.
- The answer model needs the passages around the evidence: oracle passages alone answer worse than retrieval.
- Indexing free translations hurts: they change the content, and the answers stay faithful to the wrong text.
- More context per question (the whole book, an agent that searches several times) helps aggregation and multi-hop
  questions; fact questions are already at the ceiling.

**Noise or no effect** (inside the CI): hybrid search, book routing, header and LLM-context enrichment, query
rewriting, HyDE, step-back, neighbor expansion, thinking, a larger context budget, chunk overlap.

**Not tested**: documents with tables, lists and headings (the books are plain prose); corpora larger than the context
window (where long context is not an option); access rights and incremental re-indexing; fine-tuned embeddings or
rerankers; local answer models larger than 12B (8 GB VRAM); real users' questions (the golden set was written by an LLM
and reviewed); the stability of OpenRouter prices and providers over time.

## What transfers to documents at work

Probably transfers:
- **The method**: a golden set with evidence spans, recall at a token budget, a judge calibrated against hand labels,
  dev/test split and confidence intervals. It turned several "obvious" wins (contextual retrieval, hybrid search,
  HyDE) into measured non-effects, and caught one real gain (the reranker) early.
- **Chunking along the document's own structure** (paragraphs, sections), small chunks, a token budget for the
  context instead of a fixed k.
- **Spend on the embedding and the reranker before anything else**; check that each extra stage pays on your data.
- **For multilingual users**: one multilingual embedding over the original documents; do not index machine or free
  translations.
- **Long context is a real alternative** for a small set of documents per question (a contract, a manual): with a
  provider-side prompt cache it is competitive in cost and latency.
- **An agent loop for list and comparison questions** ("all the places where…"), not for simple facts.

Probably does not transfer:
- **"No hybrid search"**: the books have few rare tokens that the embedding misses. Company documents have product
  codes, error numbers and clause ids, where BM25 is likely to help; measure it again.
- **"No enrichment"**: a book's chunks carry their context in the story; a chunk of a policy or a contract ("the limit
  is 5 days") may need its section title much more.
- **The numbers themselves**: the models know these books; real documents are unknown to the model, so closed-book
  answers will be worse and faithfulness checks matter more.
- **The cost of long context** grows with the documents per question: at a few hundred pages per question RAG wins.

## Next: M5, the service

**Recommendation: start M5**, with the recommended pipeline behind an API, in this order (the owner decides):

1. **HTTP API and a persistent index**: ASP.NET Core over `DocSearch.Core`, PostgreSQL with pgvector for chunks and
   vectors (paragraph ids and offsets kept, so citations work), the lab's chunker and embedding cache reused. One
   `POST /ask` that streams the agent's steps and the answer with citations. Aspire for local orchestration.
2. **Incremental re-indexing**: a document is re-chunked and re-embedded only when its content hash changes; the
   paragraph-id scheme already makes chunks stable.
3. **Observability**: OpenTelemetry traces of every AI call (Microsoft.Extensions.AI has it built in): tokens, cost,
   latency, cache hits, agent rounds, refusals; the numbers the reports have now, per live request.
4. **A small chat UI** with clickable citations that open the paragraph.
5. **Access rights per document**: a filter in the vector search (the book filter of EXP-05 is the same mechanism),
   tested so that the agent's `search` and `read` tools cannot reach a document the user may not see.
6. **Evaluation in CI**: the golden set on cached responses as a regression test (free, deterministic), and a small paid
   dev run before a model or prompt change.

The first thing to check with real documents of work: hybrid search and section-title enrichment again (codes and
clause ids are where BM25 and headers should help, unlike in the books).

---

**See also:** [Findings](findings.md) · [Research plan](../spec/08-research-plan.md) · [Roadmap](../plan/roadmap.md)
