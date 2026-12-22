# I01 — Solution skeleton and corpus model

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I01

| | |
|---|---|
| **Status** | done |
| **Depends on** | I00 |
| **Experiments** | — |
| **Spec** | [02 Architecture](../../spec/02-architecture.md), [03 Corpus](../../spec/03-corpus.md) |
| **Requirements** | FR-C1–FR-C4, NFR-7, NFR-8 |

## Goal
`dotnet run --project src/DocSearch.Lab -- corpus stats` prints the statistics of all seven editions, and every
paragraph has a stable id and offsets.

## You will learn
A citable document model: why ids and character offsets come before any embedding; tokenization differences between
languages.

## Tasks
- [x] `DocSearch.slnx`, `global.json` (.NET 10 SDK, Microsoft.Testing.Platform), `Directory.Build.props` (warnings as
      errors, nullable, analyzers), `Directory.Packages.props`, `.editorconfig` — copy the FilmSearch settings.
- [x] Projects `DocSearch.Core`, `DocSearch.AI` (empty for now), `DocSearch.Lab` (System.CommandLine), `tests/DocSearch.UnitTests` (xUnit v3, Shouldly).
- [x] Corpus model: `Edition`, `Chapter`, `Paragraph` (kind, text, span), normalized text ([03 §3](../../spec/03-corpus.md#3-text-model)).
- [x] Markdown loader for the format of [03 §2](../../spec/03-corpus.md#2-file-format): metadata comments, chapters,
      prose and verse paragraphs; clear errors with line numbers for format violations.
- [x] Token counting with `Microsoft.ML.Tokenizers` (`o200k_base`), behind an interface (`ITokenCounter`).
- [x] Sentence splitter per language (en, ru, sv) with tests on real dialogue lines from the books.
- [x] Lab commands: `corpus stats`, `corpus show <id> [--context n]`, `corpus find "<quote>"`.
- [x] Unit tests: loader on small fixtures and on the real files (counts, ids stable across runs, offsets point at the
      paragraph text), sentence splitter, find.
- [x] GitHub Actions: build, format check, unit tests on push to `main`.
- [x] Replace the quick counts in [spec 03 §1](../../spec/03-corpus.md#1-editions) with the output of `corpus stats`.

## Out of scope
- Any AI call, chunking, search.

## Acceptance criteria
- [x] `corpus stats` lists 7 editions with chapters, paragraphs, words, tokens.
- [x] `corpus show oz/en/c02/p001` prints the first paragraph of "Chapter I. The Cyclone".
- [x] `corpus find "silver shoes"` lists paragraph ids in `oz/en`.
- [x] Build, format and unit tests pass locally and in CI.

## Result

- **Solution**: `DocSearch.slnx` with `DocSearch.Core` (corpus model, loader, quote finder, token and word counters,
  sentence splitter), `DocSearch.AI` (empty, from I02), `DocSearch.Lab` (assembly `lab`, System.CommandLine) and
  `tests/DocSearch.UnitTests` (66 tests, about 2 s). `global.json`, `Directory.Build.props`, `.editorconfig` and the CI
  workflow are copied from FilmSearch and trimmed.
- **Packages** (all new, versions in `Directory.Packages.props`): `Microsoft.ML.Tokenizers` 3.0.0 and
  `Microsoft.ML.Tokenizers.Data.O200kBase` 3.0.0 (the tokenizer of spec 02 §5; the data package embeds the vocabulary,
  so counting needs no download), `System.CommandLine` 3.0.1 (the CLI of spec 02 §2; the 2.0 API —
  `SetAction`, `GetValue`, `Parse().InvokeAsync()` — compiles unchanged), `xunit.v3` 4.0.4 and `Shouldly` 4.3.0 (as
  in FilmSearch).
- **Corpus numbers** (`corpus stats`): 7 editions, 99 chapters, 7337 paragraphs (52 verse), 254k words, 404k tokens.
  Chapter and paragraph counts match the quick counts of I00; the table in [spec 03 §1](../../spec/03-corpus.md#1-editions)
  now holds the real numbers. Tokens per word: 1.2–1.3 in English, 1.7 in Swedish, 2.0–2.2 in Russian: a token budget
  holds about 40% less Russian text than English, which matters for budgets in EXP-02 and EXP-11.
- **Deviations and decisions**
  - The Gutenberg sources mark italics as `_text_` (244 places in `alice/en` and `jungle-book/en`, also inside a word
    and across verse lines). Spec 03 says the normalized text has no markup, so the loader drops the underscores
    (`corpus find "make their eyes"` now finds `make _their_ eyes`); spec 03 §2 documents the emphasis.
  - Editions are ordered by book, then language (`alice/en`, `alice/ru`, …), not English first as in the old table.
  - `corpus find` folds case, typographic quotes, apostrophes, dashes, `ё`/`е` and whitespace one character for one,
    so offsets of a match are offsets in the edition text. A quote does not span paragraphs.
  - `corpus show` shows neighbors across chapter boundaries (with the chapter heading). `--context` defaults to 1.
  - The sentence splitter is rule-based (spec 03 §3): Swedish dialogue uses `»…»` on both sides, Russian a dialogue
    dash; lower-case author words after a quote or dash continue the sentence. Known limit: `“Oh!” Dorothy cried.` is
    split after the quote. A test checks that every paragraph of the corpus splits into sentences that cover it.
- **Corpus quirks found** (in spec 03 §1, not fixed): poems in the Russian and Swedish editions are prose paragraphs,
  often one per line (`alice/ru/c10/p139` = «аховый»); `alice/en` keeps `* * *` scene breaks and "THE END" as
  paragraphs.
- **Follow-ups**: join poem lines of the ru/sv editions into verse blocks in `tools/corpus/build.py` (it moves
  paragraph ids, so before I03 writes evidence, or not at all); drop scene-break paragraphs.
- Session: S02.

---

**Previous:** [I00](I00-preparation.md) · **Next:** [I02](I02-ai-providers-caches.md) ·
**See also:** [Journal: M1](../../journal/m1-foundation.md) · [Spec 03: corpus](../../spec/03-corpus.md) · [ADR-0003](../../adr/0003-corpus-public-domain-editions.md) · [Guide: the problem](../../guide/01-the-problem.md) · [Roadmap](../roadmap.md)
