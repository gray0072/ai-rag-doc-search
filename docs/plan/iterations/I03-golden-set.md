# I03 — Golden set v1

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I03

| | |
|---|---|
| **Status** | todo |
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
- [ ] Dataset model and validator (`lab dataset validate`): quotes found exactly once, three language variants, unique
      ids, types from the list, answerable questions have evidence. Also a unit test over the committed file.
- [ ] Draft prompt (`evals/datasets/prompts/draft-questions.v1.md`): per chapter, questions of the given types with
      answer and exact quotes, wording that does **not** copy the text.
- [ ] `lab dataset draft --book oz --chapters 2-6 --profile <cloud model>` writes drafts to a review file
      (`evals/datasets/drafts/*.jsonl`, not used by evaluations).
- [ ] Owner review session(s): keep/edit/drop; write `unanswerable` and `cross-book` questions by hand; check the type mix
      of [07 §1](../../spec/07-evaluation.md#question-types-and-target-mix).
- [ ] `lab dataset translate` (ru, sv) with a fixed name glossary per book in `evals/datasets/README.md`; owner review.
- [ ] Split by id hash (dev ≈ 40%, test ≈ 60%), stratified by book and type; `lab dataset stats` prints the mix.
- [ ] `evals/datasets/README.md`: format, version (v1), how questions were made, glossary of names.

## Out of scope
- Running any retrieval evaluation (I04).

## Acceptance criteria
- [ ] `lab dataset validate` passes; ~150 questions; the type mix within ±5 points of the target.
- [ ] Every question reviewed by the owner (a `reviewed: true` flag or a review log).

## Open questions
- Which cloud model drafts best? Try two on one chapter and keep the better one.

## Result
_Filled in at the end of the iteration._
