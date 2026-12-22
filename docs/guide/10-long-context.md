# 10. RAG versus long context

> [Docs](../README.md) › [Guide](README.md) › 10. RAG versus long context

Cheap models now read a million tokens. All three books in one context are 173k tokens, one book about 58k on average.
So why retrieve at all? This chapter answers with the same answer model and prompt, changing only the context: retrieved passages, whole
chapters, the whole book, or all three books (EXP-10, iteration [I10](../plan/iterations/I10-rag-vs-long-context.md));
and then with a router that picks the book (EXP-13, iteration [I13](../plan/iterations/I13-final.md)).

## The question

Is an answer from the whole book better than a RAG answer? What does it cost, and how slow is it, with and without the
provider's prompt cache? Do models miss facts in the middle of a long context?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-10--rag-versus-long-context) and the I13 plan:

- Long context matches or beats RAG on aggregation and multi-hop questions.
- It loses on `detail` questions ("lost in the middle").
- It costs 20–100× more per question without caching, much less with it; RAG wins clearly on latency.
- H6 (EXP-13): with a book router the whole-book answer is as good as with the known book.

## Setup

DeepSeek V4.1 Flash (1M context), `answer.v1`, thinking off, for every run; the test split, all 89 questions ×
en/ru/sv. Scopes ([spec 06 §5](../spec/06-answering.md#5-long-context-mode-baseline-for-exp-10)):

| Scope | Context |
|---|---|
| `rag` | the reranked top 10 within 2000 tokens (the baseline) |
| `oracle-chapter` | the chapter of the evidence (from the golden set: an upper bound) |
| `retrieved-chapter` | the chapter of the top retrieved chunk |
| `book` | the whole book of the question (from the golden set) |
| `all` | all three books |
| `routed-book` (EXP-13) | the book an LLM router names; "all" when it is unsure |

The books always come first in the prompt, in reading order, so they are the same prefix for every question: the
provider's prompt cache can serve it. The faithfulness judge reads only the chapters the answer cites.

## Results

Test ([EXP-10 test](../../evals/reports/2026-12-21_EXP-10_rag-vs-long-context-test.md#conclusion),
[I10 Result](../plan/iterations/I10-rag-vs-long-context.md#result)):

| Run | Context tokens | Correctness | − RAG | Refused unanswerable | Answer latency median (p95) | End to end median | USD / 100, full price | USD / 100, with provider cache |
|---|---:|---:|---|---:|---|---:|---:|---:|
| `rag` | 1,850 | 0.91 | | 0.96 | 1.1 s (2.0) | 2.8 s | 0.014 (end to end 0.035) | 0.013 |
| `oracle-chapter` | 5,353 | 0.93 | +0.02 [−0.02, +0.05] | 0.96 | 1.1 s (2.7) | 1.2 s | 0.027 | 0.020 |
| `retrieved-chapter` | 5,239 | 0.92 | +0.01 [−0.03, +0.04] | 0.96 | 1.1 s (3.3) | 2.7 s | 0.027 | 0.017 |
| **`book`** | 57,635 | **0.95** | **+0.04 [+0.01, +0.06]** | 0.96 | 1.1 s (1.9) | 1.1 s | 0.22 | 0.066 |
| `all` | 173,091 | 0.94 | +0.03 [0.00, +0.06] | 0.89 | 1.3 s (2.1) | 1.3 s | 0.64 | 0.18 |

- **Quality.** The whole book is better than the best RAG pipeline: correctness +0.04, citation recall +0.05 [+0.01,
  +0.10], faithfulness equal. The gain comes where retrieval missed: most questions it wins had partial or no evidence
  in the RAG context, mostly Russian and Swedish queries (sv 0.88 → 0.94).
- **Lost in the middle: not seen.** `book` correctness by evidence position 0.96 / 0.98 / 0.91 (start / middle / end),
  `all` 0.94 / 0.93 / 0.95; `detail` questions 0.94 (RAG) → 0.98 (book). Refuted for this model and these 43k–173k
  token contexts ([evidence position](../../evals/reports/2026-12-21_EXP-10_rag-vs-long-context-test.md#evidence-position-in-a-long-context)).
- **Latency.** With a warm provider cache (99–100% of the book input read from it), a whole-book answer takes as long
  as a RAG answer and is faster end to end, because RAG also embeds and reranks. Without the cache (a separate probe,
  6 streamed calls each): time to the first token 1.7 s for a book, 3.2 s for all books (max 10.7 s); with the cache
  0.6–0.7 s ([latency probe](../../evals/reports/2026-12-21_EXP-10_latency-probe.md#conclusion)).
- **Cost.** At the configured full price ($0.036 per million input tokens) a book answer is 15× the RAG answer and 6×
  RAG end to end; all books 45× and 18×. With the provider cache: 1.9× and 5× RAG end to end.

**With a router instead of the known book** (EXP-13; [answers test](../../evals/reports/2026-12-21_EXP-13_answers-test.md#conclusion)):
`routed-book` − RAG is only +0.01 [−0.02, +0.05] (0.93). The router named the right book for 259 of 267 queries (97%)
and "all" for 4; the 4 it sent to a wrong book all failed, and they alone explain the drop. Cost per 100 queries:
0.23 at full price, 0.071 with the provider cache (98% hits). H6: refuted.

## What failed and why

- **A wrong document loses the answer completely.** The router followed the words: Oz questions about the Kalidahs
  ("half bear and half tiger") and the Winged Monkeys went to *The Jungle Book*. The model then said the passages do
  not mention it: wrong, but not invented. A 3% routing error cost half of the gain.
- **All books refuse less.** `all` refused unanswerable questions 0.89 against 0.96 (−0.07 [−0.19, 0.00]); 2 of its 3
  such answers said "the book does not tell" but set `answerable: true`.
- **Uncached calls cost more than the list price.** OpenRouter sent uncached calls to providers that billed $0.08–0.15
  per million input tokens, 2–4× the configured price. This model has 60+ providers listed from $0.02 to $1.2 per
  million input tokens ([latency probe](../../evals/reports/2026-12-21_EXP-10_latency-probe.md#conclusion)).

## Decision

**RAG stays the default.** The whole book is better (+0.04) and, with a warm cache, as fast at about 2× the end-to-end
cost; but the `book` scope needs to know the book, the whole-corpus context refuses worse, the cost grows with the
corpus and with every cache miss, and nothing of it runs on an 8 GB laptop. Use long context **only when the document
is known**: the user picks it, or the router answers "all" when unsure
([findings, current defaults](../research/findings.md#current-defaults)).

## Takeaways

- **Long context is a real alternative for a small document per question** (a contract, a manual): measure it
  against your RAG pipeline, it may be better.
- Put the long shared text first in the prompt and keep it identical between calls; the provider's prompt cache then
  makes it fast and cheap. Pin a provider that caches, or the cost per question is not predictable.
- The document choice is the risk. A wrong route is worse than a weaker answer: when unsure, read everything or ask
  the user.
- At a few hundred pages per question, or a corpus larger than the context window, RAG wins on cost.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-10/rag.json -c evals/configs/exp-10/book.json -s test --cold   # RAG vs whole book; costs money if not cached
dotnet run --project src/DocSearch.Lab -- ask "Why did the Tin Woodman want a heart?" -c evals/configs/exp-13/answers/routed-book.json
```

Long-context answers send up to 177k tokens per question: estimate the cost before a run
([AGENTS.md](../../AGENTS.md#commands)). The probe script: [tools/probes/long_context_latency.py](../../tools/probes/long_context_latency.py).

---

**Previous:** [9. Query transformations](09-query-transformations.md) · **Next:** [11. Cross-lingual retrieval](11-cross-lingual.md) ·
**See also:** [Spec 06 §5](../spec/06-answering.md#5-long-context-mode-baseline-for-exp-10) ·
[I10 plan](../plan/iterations/I10-rag-vs-long-context.md) · [Cost](15-cost.md) · [Findings](../research/findings.md)
