# 7. Grounded answers with citations

> [Docs](../README.md) › [Guide](README.md) › 7. Grounded answers

Retrieval finds passages; the answer model turns them into an answer that a reader can check. This chapter covers the
answer format, the choice of the answer model (cloud and local), the size of the context, and the checks that catch
invented citations (EXP-07, iteration [I08](../plan/iterations/I08-grounded-answers.md)).

## The question

Which answer model, with how much context in which order, gives correct, faithful and cited answers, refuses when the
books do not say, and answers in the question's language? Does the reranker's retrieval gain show in the answers?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-07--answers-prompt-context-budget-chat-model):

- Refusing unanswerable questions is the weakest point of all models.
- A context budget beyond 4000 tokens helps large models on aggregation questions.
- Small local models answer facts well but cite poorly and refuse badly.

## The answer format

The prompt `answer.v1` asks for JSON: the answer text, the paragraph ids it cites, and whether the question is
answerable from the passages. The rules: cite paragraph ids, answer in the language of the question, refuse when the
passages do not say, correct false premises. The passages are rendered as "Passage n: edition, chapter" followed by
`[paragraph id] text` lines, in rank order, while they fit the budget ([spec 06](../spec/06-answering.md),
[I08 Result](../plan/iterations/I08-grounded-answers.md#result)).

```mermaid
flowchart LR
    P[Reranked top 10] --> CA[Context assembler<br/>rank order, 2000 tokens,<br/>paragraph ids]
    CA --> M[Answer model<br/>JSON Schema]
    M --> V{Valid JSON?}
    V -- no --> RT[Retry once with the error] --> V2{Valid?}
    V2 -- no --> FB[Fallback: 'could not answer'<br/>counted in the report]
    V -- yes --> CH[Checks without a judge:<br/>cited ids in the context?<br/>quotes in the cited paragraph?]
    V2 -- yes --> CH
    CH --> OUT[Answer + resolved citations]
```

The checks that need no judge remove cited ids that were not in the passages ("hallucinated ids") and flag quotes of
four or more words that are not in the cited paragraph. Invalid output never crashes a run; it is counted.

## Results

Test, 89 questions × en/ru/sv, judge Claude Haiku 5.5 (local runs judged by DeepSeek); mean [95% CI]
([EXP-07 test](../../evals/reports/2026-12-11_EXP-07_final-test.md),
[local test](../../evals/reports/2026-12-11_EXP-07_local-test.md), [I08 Result](../plan/iterations/I08-grounded-answers.md#result)):

| Run | Correctness | Faithfulness | Citation recall | Refused unanswerable / answerable | Answer latency | USD / 100 queries |
|---|---|---|---|---|---|---:|
| **DeepSeek V4.1 Flash, 2000 tokens** (default) | 0.90 [0.85, 0.94] | 0.99 | 0.86 | 0.96 / 0.02 | 1.2 s | 0.014 |
| DeepSeek V4.1 Flash, 4000 tokens | 0.91 [0.86, 0.95] | 0.99 | 0.86 | 0.96 / 0.01 | 1.2 s | 0.023 |
| DeepSeek, closed-book (no passages) | 0.59 [0.50, 0.67] | — | — | 0.70 / 0.23 | 1.1 s | 0.003 |
| Gemma 4 12B QAT (local, LM Studio) | 0.90 [0.86, 0.94] | 0.98 | 0.81 | 0.85 / 0.02 | 14.9 s | local |
| Gemma 4 12B QAT, closed-book | 0.15 [0.10, 0.21] | — | — | 0.63 / 0.53 | 6.0 s | local |

The default also has citation precision 0.98 and the answer is in the question's language in 99% of queries. Closed-book
− RAG: **−0.32 [−0.40, −0.25]**: retrieval is what makes the answers correct.

**Cloud models on dev** (61 questions × 3): DeepSeek, Claude Haiku 5.5 and GPT-6 Luna all reach correctness 0.94;
Haiku and Luna are slightly less faithful (−0.02 / −0.03) at 2–3× the price
([cloud models dev](../../evals/reports/2026-12-11_EXP-07_cloud-models-dev.md)).

**Local models on dev** (20 questions): Gemma 4 12B QAT 0.95, Gemma 4 E4B 0.88, gpt-oss-20b 0.86; against DeepSeek
12B −0.01 [−0.03, 0.00], E4B −0.08 [−0.13, −0.04], gpt-oss −0.10 [−0.19, −0.03]
([local models dev](../../evals/reports/2026-12-11_EXP-07_local-models-dev.md)).

**Context variants** (DeepSeek, 30 dev questions, correctness − 2000 tokens;
[context dev](../../evals/reports/2026-12-11_EXP-07_context-dev.md#conclusion)):

| Variant | Change |
|---|---|
| 1000 tokens | +0.01 |
| 4000 tokens (top 20) | +0.04 [+0.01, +0.08] on dev; **+0.01 [−0.01, +0.03] on test** |
| 8000 tokens | +0.03 |
| passages in book order instead of rank order | +0.01 |
| thinking on (3× the output tokens) | +0.02 [0.00, +0.04] |
| no reranker | −0.07 [−0.18, +0.01] |
| oracle passages (only the evidence paragraphs) | −0.10 [−0.23, −0.01] |

**Hypotheses.** "Refusal is the weakest point of all models": refuted for the cloud models with retrieval (0.96–1.00),
met for closed-book and for Gemma 4 E4B. "More than 4000 tokens helps on aggregation": not shown. "Small local models
cite poorly and refuse badly": met for E4B, half met for 12B.

## What failed and why

- **Oracle passages are worse than retrieval.** Given only the evidence paragraphs (about 320 tokens), the model
  refused 11% of answerable questions. It needs the surrounding text to trust and resolve an answer. Do not "clean"
  the context down to the minimum.
- **Retrieval misses dominate the remaining errors**: `alice-023` (the Duchess's camomile) and partial lists of
  aggregation questions ([EXP-07 test](../../evals/reports/2026-12-11_EXP-07_final-test.md#conclusion)). Agents
  (chapter [12](12-agents.md)) attack the lists.
- **Small local models invent citations.** Gemma 4 E4B cited ids that were not in the passages 28 times in 60 answers
  and refused only a third of unanswerable questions ([I08 Result](../plan/iterations/I08-grounded-answers.md#result)).
- **Thinking tokens can cut JSON off.** Claude Haiku on OpenRouter thinks by default; its reasoning tokens count against
  the output limit, and 12 of 183 JSON answers were cut off. The profile now sends `"reasoning": {"effort": "none"}`.
- **Translated names in questions.** Golden questions that use a translated name ("Соня" for the Dormouse) made the
  model refuse; refusals in Russian and Swedish sometimes said "passages" in English (follow-ups of I08).

## Decision

**DeepSeek V4.1 Flash, `answer.v1`, 2000 tokens of passages (k = 10) in rank order, thinking off.** The 4000-token
budget won on dev but not on test (+0.01, inside the CI), so the cheaper 2000 stayed. The local choice is Gemma 4 12B
QAT: as correct on test, but it refuses less reliably (0.85), cites less (0.81) and takes about 15 s per answer.

## Takeaways

- Ask for structured output with paragraph ids, validate it, retry once with the error, then fall back. Count every
  fallback.
- Check citations in code: an id not in the context is a hallucination you can remove before the user sees it.
- Measure the closed-book answer once. It shows how much your pipeline adds and how confidently the model guesses.
- More context is not better by default. 2000 tokens was enough here; minimal context (only the evidence) was worse.
- A local 12B model can answer as correctly as a cheap cloud model, but check refusals and citations, not only
  correctness.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- ask "What did the Wizard give the Scarecrow?" --passages            # cited answer, passages shown
dotnet run --project src/DocSearch.Lab -- ask "Who is Toto?" --set answer.profile=gemma-12b-qat               # local answer model
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-07/deepseek-flash.json -c evals/configs/exp-07/deepseek-flash-oracle.json -s dev -j claude-haiku
dotnet run --project src/DocSearch.Lab -- eval labels -r <answers.json>#<run> -n 40                           # answers to label by hand
```

Answers and verdicts are cached chat responses: a re-run with another judge makes no new answer calls.

---

**Previous:** [6. Rerankers](06-rerankers.md) · **Next:** [8. Enrichment](08-enrichment.md) ·
**See also:** [Spec 06: answering](../spec/06-answering.md) · [Spec 07 §5](../spec/07-evaluation.md#5-answer-metrics) ·
[I08 plan](../plan/iterations/I08-grounded-answers.md) · [Findings](../research/findings.md)
