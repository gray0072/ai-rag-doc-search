# ADR-0003 — Corpus: public-domain editions only, English originals as evidence

> [Docs](../README.md) › [ADRs](README.md) › ADR-0003

- **Status:** Accepted
- **Date:** 2026-12-09
- **Iteration:** I00

## Context
The repository is public. The owner wants the books locally in the available translations, to read them and to ask
questions in Russian and Swedish. The well-known Russian versions are under copyright: Волков's «Волшебник Изумрудного
города» (a retelling), Заходер, Демурова, Набоков (*Alice*). The first Swedish *Oz* (about 1940) is not free either.

## Options
1. Only public-domain editions in the repository; copyrighted copies in a gitignored folder.
2. Copyrighted translations in the repository "for research". Not acceptable for a public repository.
3. Machine-translate the English originals into ru and sv. Possible later as an experiment, but a machine translation is
   not "the translation" the owner wants to read, and it makes cross-lingual results circular.

## Decision
Option 1:

| Edition | Why it is free |
|---|---|
| English originals | Project Gutenberg, public domain. |
| `alice/ru`, А. Д’Актиль 1923 | Translator died 1942; marked PD-old on ru.wikisource. A free adaptation. |
| `jungle-book/ru`, Е. М. Чистякова-Вэр 1916 | Marked PD-RusEmpire on ru.wikisource; the one song by М. А. Фроман (died 1940) likewise. |
| `alice/sv`, Nino Runeberg 1921 | Translator died 1934. |
| `jungle-book/sv`, Tom Wilson 1915 | Translator died 1923. |

The **evidence** of the golden set is always a quote from the English original, because the translations are not
aligned and the Russian *Alice* changes content. Translations serve reading and EXP-11.

`data/books/private/` is gitignored: the owner can put own copies there (same Markdown format) for reading or private
experiments; nothing in the repository depends on it.

## Consequences
- *Oz* has no ru/sv edition. Russian and Swedish questions about *Oz* can only be answered from the English text, which
  is a realistic case (documents in English, questions in another language).
- The Russian *Alice* differs from the original in places; a question answerable in English may be unanswerable in it.
- If a public-domain translation appears (or an older one is converted from pre-reform spelling), it can be added with
  the same build script.

---

**Previous:** [ADR-0002](0002-research-lab-first.md) · **Next:** [ADR-0004](0004-ai-cache-sqlite.md) ·
**See also:** [Spec 03: corpus](../spec/03-corpus.md) · [Books](../../data/books/README.md) · [I01 plan](../plan/iterations/I01-skeleton-corpus.md) · [All ADRs](README.md)
