# 4. Embedding models

> [Docs](../README.md) › [Guide](README.md) › 4. Embedding models

An embedding model turns a text into a vector, so that a question and the passage that answers it end up close
together. It decides what dense search can find, in which languages. This chapter compares eleven models, local and
cloud, with and without their task prefixes, and truncated to fewer dimensions (EXP-04, iteration
[I06](../plan/iterations/I06-embedding-study.md)).

## The question

Which embedding model finds the most evidence for English, Russian and Swedish questions over English text? Is a local
model on an 8 GB laptop GPU good enough, or is the cloud worth its cost? Do the query prefixes that models are trained with
matter? Can the vectors be cut shorter (Matryoshka truncation) to save space?

## Hypotheses

From the [research plan](../spec/08-research-plan.md#exp-04--embedding-models):

- Larger Qwen3 models beat EmbeddingGemma on English by a little, on Russian and Swedish by more.
- `nomic` (English only) fails Russian and Swedish.
- Truncation to 256 dimensions loses less than 2 points.
- Prefixes matter more for small models.

## Setup

Chunking `paragraph-pack-256-o1` (chapter [3](03-chunking.md)), dense search, no reranker; 80 answerable test questions
× en/ru/sv. Local models run in LM Studio on an RTX 4070 laptop GPU (8 GB); cloud models through OpenRouter. Exact
model ids and prices: [models](../research/models.md#embedding-models). Build time and query latency come from a
separate cold bench (`lab index bench`), because the evaluation reads cached vectors.

## Results

Test, mean [95% CI] ([models test](../../evals/reports/2026-12-11_EXP-04_models-test.md),
[speed](../../evals/reports/2026-12-11_EXP-04_speed-dev.md), [I06 Result](../plan/iterations/I06-embedding-study.md#result)):

| Model | recall@10 | recall@B2000 | MRR | en / ru / sv B2000 | Build (930 chunks) | Query median |
|---|---|---|---|---|---:|---:|
| `embeddinggemma` (300M, local; old default) | 0.73 [0.65, 0.80] | 0.71 [0.63, 0.78] | 0.55 | 0.78 / 0.77 / 0.58 | 16 s | 24 ms |
| **`gemini-embedding`** (cloud, 3072 d; new baseline) | 0.85 [0.78, 0.91] | 0.82 [0.75, 0.89] | 0.71 | 0.86 / 0.81 / 0.79 | 49 s, $0.03 | 327 ms |
| `gemini-embedding`, first 768 d | 0.83 | 0.81 | 0.68 | | | |
| `qwen3-emb-8b`, no prefix (local) | 0.86 [0.79, 0.91] | 0.85 [0.79, 0.91] | 0.67 | 0.85 / 0.86 / 0.84 | 120 s | 54 ms |
| `qwen3-emb-8b`, with instruction | 0.83 | 0.81 | 0.63 | | 120 s | 54 ms |
| `openai-3-large` (cloud) | 0.80 | 0.79 | 0.62 | | 11 s, $0.025 | 365 ms |
| `qwen3-emb-4b` (local) | 0.78 | 0.76 | 0.56 | | 74 s | 37 ms |
| `bge-m3` (local) | 0.74 | 0.73 | 0.55 | | 17 s | 19 ms |
| `e5-instruct` (local) | 0.69 | 0.69 | 0.47 | | 17 s | 18 ms |
| `openai-3-small` (cloud) | 0.64 | 0.62 | 0.46 | | 7 s, $0.004 | 383 ms |
| `qwen3-emb-0.6b` (local) | 0.58 | 0.56 | 0.43 | | 22 s | 29 ms |
| `nomic` (local, English only) | 0.29 | 0.30 | 0.21 | | 9 s | 15 ms |

**Gemini against EmbeddingGemma**: recall@B2000 +0.11 [+0.05, +0.18], MRR +0.16 [+0.10, +0.22] on test; +0.16
[+0.09, +0.24] on dev. The gain is largest on Swedish (+0.21) and on paraphrase, aggregation and multi-hop questions;
on `detail` questions (rare names) it gains nothing ([findings, EXP-04](../research/findings.md),
[models dev](../../evals/reports/2026-12-11_EXP-04_models-dev.md#conclusion)).

**Local Qwen3-Embedding-8B without its instruction** equals Gemini on test (+0.03 [−0.02, +0.08]); on dev Gemini led
it by 0.10 [0.04, 0.16]. The two splits disagree, so the honest summary is "equal, or Gemini ahead". Later, in the
factorial of EXP-13, the two were equal again with the reranker ([ch. 13](13-final-combination.md)).

### Prefixes

Many models are trained with a task text in front of the query (`task: search result | query: ` for EmbeddingGemma,
`Instruct: … Query: ` for Qwen3). Each model was run with and without it
([prefixes dev](../../evals/reports/2026-12-11_EXP-04_prefixes-dev.md#conclusion),
[Qwen3 instructions](../../evals/reports/2026-12-11_EXP-04_qwen3-instruction-dev.md)):

- **Qwen3-Embedding is better without its instruction**, at every size: recall@B2000 +0.05 (0.6B), +0.04 (4B), +0.06
  [+0.01, +0.12] (8B) on dev; +0.04 [+0.01, +0.07] for 8B on test. The model card's own wording is between ours and
  none. A possible cause (not verified): the GGUF in LM Studio pools the last token without the end-of-text token the
  model was trained with.
- EmbeddingGemma and e5 rank a little better with their prefixes (MRR −0.05 [−0.09, −0.00] and −0.07 without).
- Hypothesis "prefixes matter more for small models": refuted. They help models trained with fixed task prefixes a
  little and hurt the instruction-tuned Qwen3.

### Matryoshka truncation

Some models are trained so that the first n values of the vector are a usable shorter vector. Truncation was tested on
dev ([dimensions dev](../../evals/reports/2026-12-11_EXP-04_dimensions-dev.md#conclusion)):

| Model | Truncated to | recall@B2000 change |
|---|---|---|
| `gemini-embedding` | 1536 / 768 / 256 | 0.00 / 0.00 / −0.05 (sv −0.10) |
| `embeddinggemma` | 512 / 256 / 128 | −0.02 / −0.06 [−0.11, −0.01] / −0.13 [−0.20, −0.07] |
| `openai-3-large` | 1024 / 256 | equal / −0.09 [−0.15, −0.03] |

**Truncation hurts the cross-lingual queries, not English**: EmbeddingGemma at 128 dimensions loses en −0.03, ru
−0.18, sv −0.17. The alignment between languages lives partly in the later dimensions. Hypothesis "< 2 points at 256":
refuted. Only Gemini at 768 (a quarter of the size) loses nothing; on test −0.01 [−0.03, +0.01].

## What failed and why

- **An English-only model in a multilingual corpus.** `nomic`: dev recall@B2000 en 0.67, ru 0.04, sv 0.13
  ([models dev](../../evals/reports/2026-12-11_EXP-04_models-dev.md)). It is not "weaker"; it does not work for other
  languages at all.
- **Swedish is the weak language of the small models.** EmbeddingGemma: sv recall@B2000 0.58 against en 0.78 on test.
  This is what translation of the question can fix later (chapter [11](11-cross-lingual.md)).
- **Slow tail in the cloud.** Qwen3-8B on OpenRouter had a query p95 of 36–50 s; Gemini 320 ms median, 976 ms p95
  ([models test](../../evals/reports/2026-12-11_EXP-04_models-test.md#conclusion)).

## Decision

**Gemini embedding (`google/gemini-embedding-001`, 3072 dimensions, no prefix) for the research baseline**, chosen on
dev and confirmed on test ([ADR-0005](../adr/0005-research-baseline-cloud-embedding.md)). EmbeddingGemma stays the
offline default of the lab. Qwen3-Embedding-8B without the instruction is the local quality option; it needs 4.7 GB of
the 8 GB GPU, which the local answer model also needs. Every later experiment ran on Gemini, so a question that is not
cached needs the network.

## Takeaways

- **The embedding model is the largest single retrieval gain** of the whole research. Measure several on your own
  questions before you tune anything after it.
- Use a multilingual model if any user writes in another language than the documents. Check each language separately.
- Test the prefixes. The model card's advice was wrong for Qwen3 in this setup.
- Truncate only after measuring per language. A quarter of the dimensions was free for Gemini and not for the others.
- A good local model can match the cloud: decide by your hardware, latency and privacy needs.

## Try it

```bash
dotnet run --project src/DocSearch.Lab -- models list -f embed                  # what each provider offers
dotnet run --project src/DocSearch.Lab -- embed "Dorothy lived in Kansas" "Дороти жила в Канзасе" -p bge-m3
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-04/embeddinggemma.json -c evals/configs/exp-04/gemini-embedding.json -c evals/configs/exp-04/qwen3-emb-8b-no-prefixes.json -s dev
dotnet run --project src/DocSearch.Lab -- index bench -c evals/configs/exp-04/base.json -p bge-m3 -s dev -n 60   # cold build and latency
```

`index bench` re-embeds the whole corpus; with a cloud profile it costs money (up to $0.03 per profile).

---

**Previous:** [3. Chunking](03-chunking.md) · **Next:** [5. Hybrid search and book routing](05-hybrid-search-and-routing.md) ·
**See also:** [Models](../research/models.md) · [ADR-0005](../adr/0005-research-baseline-cloud-embedding.md) ·
[Spec 05: retrieval](../spec/05-retrieval.md) · [I06 plan](../plan/iterations/I06-embedding-study.md)
