# I03 — Golden set v1

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I03

| | |
|---|---|
| **Status** | in progress |
| **Depends on** | I01, I02 |
| **Experiments** | — |
| **Spec** | [07 §1](../../spec/07-evaluation.md#1-golden-set) |
| **Requirements** | FR-E1 |

## Goal
About 150 reviewed questions with evidence spans in English, Russian and Swedish, validated by the lab, split into dev
and test.

## You will learn
That the dataset is the hardest and most valuable part of a RAG project; how to write evidence that is independent of
chunking; how LLM-drafted questions fail (too easy, copied wording, wrong quotes).

## Tasks
- [x] Dataset model and validator (`lab dataset validate`): quotes found exactly once, three language variants, unique
      ids, types from the list, answerable questions have evidence. Also a unit test over the committed file.
- [x] Draft prompt (~~`evals/datasets/prompts/draft-questions.v1.md`~~ `src/DocSearch.AI/Prompts/dataset-draft.v2.md`,
      where every prompt of the project lives): per chapter, questions of the given types with answer and exact quotes,
      wording that does **not** copy the text.
- [x] `lab dataset draft --book oz --chapters 2-6 --profile <~~cloud~~ local model>` writes drafts to a review file
      (`evals/datasets/drafts/*.jsonl`, not used by evaluations).
- [ ] Owner review session(s): keep/edit/drop; write `unanswerable` and `cross-book` questions by hand; check the type mix
      of [07 §1](../../spec/07-evaluation.md#question-types-and-target-mix). *Agent part done (selection, editing,
      hand-written questions, type mix); the owner's review is open.*
- [x] `lab dataset translate` (ru, sv) with a fixed name glossary per book in ~~`evals/datasets/README.md`~~
      `evals/datasets/glossary.json`; ~~owner~~ agent review (owner review open).
- [x] Split by id hash (dev ≈ 40%, test ≈ 60%), stratified by book and type; `lab dataset stats` prints the mix.
- [x] `evals/datasets/README.md`: format, version (v1), how questions were made, glossary of names.

## Out of scope
- Running any retrieval evaluation (I04).

## Acceptance criteria
- [x] `lab dataset validate` passes; ~150 questions; the type mix within ±5 points of the target.
- [ ] Every question reviewed by the owner (a `reviewed: true` flag or a review log).

## Open questions
- ~~Which cloud model drafts best? Try two on one chapter and keep the better one.~~ No OpenRouter key yet: two local
  models were compared instead (see Result).

## Result

### Progress (session S04): everything except the owner's review

The golden set v1 exists, validates and has the target mix; **the owner's review is the open step** (acceptance
criterion 2). Next session: the owner reads `evals/datasets/review/golden-review.md` (`lab dataset review`) with the
book open, edits or drops lines of `golden.jsonl` and sets `"reviewed": true`; then `lab dataset validate
--require-reviewed` passes, the status becomes `done`, and a changed question bumps the dataset notes.

- **Dataset model** (`DocSearch.Core/Evaluation`): `GoldenQuestion` (spec 07 §1 plus `origin` and `reviewed`),
  `GoldenSet` (strict JSONL: unknown or missing fields fail with the line number; file hash for reports),
  `GoldenSetValidator` (FR-E1: unique `<book>-NNN` ids, known books, types, splits and origins, en/ru/sv present and ru
  in Cyrillic, answerable ⇔ evidence, ≥ 2 spans for aggregation and multi-hop, every quote exactly once in its English
  edition, 12–300 characters, no overlapping spans, other books only for cross-book; warnings for copied wording: a
  paraphrase sharing 4 consecutive words with its evidence, any question sharing 7), `ResolvedEvidence` (quote → span,
  for I04), `GoldenSplit`, `GoldenSetStats`, `WordingOverlap`.
- **Lab commands**: `dataset validate [-w] [--require-reviewed]`, `stats`, `split`, `review` (Markdown sheet with the
  evidence paragraphs, quote in bold), `draft` and `translate` (structured output from a C# schema, checked, sent back
  once with the problems, then kept with them: `StructuredChat`). Both AI commands use the chat cache, so a re-run is free.
- **Prompts**: `dataset-draft.v1` → **v2** and `dataset-translate.v1`. v1 had example questions in it, and on the
  comparison chapter the model returned the example ("Which character believed her head was empty?") with a note
  instead of a question; v2 describes the types without copyable examples and forbids notes in place of a question.
- **Tests**: 32 new (129 in all): validator rules on the real corpus, JSONL round trip and strictness, split
  determinism and stratification, stats, wording overlap, every `lab dataset` command against `FakeOpenAIProvider`
  (draft retry with the problem list, translation with the glossary, invalid translation kept untranslated), and
  `CommittedGoldenSetTests` over `golden.jsonl` (valid, 140–160 questions, mix within ±5 points, stored split = computed).
- **Numbers of v1**: 150 questions (60 Oz, 45 Alice, 45 Jungle Book; 450 queries), 207 evidence spans, 61 dev / 89
  test. Mix: fact 52, paraphrase 23, aggregation 23, multi-hop 15, unanswerable 15, detail 15, cross-book 7: every type
  within 0.3 points of the target. Origin: 88 from drafts (kept or edited), 62 written by hand (all unanswerable and
  cross-book, most cross-chapter aggregation and multi-hop; 19 of them took the idea of a draft whose quotes were wrong).

**Drafting model (open question).** No OpenRouter key yet, so two local models were compared on Oz chapter II (prompt
v1, 6 questions): `gemma-4-12b-qat` gave 5 clean drafts of 6 and needed the retry (75 s); `gemma-4-26b-a4b-qat` (MoE,
4B active, new profile `gemma-26b-a4b-qat`) gave 6 of 6 in one call (40 s), but one was the prompt's example. The 26B
was kept. Full run with v2: 312 drafts from 43 chapters (Oz 2–25 × 6, Alice 1–12 × 7, the 7 Jungle Book stories × 12,
songs skipped), 264 clean (85%), 52 min, 358k input / 47k output tokens, $0. Files in `evals/datasets/drafts/`
(`compare/` has the comparison).

**How the LLM drafts failed** (the "you will learn" of this iteration; numbers from reading all 312):
- *Quotes not word for word* (44 of the 48 flagged drafts; the other 4 had too few quotes for their type): curly
  quotes or `...` added around the quote, two sentences joined, a word changed. No quote was ambiguous and the wording
  check flagged none: the model's quotes were long and its questions short. A whole chapter (Oz IV) failed even after the retry. The validator catches all of these.
- *Wrong type*: "multi-hop" questions that need one fact (Where does Oz live? with two quotes of the same scene), and
  "aggregation" lists from one sentence. Most retyped to fact; real multi-hop questions had to be written by hand.
- *Too easy or copied wording*: fact questions that repeat the sentence ("What did the Tin Woodman use to create the heat
  ... chopped a big pile of wood"); the wording check catches only long runs, so this needs a reader.
- *Wrong or unsupported answers*: the Mouse named as the one who proposed the Caucus-race (it was the Dodo); the colour
  of a brass plate; answers with details the quotes do not contain.
- *Trivial, duplicate or ambiguous*: "What colour is the road?", the Scarecrow's straw asked twice, Dinah asked in
  three chapters, questions that every chapter could answer.
- *Translation* (gemma 26B, 150 questions in 16 calls, 9 min, all ids valid on the first try): fluent, glossary names
  used, but 29 ru and 23 sv variants were corrected by hand: a wrong verb (заржала "neighed" for заржавела "rusted"),
  changed meaning (alice-002, jungle-book-028, oz-035), wrong animal (морской лев / sjölejon for a fur seal), made-up
  words (kortgardinerne, tårplaschen), literal names (Рыбочеловек, забег Какаус), and names in paraphrase questions that
  the English avoids.

**Deviations and decisions**
- Prompts live in `src/DocSearch.AI/Prompts/` (AGENTS.md rule), not in `evals/datasets/prompts/` (plan and spec 07
  §1 updated). The glossary is `evals/datasets/glossary.json`, which the translator reads; the dataset README explains
  the choice of forms.
- Two fields beyond spec 07 §1: `origin` (`drafted`/`hand`, to compare the two later) and `reviewed`.
- The split orders each (book, type) group by SHA-256 of the id and puts the first round(40%) into dev: a pure hash
  threshold cannot keep small groups (7 cross-book) near 40%.
- The selection, editing, hand-written questions and translation review were done by the agent with the text open
  (every quote checked by the validator, every answer against its paragraph); this is not the owner's review, so
  `reviewed` is `false` on every line.
- Cross-book questions name no book; their `book` is where the answer is, and their evidence is in that book.
- No new package.

**Follow-ups**: owner review (above); I04 uses `ResolvedEvidence` for the 50% coverage rule; when the OpenRouter key is
set, a cloud drafter can be compared on the same chapter (`lab dataset draft -b oz -c 3 -p deepseek-flash -o
evals/datasets/drafts/compare/...`).

Session: S04.

---

**Previous:** [I02](I02-ai-providers-caches.md) · **Next:** [I04](I04-retrieval-eval-baselines.md) ·
**See also:** [Journal: M1](../../journal/m1-foundation.md) · [Spec 07: evaluation](../../spec/07-evaluation.md) · [Guide: the evaluation method](../../guide/02-evaluation-method.md) · [Roadmap](../roadmap.md)
