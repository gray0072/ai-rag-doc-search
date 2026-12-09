# I02 — AI providers, caches, model inventory

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I02

| | |
|---|---|
| **Status** | todo |
| **Depends on** | I01 |
| **Experiments** | — |
| **Spec** | [02 §2, §4, §6](../../spec/02-architecture.md), [05 §8](../../spec/05-retrieval.md#8-embedding-model-candidates), [06 §4](../../spec/06-answering.md#4-chat-models) |
| **Requirements** | FR-I3, FR-I4, FR-A5, NFR-3, NFR-5, NFR-7 |

## Goal
The lab can embed texts and call chat models through named profiles (LM Studio, OpenRouter), with on-disk caches, and
we know which candidate models are actually available.

## You will learn
Provider-agnostic AI code with Microsoft.Extensions.AI; caching as the thing that makes experiments cheap; what a
model's prefixes, dimensions and context length mean in practice.

## Tasks
- [ ] Profiles for chat, embedding and rerank models in `appsettings.json` (reuse the FilmSearch provider factory
      design: endpoint, model, `ReasoningEffort`, prefixes, dimensions, `ModelsPath`); OpenRouter key in user secrets.
- [ ] Cached embedding generator (decorator over `IEmbeddingGenerator`): key = model + prefix + text hash; SQLite in
      `.cache/` (or another store if a reason appears; record it). Batching, retry on transient errors.
- [ ] Cached chat client (opt-in, temperature 0 only).
- [ ] Prompt files `src/DocSearch.AI/Prompts/<name>.vN.md` and a loader; the version is logged.
- [ ] Cost accounting: tokens from responses, prices per model from configuration (as FilmSearch `AI:Pricing`).
- [ ] Lab commands: `models list` (what each profile's endpoint offers), `embed "<text>" --profile x`, `chat "<text>" --profile x`.
- [ ] Model inventory: load each candidate of spec 05 §8 and 06 §4 in LM Studio (`lms ls`, `lms load`), note exact ids,
      dimensions, context length and whether it works through the API; same for OpenRouter. Write the table into
      [docs/research/models.md](../../research/models.md).
- [ ] Find how to run a local reranker (llama.cpp `llama-server --reranking` with a GGUF reranker); note the result for I07.
- [ ] Unit tests with fake generators: cache hits, keys include the prefix, prompt loader.

## Out of scope
- Chunking, indexes, evaluation.

## Acceptance criteria
- [ ] `embed` twice with the same text calls the model once (log shows a cache hit).
- [ ] `models list` works for the LM Studio and OpenRouter profiles.
- [ ] `docs/research/models.md` lists every candidate with its status (works / not available / too slow).

## Result
_Filled in at the end of the iteration._
