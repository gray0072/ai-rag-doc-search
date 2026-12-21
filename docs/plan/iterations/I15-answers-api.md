# I15 — Answers API: RAG and the agent, streaming, citations

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I15 · ← [I14](I14-service-skeleton-search-api.md) · [I16](I16-chat-ui.md) →

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M5 Service |
| **Depends on** | I14 |
| **Parallel with** | I16 |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
`POST /api/ask` answers with the recommended pipeline (the agent over the I14 search, [ADR-0007](../../adr/0007-recommended-pipeline.md)) or single-shot RAG, and streams the agent's steps and the answer over SSE. Every citation resolves to its paragraph text and position, and a refusal says the books do not tell. A parity run of `lab eval answers` through the API on dev gives the lab's numbers.

## Draft tasks
- [ ] Move `LlmAnswerer`, `AgentAnswerer` and the citation checks from the lab to the shared pipeline library.
- [ ] `POST /api/ask` (method from configuration, per-request override for tests), SSE events: search, read, answer, citations, usage.
- [ ] `GET /api/paragraphs/{id}` with neighbors, for the citation view of I16.
- [ ] Conversations: follow-up questions with a short history (rewrite to a standalone question, as FilmSearch's rolling summary) — measured on a few golden follow-ups.
- [ ] Guardrails: step and token limits per request, timeouts, the book text as untrusted data in the prompts (already in the lab), error events instead of broken streams.
- [ ] Parity: `lab eval answers --api <url>` on dev, cached answers; integration tests with scripted tool calls.

## Result
_Filled in at the end of the iteration._
