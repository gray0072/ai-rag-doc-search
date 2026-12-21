# I19 — Observability, cost and feedback

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I19 · ← [I18](I18-users-access-rights.md) · [I20](I20-evaluation-ci.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I18, I20 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
Every answer is one trace: the agent's rounds, each model call with tokens and cost, each search stage, each SQL query. Cost per answer and per day is visible and capped; users rate answers.

## Draft tasks
- [ ] OpenTelemetry GenAI spans from Microsoft.Extensions.AI, own spans for the pipeline stages, metrics (latency, tokens, cost, refusals, rounds).
- [ ] Cost per answer stored with the answer and its trace id; budgets per user and per day.
- [ ] Thumbs up / down with a reason; a runbook: a user complains, find the trace.
- [ ] Optional Langfuse, as FilmSearch I18.

## Result
_Filled in at the end of the iteration._
