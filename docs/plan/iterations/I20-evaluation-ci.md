# I20 — Evaluation in CI and on live answers

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I20 · ← [I19](I19-observability-cost.md) · [I21](I21-deployment.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I19 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
A change to a prompt, model or pipeline setting cannot reach `main` without its numbers: the golden set replays on cached responses in CI (free, deterministic), and a paid dev run is one command before a model change. Live answers are sampled and judged.

## Draft tasks
- [ ] CI job: retrieval and answer evaluation on cached responses with thresholds (fails on a drop beyond the CI).
- [ ] A cache artifact or a committed small cache for CI; rules for when it is refreshed.
- [ ] Sampling of live answers for the judge (faithfulness, refusals), a weekly report.
- [ ] Docs: how to change a model or a prompt safely (handbook: AI engineer).

## Result
_Filled in at the end of the iteration._
