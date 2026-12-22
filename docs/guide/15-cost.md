# 15. Cost

> [Docs](../README.md) › [Guide](README.md) › 15. Cost

A quality number without its cost does not decide anything. Every report of the research has cost and latency next to the quality
metrics. This chapter collects them: what each stage costs per question, what the research itself cost, how the cost
was measured, and why the bill was often higher than the price list.

## How cost was measured

- **Every AI call goes through one usage ledger**: profile, model, operation (embedding, chat, rerank), tokens in and
  out, cache hits, provider time, USD. Each report has a *Cost* or *Usage* table built from it.
- **USD is computed at the configured price** per million tokens (`AI:Pricing` in the lab's settings), so a report
  shows what a configuration costs, not what one run happened to pay.
- **Two caches.** The lab's own cache (`.cache/ai-cache.db`, [ADR-0004](../adr/0004-ai-cache-sqlite.md)) stores every
  response; a hit costs nothing, so a repeated evaluation is free. The provider's **prompt cache** serves a repeated
  prompt prefix at a lower price; reports show these tokens as "(n cached)" and give a second USD column "with
  provider cache".
- **Cold runs for latency.** Cached runs show cache-read latency; `--cold` makes every query-time call.

## Cost per stage

At the configured OpenRouter prices, without the judge; a cached call costs nothing
([summary](../research/summary.md#cost), [findings](../research/findings.md)):

| Stage | USD | Latency | Source |
|---|---:|---|---|
| Index: Gemini embeddings of the English corpus (930 chunks, 190k tokens) | 0.03 once | 49 s | [speed](../../evals/reports/2026-12-11_EXP-04_speed-dev.md) |
| Index: LLM chunk contexts, 930 / 1,591 chunks | 0.13 / 0.20 once | ~1 min | [EXP-08](../../evals/reports/2026-12-15_EXP-08_enrichment-dense-dev.md), [EXP-13](../../evals/reports/2026-12-21_EXP-13_factorial-test.md) |
| Index: local embedding (Qwen3-8B, 8 GB laptop GPU) | 0 | 120 s | [speed](../../evals/reports/2026-12-11_EXP-04_speed-dev.md) |
| Query: dense retrieval with the Gemini query embedding | 0.003 per 1000 | 331 ms median | [I07 Result](../plan/iterations/I07-hybrid-rerank.md#result) |
| Query: DeepSeek listwise rerank of 20 | 0.24 per 1000 | ~0.75 s | [EXP-06 cloud](../../evals/reports/2026-12-11_EXP-06_cloud-dev.md#conclusion) |
| Query: Cohere Rerank 5 fast / Qwen3-Reranker-8B / Claude Haiku listwise | 0.09 / 1.2 / 0.79 per 1000 | | [I07 Result](../plan/iterations/I07-hybrid-rerank.md#result) |
| Query: LLM book router | 0.014 per 1000 | ~0.4 s | [EXP-05 books](../../evals/reports/2026-12-11_EXP-05_books-dev.md#conclusion) |
| Query: rewrite / multi-query 5 / HyDE | 0.02 / 0.04 / 0.07 per 1000 | +1–3 s | [findings, EXP-09](../research/findings.md) |
| Answer: DeepSeek, 2000 tokens of passages | 0.014 per 100 | 1.2 s | [EXP-07 test](../../evals/reports/2026-12-11_EXP-07_final-test.md#conclusion) |

## Cost per pipeline

Per 100 questions, end to end ([summary](../research/summary.md#cost)):

| Pipeline | USD per 100 questions | Latency median (p95) | Notes |
|---|---:|---|---|
| RAG (baseline): embedding, rerank of 20, answer | 0.035 | 2.8 s (4.8) | the reranker is ~60% of the cost |
| RAG with multi-query | 0.040 | 3.8 s (5.1) | no answer gain |
| **Agent, up to 6 rounds (recommended)** | 0.065 (3 types) – ~0.09 (all types) | 3.7 s (7.4) | 2.1 searches per question over all types |
| Whole book, LLM book router, cache warm | 0.071 | as the whole book | 3% wrong routes |
| Whole book in context, provider cache warm | 0.066 | 1.1 s (1.9) | 99% of the input from the provider's cache |
| Whole book in context, no cache | 0.22 (billed 2–4× more) | first token 1.7 s | |
| All three books, cache warm / cold | 0.18 / 0.64 | 1.3 s (2.1) | refuses unanswerable questions less |

The agent's input is 2.7× RAG's (the history is sent again each round; the provider cached about half of it). Long
context without the provider cache is 15× (book) or 45× (all books) the RAG answer
([EXP-10 test](../../evals/reports/2026-12-21_EXP-10_rag-vs-long-context-test.md#conclusion)).

## Cost per answer in the service and budgets

The service (I19, [spec 13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback),
[ADR-0013](../adr/0013-observability-genai-traces.md)) keeps two numbers per answer:

- **`usage.costUsd`**: the answer model's tokens at the configured price, also when they came from the cache. This is
  the number the parity runs compare with the lab (what the configuration costs).
- **`paid`**: what the request really paid: provider calls, cache hits, and the USD of the calls that missed the cache,
  the query embedding, the rerank and the follow-up rewrite included. Cache hits are free. The turn stores it with its
  trace id, so the most expensive answers lead to their traces (`GET /api/admin/usage`).

What an answer costs:

| Request | Paid | Source |
|---|---:|---|
| Agent answer, recommended pipeline, uncached | about $0.0009 (~$0.09 per 100 questions) | [summary](../research/summary.md#cost) |
| RAG answer to a follow-up, uncached: rewrite $0.000016, query embedding $0.000003, two DeepSeek calls $0.00034 | $0.0004 | [I16 Result](../plan/iterations/I16-chat-ui.md#cost) |
| A search (`POST /api/search`): one embedding and one rerank call; not budgeted | ~$0.0002 | [spec 13 §4](../spec/13-observability.md#budgets) |
| The same question again | $0 (0 provider calls, only cache hits) | [I19 Result](../plan/iterations/I19-observability-cost.md#numbers) |

**Budgets** cap the paid USD per UTC day before any model call: `Budgets:ServiceDailyUsd` (default 1.00) for all
answers, `Budgets:ClientDailyUsd` (default 0.25) per client; 0 turns a budget off. Over a budget, `POST /api/ask`
answers 429 `budgetExceeded` with the scope, the limit, the spend and when it resets. A signed-in user is one client;
anonymous visitors without an `X-Client-Id` header share one, so for them the service budget is the real cap. It is a
soft cap: answers that run at the same time all pass the check, and failed answers are not counted
([spec 13 §4](../spec/13-observability.md#budgets), [observability runbook §5](../runbooks/observability.md#5-spend-and-budgets)).
At the research's price of an agent answer, the default service budget is roughly 1,100 uncached answers a day
($1.00 / $0.0009, computed here).

## Cost of evaluation

The answer judge was often the largest item. Claude Haiku costs $0.017 per 40 judged answers, Claude Sonnet $0.34
([judge agreement](../../evals/reports/2026-12-11_EXP-07_judge-agreement.md)). In the EXP-10 test run the judge cost
$1.02 of $1.95 ([I10 Result](../plan/iterations/I10-rag-vs-long-context.md#result)). Answers and verdicts are cached,
so a re-run with another judge or a metric fix makes no new answer calls.

**Evaluation in CI costs $0.** With real calls the agent on dev would cost about $0.2 on every push
([spec 14 §1](../spec/14-evaluation-ci.md#1-why-a-replay)). Instead the CI job replays the suite offline from a CI
cache: 3 runs × 183 dev queries, 5,519 AI calls, all cache reads, $0.00; building the CI cache was free too, because
every response was already in the lab's cache ([I20 Result](../plan/iterations/I20-evaluation-ci.md#numbers),
[ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md)). Money is spent only when a change sends new model inputs:
the replay then stops on a cache miss, and the paid dev run of that change refreshes the cache. The release workflow's
stack smoke test runs on the same CI cache, also for $0 ([I21 Result](../plan/iterations/I21-deployment.md#numbers)).

## What the research cost

Spend written in the iteration Results (OpenRouter):

| Iteration | Experiments | Spend |
|---|---|---:|
| [I07](../plan/iterations/I07-hybrid-rerank.md#result) | EXP-05, EXP-06 | about $1.6 |
| [I08](../plan/iterations/I08-grounded-answers.md#result) | EXP-07 | about $2.5 lost to unused Sonnet verdicts (see below); total not recorded |
| [I09](../plan/iterations/I09-enrichment-query.md#result) | EXP-08, EXP-09 | about $1.3 |
| [I10](../plan/iterations/I10-rag-vs-long-context.md#result) | EXP-10 | about $2.2 |
| [I11](../plan/iterations/I11-cross-lingual.md#result) | EXP-11 | about $0.55 |
| [I12](../plan/iterations/I12-agentic.md#result) | EXP-12 | about $2.06 |
| [I13](../plan/iterations/I13-final.md#result) | EXP-13 | about $1.74 |
| [I14](../plan/iterations/I14-service-skeleton-search-api.md#result) | service parity | about $0.001 |
| [I15](../plan/iterations/I15-answers-api.md#result) | answer parity, follow-ups | about $0.11 |
| [I16](../plan/iterations/I16-chat-ui.md#result) | web app, the real check of a follow-up | $0.0004 |
| [I17](../plan/iterations/I17-documents-reindexing.md#result) | one-paragraph change and full rebuild of `oz/en`, cache off | about $0.009 |
| [I18](../plan/iterations/I18-users-access-rights.md#result) | access parity runs (all cache reads) | $0 |
| [I19](../plan/iterations/I19-observability-cost.md#result) | traces and budgets (fake provider only) | $0 |
| [I20](../plan/iterations/I20-evaluation-ci.md#result) | the CI suite and its cache (all cache reads) | $0.00 |
| [I21](../plan/iterations/I21-deployment.md#result) | the compose stack offline on the CI cache | $0 |

At the end of I13 the lab's OpenRouter key showed $18.9 of usage; judge calls and long-context answers took most of it
([summary](../research/summary.md#cost)). The service iterations I14–I21 together cost about $0.12, because the service
reads the lab's cache: a question the lab answered is all cache hits. A production stack starts with an empty cache:
its first import embeds the 930 chunks with Gemini for about $0.03 ([I21 Result](../plan/iterations/I21-deployment.md#numbers)).

## What went wrong with cost

- **Billing above the price list.** OpenRouter spreads calls over providers. Uncached long-context calls went to
  providers that billed $0.08–0.15 per million input tokens against the configured $0.036; this model has 60+ providers
  listed from $0.02 to $1.2 ([latency probe](../../evals/reports/2026-12-21_EXP-10_latency-probe.md#conclusion)). The
  I12 test run was billed about $1.15 against an estimate of ~$0.75 at configured prices. Budget with a margin of
  1.5–4×.
- **A stale binary used the expensive judge.** In I08 the judge default was switched from Sonnet to Haiku in the source,
  but a running binary was older, so three dev runs were judged by Sonnet: about $2.5 for verdicts that were not used.
  With three runs in parallel OpenRouter also refused requests with 402 ("would exceed your available credits given
  in-flight requests") ([I08 Result](../plan/iterations/I08-grounded-answers.md#result)).
- **Partial provider caching.** OpenRouter spreads DeepSeek calls over providers, so only part of a repeated prefix hits
  the provider cache. Putting the long shared text first helps (68% for chunk contexts, 99–100% for whole books).

## The budget rule

From 2026-12-21 the owner's rule for the research ([AGENTS.md](../../AGENTS.md#research-rules)): only cheap models at
the level of DeepSeek V4.1 Flash (`deepseek-flash`, `gemini-embedding`, `claude-haiku` as the judge); no Sonnet, GPT-6
or other expensive models. Estimate the cost of a run before it, prefer dev and cached runs, and write the money spent
in the iteration Result. The small budget shaped the research: EXP-10 used one long-context model family only (a second
one would have cost ~$1.6 for the book scope alone, [I10 Result](../plan/iterations/I10-rag-vs-long-context.md#result)),
and after the Sonnet incident some EXP-07 dev comparisons were judged on fixed subsets of 20–30 questions, with wider
intervals.

## Takeaways

- Put cost and latency next to every quality number, at a fixed configured price, and record cache hits.
- Cache every model response with a key that includes everything that changes the output (model, prompt version,
  input). Evaluation then costs money only once.
- The reranker and the judge are the hidden costs: per question the reranker was ~60% of the RAG pipeline, and judging
  was the largest item of the research.
- Long context is cheap only with a warm provider cache and a pinned provider; estimate the uncached worst case.
- Budget with a margin: the bill was 1.5–4× the price list.
- In a service, store what each answer paid next to its trace id, and cap the daily spend before the model call.
- Replay the evaluation from recorded responses in CI: a quality gate on every push for $0.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- cache stats                    # entries of .cache/ai-cache.db per kind and model
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/baseline.json -s dev --cold   # every query-time call made: real latency and cost
dotnet run --project src/DocSearch.Lab -- index bench -c evals/configs/exp-04/base.json -p bge-m3 -s dev -n 60   # local: build time, latency, $0
bash tools/eval/ci-cache.sh eval                                          # I20: the CI replay of the golden dev set, offline, $0
curl -b .cache/admin.jar "http://127.0.0.1:5190/api/admin/usage?days=7&top=10"   # I19 (admin cookie, see AGENTS.md): budgets, cost per day, the most expensive answers
```

Log lines of AI calls (cache hits, tokens, cost, retries) go to stderr.

---

**Previous:** [14. From the lab to a service](14-from-lab-to-service.md) · **Back to:** [Guide index](README.md) ·
**See also:** [Research summary: cost](../research/summary.md#cost) · [ADR-0004: AI cache](../adr/0004-ai-cache-sqlite.md) ·
[Models and prices](../research/models.md) · [Findings](../research/findings.md) ·
[Spec 13: cost and budgets](../spec/13-observability.md) · [Spec 14: evaluation in CI](../spec/14-evaluation-ci.md) ·
[Observability runbook](../runbooks/observability.md) · [Journal](../journal/README.md) · [Handbook](../handbook/README.md)
