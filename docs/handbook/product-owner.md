# Product owner guide

> [Docs](../README.md) › [Handbook](README.md) › Product owner

For the person who decides what DocSearch should do, for whom, and at what cost: what it can do today, how good and
how expensive it is (with the evidence), which levers need no code, and what to watch. The *why* behind each choice is
in the [guide](../guide/README.md); the full numbers are in the [research summary](../research/summary.md).

**Contents:** [What it does](#what-it-does) · [Quality](#quality) · [Cost and speed](#cost-and-speed) ·
[Limits](#limits) · [Levers without code](#levers-without-code) · [What to watch](#what-to-watch) ·
[What transfers to documents at work](#what-transfers-to-documents-at-work)

## What it does

| Capability | For whom | Since |
|---|---|---|
| Answers questions about the documents with paragraph citations, or says "the books do not answer this question" | Readers | [I15](../plan/iterations/I15-answers-api.md) (API), [I16](../plan/iterations/I16-chat-ui.md) (web app) |
| Questions in English, Russian and Swedish; the answer in the language of the question | Readers | I15 |
| Shows the agent's searches while it works; opens a citation in its chapter | Readers | I16 |
| Conversations with follow-up questions | Readers | I15 |
| Library and reader of the documents | Readers | I16 |
| Upload of a new document or a new version; only changed text is embedded again | Administrators | [I17](../plan/iterations/I17-documents-reindexing.md) |
| Accounts, groups, an access list per document, enforced on every read path | Administrators | [I18](../plan/iterations/I18-users-access-rights.md) |
| One trace per answer, cost per answer, daily budgets, ratings through the API | Operators, product owner | [I19](../plan/iterations/I19-observability-cost.md) |
| The golden set replayed in CI on every change; weekly sampling of live answers | AI engineer | [I20](../plan/iterations/I20-evaluation-ci.md) |
| Docker images, one compose stack, release workflow, backup scripts | Operators | [I21](../plan/iterations/I21-deployment.md) |

The service runs the pipeline the research recommended ([ADR-0007](../adr/0007-recommended-pipeline.md)): paragraphs
packed into 256-token chunks, Gemini embeddings, an LLM reranker (DeepSeek V4.1 Flash) of the top 20, and an agent
(DeepSeek V4.1 Flash) that searches and reads up to 6 rounds before it answers. The service gives the same answers as
the research lab on all 183 dev queries ([I15 parity report](../../evals/reports/2026-12-22_EXP-M5_i15-parity.md)).

## Quality

Measured on the test split (89 questions × English, Russian, Swedish), judged by Claude Haiku 5.5, which agrees with
hand labels at kappa 0.84 ([summary](../research/summary.md)):

| Metric | Agent (default) | Single-shot RAG |
|---|---:|---:|
| Correct answers | **0.95** | 0.92 |
| Faithful to the cited text | 0.98 | — |
| Citation precision / recall | 0.97 / 0.90 | — |
| Unanswerable questions refused | 0.93 | — |
| Answer in the question's language | 0.99 | — |

The agent's gain over RAG (+0.03, interval [0.00, +0.06]) comes from list, multi-part and paraphrased questions; for
simple fact questions the two are equal. Without retrieval (the model's memory only) correctness falls by a third
(EXP-07). Details per experiment: [findings](../research/findings.md).

## Cost and speed

Prices are OpenRouter's configured prices; a cached call costs nothing ([summary, "Cost"](../research/summary.md#cost)).

| What | Cost | Time |
|---|---|---|
| 100 questions, agent (default) | about **$0.09** (all question types) | 3.7 s median, 7.4 s p95 |
| 100 questions, single-shot RAG | about $0.035 | 2.8 s median, 4.8 s p95 |
| One search through the API (`POST /api/search`) | about $0.0002 | 2–4 s uncached |
| Index of the three English books (930 chunks), first time | about $0.03 | about a minute |
| A new version of *Oz* with one changed paragraph | $0.00003 (1 of 279 chunks embedded) | 5.9 s job |
| The same book fully rebuilt | $0.0088 | 18.3 s |

The I17 numbers are from the [I17 Result](../plan/iterations/I17-documents-reindexing.md#result). Billing on
OpenRouter was often 1.5–4× the configured price (it spreads calls over providers): budget with a margin.

**Budgets** cap the spend per UTC day ([spec 13 §4](../spec/13-observability.md#budgets)): by default $1.00 for the
whole service and $0.25 per client (a signed-in user, or one anonymous client). A question over a budget gets a
"budget is spent" answer before any model call. The budget is a soft cap: answers that run at the same moment can
pass it a little. The hard cap is the credit limit of the OpenRouter key.

## Limits

- **Tested on books, not on company documents.** Tables, lists, headings, product codes and clause ids were not
  tested; hybrid (keyword) search and section titles may help there, where they did not help on the books
  ([summary, "What is known"](../research/summary.md#what-is-known-what-is-noise-what-was-not-tested)).
- **The models know these books.** Real documents are unknown to the model, so faithfulness checks matter more there.
- **Russian and Swedish questions are answered from the English originals.** Indexing the free translations made
  answers worse (−0.09 correctness, EXP-11); the service imports only the English editions.
- **Cloud models.** Answers need OpenRouter (DeepSeek, Gemini). A fully local variant was measured stage by stage but
  not as one pipeline.
- **One administrator account** per deployment; no endpoint grants the admin role to more users
  ([spec 12 §2](../spec/12-users-access.md#2-users-and-sign-in)).
- **No rating buttons in the web app** yet; ratings go through the API.
- **One server.** The deployment is one host with Docker Compose ([ADR-0016](../adr/0016-deployment-docker-compose.md)).

## Levers without code

Each is a setting; the operator changes it ([configuration reference](configuration.md)).

| Lever | Setting | Default | Trade-off |
|---|---|---|---|
| Daily spend of the service | `Budgets:ServiceDailyUsd` (`BUDGET_SERVICE_DAILY_USD`) | 1.00 | Higher: more questions per day; 0 turns it off |
| Daily spend per client | `Budgets:ClientDailyUsd` (`BUDGET_CLIENT_DAILY_USD`) | 0.25 | Lower: one user cannot use the whole day's budget |
| Who may create an account | `Auth:AllowRegistration` (`ALLOW_REGISTRATION`) | true | false: only existing accounts sign in |
| Who reads a document | access list per document (administrator) | corpus public, uploads private | [Administrator guide](administrator.md#access-users-and-groups) |
| Default answer method | `Pipeline:ConfigFile` | `evals/configs/recommended.json` (agent) | `baseline.json` (RAG): cheaper and faster, −0.03 correctness. Only measured files belong here |
| Agent rounds, tokens, time, parallel answers | `Answers:MaxSteps`, `MaxInputTokens`, `TimeoutSeconds`, `MaxConcurrent` | 6, 60000, 90, 4 | Lower caps cost and wait, but may cut answers to hard questions |

A change of a model or a prompt is not a setting change: it goes through a measured run
([change a model or a prompt](change-a-model-or-prompt.md)).

## What to watch

| Question | Where |
|---|---|
| What did we spend today, and which answers cost most? | `GET /api/admin/usage` (admin; days, top answers with trace ids) |
| Which answers did users rate down? | `GET /api/admin/feedback?rating=down` |
| How often does it refuse or fail? | Metric `docsearch.answers` by `outcome` in the dashboard ([spec 13 §3](../spec/13-observability.md#3-metrics)) |
| Does a budget bite? | Metric `docsearch.budget.refusals` |
| Is quality still the same after a change? | The CI job "AI evaluation replay" ([spec 14](../spec/14-evaluation-ci.md)) |
| How good are the real answers? | The weekly `lab eval live` report ([deployment runbook §7](../runbooks/deployment.md#7-quality-of-live-answers)) |

From a complaint to the model calls of that answer: [observability runbook](../runbooks/observability.md).

## What transfers to documents at work

The method transfers (a golden set with evidence, recall at a token budget, a calibrated judge, dev and test, confidence
intervals), and so do the main choices: chunk along the document's structure, spend on the embedding and the reranker
first, one multilingual embedding over the originals, an agent for list and comparison questions. Measure hybrid search
and section titles again on your own documents. The list with reasons:
[summary, "What transfers"](../research/summary.md#what-transfers-to-documents-at-work).

---

**See also:** [Reader guide](reader.md) · [Administrator guide](administrator.md) · [Operator guide](operator.md) ·
[Guide 15: Cost](../guide/15-cost.md) · [Research summary](../research/summary.md) · [Roadmap](../plan/roadmap.md) ·
[Handbook](README.md)
