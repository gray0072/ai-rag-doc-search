# Session S12 — 2026-12-21 — Cross-lingual retrieval

> [Docs](../../README.md) › [Prompt history](../README.md) › S12

- **Iteration:** I11 (Cross-lingual retrieval)
- **Agent:** Claude Code
- **Outcome:** I11 done and pushed: Russian and Swedish Snowball BM25 (own code), `translate-to-en`, indexes over the translations (`retrieval.editionLanguages`), chapter-level matching with a chapter map, `--book`, the `names` answer metric; EXP-11 on dev and test. The default stays: ru/sv questions search the English original with Gemini, the question as asked. Translations as the index make answers worse (test −0.09: they change content, most the Russian *Alice*); translating the question helps only a weaker embedding (EmbeddingGemma, Swedish). The cheap-models budget rule is now in AGENTS.md. About $0.55 of OpenRouter credit spent.

---

## Prompt 1

English:

```text
let's do it and push
```

Original (ru):

```text
делаем и пуш
```

## Prompt 2

English:

```text
use only cheap models at the DeepSeek Flash level. $7 is left, spend it wisely.
make sure this rule is written in AGENTS or in the docs
```

Original (ru):

```text
модели используем только дешевые уровня DeepSeek Flash. осталось $7 трать разумно.
убедись что это правило записано в agents или доках
```
