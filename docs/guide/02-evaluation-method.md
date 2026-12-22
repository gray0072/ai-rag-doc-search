# 2. The evaluation method

> [Docs](../README.md) › [Guide](README.md) › 2. The evaluation method

Every decision in this guide was made by a number from one harness. This chapter explains the harness: the golden set,
the retrieval metrics, the answer metrics and the judge, and the statistics that decide "better", "worse" or "no
difference". It is the most transferable part of the project: the method works on any document set.

## The question

How do you compare two chunking strategies, two embedding models or two answer prompts so that the result is not an
impression from five questions you tried by hand?

## The golden set

`evals/datasets/golden.jsonl` has 150 questions (60 Oz, 45 Alice, 45 Jungle Book), each with an English, Russian and
Swedish variant, a reference answer, and **evidence**: short exact quotes from the English text
([spec 07 §1](../spec/07-evaluation.md#1-golden-set), [I03 Result](../plan/iterations/I03-golden-set.md#result)).

The key design choice: **retrieval is scored against evidence spans in the text, not against chunk ids.** A quote is
resolved to a character span of the book. A retrieved chunk covers a span when it contains at least 50% of the span's
characters ([spec 07 §3](../spec/07-evaluation.md#3-matching-chunks-to-evidence)). So any two chunking strategies are
scored on the same set, without relabeling.

How the set was made ([I03 Result](../plan/iterations/I03-golden-set.md#result)):

1. A local model (Gemma 4 26B A4B) drafted 312 questions from 43 chapters; 264 (85%) passed the checks.
2. A validator rejected quotes that are not word for word or not unique (44 of the 48 flagged drafts had changed
   quotes: curly quotes, `...`, joined sentences, a changed word).
3. Questions were selected and edited with the book open; 62 were written by hand (every unanswerable and cross-book
   question, most real multi-hop ones). The drafts often had the wrong type (a "multi-hop" question that needs one
   fact), copied wording, or wrong answers (the Mouse instead of the Dodo).
4. The same model translated the questions; 29 Russian and 23 Swedish variants were corrected by hand (a wrong verb,
   a wrong animal, made-up words, literal names).
5. The split is fixed by a hash of the question id: 61 questions in **dev** (tuning), 89 in **test** (conclusions),
   stratified by book and type.

**Caveat.** The selection, edits and translation review were done by an agent with the text open, not by the owner.
Every line still has `reviewed: false`; the owner's review is the open step of I03 (`in progress` in the
[roadmap](../plan/roadmap.md)). Read every number in this guide as "on golden set v1".

## Retrieval metrics

Computed per question on answerable questions, then averaged ([spec 07 §4](../spec/07-evaluation.md#4-retrieval-metrics)):

| Metric | Meaning |
|---|---|
| `recall@k` | share of evidence spans covered by the top k chunks |
| `full@k` | 1 if all spans of the question are covered by the top k: the honest metric for list and multi-hop questions |
| `recall@B` | like recall, but the cut is a **token budget** B: chunks in rank order while they fit |
| `MRR` | 1 / rank of the first chunk that covers any evidence |
| `tokens@k` | tokens in the top k: the cost side of recall |

**Why a token budget.** The answer model gets a fixed amount of text. Ten chunks of 512 tokens are not the same as ten
chunks of 128 tokens. `recall@B2000` asks the real question: "of the text the answer model will see, how much of the
evidence is in it?" With 512-token chunks a 2000-token budget holds 3 chunks, and the baseline of EXP-01 lost a quarter
of its evidence there: recall@10 0.76 at 4,757 tokens, recall@B2000 0.59
([I04 Result](../plan/iterations/I04-retrieval-eval-baselines.md#result)). `recall@B2000` is the main retrieval metric
of the project; MRR shows how good the top ranks are.

**Harness checks.** An oracle retriever (returns the evidence) scores 1.00 and a random one 0.01–0.03; a unit test
keeps the oracle at 1.00 on the committed golden set at several chunk sizes
([EXP-01 test report](../../evals/reports/2026-12-10_EXP-01_baselines-test.md)).

## Answer metrics and the judge

Answers are JSON with paragraph citations or a refusal ([spec 07 §5](../spec/07-evaluation.md#5-answer-metrics)):

| Metric | How |
|---|---|
| `correctness` | a judge model compares the answer with the reference: 2 correct and complete, 1 partly, 0 wrong (reported / 2) |
| `faithfulness` | the judge checks each claim against the passages the model saw |
| `citation precision / recall` | cited paragraphs that overlap evidence or support a claim; evidence spans whose paragraph is cited |
| `refusal pair` | unanswerable questions refused (high is good); answerable questions refused (low is good) |
| `language` | the answer is in the question's language |

Some checks need no judge: cited ids that were not in the passages ("hallucinated ids"), quotes that are not in the
cited paragraph, invalid JSON after one retry.

**The judge is calibrated before it is trusted** (EXP-07). 40 answers from several runs were labeled by hand, then four
judge models were compared with the labels
([judge agreement report](../../evals/reports/2026-12-11_EXP-07_judge-agreement.md)):

| Judge | Correctness kappa | Exact agreement | USD per 40 answers |
|---|---:|---:|---:|
| Claude Sonnet 5.5 | 0.89 | 0.95 | 0.34 |
| **Claude Haiku 5.5** (default) | 0.84 | 0.92 | 0.017 |
| DeepSeek V4.1 Flash | 0.77 | 0.89 | 0.005 |
| GPT-6 Luna | 0.61 | 0.79 | — |

Haiku agrees almost as well as Sonnet at 1/20 of the price, so it became the default judge. Rules that follow: the
judge is of another model family than the answer model (Haiku judges DeepSeek answers; DeepSeek judges Claude
answers), and a judge with kappa below 0.6 is not used for conclusions. Caveats from the report: the 40 labels were
made by an agent (a Claude model) standing in for the owner, so its errors may correlate with Haiku's; and every
faithfulness label was "faithful", so the faithfulness kappa is not defined. As a check, DeepSeek judged the model
comparison too and ranked the models the same
([I08 Result](../plan/iterations/I08-grounded-answers.md#result),
[dev report with the other judge](../../evals/reports/2026-12-11_EXP-07_cloud-models-dev-deepseek-judge.md)).

## Statistics: when is a difference real?

- **95% confidence intervals** by bootstrap over questions (1000 resamples). A question's three language variants are
  averaged first, so the unit is the question, not the query.
- **Paired differences**: two configurations are compared on the same questions; the interval of the difference
  decides. A difference whose interval contains zero is called "no difference".
- **Tune on dev, conclude on test.** The choice is written into the iteration plan before the test run, and every test
  run is logged in [`evals/reports/test-runs.md`](../../evals/reports/test-runs.md).

([spec 07 §6](../spec/07-evaluation.md#6-statistics))

```mermaid
flowchart LR
    G[Golden set<br/>dev / test] --> H[lab eval retrieval<br/>lab eval answers]
    C[Configuration files<br/>evals/configs] --> H
    H --> R[Report .md + .json<br/>CIs, per language, per type,<br/>worst questions, cost]
    R --> F[Findings row<br/>conclusion + numbers]
    F --> D[Default changes only<br/>on test evidence]
```

## What the method caught

The method stopped more changes than it started. Examples from the later chapters:

- Several "obvious" wins were measured as no effect: hybrid search (ch. [5](05-hybrid-search-and-routing.md)),
  contextual retrieval (ch. [8](08-enrichment.md)), HyDE and multi-query (ch. [9](09-query-transformations.md)).
- **Dev near its ceiling.** With the reranker, dev reached recall@B2000 0.94 and MRR 0.91 on 55 answerable questions,
  so differences of a few points could not show on it ([I09 Result](../plan/iterations/I09-enrichment-query.md#result)).
  Two candidates (multi-query in EXP-09, `translate-to-en` in EXP-11) were better on test only; they were not adopted
  on test evidence alone, and later answer runs showed no gain from them.
- **Dev interactions that did not replicate.** In the factorial of EXP-13, chunk contexts seemed to help small chunks
  (+0.07) and the local embedding (+0.06) on dev; on test both were 0.00 and −0.01. With 55 dev questions, one
  two-way interaction among twelve is easy to find by chance ([ch. 13](13-final-combination.md)).
- **Evidence is not the only right answer.** A reranker can rank first a passage that answers the question but is not
  the quoted evidence (`jungle-book-003`, [ch. 6](06-rerankers.md)). Retrieval metrics count it as a miss; answer
  metrics do not. This is why answers are measured too.

## Takeaways

- Build the golden set before you tune anything. Evidence as quotes (not chunk ids) keeps it valid when chunking
  changes.
- Use a token budget metric. Recall@k favors big chunks.
- Calibrate your judge against hand labels and report the agreement; use another model family than the answer model.
- Report confidence intervals. With about 90 test questions, differences of a few points are usually noise.
- Look at the worst questions of every run. Each report lists them with the retrieved text.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- dataset validate -w                 # golden set against the corpus
dotnet run --project src/DocSearch.Lab -- dataset stats                       # type mix, books, splits
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/dense.json -c evals/configs/exp-01/oracle.json -c evals/configs/exp-01/random.json -s dev
dotnet run --project src/DocSearch.Lab -- eval diff <report.json>#<run> <report.json>#<run> [-m recall@B2000]
dotnet run --project src/DocSearch.Lab -- eval judge-agreement -j claude-haiku [-j deepseek-flash] [-e EXP-07]
```

How to run evaluations and read reports: [evals/README.md](../../evals/README.md).

---

**Previous:** [1. The problem](01-the-problem.md) · **Next:** [3. Chunking](03-chunking.md) ·
**See also:** [Spec 07: evaluation](../spec/07-evaluation.md) · [Research plan](../spec/08-research-plan.md) ·
[Dataset README](../../evals/datasets/README.md) · [Findings](../research/findings.md)
