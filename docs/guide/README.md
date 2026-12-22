# Guide: RAG over long documents

> [Docs](../README.md) › Guide

A guide to question answering with citations over long documents, built on thirteen measured experiments (EXP-01..13).
Each chapter takes one decision of a retrieval-augmented generation (RAG) pipeline: how to cut the text, which
embedding model, hybrid search or not, which reranker, how to answer, and so on. For each decision it shows what was
expected, what was measured, what failed, and what was chosen. Every number comes from an evaluation report in
[`evals/reports/`](../../evals/reports/) or from the Result section of an iteration plan, and the chapter links it.

The corpus is three public-domain books (*The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland*, *The Jungle
Book*), with questions in English, Russian and Swedish. The books stand in for any long document set at work: manuals,
contracts, policies. Where a result will probably not carry over to such documents, the chapter says so.

## Who it is for

- **Developers who build RAG** and want to know which stages are worth their cost, with numbers instead of opinions.
- **AI engineers** who want a worked example of the method: a golden set with evidence spans, a token-budget metric,
  a judge calibrated against hand labels, a dev/test split and confidence intervals.
- **Product owners** who need the trade-offs: quality against cost and latency for each choice.

You need to know what an API call to a language model is. No machine learning background is needed.

## How to read it

Read chapters 1 and 2 first: the problem and how quality is measured. Every later chapter relies on the metrics of
chapter 2. Then follow the order (retrieval, answers, combination, service), or jump to the chapter of your question.

Each experiment chapter has the same parts:

1. **The question**: the decision to make.
2. **Hypothesis**: what was expected, written before the run (from the [research plan](../spec/08-research-plan.md)).
3. **Setup**: what was compared, on which split.
4. **Results**: the numbers, with 95% confidence intervals and links to the reports and the [findings](../research/findings.md).
5. **What failed and why**: the worst questions. Negative results are results.
6. **Decision and takeaways**: what the pipeline uses now, and what a practitioner should keep.
7. **Try it**: lab commands that reproduce the run (most read cached model answers and cost nothing).

```mermaid
flowchart LR
    P1[Part 1<br/>problem and method<br/>ch. 1–2] --> P2[Part 2<br/>retrieval<br/>ch. 3–6]
    P2 --> P3[Part 3<br/>answers<br/>ch. 7]
    P3 --> P4[Part 4<br/>what else might help<br/>ch. 8–12]
    P4 --> P5[Part 5<br/>combination, service, cost<br/>ch. 13–15]
    P2 -. measured by .-> E[ch. 2 evaluation]
    P3 -. measured by .-> E
    P4 -. measured by .-> E
```

## Contents

### Part 1. The problem and the method
1. **[The problem.](01-the-problem.md)** Long documents, three books, three languages, questions that need several
   places or have no answer; why the model's own knowledge is not enough. *(I01, I03, EXP-01)*
2. **[The evaluation method.](02-evaluation-method.md)** Golden set with evidence spans, recall at a token budget, MRR,
   bootstrap confidence intervals, dev and test, an LLM judge calibrated by hand labels. *(I03, I04, I08)*

### Part 2. Retrieval
3. **[Chunking.](03-chunking.md)** Seven strategies at equal token budgets; small paragraph-aligned chunks win.
   *(EXP-02, EXP-03)*
4. **[Embedding models.](04-embeddings.md)** Eleven models, local and cloud; prefixes; Matryoshka truncation; the
   largest single gain. *(EXP-04)*
5. **[Hybrid search and book routing.](05-hybrid-search-and-routing.md)** BM25 next to a strong embedding, and a
   document filter before search: both add nothing here. *(EXP-01, EXP-05)*
6. **[Rerankers.](06-rerankers.md)** Cross-encoders against an LLM that orders the top 20; the second largest gain.
   *(EXP-06)*

### Part 3. Answers
7. **[Grounded answers with citations.](07-grounded-answers.md)** The answer model, the context budget, refusals,
   citation checks, local models. *(EXP-07)*

### Part 4. What else might help
8. **[Enrichment and contextual retrieval.](08-enrichment.md)** Chapter headers, LLM-written chunk contexts, neighbor
   paragraphs. *(EXP-08)*
9. **[Query transformations.](09-query-transformations.md)** Rewrite, multi-query, HyDE, step-back. *(EXP-09)*
10. **[RAG versus long context.](10-long-context.md)** The whole book in a 1M-token context window; provider-side
    prompt caching; a book router. *(EXP-10, EXP-13)*
11. **[Cross-lingual retrieval.](11-cross-lingual.md)** Russian and Swedish questions over English text; translated
    editions; translating the question. *(EXP-11)*
12. **[Agents.](12-agents.md)** A model with `search` and `read` tools against single-shot RAG. *(EXP-12, EXP-13)*

### Part 5. Putting it together
13. **[The final combination.](13-final-combination.md)** A 2⁴ factorial of the candidate stages, interactions, and
    the recommended pipeline. *(EXP-13, ADR-0007)*
14. **[From the lab to a service.](14-from-lab-to-service.md)** One shared pipeline library, PostgreSQL with pgvector,
    streaming answers, conversations, and parity runs that prove the service gives the lab's numbers; then the web
    app, document versions, access per document, traces, evaluation in CI and deployment. *(I14–I21)*
15. **[Cost.](15-cost.md)** What each choice costs per 100 questions, how cost was measured, the budget rule of the
    research, what a service answer pays and the daily budgets. *(all reports, I19, I20)*

## Beyond the guide

The guide is about decisions and their evidence. Other parts of the documentation:

- **[Build journal](../journal/README.md)**: plan versus fact for every iteration, with the problems and how they were
  solved.
- **[Handbook](../handbook/README.md)**: a page per role, local setup, the configuration, how to change a model or a
  prompt.
- **Service specs**: [09 service](../spec/09-service.md), [10 web app](../spec/10-web-app.md),
  [11 documents](../spec/11-documents.md), [12 users and access](../spec/12-users-access.md),
  [13 observability and cost](../spec/13-observability.md), [14 evaluation in CI](../spec/14-evaluation-ci.md),
  [15 deployment](../spec/15-deployment.md).
- **Service decisions**: [ADR-0011 web app](../adr/0011-web-app-stack.md),
  [ADR-0012 documents and jobs](../adr/0012-documents-versions-job-queue.md),
  [ADR-0013 observability](../adr/0013-observability-genai-traces.md),
  [ADR-0014 evaluation in CI](../adr/0014-evaluation-in-ci-cache-replay.md),
  [ADR-0015 users and access](../adr/0015-users-and-document-access.md),
  [ADR-0016 deployment](../adr/0016-deployment-docker-compose.md).
- **Runbooks**: [deployment](../runbooks/deployment.md), [observability](../runbooks/observability.md).
- **Website**: the same pages at [gray0072.github.io/ai-rag-doc-search](https://gray0072.github.io/ai-rag-doc-search/).

## The answer in one table

What the research recommends ([summary](../research/summary.md), [ADR-0007](../adr/0007-recommended-pipeline.md)):

| Stage | Choice | Chapter |
|---|---|---|
| Chunking | whole paragraphs packed up to 256 tokens, one paragraph of overlap | [3](03-chunking.md) |
| Embedding | Gemini embedding (3072 dims) over the English originals; local option Qwen3-Embedding-8B without its instruction | [4](04-embeddings.md) |
| Hybrid, book routing | no | [5](05-hybrid-search-and-routing.md) |
| Reranker | an LLM (DeepSeek V4.1 Flash) orders the top 20 | [6](06-rerankers.md) |
| Enrichment, query transformations | no | [8](08-enrichment.md), [9](09-query-transformations.md) |
| Answer | an agent with `search` and `read` tools, JSON answer with paragraph citations; single-shot RAG as the cheaper fallback | [7](07-grounded-answers.md), [12](12-agents.md) |

On the test split: correctness 0.95, faithfulness 0.98, citation recall 0.90, unanswerable questions refused 0.93,
about $0.09 per 100 questions ([summary](../research/summary.md#the-recommended-pipeline)).

---

**Start reading:** [1. The problem](01-the-problem.md) · **See also:** [Research summary](../research/summary.md) ·
[Findings](../research/findings.md) · [Research plan](../spec/08-research-plan.md) ·
[Evaluation reports](../../evals/reports/) · [Journal](../journal/README.md) · [Handbook](../handbook/README.md) ·
[Website](https://gray0072.github.io/ai-rag-doc-search/) · [Docs hub](../README.md)
