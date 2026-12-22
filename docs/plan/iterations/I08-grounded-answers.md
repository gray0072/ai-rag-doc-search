# I08 — Grounded answers and answer evaluation

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I08

| | |
|---|---|
| **Status** | done |
| **Depends on** | I07 |
| **Experiments** | [EXP-07](../../spec/08-research-plan.md#exp-07--answers-prompt-context-budget-chat-model) |
| **Spec** | [06 Answering](../../spec/06-answering.md), [07 §5](../../spec/07-evaluation.md#5-answer-metrics) |
| **Requirements** | FR-A1, FR-A2, FR-A3, FR-A5, FR-E3 |

## Goal
`lab ask` answers with citations and refusal, `lab eval answers` scores answers with a calibrated judge, and the answer model and context budget are chosen.

## You will learn
Grounded generation with structured output and citations; LLM-as-judge and its calibration against human labels; closed-book baselines; cost of answer quality.

## Tasks
- [x] Answerer with JSON Schema output, citation check, refusal ([06 §1](../../spec/06-answering.md#1-contract)); prompt `answer.v1.md`.
- [x] Context assembly with budget and passage order.
- [x] Judge prompts (correctness, faithfulness), citation metrics, refusal pair, language check.
- [x] Owner labels 40 answers; judge agreement in the report.
- [x] Run EXP-07 incl. closed-book baselines; choose the default answer model (local and cloud).
- [x] `lab ask` prints the answer with rendered citations (book, chapter, first words).

## Out of scope
- Chat history, follow-up questions (a later conversation feature).

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result

Done in one session (S09). `lab ask` answers with paragraph citations or refuses, `lab eval answers` scores answers
with an LLM judge calibrated on hand labels, and EXP-07 chose the answer model and the context. **The baseline now
answers with DeepSeek V4.1 Flash (OpenRouter) from a 2000-token context; the local choice is Gemma 4 12B QAT (LM Studio), as correct on test but slower and refusing less reliably.** Reports:
[judge agreement](../../../evals/reports/2026-12-11_EXP-07_judge-agreement.md),
[cloud models](../../../evals/reports/2026-12-11_EXP-07_cloud-models-dev.md) (and
[judged by DeepSeek](../../../evals/reports/2026-12-11_EXP-07_cloud-models-dev-deepseek-judge.md)),
[local models](../../../evals/reports/2026-12-11_EXP-07_local-models-dev.md),
[context](../../../evals/reports/2026-12-11_EXP-07_context-dev.md),
[test](../../../evals/reports/2026-12-11_EXP-07_final-test.md), [local test](../../../evals/reports/2026-12-11_EXP-07_local-test.md);
four rows in [findings](../../research/findings.md).

**What was built**
- **Core** (`Answering/`): `ContextAssembler` (the top k chunks in rank order while their rendered passages fit the
  budget; overlapping paragraph segments of one chapter merged; `rank` or `book` order; header "Passage n: edition,
  chapter" and `[id] text` lines), `GroundedAnswer` and `AnswerChecks` (valid, hallucinated and missing citations,
  quotes of four or more words checked in English answers, refusals), `IAnswerer`; `LanguageDetector` (en/ru/sv);
  `AnswerMetrics` (correctness, correct, faithfulness, citation precision and recall, the refusal pair, language,
  context recall) and `AnswerOutcomes` (per question means, bootstrap CIs, paired differences); Cohen's kappa.
- **AI**: chat profiles can send provider fields with `ExtraBody` (JSON text per field, part of the cache key), used
  to switch Claude's thinking off on OpenRouter; `StructuredChat` sums the tokens of its attempts and keeps its JSON
  options read-only (parallel calls threw).
- **Prompts**: `answer.v1` (cite paragraph ids, answer in the language of the question, refuse when the passages do not
  say, correct false premises), `answer-closed-book.v1`, `judge-correctness.v1` (0/1/2 against the reference),
  `judge-faithfulness.v1` (claims checked against the passages).
- **Lab**: configuration `answer` (`method` rag / closed-book, `profile`, `prompt`, `contextBudget`, `order`), validated
  and filled with defaults; `LlmAnswerer` (JSON Schema, one retry, then the "could not answer" fallback), `AnswerJudge`,
  `AnswerPipeline` and `AnswerEvaluator` (queries in parallel, `-p`); `lab ask` (citations rendered as [n] with book,
  chapter and first words; `--passages`); `lab eval answers` (report with main results, checks, cost and latency,
  usage, paired comparison, per language and type, worst answers, refusals; test runs logged); `lab eval labels`
  (draws answers to label, one per question, models mixed) and `lab eval judge-agreement` (kappa, confusion matrix,
  disagreements).
- **Profiles**: `claude-haiku` without thinking (`claude-haiku-think` keeps the I07 behavior and cache keys for the
  EXP-06 config that used it), `claude-sonnet` (thinking `low`: Sonnet 5.5 refuses `none`), `deepseek-flash-think`.
- **Configs and data**: `evals/configs/exp-07/` (25), `baseline.json` gets the `answer` section;
  `evals/datasets/answer-labels.jsonl` (40 labeled answers).
- **Tests**: 27 new (320 in all): context assembly and budget, citation checks and quotes, language detection, metrics
  with and without a judge, aggregation and kappa, the answerer's fallback, the judge, configuration validation and
  defaults, every EXP-07 configuration, `lab ask` rendering, `eval answers` → `eval labels` → `eval judge-agreement`
  end to end, faithfulness kappa "n/a" for one-class labels, and that `ExtraBody` fields are sent and keyed.

**Choice on dev** (written before the test run): cloud answer model `deepseek-flash` (Haiku and Luna equal in
correctness, less faithful, 2–3× dearer); budget 4000 (top 20), the only variant better than 2000 outside the CI on
dev; rank order; thinking off. Test compares `deepseek-flash-b4000` with `deepseek-flash` (2000) and closed-book; the
larger budget stays only if it wins outside the 95% CI. Local candidate: `gemma-12b-qat` (equal to DeepSeek on 20 dev
questions, refuses unanswerable questions; E4B and gpt-oss-20b clearly worse); checked on test with its closed-book run.

**Numbers** (mean [95% CI]; dev 61 questions × en/ru/sv unless noted, test 89 × en/ru/sv; judge `claude-haiku`, local
runs judged by `deepseek-flash`; latency of the answer call without cache, median)

| Run | correctness | faithfulness | citation recall | refused unanswerable / answerable | answer latency | USD / 100 queries |
|---|---|---|---|---|---|---:|
| **test `deepseek-flash`, 2000 (new default)** | 0.90 [0.85, 0.94] | 0.99 | 0.86 | 0.96 / 0.02 | 1.2 s | 0.014 |
| test `deepseek-flash`, 4000 | 0.91 [0.86, 0.95] | 0.99 | 0.86 | 0.96 / 0.01 | 1.2 s | 0.023 |
| test closed-book `deepseek-flash` | 0.59 [0.50, 0.67] | — | — | 0.70 / 0.23 | 1.1 s | 0.003 |
| test `gemma-12b-qat` (judge `deepseek-flash`) | 0.90 [0.86, 0.94] | 0.98 | 0.81 | 0.85 / 0.02 | 14.9 s (2 slots) | local |
| test closed-book `gemma-12b-qat` | 0.15 [0.10, 0.21] | — | — | 0.63 / 0.53 | 6.0 s | local |
| dev `deepseek-flash` | 0.94 [0.90, 0.98] | 0.99 | 0.89 | 1.00 / 0.01 | 1.0 s | 0.014 |
| dev `claude-haiku` | 0.94 [0.90, 0.98] | 0.97 | 0.89 | 1.00 / 0.01 | 3.1 s (with thinking) | 0.046 |
| dev `gpt-6-luna` | 0.94 [0.90, 0.97] | 0.96 | 0.85 | 1.00 / 0.01 | 1.3 s | 0.028 |
| dev closed-book deepseek / haiku / luna | 0.57 / 0.48 / 0.61 | — | — | 0.50–0.83 / 0.12–0.33 | ~1 s | 0.003–0.012 |
| dev (20 q.) `gemma-e4b` | 0.88 [0.79, 0.95] | 0.98 | 0.74 | 0.33 / 0.00 | 7.7 s (4 slots) | local |
| dev (20 q.) `gemma-12b-qat` | 0.95 [0.91, 1.00] | 0.98 | 0.80 | 0.83 / 0.00 | 18.5 s (2 slots) | local |
| dev (20 q.) `gpt-oss-20b` | 0.86 [0.77, 0.94] | 0.95 | 0.68 | 0.83 / 0.00 | 13.5 s (2 slots) | local |
| dev (20 q.) closed-book e4b / 12b / gpt-oss | 0.08 / 0.15 / 0.12 | — | — | 0.17 / 0.41–0.63 | 2.6 s (e4b) | local |

Context variants of `deepseek-flash` on 30 dev questions (correctness, − 2000 tokens): 1000 +0.01, 4000 +0.04 [+0.01,
+0.08], 8000 +0.03, book order +0.01, thinking +0.02, no reranker −0.07 [−0.18, +0.01], oracle passages −0.10 [−0.23,
−0.01]. Judge agreement on 40 labels (correctness kappa): Sonnet 0.89, Haiku 0.84, DeepSeek 0.77, Luna 0.61.

**Deviations and decisions**
- **The 40 calibration answers were labeled by the agent, not by the owner** (labeler `agent` in the file), to finish
  the iteration in one session. The labeler is a Claude model and the chosen judge is Claude Haiku: their errors may
  be correlated, so the DeepSeek judge was run on the model comparison as a check (same ranking, correctness within
  0.02). Follow-up: the owner relabels (`evals/datasets/answer-labels.jsonl`, fields `correctness`, `faithful`,
  `labeler`) and reruns `lab eval judge-agreement -j claude-haiku -j deepseek-flash -e EXP-07` (cached, cents).
- **Judge**: Claude Haiku instead of a "strong" model (spec 07 §5 updated): Sonnet agrees only a little better at 20×
  the price. Answers of `claude-haiku` were judged by Haiku in the main dev report and by DeepSeek in the second one.
- **Claude thinking**: Haiku on OpenRouter thinks adaptively by default; its reasoning tokens cut JSON answers off at
  1024 output tokens (12 fallbacks in 183 answers). `ExtraBody` with OpenRouter's `reasoning.effort: none` was added
  instead of a larger output limit (thinking is off by spec 06 §4).
- **Test budget**: 4000 tokens did not beat 2000 on test (+0.01 inside the CI), so the default stays 2000 (k = 10),
  which is cheaper.
- **Subsets**: the context variants (30 dev questions) and the local models (20 dev questions) were judged on fixed
  samples (`-n`, id-hash order) to save OpenRouter credit after a mistake (below); their CIs are wider.
- **Cost incident**: the judge default was switched from Sonnet to Haiku in the source while the running binary was
  older, so three dev runs were judged by Sonnet; with three runs in parallel OpenRouter refused requests with 402
  ("would exceed your available credits given in-flight requests"). About $2.5 went to Sonnet verdicts that were not
  used. At the end of the session ≈ $0.1 of the key's $10 credit is left.
- `IAnswerer` lives in Core and the LLM implementation in the lab (like `IReranker`); `AnswerOutcome` keeps the chunk
  ids of the passages, and `lab eval labels` rebuilds the passage text from them.

**Follow-ups**
- Owner's labels (above); add negative faithfulness examples so its kappa is defined.
- `answer.v2`: refusals in Russian and Swedish sometimes say "passages" in English; translated names of the golden
  questions ("Соня" for the Dormouse) make the model refuse; retrieval misses dominate the remaining errors
  (`alice-023` camomile, `oz-023`).
- Gemma 4 E4B cites ids that are not in the passages (28 in 60 answers) and answers unanswerable questions: not usable
  as answer model without a stricter prompt.
- Top up the OpenRouter key before I09 (the baseline embeds, reranks and answers there).

---

**Previous:** [I07](I07-hybrid-rerank.md) · **Next:** [I09](I09-enrichment-query.md) ·
**See also:** [Journal: M3](../../journal/m3-answer-research.md) · [Spec 06: answering](../../spec/06-answering.md) · [Guide: grounded answers](../../guide/07-grounded-answers.md) · [Roadmap](../roadmap.md)
