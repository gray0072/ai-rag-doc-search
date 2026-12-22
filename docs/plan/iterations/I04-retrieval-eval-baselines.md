# I04 — Retrieval evaluation runner and baselines

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I04

| | |
|---|---|
| **Status** | done |
| **Depends on** | I03 |
| **Experiments** | [EXP-01](../../spec/08-research-plan.md#exp-01--baselines-and-sanity) |
| **Spec** | [04 §1, §5](../../spec/04-chunking.md), [05 §1–3](../../spec/05-retrieval.md), [07 §2–7](../../spec/07-evaluation.md) |
| **Requirements** | FR-I1, FR-I2, FR-I5, FR-R1 (dense, keyword), FR-R3, FR-R4, FR-E2, FR-E4, FR-E5, NFR-1, NFR-2, NFR-4 |

## Goal
`lab eval retrieval` scores any index configuration against the golden set with confidence intervals, and the first
baselines are measured.

## You will learn
Retrieval metrics that are fair across chunkings (recall at a token budget); bootstrap confidence intervals; reading
failures instead of averages.

## Tasks
- [x] Pipeline configuration files with `base` and `--set` overrides ([02 §4](../../spec/02-architecture.md#4-configuration)).
- [x] Chunk model with paragraph ids and spans; the `fixed` strategy (size, overlap) as the first `IChunker`.
- [x] In-memory dense index (exact cosine, `TensorPrimitives`) over the cached embeddings; `lab index build`, `lab search`.
- [x] Simple BM25 over English tokens with a stemmer (library or own; I07 revisits it).
- [x] Evidence span resolution and chunk coverage ([07 §3](../../spec/07-evaluation.md#3-matching-chunks-to-evidence)).
- [x] Metrics: recall@k, full@k, recall@B, MRR, tokens@k, evidence density; per language, type, book.
- [x] Bootstrap CIs and paired comparison; `lab eval diff`.
- [x] Report writer (Markdown + JSON) as in [07 §7](../../spec/07-evaluation.md#7-reports); `evals/README.md` with commands.
- [x] Run EXP-01: random, BM25, dense `fixed-512` EmbeddingGemma, oracle; closed-book answers on a sample of 30 questions
      (a minimal answer call; the real answerer comes in I08).
- [x] Write the EXP-01 report and the first rows of [findings](../../research/findings.md).

## Acceptance criteria
- [x] A retrieval evaluation of one configuration over all 450 queries finishes in under a minute with a warm cache.
- [x] The oracle configuration scores recall 1.0 (harness check); random scores near zero.
- [x] EXP-01 report committed; findings updated.

## Result

Done in one session (S05). `lab eval retrieval` scores any configuration against the golden set with 95% CIs, and
EXP-01 is measured: [test report](../../../evals/reports/2026-12-10_EXP-01_baselines-test.md),
[dev report](../../../evals/reports/2026-12-10_EXP-01_baselines-dev.md), closed-book sheets
([deepseek-flash](../../../evals/reports/2026-12-10_EXP-01_closed-book-deepseek-flash.md),
[gemma-e4b](../../../evals/reports/2026-12-10_EXP-01_closed-book-gemma-e4b.md)), five rows in
[findings](../../research/findings.md). How to use it: [evals/README.md](../../../evals/README.md).

**What was built**
- **Core/Chunking**: `Chunk` (id `oz/en/c02#003`, edition, chapter, character span in the normalized text, tokens,
  paragraph ids it overlaps), `IChunker`, `FixedTokenChunker` (windows of `size` tokens every `size − overlap` tokens
  over the chapter text including its heading, cut at token starts of `o200k_base`, never across a chapter; new
  `ITokenCounter.GetTokenStarts`).
- **Core/Retrieval**: `IRetriever` (query → ranked hits + per-stage timings), `DenseIndex` (vectors normalized once
  into one matrix, exact cosine with `TensorPrimitives.Dot`), `DenseRetriever` over an `IQueryEncoder` (Core knows no
  provider; the lab adapts `TextEmbedder`), `Bm25Retriever` (Okapi BM25, Lucene idf, `EnglishAnalyzer`: Lucene's 33
  stop words, possessives, own port of the Porter stemmer), `RandomRetriever` (seeded by query id).
- **Core/Evaluation**: `EvidenceSpan` and the 50% coverage rule, `EvidenceSpans` (from the validator's resolved
  quotes), `RetrievalMetrics` (recall@k, full@k, recall@B, MRR, tokens@k, density@B2000), `RetrievalEvaluator`,
  `OracleRetriever`, `Bootstrap` (percentile, 1000 resamples, fixed seed; paired difference with verdict),
  `Outcomes` (question = bootstrap unit: its languages are averaged first).
- **Lab**: `PipelineConfig` + `PipelineConfigLoader` (`base`, `--set`, strict keys, validation; overrides are appended
  to the run name), `IndexBuilder`, commands `index build`, `search`, `eval retrieval` (prints the main table; with
  `-e` writes `evals/reports/<date>_<EXP>_<label>.md|.json`; runs on test are logged in `reports/test-runs.md`),
  `eval diff` (paired b − a per metric and per language, largest per-question losses and gains), `eval closed-book`
  (prompt `closed-book.v1`, sample by id hash, a sheet with an empty grade column). Report writer: header (date,
  commit, dataset version and hash, split), configurations with build and query time, main table with CIs and the best
  candidate in bold (random and oracle excluded), all metrics, paired comparison with the baseline, per language
  (all headline metrics), per type (recall@10, full@10, and per language), per book, failures (10 worst questions of
  the baseline with their top-3 chunks; 10 largest losses of each other candidate), cost, effective configurations.
- **Configs**: `evals/configs/baseline.json` and `exp-01/{random,bm25,dense,oracle}.json`.
- **Tests**: 100 new (229 in all): stemmer (the paper's examples), analyzer, token starts, fixed chunker on the real
  Oz text (chapter bounds, no gaps, spans, paragraphs, overlap, determinism), dense/BM25/random retrievers, coverage
  and every metric, bootstrap and paired verdicts, **the oracle at recall 1.0 over the committed golden set at
  128 / 512 / 1024+200 tokens and random near 0**, config loader (base, `--set`, strictness, cycles, every committed
  config loads), and every new lab command against `FakeOpenAIProvider` (report files, test-run log, diff, index
  build reuses cached embeddings, closed-book sheet).

**EXP-01 numbers** (test split, 80 answerable questions × en/ru/sv; mean [95% CI])

| Run | recall@5 | recall@10 | full@10 | recall@B2000 | MRR | tokens@10 |
|---|---|---|---|---|---|---:|
| random | 0.01 [0.00, 0.03] | 0.03 [0.01, 0.05] | 0.03 | 0.01 | 0.02 | 4,749 |
| bm25 | 0.28 [0.24, 0.32] | 0.32 [0.28, 0.36] | 0.30 | 0.27 | 0.23 | 2,864 |
| dense (baseline) | 0.67 [0.59, 0.75] | 0.76 [0.68, 0.83] | 0.71 | 0.59 | 0.53 | 4,757 |
| oracle | 1.00 | 1.00 | 1.00 | 1.00 | 1.00 | 626 |

English only: dense recall@5 0.73, bm25 0.72 (paired recall@10 difference −0.02 [−0.10, +0.05]: no difference).
Dense recall@10 per language: en 0.82, ru 0.79, sv 0.67; BM25: en 0.80, ru 0.00, sv 0.16. Closed-book (30 English
test questions, graded by the agent): deepseek-flash 43% [27%, 61%] correct and complete, gemma-e4b 13% [5%, 30%].
Hypotheses: dense 0.6–0.7 recall@5 on English — met (0.73); BM25 far behind on paraphrases — **not** seen on English;
closed-book ≥ 60% — refuted.

**Acceptance**: a warm evaluation of one configuration over all 450 queries took 8.5 s (dense; the cold build with
312 chunks embedded took 8.4 s, a cold query ≈ 20 ms); the oracle scores recall 1.0 (unit test over the committed set)
and random 0.01–0.03; reports committed and findings updated.

**Deviations and decisions**
- **Closed-book**: two models instead of one (the local default answer model and a cloud model, now that the
  OpenRouter key is set), and graded by the agent with the 0/1/2 scale of spec 07 §5, because the judge is calibrated
  only in I08. The answers are in the chat cache, so the I08 judge can re-score them.
- **recall@B** stops at the first chunk that does not fit (spec 07 §4 now says so). With fixed-512 the budgets
  500 / 1000 / 2000 / 4000 hold 0 / 1 / 3 / 7 chunks; recall@B500 is 0.05 for dense (the chunks of 34–499 tokens at
  chapter ends). This is the honest cost of big chunks, and what I05 compares.
- **Fixed windows include the chapter heading** in the first chunk of a chapter (the chapter text from its heading).
- **Report files**: `<date>_EXP-01_<label>` with the split in the label (`baselines-test`, `baselines-dev`); the JSON
  is compact with metrics rounded to 4 decimals (630 KB for 4 runs × 267 queries).
- **Configuration keys** exist from the iteration that implements them; `headers` accepts only `none` until I09,
  chunking only `fixed` until I05 (spec 02 §4 updated).
- **BM25**: own implementation (Porter 1980 port, Lucene stop words and idf) instead of a library: ~300 lines, no
  dependency, deterministic; I07 decides about Snowball and Russian/Swedish stemming (spec 05 §3 updated).
- **New package** `System.Numerics.Tensors` 10.0.13 in Core: `TensorPrimitives` for the exact cosine scan (spec 02 §2);
  the version Microsoft.Extensions.AI already brought into the AI project.
- **OpenRouter key**: copied from FilmSearch's user secrets into the lab's (`AI:Providers:openrouter:ApiKey`); the
  `deepseek-flash` profile works (models.md updated).
- The test split was run three times with the same four configurations while the report layout was finished
  (`test-runs.md` shows it); no parameter was chosen.
- I03's owner review is still open: the golden set is v1 with `reviewed: false`. If the owner changes questions, the
  dataset version goes up and EXP-01 should be re-run (seconds with a warm cache).

**Follow-ups**
- I05: chunk boundaries (alice-010 lost because the evidence ends one chunk early) and multi-span aggregation
  (dense full@10 0.46) are the main failures of fixed-512.
- I06 / I11: Swedish is the weak language of EmbeddingGemma (recall@B2000 sv 0.42 vs en 0.71).
- I07: BM25 equals dense on English and adds nothing for ru/sv without query translation: hybrid should be measured
  per language, and `translate-to-en` (EXP-11) may be what makes it pay.
- I08: re-score the closed-book answers with the calibrated judge; the owner may re-grade the sheets.

Session: S05.

---

**Previous:** [I03](I03-golden-set.md) · **Next:** [I05](I05-chunking-study.md) ·
**See also:** [Journal: M2](../../journal/m2-retrieval-research.md) · [Spec 07: evaluation](../../spec/07-evaluation.md) · [Guide: the evaluation method](../../guide/02-evaluation-method.md) · [Guide: hybrid search](../../guide/05-hybrid-search-and-routing.md) · [Roadmap](../roadmap.md)
