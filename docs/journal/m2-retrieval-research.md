# M2 — Retrieval research

> [Docs](../README.md) › [Journal](README.md) › M2 Retrieval research

**Plan:** an evaluation runner with confidence intervals, then one study per retrieval decision: chunking, embedding
model, hybrid search, book routing and rerankers. **Fact:** done on 2026-12-10 and 2026-12-11 in four sessions
(S05–S08), one per iteration. Three defaults changed on evidence (chunking, embedding, reranker); hybrid search and
book routing were measured and not adopted.

| Iteration | Planned sessions | Fact | Commit | Key number (test) |
|---|---|---|---|---|
| [I04 Retrieval evaluation runner and baselines](#i04--retrieval-evaluation-runner-and-baselines) | 1–2 | S05 | [`35f7a14`](https://github.com/gray0072/ai-rag-doc-search/commit/35f7a14) | Dense recall@10 0.76, BM25 0.32, random 0.03, oracle 1.00 |
| [I05 Chunking study](#i05--chunking-study) | 2 | S06 | [`2e2873d`](https://github.com/gray0072/ai-rag-doc-search/commit/2e2873d) | recall@B2000 0.59 → 0.71 with `paragraph-pack` 256 |
| [I06 Embedding model study](#i06--embedding-model-study) | 1–2 | S07 | [`7488af1`](https://github.com/gray0072/ai-rag-doc-search/commit/7488af1) | recall@B2000 0.71 → 0.82 with Gemini embedding |
| [I07 Hybrid search, book routing, rerankers](#i07--hybrid-search-book-routing-rerankers) | 2 | S08 | [`88d2470`](https://github.com/gray0072/ai-rag-doc-search/commit/88d2470) | recall@B2000 0.82 → 0.91, MRR 0.71 → 0.86 with an LLM reranker |

```mermaid
flowchart LR
    Q[Question<br/>en / ru / sv] --> E[Gemini query embedding]
    E --> D[Dense search<br/>paragraph-pack 256 chunks]
    D --> R[LLM listwise rerank<br/>DeepSeek, top 20]
    R --> K[Top 10 passages<br/>2000-token budget]
```

The retrieval at the end of M2. Each box was a measured choice; the boxes that are not there (BM25, fusion, a book
router, a cross-encoder) lost.

---

## I04 — Retrieval evaluation runner and baselines

[Plan](../plan/iterations/I04-retrieval-eval-baselines.md) · [Session S05](../prompts/sessions/2026-12-10_S05_retrieval-eval-baselines.md) ·
Commit [`35f7a14`](https://github.com/gray0072/ai-rag-doc-search/commit/35f7a14) ·
Reports: [test](../../evals/reports/2026-12-10_EXP-01_baselines-test.md), [dev](../../evals/reports/2026-12-10_EXP-01_baselines-dev.md),
closed-book [deepseek-flash](../../evals/reports/2026-12-10_EXP-01_closed-book-deepseek-flash.md) and
[gemma-e4b](../../evals/reports/2026-12-10_EXP-01_closed-book-gemma-e4b.md)

**Planned:** `lab eval retrieval` scores any index configuration against the golden set with confidence intervals; the
first baselines (EXP-01) are measured.

**Built:** a chunk model and the `fixed` chunker; dense retrieval with an exact cosine scan, an own BM25 (Porter
stemmer, Lucene stop words and idf), random and oracle retrievers; metrics recall@k, full@k, recall@B (recall within a
token budget), MRR, tokens@k; bootstrap confidence intervals with the question as the unit; strict pipeline
configuration files with a `base` and `--set`; commands `index build`, `search`, `eval retrieval`, `eval diff`,
`eval closed-book`; a report with the worst questions and their top chunks.

**Deviations:**
- Closed-book with two models (a local and a cloud one, now that the OpenRouter key was set), graded by the agent,
  because the judge is calibrated only in I08.
- recall@B stops at the first chunk that does not fit; with fixed-512, a 2000-token budget holds 3 chunks.
- An own BM25 (~300 lines, no dependency) instead of a library.
- The test split was run three times with the same four configurations while the report layout was finished; no
  parameter was chosen.

| Problem | Cause | Solution |
|---|---|---|
| recall@B500 was 0.05 for dense | 512-token chunks do not fit a small budget | Kept: the honest cost of big chunks, and the question of I05 |
| BM25 found nothing in Russian (recall@10 0.00) | An English analyzer on Russian questions | Measured per language; hybrid needs English queries (I07, I11) |
| alice-010 lost | The evidence ends one chunk early | Chunk boundaries became the main question of I05 |

**Numbers** (test, 80 answerable questions × en/ru/sv): dense EmbeddingGemma recall@5 0.67 [0.59, 0.75], recall@10
0.76 [0.68, 0.83], recall@B2000 0.59, MRR 0.53; BM25 recall@10 0.32; random 0.03; oracle 1.00. On English only, BM25
equals dense (recall@10 −0.02 [−0.10, +0.05]). Closed-book (30 English questions): DeepSeek 43% correct, Gemma E4B
13%: the hypothesis "≥ 60%" was refuted. A warm evaluation of 450 queries took 8.5 s. Tests: 100 new, 229 in all.

**Follow-ups:** I05 chunk boundaries and multi-span questions (dense full@10 0.46 on aggregation); Swedish is the weak
language of EmbeddingGemma (recall@B2000 0.42); re-score closed-book with the calibrated judge in I08.

## I05 — Chunking study

[Plan](../plan/iterations/I05-chunking-study.md) · [Session S06](../prompts/sessions/2026-12-10_S06_chunking-study.md) ·
Commit [`2e2873d`](https://github.com/gray0072/ai-rag-doc-search/commit/2e2873d) ·
Reports: EXP-02 [dev](../../evals/reports/2026-12-10_EXP-02_strategies-dev.md) / [test](../../evals/reports/2026-12-10_EXP-02_strategies-test.md),
EXP-03 [test](../../evals/reports/2026-12-10_EXP-03_sizes-test.md)

**Planned:** know which chunking strategy, size and overlap retrieve the evidence best at a fixed token budget, and
make it the default.

**Built:** six new strategies (`sentence-pack`, `paragraph-pack`, `paragraph`, `sentence-window`, `parent-child`,
`semantic`), hits collapsed when a small indexed piece lies inside a returned chunk, `lab chunks inspect`, a
recall@B curve from 500 to 4000 tokens in the report; 29 configurations in `exp-02/` and `exp-03/`.

**Deviations:**
- **The new default was chosen on dev**: `paragraph-pack-256-o1` ties with `paragraph-pack-128` and
  `parent-child-128-256` at the budgets on dev, with better top ranks. On test `paragraph-pack-128` had a higher B2000
  point estimate (+0.04, inside the CI); the default was not changed after seeing test.
- Search depth 100 (was 50), so small chunks can fill the 4000-token budget; the EXP-01 configs pin depth 50.
- Configuration names follow spec 04 (`maxTokens`, `overlapSentences`) instead of one shared `size`.

| Problem | Cause | Solution |
|---|---|---|
| `sentence-window` was the worst strategy (recall@10 0.52) | The evidence sentence lacks the names the question uses | Not adopted; names in chunks are what I09's enrichment targets |
| Old reports would change with the new default | Configs inherit `baseline.json` | Earlier configs pin the values they were run with |

**Numbers** (test): new default − `fixed-512`: recall@B1000 +0.22 [+0.13, +0.31], recall@B2000 +0.12 [+0.05, +0.20]
(en +0.07, ru +0.13, sv +0.16), recall@10 −0.03 [−0.10, +0.04], with half the tokens (tokens@10 2,053 vs 4,757).
`parent-child-128-1024` has the best recall@10 (0.88) at 8,855 tokens@10. Cold, the sentence-level indexes cost ~60 s
of embedding. Tests: 35 new, 264 in all.

**Follow-ups:** compare embedding models on the new default (I06); rerankers may favor large parents (I07).

## I06 — Embedding model study

[Plan](../plan/iterations/I06-embedding-study.md) · [Session S07](../prompts/sessions/2026-12-11_S07_embedding-study.md) ·
Commit [`7488af1`](https://github.com/gray0072/ai-rag-doc-search/commit/7488af1) ·
[ADR-0005](../adr/0005-research-baseline-cloud-embedding.md) ·
Reports: models [dev](../../evals/reports/2026-12-11_EXP-04_models-dev.md) / [test](../../evals/reports/2026-12-11_EXP-04_models-test.md),
[prefixes](../../evals/reports/2026-12-11_EXP-04_prefixes-dev.md), [dimensions](../../evals/reports/2026-12-11_EXP-04_dimensions-dev.md),
[speed and cost](../../evals/reports/2026-12-11_EXP-04_speed-dev.md)

**Planned:** know which embedding model (local and cloud), prefixes and dimensions to use, per language, with build
time and cost.

**Built:** `index.dimensions` (Matryoshka truncation, client-side, so the cache keeps one full vector per text) and
`index.prefixes`; `lab index bench` (a cold build and single-query latency per profile); eleven models measured.

**Deviations:**
- **A cloud model, not a local one, became the baseline** (ADR-0005). The choice was written into the plan before the
  test run. Test then showed local Qwen3-8B (no instruction) equal to Gemini; the baseline was not changed after
  seeing test. Qwen3-8B needs 4.7 GB of the 8 GB GPU, which the answer model of I08 also needs.
- The prefix experiment was widened with the model card's wording, because Qwen3 was better without its instruction.
- Speed was measured by a bench: the evaluation's own times are cache reads.

| Problem | Cause | Solution |
|---|---|---|
| Qwen3-Embedding was worse with its query instruction, at every size | A guess, not checked: last-token pooling without the end-of-text token in the GGUF | `"prefixes": false` for the Qwen3 profiles |
| Truncation to 256 dims lost 4–9 points | Mostly ru/sv: the cross-lingual alignment needs the later dimensions | Not used; Gemini at 768 loses nothing |
| `lab search` printed `1265,1 ms` | Timings in the current culture | Fixed |

**Numbers** (test): Gemini recall@B2000 0.82 [0.75, 0.89] vs EmbeddingGemma 0.71 (+0.11 [+0.05, +0.18]), MRR +0.16;
en / ru / sv 0.86 / 0.81 / 0.79. Qwen3-8B without prefix 0.85, nomic 0.30. Cold build of the corpus: Gemini 49 s,
$0.03; EmbeddingGemma 16 s; Qwen3-8B 120 s. Query: 327 ms (Gemini), 24 ms (EmbeddingGemma). Tests: 7 new, 271 in all.

**Follow-ups:** Gemini gains nothing on `detail` questions, where BM25 may help (I07); Gemini at 768 dimensions would
be a 4× smaller pgvector index (M5).

## I07 — Hybrid search, book routing, rerankers

[Plan](../plan/iterations/I07-hybrid-rerank.md) · [Session S08](../prompts/sessions/2026-12-11_S08_hybrid-rerank.md) ·
Commit [`88d2470`](https://github.com/gray0072/ai-rag-doc-search/commit/88d2470) ·
[ADR-0006](../adr/0006-llm-listwise-reranking.md) ·
Reports: [hybrid](../../evals/reports/2026-12-11_EXP-05_hybrid-dev.md), [book routing](../../evals/reports/2026-12-11_EXP-05_books-dev.md),
[cloud rerankers](../../evals/reports/2026-12-11_EXP-06_cloud-dev.md), [test](../../evals/reports/2026-12-11_EXP-06_final-test.md)

**Planned:** know whether BM25, fusion, book routing and a reranker improve retrieval enough to pay for their latency
and cost.

**Built:** one retrieval pipeline configured by `retrieval.mode: hybrid` with weighted RRF or min-max fusion,
`retrieval.books` (oracle, vote, LLM router) and `retrieval.rerank` (cross-encoder over an HTTP rerank endpoint, or an
LLM listwise ranking with a JSON Schema, one retry, then the usable part); `eval retrieval --cold` for latency per
stage; report sections for latency, book routing and fallbacks.

**Deviations:**
- **The reranker that won is an LLM, not a cross-encoder**, and it needs a cloud call per question (ADR-0006 records
  why, and how to switch it off offline).
- Cohere Rerank 5 fast and Claude Haiku were added to the candidates.
- Local LLM listwise was tried with Gemma 4 E4B only: its invalid rankings (44% incomplete) made a larger local model
  not worth the GPU time.
- `--cold` instead of a separate bench.

| Problem | Cause | Solution |
|---|---|---|
| Hybrid search was worse than dense (RRF k60 −0.08 on dev) | Gemini already finds rare names; BM25 adds noise, most for Swedish | Not adopted |
| Even the oracle book filter gained nothing | Identical metrics on dev with Gemini; the LLM router misroutes 2% on test | No book routing |
| Both local cross-encoders made retrieval worse | Worse in every language, at 0.3–0.45 s for 20 passages | Not adopted; LLM listwise instead |
| A reranker can rank first a passage that answers but is not the quoted evidence | Metrics use the evidence only | Caveat; I08 checks the answers |

**Numbers:** DeepSeek listwise top 20 − dense on test: recall@B2000 +0.09 [+0.04, +0.14] (0.91 vs 0.82), MRR +0.15
[+0.09, +0.22] (0.86 vs 0.71), recall@5 +0.13. Query latency (cold) 1090 / 2108 ms median / p95 vs 331 / 978 ms,
$0.24 per 1000 queries. Depth 50 adds little over 20. Cost of the session's runs: about $1.6 on OpenRouter. Tests:
22 new, 293 in all.

**Follow-ups:** answers on top of the reranked top 10 (I08); hybrid with translated queries (I11).

---

**Previous:** [M1 Foundation](m1-foundation.md) · **Next:** [M3 Answer research](m3-answer-research.md) ·
**See also:** [Guide ch. 2 Evaluation](../guide/02-evaluation-method.md) · [ch. 3 Chunking](../guide/03-chunking.md) ·
[ch. 4 Embeddings](../guide/04-embeddings.md) · [ch. 5 Hybrid search and routing](../guide/05-hybrid-search-and-routing.md) ·
[ch. 6 Rerankers](../guide/06-rerankers.md) · [Findings](../research/findings.md)
