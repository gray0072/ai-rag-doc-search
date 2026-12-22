# I13 — Final combination and write-up

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I13

| | |
|---|---|
| **Status** | done |
| **Depends on** | I09, I10, I11, I12 |
| **Experiments** | [EXP-13](../../spec/08-research-plan.md#exp-13--final-combination) |
| **Spec** | [08](../../spec/08-research-plan.md) |
| **Requirements** | — |

## Goal
A recommended pipeline with numbers, and a short write-up of what was learned and what transfers to documents at work.

## You will learn
Interactions between choices; summarizing research honestly (what is known, what is noise, what was not tested).

## Tasks
- [x] Small factorial of the top options (chunking × embedding × reranker × enrichment) on test.

Candidates from I10–I12 (findings): the whole book in context with a book router (`long-book`, EXP-10), `translate-to-en`
for ru/sv questions with a weaker embedding (EXP-11), the agent with `search` / `read` tools (`agent-6`, EXP-12: +0.04
on test, 1.9× the cost). Multi-query (EXP-09) gave no answer gain in EXP-12.
- [x] Recommended configuration as `evals/configs/recommended.json`.
- [x] Write-up `docs/research/summary.md`: decisions with numbers, cost table, open questions; update README.
- [x] Decide whether to start M5 (service) and which parts first.

## Design and hypotheses (written before the runs)

**Part A — retrieval factorial, 2⁴ = 16 configurations** (`evals/configs/exp-13/<chunking>-<embedding>-<enrichment>-<reranker>.json`,
every factor pinned in full):

| Factor | Level 1 (baseline) | Level 2 | Why level 2 |
|---|---|---|---|
| Chunking | `paragraph-pack` 256, 1 paragraph overlap | `paragraph-pack` 128, no overlap | runner-up of EXP-03 (equal at the budgets, worse at the top ranks) |
| Embedding | `gemini-embedding` | `qwen3-emb-8b`, no prefix (local) | equal to Gemini on test in EXP-04, the best local model |
| Enrichment | none | LLM chunk context (`chunk-context.v1`, DeepSeek) | the only enrichment with a positive point estimate on test (EXP-08) |
| Reranker | LLM listwise, DeepSeek, top 20 | none | the largest gain measured (EXP-06) |

Run all 16 on **dev** first and choose there; then the same 16 on **test**, to report main effects and two-way
interactions with 95% CIs (a small script over the report JSON: a factor's effect is the mean over questions of the
mean of its level-2 runs minus the mean of its level-1 runs, bootstrapped over questions). Metrics: recall@B2000 (main),
MRR, recall@10.

- **H1** The reranker is the largest effect, and it shrinks the differences of the other factors (with the reranker,
  chunking and embedding differences are smaller than without it).
- **H2** Enrichment has no main effect (as EXP-08), but helps the 128-token chunks more than the 256-token ones (a
  small chunk lacks the names and the scene that a context adds): a positive chunking × enrichment interaction.
- **H3** Qwen3-8B equals Gemini (inside the CI) with and without the reranker.
- **H4** With the reranker, `paragraph-pack` 128 catches up at the top ranks (the reranker picks among 20 small chunks).
- **H5** The recommended retrieval is the current baseline: no combination beats it by more than the CI on dev.

**Part B — answer methods on test, all question types** (`evals/configs/exp-13/answers/`): `rag` (the baseline),
`agent-6` (EXP-12), `routed-book` (new scope: an LLM book router names the book, the answer reads all of it; `book` of
EXP-10 took the book from the golden set). The judge is `claude-haiku`.

- **H6** `routed-book` ≈ `book` of EXP-10 (the router is right on 96–97% of queries), so it keeps the +0.03–0.04 over RAG.
- **H7** `agent-6` over all types: +0.02–0.04 over RAG, the gain only on `aggregation` and `multi-hop`; refusal of
  unanswerable questions not worse.

**Cost estimate** (configured prices; billing has been up to 1.5× the estimate): contexts of the 1,591 chunks of
`paragraph-pack` 128 ≈ $0.22 (930 chunks cost $0.13 in EXP-08); listwise reranking of new candidate lists ≈ $0.035 per
dev run and $0.055 per test run, about 6 new runs each ≈ $0.55; Gemini embeddings of the new chunk texts ≈ $0.01;
Qwen3 runs locally. Part B: `agent-6` on the ~105 test queries that EXP-12 did not run ≈ $0.07, `routed-book` mostly
cache hits (same prompt as `book` when the router is right), judge ≈ $0.15. Total ≈ $1.0 of the $2.84 left.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Result
Session S14 (2026-12-21), one session. Only cheap models (the owner's budget rule): DeepSeek V4.1 Flash wrote the chunk
contexts, reranked, routed and answered; Claude Haiku 5.5 judged; Gemini and local Qwen3-Embedding-8B (LM Studio)
embedded. **About $1.74 spent** (OpenRouter usage 17.16 → 18.91; estimate before the runs ≈ $1.0 at configured prices):
chunk contexts for `paragraph-pack` 128 $0.23, about 11 new rerank runs on dev and test ~$0.45 at configured prices,
the answer runs ~$0.25; billing was again above the configured prices. About $1.09 of credit is left.

**Built**
- Long-context scope `routed-book`: the configuration's LLM book router (`retrieval.books` with filter `router`) names
  the book, the answer reads the whole book; "all" or an invalid route reads all books. Unlike `book` it needs no
  golden question, so `lab ask` serves it. The route time is in the timings, a router problem in the problems; the
  report names the router. Spec [06 §5](../../spec/06-answering.md#5-long-context-mode-baseline-for-exp-10).
- `tools/eval/factorial.py` (Python standard library, no new package): main effects, conditional effects and two-way
  interactions of a 2^k factorial from a retrieval report JSON, with the lab's statistics (a question's languages
  averaged first, bootstrap CI over questions); appended to the factorial reports.
- Configs: `evals/configs/exp-13/` (16 factorial runs, every factor pinned), `exp-13/answers/` (`rag`, `agent-6`,
  `routed-book`) and `evals/configs/recommended.json`. 2 new unit tests (395 → 397).

**Numbers** (details in [findings](../../research/findings.md) and the reports:
[factorial dev](../../../evals/reports/2026-12-21_EXP-13_factorial-dev.md),
[factorial test](../../../evals/reports/2026-12-21_EXP-13_factorial-test.md),
[answers test](../../../evals/reports/2026-12-21_EXP-13_answers-test.md))

Retrieval, recall@B2000 / MRR, the baseline and the best alternatives:

| Run | dev | test | test − baseline recall@B2000 |
|---|---|---|---|
| `pp256-gemini-none-rerank` (baseline) | **0.94 / 0.91** | 0.90 / 0.87 | |
| `pp256-gemini-context-rerank` | 0.94 / 0.91 | **0.92** / 0.87 | +0.02 [−0.02, +0.06] |
| `pp256-qwen3-none-rerank` (local embedding) | 0.89 / 0.89 | 0.90 / 0.88 | 0.00 [−0.05, +0.04] |
| `pp256-qwen3-context-rerank` | 0.92 / 0.90 | 0.91 / **0.89** | +0.01 [−0.03, +0.05] |
| `pp128-gemini-context-rerank` | 0.91 / 0.85 | 0.92 / 0.88 | +0.01 [−0.03, +0.06] |
| `pp256-gemini-none-dense` (no reranker) | 0.90 / 0.71 | 0.82 / 0.71 | −0.08 [−0.13, −0.04] |

Main effects on test (recall@B2000 / MRR): reranker +0.03 / +0.21, enrichment +0.02 / +0.01, chunking 128 +0.01 /
−0.03, Qwen3 −0.01 / −0.01. Interaction reranker × chunking +0.06 on dev and test.

Answers on test, all 89 questions × en/ru/sv:

| Run | Correctness | − RAG | Aggregation | Multi-hop | Refused unanswerable | Answer USD / 100 |
|---|---:|---|---:|---:|---:|---:|
| `rag` | 0.92 | | 0.82 | 0.87 | 0.96 | 0.014 |
| `agent-6` | **0.95** | +0.03 [0.00, +0.06] | 0.90 | 0.94 | 0.93 | 0.043 + 2.1 searches |
| `routed-book` | 0.93 | +0.01 [−0.02, +0.05] | 0.90 | 0.89 | 0.96 | 0.071 (cache) / 0.23 |

Hypotheses: H1 met for MRR; H2 not confirmed (the dev interactions did not replicate on test); H3 met on test only;
H4 refuted (the reranker gives 128-token chunks nothing at B2000: ~20 fit); H5 met; H6 refuted (wrong routes, 3%, all
fail); H7 met.

**Decisions**
- Recommended pipeline: the baseline retrieval with agent answers, `evals/configs/recommended.json`
  ([ADR-0007](../../adr/0007-recommended-pipeline.md)). `baseline.json` stays single-shot RAG (the research baseline
  and the cheaper fallback); no default of the baseline changed.
- Long context only when the document is known: an LLM router's wrong book loses the answer.
- M5: recommended to start, in this order: API with pgvector and streaming agent answers, incremental re-indexing,
  OpenTelemetry of AI calls, chat UI with citations, access rights per document, evaluation in CI
  ([summary](../../research/summary.md#next-m5-the-service)). The owner decides when.

**Deviations from the plan**
- The factorial ran on dev first (choice) and then on test (conclusion), not on test only, to follow "tune on dev".
- `translate-to-en` was not in the final combination: with Gemini it changed no answers (EXP-11); it matters only for
  a weak local embedding. Multi-query was dropped too (no answer gain in EXP-12).
- The answer runs were warm (cached answers of EXP-10/12 reused); latency is quoted from the cold runs of EXP-10/12.

**Follow-ups**
- Real documents of work: re-check hybrid search and section-title headers (codes and clause ids), and long context
  with a user-chosen document.
- Agent: a completeness check of lists before answering; give it the glossary's English names for ru/sv questions.
- A rerank depth larger than the budget holds for small chunks (e.g. 128-token chunks with a 40-deep rerank).

---

**Previous:** [I12](I12-agentic.md) · **Next:** [I14](I14-service-skeleton-search-api.md) ·
**See also:** [Journal: M4](../../journal/m4-beyond-the-basics.md) · [ADR-0007](../../adr/0007-recommended-pipeline.md) · [Guide: the final combination](../../guide/13-final-combination.md) · [Research summary](../../research/summary.md) · [Roadmap](../roadmap.md)
