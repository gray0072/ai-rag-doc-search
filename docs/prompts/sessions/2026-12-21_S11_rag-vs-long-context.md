# Session S11 — 2026-12-21 — RAG versus long context

> [Docs](../../README.md) › [Prompt history](../README.md) › S11

- **Iteration:** I10 (RAG versus long context)
- **Agent:** Claude Code
- **Outcome:** I10 done and pushed: long-context answer mode (`answer.method: long-context`, scopes `oracle-chapter`, `retrieved-chapter`, `book`, `all`) with paragraph ids in the text, provider-cache cost and evidence-position tracking, EXP-10 on the full test split. The whole book in context beats RAG (correctness +0.04 [+0.01, +0.06]), no lost-in-the-middle effect; with DeepSeek's prompt cache it is as fast as RAG and 2× its end-to-end cost, without it 6–18× (and pricier providers in practice). RAG stays the default; `long-book` with a router is a candidate for I13. About $2.2 of OpenRouter credit spent, cheap models only (DeepSeek V4.1 Flash, Claude Haiku 5.5 as judge, Gemini embedding).

---

## Prompt 1

English:

```text
let's do it
```

Original (ru):

```text
делаем
```

## Prompt 2

English:

```text
use only cheap models at the DeepSeek Flash level. I've topped up $10, spend it wisely.
push at the end
```

Original (ru):

```text
модели используем только дешевые уровня DeepSeek Flash. я закинул $10, трать разумно.
в конце пуш
```
