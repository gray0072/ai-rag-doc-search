# M1 — Foundation

> [Docs](../README.md) › [Journal](README.md) › M1 Foundation

**Plan:** a spec and a research plan, the corpus of three public-domain books in three languages, a .NET solution with
the corpus model, AI providers with on-disk caches, and a golden set of questions with evidence. **Fact:** done on
2026-12-09 and 2026-12-10 in four sessions (S01–S04), except the owner's review of the golden set, which is still open.

| Iteration | Planned sessions | Fact | Commit | Key number |
|---|---|---|---|---|
| [I00 Preparation](#i00--preparation) | 1 | S01 | [`bdfec65`](https://github.com/gray0072/ai-rag-doc-search/commit/bdfec65) | 7 editions of 3 books in `data/books/` |
| [I01 Solution skeleton and corpus model](#i01--solution-skeleton-and-corpus-model) | 1 | S02 | [`d5c6b6c`](https://github.com/gray0072/ai-rag-doc-search/commit/d5c6b6c) | 7,337 paragraphs, 254k words, 404k tokens |
| [I02 AI providers, caches, model inventory](#i02--ai-providers-caches-model-inventory) | 1 | S03 | [`81878b7`](https://github.com/gray0072/ai-rag-doc-search/commit/81878b7) | All 7 local embedding candidates work |
| [I03 Golden set v1](#i03--golden-set-v1) | 2 (owner review) | S04 | [`48c1d1c`](https://github.com/gray0072/ai-rag-doc-search/commit/48c1d1c) | 150 questions × en/ru/sv, 207 evidence spans |

---

## I00 — Preparation

[Plan](../plan/iterations/I00-preparation.md) · [Session S01](../prompts/sessions/2026-12-09_S01_preparation.md) ·
Commit [`bdfec65`](https://github.com/gray0072/ai-rag-doc-search/commit/bdfec65) ·
[ADR-0001](../adr/0001-dotnet-and-meai.md) · [ADR-0002](../adr/0002-research-lab-first.md) ·
[ADR-0003](../adr/0003-corpus-public-domain-editions.md)

**Planned:** a repository the next session can start coding in: spec, research plan, roadmap, conventions for agents,
and the books in all available public-domain translations.

**Built:** the spec and the research plan with the experiments EXP-01..13, the roadmap, AGENTS.md, and the corpus:
`oz/en`, `alice/en|ru|sv`, `jungle-book/en|ru|sv` in `data/books/`, with the download and build scripts in
`tools/corpus/`. The stack and the research-first shape were decided by analogy with FilmSearch (ADR-0001, ADR-0002).

**Deviations:** there is no public-domain Russian or Swedish translation of *Oz*, so it is English only. The Russian
*Alice* is a 1923 adaptation (the 1909 translation is only in pre-reform spelling, the others are under copyright),
and the Russian *Jungle Book* lacks most songs ([spec 03](../spec/03-corpus.md)).

| Problem | Cause | Solution |
|---|---|---|
| Wikimedia answered 429 | It refuses Python's `urllib` and bursts | `curl` with 2 s spacing |
| Cyrillic titles were mangled | They passed through the Windows command line | Python percent-encodes the URLs before `curl` (`tools/corpus/download.sh`) |

**Follow-ups:** none recorded; I01 builds the solution on this corpus.

## I01 — Solution skeleton and corpus model

[Plan](../plan/iterations/I01-skeleton-corpus.md) · [Session S02](../prompts/sessions/2026-12-09_S02_skeleton-corpus.md) ·
Commit [`d5c6b6c`](https://github.com/gray0072/ai-rag-doc-search/commit/d5c6b6c) · [Spec 03](../spec/03-corpus.md)

**Planned:** `lab corpus stats` prints the statistics of all seven editions, and every paragraph has a stable id and
offsets.

**Built:** `DocSearch.slnx` with `DocSearch.Core` (corpus model, loader, quote finder, token and word counters,
sentence splitter), `DocSearch.Lab` (System.CommandLine) and the unit tests; `global.json`, `Directory.Build.props`,
`.editorconfig` and CI copied from FilmSearch and trimmed. Commands `corpus stats`, `corpus show`, `corpus find`.

**Deviations:**
- The Gutenberg sources mark italics as `_text_` (244 places in `alice/en` and `jungle-book/en`). The loader drops
  the underscores, so `corpus find "make their eyes"` finds `make _their_ eyes`; spec 03 §2 documents it.
- Editions are ordered by book, then language, not English first.
- `corpus find` folds case, quotes, apostrophes, dashes, `ё`/`е` and whitespace one character for one, so the offsets of
  a match are offsets in the edition text.

| Problem | Cause | Solution |
|---|---|---|
| Quotes did not match the text | Emphasis markup inside words and across verse lines | The normalized text has no markup |
| `“Oh!” Dorothy cried.` is split after the quote | Rule-based sentence splitter | Known limit; a test checks that the sentences of every paragraph cover it |
| Poems in the ru and sv editions are one paragraph per line | Source layout | Noted in spec 03 §1, not fixed |

**Numbers:** 7 editions, 99 chapters, 7,337 paragraphs (52 verse), 254k words, 404k tokens. Tokens per word: 1.2–1.3
in English, 1.7 in Swedish, 2.0–2.2 in Russian, so a token budget holds about 40% less Russian text. Tests: 66, about
2 s.

**Follow-ups:** join poem lines of the ru/sv editions in `build.py`; drop scene-break paragraphs.

## I02 — AI providers, caches, model inventory

[Plan](../plan/iterations/I02-ai-providers-caches.md) · [Session S03](../prompts/sessions/2026-12-10_S03_ai-providers-caches.md) ·
Commit [`81878b7`](https://github.com/gray0072/ai-rag-doc-search/commit/81878b7) ·
[ADR-0004](../adr/0004-ai-cache-sqlite.md) · [Models](../research/models.md)

**Planned:** the lab embeds texts and calls chat models through named profiles (LM Studio, OpenRouter), with on-disk
caches, and the available candidate models are known.

**Built:** `DocSearch.AI` with providers (`lmstudio`, `openrouter`, `llamacpp`) and profiles (chat, embedding,
rerank); `AiProviders` is the only class that knows the OpenAI SDK. One SQLite cache file `.cache/ai-cache.db` for
embeddings and chat responses; `AiUsageLedger` records every call and cache hit with its cost; `PromptLibrary` with
versioned prompts. Lab commands `models list`, `embed`, `chat`, `cache stats`. `FakeOpenAIProvider` answers
OpenAI-compatible HTTP in memory, so tests run the real SDK.

**Deviations:**
- Providers and profiles are split (FilmSearch keeps the endpoint and key on each profile): the lab has ~20 profiles.
- An own retry handler instead of `Microsoft.Extensions.Http.Resilience`: the lab needs retries and an attempt timeout
  only. A run that loses its model should stop, not answer with another model.
- The endpoint is part of the embedding and chat cache keys: the same model id on another server can be another
  quantization.
- No OpenRouter call was made: the lab had no key yet.

| Problem | Cause | Solution |
|---|---|---|
| Every lab run waited ~2.2 s for its first LM Studio request | `localhost` tries IPv6 first, and the system proxy lookup took as long | Endpoints use `127.0.0.1`, the proxy is off for loopback: ~120 ms in a fresh process |
| `lms get` did not know GGUF embedders and hung on Hugging Face URLs | LM Studio's download queue | Files downloaded with `curl` into LM Studio's folder |
| A list option kept its default items | The configuration binder appends to pre-filled lists | List options default to empty and fall back in code |

**Numbers:** 16 paragraphs (≈ 3k tokens) embed in 0.35 s (nomic) to 1.7 s (Qwen3 8B), so even the 8B model embeds the
corpus in about 4 minutes. OpenRouter lists 516 models. Two local rerankers work in llama.cpp's server (≈ 0.5 s for 20
paragraphs). Tests: 31 new, 97 in all.

**Follow-ups:** I06 checks the weak Russian pair of Qwen3-Embedding 0.6B; I07 implements the reranker client.

## I03 — Golden set v1

[Plan](../plan/iterations/I03-golden-set.md) · [Session S04](../prompts/sessions/2026-12-10_S04_golden-set.md) ·
Commit [`48c1d1c`](https://github.com/gray0072/ai-rag-doc-search/commit/48c1d1c) · [Spec 07](../spec/07-evaluation.md)

**Status: in progress.** Everything except the owner's review is done. The golden set is v1 with `reviewed: false` on
every line; the owner's review is still open in the [roadmap](../plan/roadmap.md).

**Planned:** about 150 reviewed questions with evidence spans in English, Russian and Swedish, validated by the lab,
split into dev and test.

**Built:** the dataset model and a strict validator (unique ids, en/ru/sv present, every quote exactly once in its
English edition, enough spans for aggregation and multi-hop, warnings for copied wording); commands `dataset validate`,
`stats`, `split`, `review`, `draft` and `translate` (structured output from a C# schema, one retry with the problems).

**Deviations:**
- The selection, editing, hand-written questions and the translation review were done by the agent, not the owner.
- Prompts live in `src/DocSearch.AI/Prompts/`, not in `evals/datasets/prompts/`.
- Two fields beyond spec 07 §1: `origin` (drafted or hand) and `reviewed`.
- The split uses a SHA-256 order per (book, type) group: a hash threshold cannot keep 7 cross-book questions near 40%.

| Problem | Cause | Solution |
|---|---|---|
| 44 of 48 flagged drafts had quotes not word for word | The model added quotes, joined sentences, changed a word | The validator catches all of them |
| "Multi-hop" questions that need one fact | The model's idea of the type | Retyped to fact; real multi-hop questions written by hand |
| Wrong answers (the Mouse instead of the Dodo) | The model | Every answer checked against its paragraph |
| The prompt's example question came back as a draft | Prompt v1 had copyable examples | `dataset-draft.v2` describes the types without examples |
| A wrong verb, a wrong animal, made-up words in translations | Local model `gemma-4-26b-a4b-qat` | 29 ru and 23 sv variants corrected by hand |

**Numbers:** 150 questions (60 Oz, 45 Alice, 45 Jungle Book; 450 queries), 207 evidence spans, 61 dev / 89 test; every
type within 0.3 points of the target mix. 88 questions from drafts, 62 by hand. Drafting: 312 drafts from 43
chapters, 264 clean (85%), 52 min, $0 (local). Tests: 32 new, 129 in all.

**Follow-ups:** the owner's review (then `lab dataset validate --require-reviewed`); compare a cloud drafter on the same
chapter.

---

**Previous:** — · **Next:** [M2 Retrieval research](m2-retrieval-research.md) ·
**See also:** [Guide ch. 1 The problem](../guide/01-the-problem.md) ·
[Guide ch. 2 The evaluation method](../guide/02-evaluation-method.md) · [Corpus spec](../spec/03-corpus.md) ·
[Journal](README.md)
