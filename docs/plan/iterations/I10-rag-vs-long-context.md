# I10 — RAG versus long context

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I10

| | |
|---|---|
| **Status** | done |
| **Depends on** | I08 |
| **Experiments** | [EXP-10](../../spec/08-research-plan.md#exp-10--rag-versus-long-context) |
| **Spec** | [06 §5](../../spec/06-answering.md#5-long-context-mode-baseline-for-exp-10) |
| **Requirements** | FR-A4 |

## Goal
A measured answer to "do we need RAG if the book fits into the context window?" in quality, latency and money.

## You will learn
Long-context models and their failure modes (lost in the middle); prompt caching economics; when retrieval is still the right tool.

## Tasks
- [x] Long-context mode: oracle chapter / whole book / all books, with paragraph ids in the text.
- [x] Prompt caching where the provider supports it; record cached vs uncached token prices.
- [x] Run EXP-10 on cloud models with 128k+ context on the test split (or a fixed subset if the cost is high; say so).
- [x] Write the comparison with a cost table per 100 questions.

## Out of scope
- Local long-context runs (8 GB VRAM).

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result
Session S11 (2026-12-21), one session. Only cheap models (the owner's budget: $10 of OpenRouter credit, DeepSeek V4.1
Flash level): DeepSeek V4.1 Flash (1M context) answered in every run and reranked, Claude Haiku 5.5 (the calibrated
judge) judged, Gemini embedded the queries. **About $2.2 spent** (OpenRouter's daily usage): the test run $1.95 (answers
and reranking $0.91, the judge $1.02), the smoke run $0.05, the latency probe $0.19.

**Built**
- Answer method `long-context` with `answer.scope` (`oracle-chapter`, `retrieved-chapter`, `book`, `all`;
  `LongContextAssembler`, `LongContextScopes`): whole chapters, one passage per chapter, every paragraph with its id,
  rendered by the same code as RAG passages and given to the same prompt (`answer.v1`). Chapters in reading order and
  contexts memoized per chapter set, so a book is always the same prompt prefix (the provider's cache) and is counted
  once. The oracle scopes take the book or the evidence from the golden question (`QuestionHint`); `lab ask` refuses
  them.
- The faithfulness judge of a `book` / `all` answer reads the chapters the answer cites (`AnswerPipeline.JudgeContext`),
  not 170k tokens.
- Cost with the provider's prompt cache: cached input tokens per answer (`StructuredResult`, `AnswerResult`,
  `AnswerOutcome.CachedInputTokens`), the run's `AnswerUsdWithProviderCache` next to the full-price `AnswerUsd` in the
  report.
- "Lost in the middle": `AnswerOutcome.EvidenceDepth` (where the evidence sits in a multi-chapter context, 0..1) and a
  report table of correctness by start / middle / end.
- Configs `evals/configs/exp-10/` (`rag` pins the baseline); a latency probe outside the lab
  ([tools/probes/long_context_latency.py](../../../tools/probes/long_context_latency.py)): streamed calls with and
  without a cacheable prefix, because the provider caches automatically and the lab does not stream. 9 new unit tests
  (337 → 346).

**Numbers** (test split, all 89 questions × en/ru/sv, no subset; details in [findings](../../research/findings.md),
[report](../../../evals/reports/2026-12-21_EXP-10_rag-vs-long-context-test.md),
[latency probe](../../../evals/reports/2026-12-21_EXP-10_latency-probe.md))

| Run | Context tokens | Correctness | − RAG | Refused unanswerable | Answer latency median (p95) | End to end median | USD / 100 full price | USD / 100 with provider cache |
|---|---:|---:|---|---:|---|---:|---:|---:|
| `rag` | 1,850 | 0.91 | | 0.96 | 1.1 s (2.0) | 2.8 s | 0.014 (end to end 0.035) | 0.013 |
| `long-oracle-chapter` | 5,353 | 0.93 | +0.02 [−0.02, +0.05] | 0.96 | 1.1 s (2.7) | 1.2 s | 0.027 | 0.020 |
| `long-retrieved-chapter` | 5,239 | 0.92 | +0.01 [−0.03, +0.04] | 0.96 | 1.1 s (3.3) | 2.7 s | 0.027 | 0.017 |
| `long-book` | 57,635 | 0.95 | +0.04 [+0.01, +0.06] | 0.96 | 1.1 s (1.9) | 1.1 s | 0.22 | 0.066 |
| `long-all` | 173,091 | 0.94 | +0.03 [0.00, +0.06] | 0.89 | 1.3 s (2.1) | 1.3 s | 0.64 | 0.18 |

Latencies with 6 queries at a time and every call made (`--cold`); 99–100% of the book input came from DeepSeek's
prompt cache. Without it (probe): time to first token 1.7 s (book) and 3.2 s (all books, max 10.7 s).

**Decisions**
- RAG stays the default; no spec default changed. The whole book is better (+0.04) and, with a warm provider cache,
  as fast and only 2× the end-to-end cost of RAG, but the `book` scope needs the book (taken from the golden set here;
  the router of EXP-05 misroutes 2% of test queries), the whole corpus refuses unanswerable questions worse, the cost
  grows with the corpus and with every cache miss, and nothing of it runs on the 8 GB laptop. `long-book` with a book
  router is a candidate for I13.
- The judge reads the cited chapters only: cheaper and within what a cheap judge reads reliably; an uncited true claim
  from another chapter counts as unsupported, as in RAG. Faithfulness stayed 0.98–1.00 in every run.
- One answer model: a second long-context family (GPT-6 Luna, Claude Haiku at $0.1 per M input, 3× DeepSeek) would
  cost ~$1.6 for the book scope alone and was left out (the owner's budget rule). Lost-in-the-middle results hold for
  DeepSeek V4.1 Flash only.
- No ADR: no default changed and no new package.

**Deviations from the plan**
- Added the `retrieved-chapter` scope (a realistic variant of the oracle chapter) and the latency probe; the oracle
  chapter of an unanswerable question (no evidence) is the chapter of the top retrieved chunk.
- No dev run beyond a 5-question smoke run: EXP-10 tunes nothing, so the conclusion is drawn on test directly.
- The "without caching" cost is the configured full price ($0.036 per M, the cheap end of OpenRouter's providers);
  uncached calls of the probe were billed $0.08–0.15 per M. The provider cache cannot be switched off, so cost without
  it is computed, not measured, in the main run.

**Follow-ups**
- I13: `long-book` with the LLM book router against the final RAG pipeline; pin a cheap caching provider
  (OpenRouter `provider.order`) so that cost per question is predictable.
- A second long-context model family when the budget allows (lost in the middle is model-specific).
- `answer.v1` lets the model say "the book does not tell" with `answerable: true` (2 of 3 unrefused unanswerable
  queries of `long-all`): a prompt or check fix belongs to I13.

---

**Previous:** [I09](I09-enrichment-query.md) · **Next:** [I11](I11-cross-lingual.md) ·
**See also:** [Journal: M3](../../journal/m3-answer-research.md) · [Guide: RAG versus long context](../../guide/10-long-context.md) · [Roadmap](../roadmap.md)
