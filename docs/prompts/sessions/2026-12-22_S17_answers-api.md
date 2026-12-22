# Session S17 — 2026-12-22 — I15: answers API

> [Docs](../../README.md) › [Prompt history](../README.md) › S17

- **Iteration:** I15
- **Agent:** Claude Code (agents per step, in parallel where the steps are independent, then a review agent)
- **Outcome:** I15 in seven step commits (ADR-0010 and spec 09; shared answering in `DocSearch.Pipeline`; paragraphs
  API; ask API with JSON and SSE and guardrails; conversations with follow-up rewriting and their measurement; answer
  parity; docs and Result), then a review commit; agents in parallel for steps 1–3 and 5–6. Answer parity on dev 183 of
  183 for the agent (correctness 0.97 [0.94, 0.99]) and for RAG (0.94 [0.90, 0.98]); follow-ups: raw keep 96% of the
  recall, rewrite − golden −0.033 [−0.122, +0.044] recall@B2000; tests 447 → 536. Cloud spend ≈ $0.11. Review: fixed
  HTTP clients created by concurrent first requests (lock), a stream that could report `timeout` after storing its
  turn, and a title cut through an emoji; added a concurrent-turns test; 538 tests green; answer parity rerun 183 of
  183, $0 (by-hand API checks $0.001).

---

## Prompt 1

English:

```text
we do all the steps to the end. one commit per step. use agents where things can be parallelized.
at the end an agent for review and fixes, and a commit.
```

Original (ru):

```text
делаем все шаги до конца. на каждый шаг свой коммит. используй агентов где можно распараллелить.
в конце агент на ревью и фикс и коммит.
```
