# I06 — Embedding model study

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I06

| | |
|---|---|
| **Status** | done |
| **Depends on** | I05 |
| **Experiments** | [EXP-04](../../spec/08-research-plan.md#exp-04--embedding-models) |
| **Spec** | [05 §2, §8](../../spec/05-retrieval.md#8-embedding-model-candidates) |
| **Requirements** | FR-I3, NFR-3 |

## Goal
Know which embedding model (local and cloud), prefixes and dimensions to use, per language, with build time and cost.

## You will learn
How embedding models differ in practice: multilingual quality, instruction prefixes, Matryoshka truncation, speed on a laptop GPU, price.

## Tasks
- [x] Profiles for every available candidate of [docs/research/models.md](../../research/models.md).
- [x] Matryoshka truncation as an option of the dense index (renormalize after truncation).
- [x] Run EXP-04: models × prefixes on/off × dims; en, ru and sv questions against the English text.
- [x] Measure index build time (whole English corpus) and query latency per model; cost for cloud models.
- [x] Choose the default local and the default cloud model; update spec 05.

## Out of scope
- Fine-tuning an embedding model.

## Acceptance criteria
- [x] Report(s) in `evals/reports/`, conclusions in [findings](../../research/findings.md), the default in the spec updated if it changed.
- [x] Build, format and unit tests pass locally and in CI.

## Open questions
- LM Studio may not expose some models through `/v1/embeddings`; note it in models.md and skip.

## Result

Done in one session (S07). Eleven embedding models measured on the golden set with their prefixes on and off and
truncated to fewer dimensions; **the baseline now embeds with `gemini-embedding`** (OpenRouter), chosen on dev and
confirmed on test ([ADR-0005](../../adr/0005-research-baseline-cloud-embedding.md)). Reports: models
[dev](../../../evals/reports/2026-12-11_EXP-04_models-dev.md) / [test](../../../evals/reports/2026-12-11_EXP-04_models-test.md),
[prefixes](../../../evals/reports/2026-12-11_EXP-04_prefixes-dev.md),
[Qwen3 instructions](../../../evals/reports/2026-12-11_EXP-04_qwen3-instruction-dev.md),
[dimensions](../../../evals/reports/2026-12-11_EXP-04_dimensions-dev.md),
[chunk size re-check](../../../evals/reports/2026-12-11_EXP-04_chunk-size-dev.md),
[speed and cost](../../../evals/reports/2026-12-11_EXP-04_speed-dev.md); six rows in [findings](../../research/findings.md).

**What was built**
- **Configuration**: `index.dimensions` (Matryoshka truncation: the first n values, renormalized by `DenseIndex`;
  only for profiles with the new `Matryoshka` flag; the cache keeps full vectors, so every truncation shares them) and
  `index.prefixes` (false embeds bare texts). `IndexEmbedder` applies both for dense retrieval and `semantic` chunking;
  run names and the report's Configurations table show the variant (`embed 256d no-prefixes`).
- **AI**: `TextEmbedder.WithoutPrefixes()`; `CreateEmbedder(profile, readCache: false)` sends every text and overwrites
  the cache (a cold build without deleting the cache).
- **`lab index bench`**: per profile a cold build of a configuration's chunks and single-query latency over a split's
  questions; prints build time, chunks/s, median / p95, provider tokens and USD.
- **Profiles**: `Matryoshka` on EmbeddingGemma, Qwen3, OpenAI 3 and Gemini; `qwen3-emb-0.6b-card` / `qwen3-emb-8b-card`
  with the model card's instruction.
- **Configs**: `evals/configs/exp-04/` (34, on a pinned `base.json`); `baseline.json` now `gemini-embedding`; the 33
  configs of EXP-01..03 pin `embeddinggemma` so their reports stay reproducible.
- **Tests**: 7 new (271 in all): prefix-less embedding, the cold embedder, `index.dimensions` validation, truncation
  needs a Matryoshka profile and cannot exceed it, the index embedder keeps the first dimensions of queries and
  documents, `index bench` re-embeds everything and times single queries.
- Fixed: `lab search` printed its timings in the current culture (`1265,1 ms`).

**Choice on dev**, written here before the test run: research default `gemini-embedding` (3072 dims), local default
stays `embeddinggemma`, `qwen3-emb-8b` without the instruction is the local quality alternative; chunking stays
`paragraph-pack-256-o1`; test to confirm the models table plus `qwen3-emb-8b-no-prefixes` and `gemini-embedding-768`.

**Numbers** (test, 80 answerable questions × en/ru/sv; mean [95% CI]; build and query from the cold bench)

| Run | recall@10 | recall@B1000 | recall@B2000 | MRR | en / ru / sv B2000 | Build | Query (median) |
|---|---|---|---|---|---|---:|---:|
| embeddinggemma (old default) | 0.73 [0.65, 0.80] | 0.64 | 0.71 [0.63, 0.78] | 0.55 | 0.78 / 0.77 / 0.58 | 16 s | 24 ms |
| **gemini-embedding (new baseline)** | 0.85 [0.78, 0.91] | 0.75 | 0.82 [0.75, 0.89] | 0.71 | 0.86 / 0.81 / 0.79 | 49 s, $0.03 | 327 ms |
| gemini-embedding-768 | 0.83 | 0.74 | 0.81 | 0.68 | | | |
| qwen3-emb-8b, no prefix | 0.86 [0.79, 0.91] | 0.75 | 0.85 [0.79, 0.91] | 0.67 | 0.85 / 0.86 / 0.84 | 120 s | 54 ms |
| qwen3-emb-8b (instruction) | 0.83 | 0.74 | 0.81 | 0.63 | | | |
| openai-3-large | 0.80 | 0.70 | 0.79 | 0.62 | | 11 s, $0.025 | 365 ms |
| qwen3-emb-4b (instruction) | 0.78 | 0.66 | 0.76 | 0.56 | | 74 s | 37 ms |
| bge-m3 | 0.74 | 0.63 | 0.73 | 0.55 | | 17 s | 19 ms |
| e5-instruct | 0.69 | 0.59 | 0.69 | 0.47 | | 17 s | 18 ms |
| openai-3-small | 0.64 | 0.53 | 0.62 | 0.46 | | 7 s, $0.004 | 383 ms |
| qwen3-emb-0.6b (instruction) | 0.58 | 0.46 | 0.56 | 0.43 | | 22 s | 29 ms |
| nomic | 0.29 | 0.24 | 0.30 | 0.21 | | 9 s | 15 ms |

Gemini − EmbeddingGemma on test: recall@B2000 +0.11 [+0.05, +0.18], MRR +0.16 [+0.10, +0.22]; on dev +0.16
[+0.09, +0.24]. Qwen3-8B without the instruction − Gemini: test +0.03 [−0.02, +0.08], dev −0.10 [−0.16, −0.04].

**Hypotheses** (research plan): larger Qwen3 beats EmbeddingGemma a little on English and more on ru/sv — met on test
without the instruction (en +0.07, ru +0.09, sv +0.26), not on dev with it; nomic fails ru/sv — met (dev ru 0.04,
sv 0.13); truncation to 256 loses < 2 points — refuted (4–9 points, mostly ru/sv; Gemini 768 loses nothing);
prefixes matter more for small models — refuted (they help EmbeddingGemma and e5 a little and hurt Qwen3 at every size).

**Deviations and decisions**
- **Gemini, not a local model, for the baseline** ([ADR-0005](../../adr/0005-research-baseline-cloud-embedding.md)):
  the dev choice was written into this plan before the test run. Test then showed local Qwen3-8B (no instruction)
  equal to Gemini; the baseline was not changed after seeing test. Qwen3-8B needs 4.7 GB of the 8 GB GPU, which the
  answer model of I08 also needs. `AI:DefaultEmbeddingProfile` stays `embeddinggemma` (offline lab commands).
- **Prefix experiment widened**: Qwen3 was better without the instruction, so the model card's wording was tried too
  (two extra profiles); none is still best. The cause (last-token pooling without `<|endoftext|>` in the GGUF) is a
  guess, not checked.
- **Truncation is client-side** for every model (also OpenAI's, whose `dimensions` request field gives the same
  vectors up to normalization): the cache holds one full vector per text. nomic v1.5 is not marked Matryoshka (it
  needs a layer norm before the cut).
- **Speed measured by a bench, not by the evaluation**: the evaluation's build and query times are cache reads. The
  bench ran on dev questions; LM Studio's JIT loading put one model on the GPU at a time.
- Chunk size re-checked with the new models (I05 follow-up): `paragraph-pack-256-o1` stays.
- No new packages.

**Follow-ups**
- I07: Gemini gains nothing on `detail` questions (rare names): exactly where BM25 may help in the hybrid.
- I08: decide whether Qwen3-8B (local) can share the GPU with the answer model, or whether a local pipeline keeps
  EmbeddingGemma; measure latency with both loaded.
- I11: truncation and the weaker models fail mostly on Russian and Swedish; cross-lingual retrieval should be measured
  per model, not only with the baseline.
- M5: Gemini at 768 dimensions equals 3072: a 4× smaller pgvector index.

Session: S07.

---

**Previous:** [I05](I05-chunking-study.md) · **Next:** [I07](I07-hybrid-rerank.md) ·
**See also:** [Journal: M2](../../journal/m2-retrieval-research.md) · [ADR-0005](../../adr/0005-research-baseline-cloud-embedding.md) · [Guide: embeddings](../../guide/04-embeddings.md) · [Models](../../research/models.md) · [Roadmap](../roadmap.md)
