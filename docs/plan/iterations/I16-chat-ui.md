# I16 — Chat UI with citations and a reading pane

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I16 · ← [I15](I15-answers-api.md) · [I17](I17-documents-reindexing.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I17 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
A web app where a user asks a question in en, ru or sv, sees the agent's searches while it works, reads the answer with numbered citations, and opens a citation in a reading pane that shows the paragraph highlighted in its chapter.

## Draft tasks
- [ ] ADR: web stack (React + Vite + TanStack Query + shadcn/ui as FilmSearch I02, or Next.js; no SEO need here, so Vite is the proposal).
- [ ] Chat page: streaming steps, answer, citation chips, refusal state, language of the question.
- [ ] Reading pane: chapter text around the cited paragraph, highlight, previous / next chapter.
- [ ] Library page: the books and chapters (browse without asking).
- [ ] Web tests (Vitest), Playwright smoke test against a stub API in CI; screenshots script for the docs (I22).
- [ ] The web app in the AppHost.

## Result
_Filled in at the end of the iteration._
