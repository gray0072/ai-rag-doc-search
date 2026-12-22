# Datasets

> [Docs](../../docs/README.md) › Datasets

| File | What | Used by evaluations |
|---|---|---|
| [golden.jsonl](golden.jsonl) | The golden set: questions in en, ru and sv with reference answers and evidence quotes | Yes |
| [glossary.json](glossary.json) | Name forms per book that the ru and sv questions use | Translation input; since I11 also the `names` answer metric |
| [chapter-map.json](chapter-map.json) | For each translated edition, the chapter of the English original that each of its chapters corresponds to (`null`: none) | `eval retrieval --match chapter` (I11, EXP-11); `lab` checks it against the corpus |
| [followups.jsonl](followups.jsonl) | Follow-up questions of a conversation, each one leaning on an earlier turn, with the golden question it stands for | `eval followups` (I15, EXP-M5): retrieval of raw, rewritten and golden questions |
| [drafts/](drafts/) | LLM drafts of questions per chapter, with the checks that failed | No (review material) |
| `review/golden-review.md` | Review sheet made by `lab dataset review` (gitignored, regenerate it) | No |

## Golden set

**Version: v1** (I03, 2026-12-10). A report names this version and the file hash that `lab dataset validate` prints.
Format and design: [spec 07 §1](../../docs/spec/07-evaluation.md#1-golden-set). One question per line:

| Field | Meaning |
|---|---|
| `id` | `<book>-NNN`, unique; never reused for another question |
| `book` | `oz`, `alice` or `jungle-book`: the book the answer is in |
| `type` | `fact`, `paraphrase`, `aggregation`, `multi-hop`, `unanswerable`, `detail`, `cross-book` |
| `split` | `dev` (tuning) or `test` (conclusions), from `lab dataset split` |
| `answerable` | `false` only for `unanswerable` questions |
| `question` | `en`, `ru`, `sv`: the same question in three languages |
| `answer` | Reference answer in English; for an unanswerable question, why the book cannot answer it |
| `evidence` | `[{edition, quote}]`: short exact quotes from the English edition, each found exactly once there |
| `origin` | `drafted` (an LLM draft, kept or edited in review) or `hand` (written by hand) |
| `reviewed` | `true` once the owner has checked the line with the book open |
| `notes` | Optional: what was changed in review, why a question is tricky |

Rules (checked by `lab dataset validate` and by the unit test `CommittedGoldenSetTests`):
- Every evidence quote occurs **exactly once** in its English edition (case, typographic quotes, dashes and whitespace
  are folded). A quote stays inside one paragraph, is 12–300 characters long, and does not overlap another quote of
  the same question.
- `aggregation` and `multi-hop` questions have at least two evidence spans; `unanswerable` questions have none.
- Only `cross-book` questions may quote another book than their `book`.
- `ru` is written in Cyrillic, `en` and `sv` are not.
- Warnings (not errors): a `paraphrase` question that shares four or more consecutive words with its evidence, any
  question that shares seven, a quote longer than 300 characters.

Commands:

```bash
dotnet run --project src/DocSearch.Lab -- dataset validate [-w] [--require-reviewed]   # FR-E1; -w prints warnings
dotnet run --project src/DocSearch.Lab -- dataset stats                               # type mix, books, splits, review state
dotnet run --project src/DocSearch.Lab -- dataset review                              # review sheet with the evidence paragraphs
dotnet run --project src/DocSearch.Lab -- dataset split                               # assign dev/test (rewrites the file)
dotnet run --project src/DocSearch.Lab -- dataset draft -b oz -c 2-6 -p gemma-26b-a4b-qat   # drafts into drafts/
dotnet run --project src/DocSearch.Lab -- dataset translate -p gemma-26b-a4b-qat [--ids oz-001 ...] [--force]
```

## How v1 was made

1. **Drafts.** `lab dataset draft` sent each chapter to a chat model with the prompt
   [`dataset-draft.v2`](../../src/DocSearch.AI/Prompts/dataset-draft.v2.md) (structured output, temperature 0) and
   checked every answer like the golden set: quotes exactly once, enough quotes for aggregation and multi-hop, no
   copied wording. An answer with problems went back once with the list; what was still wrong is kept in the draft
   with its `problems`. The draft files in [drafts/](drafts/) are the raw output.
2. **Selection and editing.** _See the I03 result for the numbers._ Drafts were kept, rewritten (questions that
   copied the text, answers that missed part of the evidence, quotes that did not prove the answer) or dropped.
   Questions that span chapters (most `aggregation` and `multi-hop`), all `unanswerable` and all `cross-book`
   questions were written by hand (`origin: hand`).
3. **Translation.** `lab dataset translate` with [`dataset-translate.v1`](../../src/DocSearch.AI/Prompts/dataset-translate.v1.md)
   and the glossary of the book; then read and corrected by hand.
4. **Split.** `lab dataset split`: within each (book, type) group the questions are ordered by the SHA-256 of their
   id and the first 40% (rounded) go to `dev`. The split of v1 is frozen: a question added later gets a new id and is
   split with its group, which can move other questions of the same group; such a change makes a new dataset version.
5. **Owner review.** Every line is checked by the owner with the book open (`lab dataset review` writes a sheet with the
   evidence paragraphs) and gets `reviewed: true`. Until then the set is a candidate.

## Follow-ups

[followups.jsonl](followups.jsonl) (I15) measures the follow-up rewrite of the service (spec 09 §2,
[`query-condense.v1`](../../src/DocSearch.AI/Prompts/query-condense.v1.md)). Each line is one short conversation:

| Field | Meaning |
|---|---|
| `id` | `fu-NN`, unique |
| `golden` | The golden question the follow-up stands for: answerable, in `dev`, one follow-up per golden question |
| `history` | Earlier turns, oldest first: `{question: {en, ru, sv}, answer: {en, ru, sv}}` (one turn in v1) |
| `followUp` | `en`, `ru`, `sv`: the golden question asked as a follow-up, with a pronoun or a description instead of the name ("How long was he?") |

The answers of the history are short and written by hand, without citations, like an answer the service would store.
Rules (checked by `FollowUpSet.Validate`, which `eval followups` runs before any model call, and by a unit test on the
committed file): the golden question exists, is answerable and in `dev`; every text is non-empty; the `ru` texts are in
Cyrillic. Evidence and metrics come from the golden question, so a follow-up is scored with the golden evidence
(query ids `<golden>/<language>`).

v1 (2026-12-22, I15): 15 follow-ups (Oz 6, Alice 4, The Jungle Book 5), chosen from the dev split to mix types (fact 7, multi-hop 3,
aggregation 2, detail 2, paraphrase 1) and to need the history to be understood. They were written by hand from the
golden questions; the ru and sv forms follow the glossary. Dev only: they tune the rewrite prompt, the test split stays
untouched.

## Name forms (glossary)

The ru and sv questions use the forms in [glossary.json](glossary.json): the forms of common published translations
where there is a settled one (Страшила, Железный Дровосек, Fågelskrämman, Plåtmannen; Чеширский Кот, Шляпник,
Мартовский Заяц, Черепаха Квази; Шерхан, Багира, Балу), else a transliteration. They do not follow the Russian and
Swedish editions of the corpus: a user asks in the words they know, and the evidence is always English
([ADR-0003](../../docs/adr/0003-corpus-public-domain-editions.md)). *Oz* has no translation in the corpus, so its
ru and sv questions test cross-lingual retrieval only.

## Changes

| Version | Date | Change |
|---|---|---|
| v1 | 2026-12-10 | First version (I03). |
| followups v1 | 2026-12-22 | 15 follow-ups over dev golden questions (I15). |
