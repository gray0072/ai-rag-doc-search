# 5. Hybrid search and book routing

> [Docs](../README.md) › [Guide](README.md) › 5. Hybrid search and book routing

Two common additions to dense search: **hybrid search** (fuse the dense ranking with a keyword ranking, BM25) and
**routing** (pick the document first, then search only inside it). Both are standard advice. On these books, with a
strong multilingual embedding, neither helped. This chapter shows the evidence and explains why the result may be
different on your documents (EXP-01 and EXP-05, iterations [I04](../plan/iterations/I04-retrieval-eval-baselines.md)
and [I07](../plan/iterations/I07-hybrid-rerank.md)).

## The question

Does BM25 add what the embedding misses (rare names, exact phrases)? Does a book filter before the search remove
passages of the wrong book from the top?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-05--keyword-hybrid-and-book-routing):

- EXP-01: BM25 is far behind dense on paraphrase questions.
- EXP-05: hybrid helps `detail` questions by a few points and does not hurt elsewhere.
- EXP-05: routing gains little on English questions but matters for `cross-book` questions (which name no book).

## Background in two paragraphs

**BM25** scores a chunk by the question's words it contains, weighting rare words more. It needs the same words in the
same language. The lab has its own implementation (English Porter stemmer, Lucene stop words and idf; later Russian
and Swedish Snowball stemmers). **Fusion** combines two rankings: Reciprocal Rank Fusion (RRF) adds 1 / (k + rank)
from each list; weighted fusion adds normalized scores with a weight per list.

**Routing** asks first "which book is this about?" and filters the search to that book. Three routers were tried: an
oracle (the evidence's book, an upper bound), voting by the books of the top hits, and an LLM (DeepSeek V4.1 Flash with
the book descriptions).

## Results: BM25 alone (EXP-01)

Test, EmbeddingGemma over `fixed-512` ([EXP-01 test](../../evals/reports/2026-12-10_EXP-01_baselines-test.md#conclusion)):

- **English questions: BM25 is as good as dense.** Paired recall@10 difference −0.02 [−0.10, +0.05]. Even on
  paraphrase questions BM25 found 0.85 (dense 0.92, intervals overlap): the questions still share rare content words
  (names, objects) with the text. Hypothesis "far behind on paraphrases": not seen.
- **Other languages: useless.** BM25 recall@10 ru 0.00, sv 0.16 (only shared names). Dense: en 0.82, ru 0.79, sv 0.67.

## Results: hybrid with Gemini (EXP-05)

Dev, recall@B2000 [95% CI] ([hybrid dev](../../evals/reports/2026-12-11_EXP-05_hybrid-dev.md#conclusion),
[BM25 tuning](../../evals/reports/2026-12-11_EXP-05_bm25-tuning-dev.md), [I07 Result](../plan/iterations/I07-hybrid-rerank.md#result)):

| Run | recall@B2000 | − dense | MRR |
|---|---|---|---|
| dense (Gemini) | 0.89 [0.82, 0.96] | | 0.71 |
| hybrid RRF, k 60 | 0.82 | −0.08 [−0.12, −0.03] | 0.62 |
| hybrid weighted | | −0.05 | |
| hybrid weighted, dense weight 0.7 | 0.87 | −0.02 [−0.05, +0.01] | 0.71 |

Every variant (RRF k 5–100, 20–100 candidates, dense weights 0.3–0.8, weighted fusion) was worse or, at best, equal.
English alone lost too (RRF −0.12), because Gemini (0.91) is far ahead of BM25 (0.72) and the weaker list only adds
noise. BM25's own parameters `k1` and `b` did not matter (English B2000 0.70–0.74 over the grid). On test the best
variant was equal: 0.00 [−0.02, +0.01] ([EXP-06 test](../../evals/reports/2026-12-11_EXP-06_final-test.md#conclusion)).
With the weaker EmbeddingGemma hybrid was no better either (weighted equal, RRF −0.03).

In EXP-11 BM25 was tried again, with the question translated into English first (BM25 then finds Russian questions:
recall@10 0.00 → 0.72). Fused with Gemini it was still worse, −0.07 recall@10 in every language
([findings, EXP-11](../research/findings.md), [translate dev](../../evals/reports/2026-12-21_EXP-11_translate-dev.md)).

## Results: book routing (EXP-05)

Dev, dense Gemini ([books dev](../../evals/reports/2026-12-11_EXP-05_books-dev.md#conclusion)):

| Router | Effect | Routes |
|---|---|---|
| oracle (the evidence's book) | 0.00 on every metric | always right |
| LLM router (DeepSeek, `book-router.v1`) | 0.00 on dev; test −0.01 [−0.03, +0.01] | dev 96% right, 4% "all books", 0% wrong; test 2% wrong |
| voting by the top 5 hits | 100% right with Gemini; −0.05 recall@B2000 with EmbeddingGemma | 8% wrong with EmbeddingGemma, 18% of Swedish queries |

Even a perfect filter gains nothing, because Gemini never ranked another book's passages above the evidence here. Also
not on `cross-book` questions: they name no book, but their content identifies it. The LLM router costs one chat call
(~0.4 s, $0.014 per 1000 queries).

## What failed and why

- **Swedish and shared names.** BM25 matched names that appear in many scenes and pulled in passages of the wrong
  scene; the hybrid loss was largest for Swedish and absent for Russian (BM25 finds nothing in Russian, so it adds
  nothing to fuse) ([hybrid dev](../../evals/reports/2026-12-11_EXP-05_hybrid-dev.md#conclusion)).
- **A router's mistakes are final.** When the filter names the wrong book, the evidence cannot be found at all. In
  EXP-13 the same router sent Oz questions about the Kalidahs ("half bear and half tiger") and the Winged Monkeys to
  *The Jungle Book*, and every such answer failed ([ch. 10](10-long-context.md)).

## Decision

**Dense search over all books; no BM25, no book filter** ([ADR-0006](../adr/0006-llm-listwise-reranking.md)). Both
stay available as configuration (`retrieval.mode: hybrid`, `retrieval.books`).

## Takeaways: why your result may differ

- The books have few rare tokens that the embedding misses. **Company documents have product codes, error numbers and
  clause ids**: exactly where BM25 is likely to help. Measure hybrid again on your data
  ([summary](../research/summary.md#what-transfers-to-documents-at-work)).
- A weak list in a fusion hurts. If one retriever is far behind, fusion adds noise; tune the weight or drop it.
- BM25 needs the query in the documents' language. For cross-lingual users, translate the query first or rely on a
  multilingual embedding.
- A document filter is an access-rights tool and a cost tool, not a quality tool, when the embedding is strong. A wrong
  filter loses the answer completely: when unsure, search everything.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -c evals/configs/exp-01/dense.json -s dev -l en
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-05/dense.json -c evals/configs/exp-05/hybrid.json -c evals/configs/exp-05/hybrid-weighted-w0.7.json -s dev
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-05/books-oracle.json -c evals/configs/exp-05/books-router-deepseek.json -s dev
```

---

**Previous:** [4. Embedding models](04-embeddings.md) · **Next:** [6. Rerankers](06-rerankers.md) ·
**See also:** [Spec 05: retrieval](../spec/05-retrieval.md) · [ADR-0006](../adr/0006-llm-listwise-reranking.md) ·
[I07 plan](../plan/iterations/I07-hybrid-rerank.md) · [Findings](../research/findings.md)
