# I12 — Agentic multi-hop retrieval

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I12

| | |
|---|---|
| **Status** | done |
| **Depends on** | I09 |
| **Experiments** | [EXP-12](../../spec/08-research-plan.md#exp-12--multi-hop-and-agentic-retrieval) |
| **Spec** | [06 §6](../../spec/06-answering.md#6-agentic-mode-exp-12) |
| **Requirements** | FR-A1 |

## Goal
Know whether an agent with search tools beats single-shot retrieval on aggregation and multi-hop questions, and at what cost.

## You will learn
Tool calling for retrieval; step limits and stopping; measuring agents (steps, tokens, latency) next to quality.

## Tasks
- [x] Tools `search(query, book?)` and `read(paragraph id, n)`; agent loop with a step limit (own loop, as FilmSearch ADR-0006).
- [x] Run EXP-12 on `aggregation` and `multi-hop` questions plus a `fact` control group.
- [x] Trace of every step in the JSON report.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result
Session S13 (2026-12-21), one session. Only cheap models (the owner's budget rule): DeepSeek V4.1 Flash drove the
agent, wrote the multi-query texts, reranked and answered; Claude Haiku 5.5 judged; Gemini embedded the queries.
**About $2.06 spent** (OpenRouter usage 15.08 → 17.14): two dev runs ~$0.65, the test run ~$1.15 (billed more than the
lab's estimate at configured prices, ~$0.75), smoke questions a few cents. About $2.86 of credit is left.

**Built**
- Answer method `agent` (`answer.steps`, default 6; `answer.contextBudget` per search, default 2000; prompt `agent.v2`):
  our own loop over `IChatClient` (`AgentAnswerer`, as FilmSearch ADR-0006), tools `search(query, book?)` (the
  configuration's retrieval pipeline, reranker included) and `read(id, n)`. Up to 4 tool calls per round, searches at
  the same time; a reply without tools is the answer (JSON parsed from the reply, `JsonPart`), after the limit or an
  invalid reply the answer is asked for without tools with the JSON Schema. Invalid arguments, unknown tools and extra
  calls become error results the model reads. Spec: [06 §6](../../spec/06-answering.md#6-agentic-mode-exp-12).
- `AgentContext` (Core): what the tools showed, rendered as RAG passages with paragraph ids, never repeated ("3 more
  matches were shown before"); everything shown is the answer's context, so citation checks, the judge and the metrics
  work as for RAG.
- Trace in the report (`AnswerOutcome.Agent`): every model call (tokens, time, text) and tool call (arguments, new
  passages, tokens, time, error); the report has an "Agent" section (rounds, searches, reads, errors, limit hits,
  tokens, time, per type) and shows the tool calls next to failed answers. `lab ask` prints the trace.
- Metric `context-full` (every evidence span in the passages) next to `context-recall`, with a per-type table.
- The chat cache also caches calls with tools (tool declarations and tool mode in the key; keys of calls without tools
  unchanged, so the old cache stays valid): a re-run with another judge replays the agent.
- Configs `evals/configs/exp-12/` (`rag` pins the EXP-10 pipeline, `multi-query`, `agent-3`, `agent-6`). The fake
  OpenAI provider of the tests returns scripted tool calls. 16 new unit tests (379 → 395).

**Numbers** (test split, the 54 `aggregation`, `multi-hop` and `fact` questions × en/ru/sv, every call made; details in
[findings](../../research/findings.md), [test report](../../../evals/reports/2026-12-21_EXP-12_agent-test.md),
[dev report](../../../evals/reports/2026-12-21_EXP-12_agent-dev.md))

| Run | Correctness | − RAG | Aggregation | Multi-hop | Fact | Context-full (aggregation) | Rounds / searches | End to end median (p95) | USD / 100 end to end |
|---|---:|---|---:|---:|---:|---:|---|---|---:|
| `rag` | 0.92 | | 0.82 | 0.87 | 0.98 | 0.46 | — / 1 | 2.5 s (4.5) | 0.035 |
| `multi-query` | 0.91 | −0.01 [−0.04, +0.02] | 0.82 | 0.85 | 0.97 | 0.54 | — / 6 texts | 3.8 s (5.1) | 0.040 |
| `agent-3` | 0.93 | +0.01 [−0.03, +0.05] | 0.88 | 0.87 | 0.97 | 0.87 | 1.15 / 1.8 | 3.6 s (8.0) | 0.066 |
| `agent-6` | 0.96 | +0.04 [+0.02, +0.07] | 0.90 | 0.96 | 0.99 | 0.85 | 1.22 / 1.7 | 3.7 s (7.4) | 0.065 |

USD at the configured prices: answer model, reranking and query texts (DeepSeek), embeddings; the judge excluded.

**Decisions**
- No default changed: the agent is the best answer method measured (test +0.04, dev +0.02 inside the CI) and the
  first candidate for I13, where it is combined with the other candidates; the baseline stays single-shot RAG until
  then. Spec 06 §6 describes the mode.
- Our own loop, no agent framework (as FilmSearch ADR-0006): the loop is ~150 lines, and the trace, the limits and the
  cache are ours to measure. No ADR: no default and no package changed.
- Step limit 6 over 3: the limit hardly binds (3% / 0% of queries), and the 3 / 6 order flips between dev and test.
- Prompt `agent.v2` (dev): answer in the language of the question after English searches; no text around the JSON.

**Deviations from the plan**
- Added `multi-query` (EXP-09's best query transformation) as the research plan's "multi-query" arm, and the
  `context-full` metric for "full@B-like coverage of all evidence".
- A first dev run with `agent.v1` showed retries (text before a fenced JSON answer) and Swedish answers in English;
  fixed in the harness and the prompt, the dev run repeated ([v1 report](../../../evals/reports/2026-12-21_EXP-12_agent-v1-dev.md)).
- `cross-book` questions (3 dev, 4 test) were left out, as the plan's types say.

**Follow-ups**
- I13: `agent-6` against and with the other candidates; a prompt that checks a list for completeness before answering
  (the main remaining aggregation failure).
- An agent with a cheaper search (no reranker, or a smaller top) to cut the 1.7 rerank calls per question.
- ru/sv questions: give the agent the English names of the glossary, or translate the question first
  (`translate-to-en`, EXP-11), to avoid wrong query translations.

---

**Previous:** [I11](I11-cross-lingual.md) · **Next:** [I13](I13-final.md) ·
**See also:** [Journal: M4](../../journal/m4-beyond-the-basics.md) · [Guide: agents](../../guide/12-agents.md) · [Roadmap](../roadmap.md)
