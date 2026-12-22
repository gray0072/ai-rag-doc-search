# M3 — Answer research

> [Docs](../README.md) › [Journal](README.md) › M3 Answer research

**Plan:** grounded answers with paragraph citations and refusals, an answer judge calibrated on hand labels, then
three studies: chunk enrichment, query transformations, and RAG against the whole book in the context window.
**Fact:** done in three sessions on three days (S09 on 2026-12-11, S10 on 2026-12-15, S11 on 2026-12-21). One default
was set (the answer model and its context); enrichment, query transformations and long context were measured and not
adopted.

| Iteration | Planned sessions | Fact | Commit | Key number (test) |
|---|---|---|---|---|
| [I08 Grounded answers and answer evaluation](#i08--grounded-answers-and-answer-evaluation) | 2 | S09 | [`04b3fe6`](https://github.com/gray0072/ai-rag-doc-search/commit/04b3fe6) | Correctness 0.90 with RAG vs 0.59 closed-book |
| [I09 Enrichment and query transformations](#i09--enrichment-and-query-transformations) | 1–2 | S10 | [`31b2fd9`](https://github.com/gray0072/ai-rag-doc-search/commit/31b2fd9) | No enrichment changes retrieval (±0.02 on dev) |
| [I10 RAG versus long context](#i10--rag-versus-long-context) | 1 | S11 | [`3ed22c9`](https://github.com/gray0072/ai-rag-doc-search/commit/3ed22c9) | Whole book +0.04 correctness at 2× the end-to-end cost (warm cache) |

---

## I08 — Grounded answers and answer evaluation

[Plan](../plan/iterations/I08-grounded-answers.md) · [Session S09](../prompts/sessions/2026-12-11_S09_grounded-answers.md) ·
Commit [`04b3fe6`](https://github.com/gray0072/ai-rag-doc-search/commit/04b3fe6) ·
Reports: [judge agreement](../../evals/reports/2026-12-11_EXP-07_judge-agreement.md),
[cloud models](../../evals/reports/2026-12-11_EXP-07_cloud-models-dev.md),
[local models](../../evals/reports/2026-12-11_EXP-07_local-models-dev.md),
[context](../../evals/reports/2026-12-11_EXP-07_context-dev.md), [test](../../evals/reports/2026-12-11_EXP-07_final-test.md)

**Planned:** `lab ask` answers with citations and refusals, `lab eval answers` scores answers with a calibrated judge,
and the answer model and context budget are chosen.

**Built:** a context assembler (top chunks in rank order within a token budget, paragraph ids in the text), citation
checks (valid, hallucinated and missing ids, quotes, refusals), a language detector, answer metrics (correctness,
faithfulness, citation precision and recall, refusals, language); prompts `answer.v1`, `judge-correctness.v1`,
`judge-faithfulness.v1`; commands `ask`, `eval answers`, `eval labels`, `eval judge-agreement` (Cohen's kappa);
`ExtraBody` provider fields in chat profiles.

**Deviations:**
- **The 40 calibration answers were labeled by the agent, not the owner**, to finish in one session. The labeler is a
  Claude model and the judge is Claude Haiku, so their errors may be correlated: the DeepSeek judge was run on the
  model comparison as a check (same ranking, correctness within 0.02).
- **The judge is Claude Haiku**, not a "strong" model: Sonnet agrees only a little better at 20× the price.
- A 4000-token context did not beat 2000 on test (+0.01, inside the CI), so the default stays 2000 (k = 10).
- The context variants (30 questions) and the local models (20 questions) were judged on fixed samples to save credit.

| Problem | Cause | Solution |
|---|---|---|
| JSON answers of Claude Haiku were cut off (12 fallbacks in 183) | OpenRouter's Claude models think by default, and the reasoning tokens count against the output limit | `ExtraBody` sends `"reasoning": {"effort": "none"}` (part of the cache key) |
| Three dev runs were judged by Sonnet; OpenRouter answered 402 | The judge default was changed in the source while an older binary ran; three runs in parallel exceeded the credit | About $2.5 spent on unused verdicts; about $0.1 of the $10 credit left at the end |
| Parallel structured calls threw | Schema creation on first use mutated shared JSON options | Options read-only with the resolver set up front |
| Gemma 4 E4B cited ids not in the passages (28 in 60 answers) | A small local model | Not usable as answer model without a stricter prompt |

**Numbers** (test, 89 questions × en/ru/sv, judge Claude Haiku): DeepSeek V4.1 Flash with 2000 tokens correctness 0.90
[0.85, 0.94], faithfulness 0.99, citation recall 0.86, refused unanswerable 0.96, 1.2 s, $0.014 per 100 queries;
closed-book 0.59 [0.50, 0.67]; local Gemma 4 12B QAT 0.90 [0.86, 0.94] at 14.9 s. Judge agreement on 40 labels
(correctness kappa): Sonnet 0.89, Haiku 0.84, DeepSeek 0.77, Luna 0.61. Tests: 27 new, 320 in all.

**Follow-ups:** the owner relabels the calibration set; `answer.v2` for refusals that say "passages" in Russian and
Swedish; top up the OpenRouter key before I09.

## I09 — Enrichment and query transformations

[Plan](../plan/iterations/I09-enrichment-query.md) · [Session S10](../prompts/sessions/2026-12-15_S10_enrichment-query.md) ·
Commit [`31b2fd9`](https://github.com/gray0072/ai-rag-doc-search/commit/31b2fd9) ·
Reports: EXP-08 [dev](../../evals/reports/2026-12-15_EXP-08_enrichment-dev.md) / [test](../../evals/reports/2026-12-15_EXP-08_enrichment-test.md),
[neighbors](../../evals/reports/2026-12-15_EXP-08_neighbors-dev.md); EXP-09 [dev](../../evals/reports/2026-12-15_EXP-09_query-dev.md) /
[test](../../evals/reports/2026-12-15_EXP-09_query-test.md)

**Planned:** know whether chunk headers, LLM-written chunk contexts (contextual retrieval) and query transformations
pay off.

**Built:** enrichment as an index prefix of a chunk (embedded and scored by BM25, never shown to the answer model):
`book-chapter` headers and LLM chunk contexts written chapter first, so the provider's prompt cache serves the chapter;
query transformations `rewrite`, `multi-query`, `hyde`, `step-back` fused with RRF; `answer.neighbors`; provider-side
prompt caching counted and priced in the reports.

**Deviations:**
- `neighbors` is an answer option, not an index option, and was measured on answers only.
- The local context writer ran on *Alice* only: with no gain from the cloud writer's contexts, a full local build was
  not worth 20 minutes.
- `multi-query` 5 was better on test only; it is not adopted on test evidence alone (tune on dev) and became a
  candidate for I13.

| Problem | Cause | Solution |
|---|---|---|
| Chunk contexts lowered aggregation full@10 (0.57 → 0.43 on dev) | Contexts make the chunks of one scene alike, and they crowd the top 10 | Not adopted |
| Step-back made dense retrieval worse | A general question finds the episode, not the detail | Not adopted |
| Small gains could not show on dev | Dev is near its ceiling with the reranker (recall@B2000 0.94, MRR 0.91 on 55 questions) | Candidates re-checked in I13; golden set v2 could add harder questions |
| Transformations of ru/sv questions also translate | They write English, the language of the index | Per-language rows separate the effects; led to `translate-to-en` in I11 |

**Numbers:** enrichment − none on dev within ±0.02 recall@B2000; on test with the reranker `llm-context` +0.01 [−0.03,
+0.06]. On test `multi-query` 5 with the reranker: recall@B2000 +0.04 [+0.01, +0.08], MRR +0.07 [+0.03, +0.11]; each
transformation adds 1–3 s per query. 930 contexts cost $0.13 with DeepSeek (68% of the input from its prompt cache).
Session spend about $1.3, cheap models only. Tests: 17 new, 337 in all.

**Follow-ups:** `translate-to-en` in I11; `multi-query` 5 re-checked in I13.

## I10 — RAG versus long context

[Plan](../plan/iterations/I10-rag-vs-long-context.md) · [Session S11](../prompts/sessions/2026-12-21_S11_rag-vs-long-context.md) ·
Commit [`3ed22c9`](https://github.com/gray0072/ai-rag-doc-search/commit/3ed22c9) ·
Reports: [test](../../evals/reports/2026-12-21_EXP-10_rag-vs-long-context-test.md),
[latency probe](../../evals/reports/2026-12-21_EXP-10_latency-probe.md)

**Planned:** a measured answer to "do we need RAG if the book fits into the context window?" in quality, latency and
money.

**Built:** answer method `long-context` with scopes `oracle-chapter`, `retrieved-chapter`, `book`, `all`: whole
chapters with paragraph ids, rendered as RAG passages and given to the same prompt, in reading order so a book is
always the same prompt prefix for the provider's cache; cached input tokens per answer in the cost; correctness by the
position of the evidence ("lost in the middle"); a latency probe outside the lab.

**Deviations:**
- Added the `retrieved-chapter` scope (a realistic variant of the oracle chapter) and the latency probe.
- No dev run beyond a 5-question smoke run: EXP-10 tunes nothing, so it concludes on test directly.
- One answer model only (DeepSeek): a second family would have cost ~$1.6 for the book scope alone (the owner's
  budget rule).

| Problem | Cause | Solution |
|---|---|---|
| The faithfulness judge would read 170k tokens per answer | Whole-book contexts | The judge reads the chapters the answer cites |
| Cost without the provider cache cannot be measured | The provider caches automatically | Computed at the configured price; a separate probe measured uncached calls ($0.08–0.15 per M billed vs $0.036 configured) |
| All-books answers said "the book does not tell" with `answerable: true` | `answer.v1` allows it | A prompt or check fix for I13 |

**Numbers** (test, 89 questions × en/ru/sv): RAG correctness 0.91; whole book 0.95 (+0.04 [+0.01, +0.06]); all three
books 0.94 but refused unanswerable 0.89 vs 0.96. With DeepSeek's prompt cache (99–100% hits) a whole-book answer took
1.1 s and $0.066 per 100 queries, against $0.22 at full price; RAG end to end $0.035. No lost-in-the-middle effect.
Session spend about $2.2. Tests: 9 new, 346 in all.

**Follow-ups:** `long-book` with an LLM book router in I13; pin a cheap caching provider for predictable cost.

---

**Previous:** [M2 Retrieval research](m2-retrieval-research.md) · **Next:** [M4 Beyond the basics](m4-beyond-the-basics.md) ·
**See also:** [Guide ch. 7 Grounded answers](../guide/07-grounded-answers.md) · [ch. 8 Enrichment](../guide/08-enrichment.md) ·
[ch. 9 Query transformations](../guide/09-query-transformations.md) · [ch. 10 Long context](../guide/10-long-context.md) ·
[Findings](../research/findings.md)
