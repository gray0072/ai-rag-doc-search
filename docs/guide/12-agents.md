# 12. Agents

> [Docs](../README.md) › [Guide](README.md) › 12. Agents

Single-shot RAG searches once with the question and answers from what it found. An agent lets the model search
itself: it can split the question, search for each part, read around a passage, and decide when it has enough. This
chapter measures such an agent against single-shot RAG and against multi-query (EXP-12, iteration
[I12](../plan/iterations/I12-agentic.md)), and over all question types in EXP-13
([I13](../plan/iterations/I13-final.md)). The agent became the answer method of the recommended pipeline.

## The question

Does a model with `search` and `read` tools answer list and multi-hop questions better than single-shot RAG, with the
same model, retrieval and answer rules? At what cost and latency? Does it hurt simple facts?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-12--multi-hop-and-agentic-retrieval), the I12 plan and the
I13 plan:

- The agent wins on multi-hop and aggregation questions.
- It does not help `fact` questions.
- It takes 3–5× the latency of RAG.
- H7 (EXP-13): over all types +0.02–0.04, the gain on aggregation and multi-hop.

## The agent

Our own loop over `IChatClient`, about 150 lines, no agent framework, so the trace, the limits and the cache stay
measurable ([spec 06 §6](../spec/06-answering.md#6-agentic-mode-exp-12)):

- **Tools**: `search(query, book?)` runs the configuration's retrieval pipeline, reranker included, and returns up to
  2000 new tokens of passages; `read(id, n)` returns paragraphs around an id.
- **Rounds**: up to 6 (`agent-6`) or 3 (`agent-3`); up to 4 tool calls per round, run at the same time.
- **Answer**: a reply without tool calls is the answer, in the same JSON with paragraph citations as RAG
  (prompt `agent.v2`). Everything the tools showed is the answer's context, so citation checks, the judge and the
  metrics work as for RAG.
- **Errors**: invalid arguments, unknown tools and extra calls become error results that the model reads.

The shape of one run (an illustration, not a recorded trace; `lab ask` prints real ones):

```mermaid
sequenceDiagram
    participant U as Question
    participant M as Answer model (DeepSeek)
    participant S as search / read
    U->>M: question + tool declarations
    M->>S: search("Wizard gives Scarecrow", oz)
    M->>S: search("Wizard gives Tin Woodman", oz)
    S-->>M: reranked passages with paragraph ids
    M->>S: read(oz/en/c15/p020, 3)
    S-->>M: neighbor paragraphs
    M-->>U: JSON answer + cited paragraph ids
```

## Results

**EXP-12**, test, the 54 `aggregation`, `multi-hop` and `fact` questions × en/ru/sv, every call made, judge Claude
Haiku ([agent test](../../evals/reports/2026-12-21_EXP-12_agent-test.md#conclusion),
[I12 Result](../plan/iterations/I12-agentic.md#result)):

| Run | Correctness | − RAG | Aggregation | Multi-hop | Fact | Context-full (aggregation) | Rounds / searches | End to end median (p95) | USD / 100 |
|---|---:|---|---:|---:|---:|---:|---|---|---:|
| `rag` | 0.92 | | 0.82 | 0.87 | 0.98 | 0.46 | — / 1 | 2.5 s (4.5) | 0.035 |
| `multi-query` | 0.91 | −0.01 [−0.04, +0.02] | 0.82 | 0.85 | 0.97 | 0.54 | — / 6 texts | 3.8 s (5.1) | 0.040 |
| `agent-3` | 0.93 | +0.01 [−0.03, +0.05] | 0.88 | 0.87 | 0.97 | 0.87 | 1.15 / 1.8 | 3.6 s (8.0) | 0.066 |
| **`agent-6`** | **0.96** | **+0.04 [+0.02, +0.07]** | 0.90 | 0.96 | 0.99 | 0.85 | 1.22 / 1.7 | 3.7 s (7.4) | 0.065 |

- **The gain comes from retrieval.** The agent found every evidence span of an aggregation question in 85% of the
  queries (`context-full`), RAG in 46%; over all types context-full +0.12 [+0.05, +0.21]. It writes one search per
  part (per character, per event) and limits it to the book.
- **Citation recall** +0.06 [0.00, +0.11]; faithfulness equal.
- **Behavior**: mostly one round with about two searches at the same time; a second round in 12–17% of queries; `read`
  0.1–0.2 times per query. The step limit hardly binds: 3% of `agent-3` queries hit it, none of `agent-6` (at most 4
  rounds). On dev `agent-3` was the better one (− RAG +0.03 [−0.01, +0.07], `agent-6` +0.02 [−0.01, +0.06]), so the
  3 / 6 difference is variance of the agent's choices, not an effect of the limit.
- **Cost**: 6.5k input tokens per query for the agent model (2.7× RAG, because the history is sent again each round;
  the provider cached 48% of it) plus 1.7 searches, each a rerank call: 1.9× the end-to-end cost of RAG.

**EXP-13**, test, all 89 questions × en/ru/sv ([answers test](../../evals/reports/2026-12-21_EXP-13_answers-test.md#conclusion)):

| Run | Correctness | Faithfulness | Citation recall | Refused unanswerable | Aggregation | Multi-hop | Paraphrase | Detail |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| `rag` | 0.92 [0.88, 0.95] | 0.97 | 0.86 | 0.96 | 0.82 | 0.87 | 0.85 | 0.94 |
| **`agent-6`** | **0.95 [0.91, 0.98]** | 0.98 | 0.90 | 0.93 | 0.90 | 0.94 | 0.90 | 0.91 |

`agent-6` − `rag`: correctness **+0.03 [0.00, +0.06]**, citation recall +0.04 [0.00, +0.08]; refused unanswerable
−0.04 [−0.19, +0.11] (inside the CI). On unanswerable questions the agent searches hardest before it refuses: 3.3
rounds and 5 searches. Answer-model cost per 100 queries: 0.014 (RAG) against 0.043, plus about 2.1 reranked searches
per question.

**Hypotheses.** Wins on multi-hop and aggregation: met. No help for `fact`: met. 3–5× latency: refuted, 1.5×, because
most questions need one round and the searches of a round run at the same time. H7: met.

## What failed and why

- **It stops before the list is complete.** Missed items: the giant spider of the road south, the Duchess among the
  Queen's victims. A check for completeness before answering is a follow-up.
- **It translates the question itself.** For ru/sv questions the agent writes English queries, and sometimes the
  translation is wrong: "белый котик" became "white kitten" (dev). Two Swedish answers came in English.
- **Multi-query is not decomposition.** Five LLM paraphrases of the whole question raised context recall a little
  (0.88 → 0.90) but not the answers. The agent searches for the parts.
- **Agent v1** wrote a line of text before a fenced JSON answer and answered some Swedish questions in English; the
  harness now takes the JSON out of such a reply and the prompt `agent.v2` fixes the language
  ([v1 dev report](../../evals/reports/2026-12-21_EXP-12_agent-v1-dev.md)).

## Decision

**The agent (`agent-6`) is the answer method of the recommended pipeline**
([ADR-0007](../adr/0007-recommended-pipeline.md), `evals/configs/recommended.json`). Single-shot RAG stays the research
baseline and the cheaper fallback: for fact questions the two are equal.

## Takeaways

- Use an agent loop for list, comparison and multi-part questions ("all the places where…"), not for simple facts.
- The agent's value is decomposition: one search per part, limited to the right document. Give it a good search tool
  (here, the reranked pipeline) rather than many tools.
- Write the loop yourself if you need to measure it: every model call and tool call in a trace, a step limit, a token
  budget, and errors returned to the model instead of thrown.
- Expect about 2× the cost and 1.5× the latency of RAG when searches run in parallel.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- ask "What did the Wizard give the Scarecrow, the Tin Woodman and the Lion?" -c evals/configs/exp-12/agent-6.json   # prints the trace
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-12/rag.json -c evals/configs/exp-12/agent-6.json -s dev -t aggregation -j claude-haiku
dotnet run --project src/DocSearch.Lab -- ask "Who is Toto?" -c evals/configs/recommended.json
```

Each `search` of the agent runs the reranker (~$0.0002 per call, in the usage table, not in "answer USD").

---

**Previous:** [11. Cross-lingual retrieval](11-cross-lingual.md) · **Next:** [13. The final combination](13-final-combination.md) ·
**See also:** [Spec 06 §6](../spec/06-answering.md#6-agentic-mode-exp-12) · [ADR-0007](../adr/0007-recommended-pipeline.md) ·
[I12 plan](../plan/iterations/I12-agentic.md) · [Findings](../research/findings.md)
