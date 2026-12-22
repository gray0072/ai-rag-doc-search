# ADR-0005 — Research baseline on a cloud embedding model, a local model as the offline default

> [Docs](../README.md) › [ADRs](README.md) › ADR-0005

- **Status:** Accepted
- **Date:** 2026-12-11
- **Iteration:** I06

## Context
EXP-04 compared eleven embedding models on the golden set (en/ru/sv questions against the English books). The
baseline so far was EmbeddingGemma 300M in LM Studio, inherited from FilmSearch. Every later experiment (hybrid
search, rerankers, answers, enrichment) is built on the baseline, so a weak retriever there would hide or exaggerate
the effect of the next stage. The lab runs models locally in LM Studio and in the cloud through OpenRouter
(ADR-0001), and it must keep working offline for the owner.

Results on test (recall@B2000, 95% CI): EmbeddingGemma 0.71; `google/gemini-embedding-001` 0.82 (+0.11 [+0.05, +0.18],
chosen on dev where it led every model); Qwen3-Embedding-8B locally without the instruction prefix 0.85 (equal to
Gemini on test, 0.10 below it on dev); OpenAI text-embedding-3-large 0.79. Cost of a cold build of the corpus:
Gemini $0.03 and 49 s; Qwen3-8B free, 120 s, 4.7 GB of the 8 GB GPU.

## Options
1. **Keep EmbeddingGemma as the baseline.** Local, tiny (0.3 GB), fast (16 s build, 24 ms per query). But 0.11–0.14
   below the best models, and weakest on Swedish: later stages would be measured on a retriever that misses a fifth
   of the evidence that better models find.
2. **Qwen3-Embedding-8B locally, no instruction.** Free and as good as Gemini on test. But it takes 4.7 GB of VRAM:
   with an answer model loaded (I08: Gemma 4 E4B, 6.3 GB) the two do not fit the 8 GB GPU, and LM Studio unloads one
   to load the other on every question. Its quality on dev was clearly below Gemini.
3. **Gemini embedding through OpenRouter.** The best on dev, confirmed better than EmbeddingGemma on test, no GPU,
   cents per corpus. Needs the OpenRouter key and the network for texts that are not cached; queries take ~0.3 s
   (p95 ~1 s) when not cached.

## Decision
Option 3 for the research baseline (`evals/configs/baseline.json`: `"embedding": "gemini-embedding"`, full 3072
dimensions; 768 are equal and kept in mind for a service). EmbeddingGemma stays the default embedding profile of the
lab commands (`AI:DefaultEmbeddingProfile`) and the offline fallback; Qwen3-Embedding-8B without the instruction is
the local quality option, to be re-checked when the GPU budget is known (I08).

## Consequences
- Runs of the baseline and of configurations derived from it need the OpenRouter key whenever a text is not in the
  cache (new chunk texts, new questions). With a warm cache they run offline. Unit tests are not affected (fake
  provider).
- Configurations of EXP-01..03 pin `"embedding": "embeddinggemma"`, so their reports stay reproducible.
- Cost is negligible now (< $0.05 per corpus build); it is logged in every report, so a growing corpus would show.
- Reversal: set the baseline's `embedding` to `qwen3-emb-8b` with `"prefixes": false`, or to `embeddinggemma`; the
  vectors of all three are cached.

---

**Previous:** [ADR-0004](0004-ai-cache-sqlite.md) · **Next:** [ADR-0006](0006-llm-listwise-reranking.md) ·
**See also:** [Guide: embeddings](../guide/04-embeddings.md) · [I06 plan](../plan/iterations/I06-embedding-study.md) · [Models](../research/models.md) · [All ADRs](README.md)
