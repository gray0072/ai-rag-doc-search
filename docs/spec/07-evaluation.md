# 07 — Evaluation

> [Docs](../README.md) › [Spec](00-overview.md) › 07

Evaluation comes before tuning: no chunking or model decision is made without a number from this harness. The design
follows one rule: **retrieval is scored against evidence spans in the text, not against chunk ids**, so that any two
chunking strategies can be compared on the same golden set.

## 1. Golden set

`evals/datasets/golden.jsonl`, one question per line:

```json
{
  "id": "oz-017",
  "book": "oz",
  "type": "aggregation",
  "split": "test",
  "answerable": true,
  "question": {
    "en": "What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?",
    "ru": "Что Волшебник дал Страшиле, Железному Дровосеку и Льву?",
    "sv": "Vad gav trollkarlen Fågelskrämman, Plåtmannen och Lejonet?"
  },
  "answer": "Brains of bran mixed with pins and needles; a silk heart stuffed with sawdust; courage to drink from a green-gold dish.",
  "evidence": [
    { "edition": "oz/en", "quote": "took up a measure of bran, which he mixed with a great many pins and needles" },
    { "edition": "oz/en", "quote": "a pretty heart, made entirely of silk and stuffed with sawdust" },
    { "edition": "oz/en", "quote": "poured into a green-gold dish, beautifully carved" }
  ],
  "notes": "Chapter XVI. The ru and sv variants are illustrative; the dataset README fixes the name forms."
}
```

- **Evidence** is a short exact quote from the English edition (FR-E1: it must occur exactly once there; make the quote
  longer until it does). The loader resolves it to a character span. A question may need several evidence spans.
- **Unanswerable** questions have `answerable: false` and no evidence.
- **Question variants** in ru and sv are translations of the English question that keep the meaning, not word for word.
  Names follow the usual translations in each language (Страшила or Пугало, Fågelskrämman), and the dataset README lists
  the forms used.

### Question types and target mix

About 150 questions: 60 *Oz*, 45 *Alice*, 45 *Jungle Book*, each in three languages (450 queries).

| Type | Share | Example | What it stresses |
|---|---|---|---|
| `fact` | 35% | "What was the Tin Woodman's job before he was enchanted?" | Basic retrieval. |
| `paraphrase` | 15% | "Which animal could vanish leaving only its smile?" | Vocabulary mismatch between question and text. |
| `aggregation` | 15% | "List the gifts of the Wizard." | Several evidence spans, often in different scenes. |
| `multi-hop` | 10% | "Who killed the witch that had enslaved the Winkies, and with what?" | Chaining two facts. |
| `unanswerable` | 10% | "What colour were Dorothy's ruby slippers in the book?" (a trap), "What was Dorothy's surname?" | Refusal, model's own knowledge. |
| `detail` | 10% | "How many times can the owner of the Golden Cap call the Winged Monkeys?" | Exact small facts models do not remember. |
| `cross-book` | 5% | "Who orders executions in the story?" with no book named | Book routing and ambiguity. |

Types are labels for analysis; every metric is reported per type.

### How the set is made (I03)

1. An LLM drafts candidate questions per chapter with answer and quotes (`lab dataset draft`, prompt
   `src/DocSearch.AI/Prompts/dataset-draft.vN.md`, as every prompt of the project).
2. The validator rejects drafts whose quotes do not occur exactly once (`lab dataset validate`, also a unit test).
3. **The owner reviews every question** with the book open: keeps, edits or drops it, and writes the unanswerable and
   cross-book questions by hand (an LLM is bad at both).
4. An LLM translates the questions to ru and sv; the owner reviews them.
5. The split is fixed per question by a hash of the id: about 40% `dev` (tuning), 60% `test` (conclusions), stratified
   by book and type.

The dataset has a version (`evals/datasets/README.md`); a report names the version it used.

## 2. What is measured where

| Suite | Calls a chat model | Speed | Used for |
|---|---|---|---|
| `retrieval` | No (except query transformations) | Seconds to minutes | Chunking, embeddings, BM25, hybrid, rerankers |
| `answers` | Answer model + judge | Minutes to an hour | Answer prompts, chat models, context budgets, long context, agentic |

## 3. Matching chunks to evidence

A retrieved chunk **covers** an evidence span when it contains at least 50% of the span's characters (a chunk boundary
in the middle of a quote still counts if most of it is there). For `parent-child` and `sentence-window` strategies, the
text that is passed to the answer model (the parent or the window) is matched, not the small indexed piece.

**Chapter level (I11, EXP-11)**: chunks of a translation never share characters with the English evidence, and the
translations are not aligned paragraph by paragraph. `lab eval retrieval --match chapter` counts a chunk as covering a
span when it lies in the span's chapter, with the chapters of each translation mapped to the original by
`evals/datasets/chapter-map.json` (a translation may drop or add chapters: the Russian *Jungle Book* has a preface and
no songs). The same matching is applied to every run of the report; it is coarse (EXP-11: every variant at 0.99–1.00
recall@10), so translated indexes are compared by their answers.

## 4. Retrieval metrics

Computed per question and averaged, per language, per type and per book; answerable questions only.

| Metric | Definition |
|---|---|
| `recall@k` | Share of evidence spans covered by the top k chunks (k = 1, 3, 5, 10, 20). |
| `full@k` | 1 if all evidence spans of the question are covered by the top k, else 0. The honest metric for aggregation and multi-hop. |
| `recall@B` | Like recall, but the cut is a token budget B (500, 1000, 1500, 2000, 3000, 4000) instead of k: chunks are taken in rank order while they fit; the first chunk that does not fit ends the list (a budget smaller than one chunk retrieves nothing). **The main metric for comparing chunk sizes.** |
| `MRR` | 1 / rank of the first chunk that covers any evidence within the retrieved list (`retrieval.depth`, 50); 0 if none. |
| `tokens@k` | Average tokens in the top k: the cost side of recall. |
| `evidence density` | Evidence characters / retrieved characters at budget B: how much of the context is useful. |
| `latency` | Per stage, median and p95. |

## 5. Answer metrics

| Metric | How |
|---|---|
| `correctness` | Judge compares the answer with the reference: 2 correct and complete, 1 partly, 0 wrong. |
| `faithfulness` | Judge splits the answer into claims and checks each against the passages the model saw: share supported. |
| `citation precision` | Share of cited paragraphs that overlap an evidence span or that the judge rates as supporting the claim. |
| `citation recall` | Share of evidence spans whose paragraph is cited. |
| `refusal` | Unanswerable questions: share correctly refused. Answerable: share wrongly refused. Reported as a pair. |
| `language` | Answer in the language of the question (detected), share. |
| `names` | Of the names of `evals/datasets/glossary.json` that the question uses (in its language, matched by the BM25 stems), the share the answer repeats in the same form (I11). |
| Cost and speed | Tokens in/out, latency, USD per 100 questions. |

### Judge

- A cloud model of another family than the answer model under test, given by profile (`-j`); prompts versioned
  (`judge-correctness.vN.md`, `judge-faithfulness.vN.md`); temperature 0; structured output. The judge sees the
  question, the reference and the answer for correctness, and the passages the model saw for faithfulness; it is not
  called for refused answers (a refusal of an answerable question counts as correctness 0) or for closed-book
  faithfulness (no passages).
- **Calibration** (I08): 40 answers drawn from several runs (`lab eval labels`, one per question, models mixed,
  refusals excluded) are labeled by hand in `evals/datasets/answer-labels.jsonl`; `lab eval judge-agreement` reports
  Cohen's kappa and exact agreement for correctness and accuracy for faithfulness (kappa only when the labels have both
  classes). A judge with correctness kappa below 0.6 is not used for conclusions.
- Default judge since I08: `claude-haiku` (kappa 0.84, $0.02 per 40 answers; `claude-sonnet` 0.89 at 20× the price,
  `deepseek-flash` 0.77, `gpt-6-luna` 0.61). Answers of `claude-haiku` are judged by `deepseek-flash`.
- Answers and verdicts are cached chat responses, so a new judge can re-score old answers without new answer calls.

## 6. Statistics

- 95% confidence intervals by bootstrap over questions (1000 resamples).
- Two configurations are compared **paired** (same questions): the confidence interval of the difference decides "better",
  "worse" or "no difference".
- With ~90 test questions per language, differences of a few points are usually noise. The reports say so.
- Tuning is done on `dev`; the final row of every experiment is the chosen configuration on `test`. Looking at `test`
  results to choose parameters is not allowed (every run on `test` is logged in `evals/reports/test-runs.md`).
- Aggregation: a question's language variants are averaged first, so the bootstrap unit is the question, also when
  the three languages are reported together.

## 7. Reports

`evals/reports/YYYY-MM-DD_EXP-NN_<label>.md` and `.json`:

- Header: date, git commit, dataset version, split, models with ids, every configuration (effective JSON).
- Main table: one row per configuration, metrics with confidence intervals, best values in bold.
- Breakdowns: per language, per type, per book.
- Failures: the 10 questions with the largest loss against the baseline, with the retrieved chunks.
- Conclusion: two or three sentences, also copied into [docs/research/findings.md](../research/findings.md).
- The JSON file holds the header, the effective configurations, the cost of each index and every query with its
  metrics and top-10 chunk ids, so `lab eval diff` can compare runs of different reports without re-running them.

---

**Previous:** [06 — Answering](06-answering.md) · **Next:** [08 — Research plan](08-research-plan.md)
