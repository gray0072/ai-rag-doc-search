# Session S09 — 2026-12-11 — Grounded answers and answer evaluation

> [Docs](../../README.md) › [Prompt history](../README.md) › S09

- **Iteration:** I08 (Grounded answers and answer evaluation)
- **Agent:** Claude Code
- **Outcome:** I08 done: grounded answers with citations, checks and refusals (`lab ask`), answer evaluation with an LLM judge (`lab eval answers`), judge calibration on 40 hand labels (labeled by the agent; Claude Haiku chosen, kappa 0.84), EXP-07 on dev and test: default answer model `deepseek-flash` with a 2000-token context (test correctness 0.90 vs 0.59 closed-book), local `gemma-12b-qat` (test correctness 0.90); `ExtraBody` profile option to switch Claude's thinking off. About $2.5 of OpenRouter credit went to Sonnet verdicts by mistake (stale binary).

---

## Prompt 1

English:

```text
let's do I08 and commit
```

Original (ru):

```text
делаем I08 и коммитим
```
