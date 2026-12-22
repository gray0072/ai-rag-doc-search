# I00 — Preparation: idea, spec, plan, corpus

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I00

| | |
|---|---|
| **Status** | done |
| **Depends on** | — |
| **Experiments** | — |
| **Spec** | all of [spec](../../spec/00-overview.md) |

## Goal
A repository the next session can start coding in: spec, research plan, roadmap, conventions for agents, and the books
in the repository in all available public-domain translations.

## Tasks
- [x] Project idea and name (`ai-rag-doc-search`, product name DocSearch), learning goals, how it transfers to work.
- [x] Find public-domain editions: English originals (Project Gutenberg), Russian and Swedish translations (Wikisource).
- [x] Download and normalize the books to Markdown (`tools/corpus`), check that a fresh download rebuilds identical files.
- [x] Spec 00–08, roadmap, iteration plans, ADR-0001..0003, AGENTS.md, README.
- [x] GitHub repository, first push.

## Result

- Corpus: `oz/en`, `alice/en|ru|sv`, `jungle-book/en|ru|sv` in `data/books/`. No public-domain Russian or Swedish
  translation of *Oz* exists (Volkov's «Волшебник Изумрудного города» is a retelling under copyright; the first Swedish
  translation is from about 1940). The Russian *Alice* is Д’Актиль's 1923 adaptation, chosen because the 1909 Allegro
  translation is only on Wikisource in pre-reform spelling and the other modern translations are under copyright.
  The Russian *Jungle Book* (Чистякова-Вэр) lacks most songs. Details in [spec 03](../../spec/03-corpus.md) and
  [ADR-0003](../../adr/0003-corpus-public-domain-editions.md).
- Pitfalls: Wikimedia answers 429 to Python's `urllib` and to bursts; `curl` with 2 s spacing works. Cyrillic titles on
  the Windows command line are mangled, so URLs are percent-encoded by Python before `curl` (`tools/corpus/download.sh`).
- The stack and the research-first shape were decided by analogy with FilmSearch (ADR-0001, ADR-0002).
- Session: S01.

---

**Next:** [I01](I01-skeleton-corpus.md) ·
**See also:** [Journal: M1](../../journal/m1-foundation.md) · [Spec overview](../../spec/00-overview.md) · [ADR-0001](../../adr/0001-dotnet-and-meai.md) · [ADR-0002](../../adr/0002-research-lab-first.md) · [Roadmap](../roadmap.md)
