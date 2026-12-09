# I01 — Solution skeleton and corpus model

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I01

| | |
|---|---|
| **Status** | todo |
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
- [ ] `DocSearch.slnx`, `global.json` (.NET 10 SDK, Microsoft.Testing.Platform), `Directory.Build.props` (warnings as
      errors, nullable, analyzers), `Directory.Packages.props`, `.editorconfig` — copy the FilmSearch settings.
- [ ] Projects `DocSearch.Core`, `DocSearch.AI` (empty for now), `DocSearch.Lab` (System.CommandLine), `tests/DocSearch.UnitTests` (xUnit v3, Shouldly).
- [ ] Corpus model: `Edition`, `Chapter`, `Paragraph` (kind, text, span), normalized text ([03 §3](../../spec/03-corpus.md#3-text-model)).
- [ ] Markdown loader for the format of [03 §2](../../spec/03-corpus.md#2-file-format): metadata comments, chapters,
      prose and verse paragraphs; clear errors with line numbers for format violations.
- [ ] Token counting with `Microsoft.ML.Tokenizers` (`o200k_base`), behind an interface (`ITokenCounter`).
- [ ] Sentence splitter per language (en, ru, sv) with tests on real dialogue lines from the books.
- [ ] Lab commands: `corpus stats`, `corpus show <id> [--context n]`, `corpus find "<quote>"`.
- [ ] Unit tests: loader on small fixtures and on the real files (counts, ids stable across runs, offsets point at the
      paragraph text), sentence splitter, find.
- [ ] GitHub Actions: build, format check, unit tests on push to `main`.
- [ ] Replace the quick counts in [spec 03 §1](../../spec/03-corpus.md#1-editions) with the output of `corpus stats`.

## Out of scope
- Any AI call, chunking, search.

## Acceptance criteria
- [ ] `corpus stats` lists 7 editions with chapters, paragraphs, words, tokens.
- [ ] `corpus show oz/en/c02/p001` prints the first paragraph of "Chapter I. The Cyclone".
- [ ] `corpus find "silver shoes"` lists paragraph ids in `oz/en`.
- [ ] Build, format and unit tests pass locally and in CI.

## Result
_Filled in at the end of the iteration._
