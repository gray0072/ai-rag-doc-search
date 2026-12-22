# I02 — AI providers, caches, model inventory

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I02

| | |
|---|---|
| **Status** | done |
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
- [x] Profiles for chat, embedding and rerank models in `appsettings.json` (reuse the FilmSearch provider factory
      design: endpoint, model, `ReasoningEffort`, prefixes, dimensions, `ModelsPath`); OpenRouter key in user secrets.
- [x] Cached embedding generator (decorator over `IEmbeddingGenerator`): key = model + prefix + text hash; SQLite in
      `.cache/` (or another store if a reason appears; record it). Batching, retry on transient errors.
- [x] Cached chat client (opt-in, temperature 0 only).
- [x] Prompt files `src/DocSearch.AI/Prompts/<name>.vN.md` and a loader; the version is logged.
- [x] Cost accounting: tokens from responses, prices per model from configuration (as FilmSearch `AI:Pricing`).
- [x] Lab commands: `models list` (what each profile's endpoint offers), `embed "<text>" --profile x`, `chat "<text>" --profile x`.
- [x] Model inventory: load each candidate of spec 05 §8 and 06 §4 in LM Studio (`lms ls`, `lms load`), note exact ids,
      dimensions, context length and whether it works through the API; same for OpenRouter. Write the table into
      [docs/research/models.md](../../research/models.md).
- [x] Find how to run a local reranker (llama.cpp `llama-server --reranking` with a GGUF reranker); note the result for I07.
- [x] Unit tests with fake generators: cache hits, keys include the prefix, prompt loader.

## Out of scope
- Chunking, indexes, evaluation.

## Acceptance criteria
- [x] `embed` twice with the same text calls the model once (log shows a cache hit).
- [x] `models list` works for the LM Studio and OpenRouter profiles.
- [x] `docs/research/models.md` lists every candidate with its status (works / not available / too slow).

## Result

- **Provider layer** (`DocSearch.AI`): `AiOptions` binds the `AI` section: **providers** (`lmstudio`, `openrouter`,
  `llamacpp`: endpoint, key, timeout, retries, model list paths) and **profiles** (chat, embedding, rerank: provider,
  model, parameters). `AiProviders` is the only class that knows the OpenAI SDK; it builds per profile
  - chat: profile defaults (temperature, output limit, `reasoning_effort`) → `ResponseCachingChatClient` (opt-in) →
    `UsageTrackingChatClient` → provider;
  - embeddings: `CachingEmbeddingGenerator` (cache + batching) → `UsageTrackingEmbeddingGenerator` → provider, wrapped
    in `TextEmbedder`, which adds the query or document prefix of the profile;
  - HTTP: `TransientRetryHandler` per profile (attempt timeout; retries of connection errors, 429, 502, 503, 504 with
    backoff and `Retry-After`; no retry of timeouts and 500, as in FilmSearch).
- **Cache**: one SQLite file `.cache/ai-cache.db` ([ADR-0004](../../adr/0004-ai-cache-sqlite.md)). Embedding key =
  SHA-256 of endpoint + model + dimensions + input with prefix; misses are de-duplicated, sent in batches of the
  profile's `BatchSize` and stored per batch. Chat cache only at temperature 0 without tools.
- **Cost accounting**: `AiUsageLedger` records every provider call (tokens as reported, cost from `AI:Pricing`, time)
  and every cache hit (zero cost); the lab prints the totals after each AI command.
- **Prompts**: `PromptLibrary` (from FilmSearch, plus `GetById("name.vN")`), `Prompts/lab-chat.v1.md`, prompt README.
- **Lab commands**: `models list [-p] [-f] [--all]`, `embed <text>... [-p] [--query]`, `chat <message> [-p] [-t]
  [--cache]`, `cache stats`. Configuration: `appsettings.json`, user secrets (`UserSecretsId` of the lab), environment
  variables `DOCSEARCH_*`. Log lines go to stderr.
- **Tests**: 31 new (97 in all, 3 s). `FakeOpenAIProvider` answers OpenAI-compatible HTTP in memory, so the tests run
  the real SDK and pipeline: cache hits, prefixes in keys, batching and de-duplication, persistence across reopen,
  wrong dimensions, chat cache rules, retries, configuration errors, model lists, prompt loader, and the lab commands.
- **Acceptance**: `embed` twice → one request, the second run logs `cache hits 1, misses 0` and `0 requests`
  (real LM Studio and unit test). `models list` works for LM Studio (`/api/v0/models`: type, state, quantization,
  context) and OpenRouter (`/models`, `/embeddings/models`, `/rerank/models`: 516 models with context and prices; the
  lists need no key). [models.md](../../research/models.md) lists every candidate with its status.
- **Model inventory** ([models.md](../../research/models.md)): all 7 local embedding candidates work (EmbeddingGemma,
  nomic, Qwen3-Embedding 0.6B / 4B / 8B, BGE-M3, e5-large-instruct); 16 paragraphs (≈ 3k tokens) take 0.35 s (nomic)
  to 1.7 s (Qwen3 8B), so even the 8B model embeds the corpus in about 4 minutes. A translation-pair check confirms
  nomic is English-only; Qwen3 0.6B has a weak Russian pair, to be checked in I06. All 3 local chat candidates work
  (0.7–3.3 s for a short answer). Two local rerankers work in llama.cpp's server (≈ 0.5 s for 20 paragraphs).
  OpenRouter offers every cloud candidate plus a `/rerank` API with Cohere and Qwen3 rerankers (spec 05 §5 updated).
- **Local reranker (for I07)**: `winget install ggml.llamacpp` (b13132, Vulkan) and
  `llama-server -m <gguf> --reranking --port 8012 …` serve `/v1/rerank`; LM Studio cannot (no endpoint, and its bundled
  `llama-server.exe` does not run standalone). Profiles `bge-reranker-v2-m3` and `qwen3-reranker-0.6b` (provider
  `llamacpp`) and two OpenRouter rerank profiles are configured; the `IReranker` client comes in I07.
- **Deviations and decisions**
  - Providers and profiles are split (FilmSearch has the endpoint and key on each profile): the lab has ~20 profiles,
    6 of them on OpenRouter. The key moved to `AI:Providers:openrouter:ApiKey` (AGENTS.md and spec 02 §4 updated).
  - Retries: an own `DelegatingHandler` instead of `Microsoft.Extensions.Http.Resilience` (Polly, DI): the lab needs
    retry and an attempt timeout only, no circuit breaker or fallback (a run that loses its model should stop, not
    answer with another model). No package added for it.
  - The endpoint is part of the embedding and chat cache keys (spec 02 §6 said model id + prefix + text hash): the same
    model id on another server can be another quantization.
  - The chat cache also skips calls with tools; streaming calls are not cached.
  - Added `cache stats` (not in the plan): shows what the cache holds per model.
- **Packages** (versions in `Directory.Packages.props`): `Microsoft.Extensions.AI` and `.AI.OpenAI` 10.11.0
  (ADR-0001, as FilmSearch), `Microsoft.Data.Sqlite` 10.0.15 (ADR-0004), `Microsoft.Extensions.Configuration.Json`,
  `.UserSecrets`, `.EnvironmentVariables`, `.Binder` and `Microsoft.Extensions.Logging` 10.0.15 (lab configuration with
  user secrets, logging of AI calls; no generic host needed for a console).
- **Found on the way** (in AGENTS.md pitfalls):
  - From .NET, every lab run waited ~2.2 s for its first LM Studio request: `localhost` tries IPv6 first (LM Studio
    listens on IPv4) and the system proxy lookup (WPAD) took as long. Endpoints are `127.0.0.1` and the proxy is off
    for loopback: a short embedding now takes ~120 ms in a fresh process (35 ms with curl).
  - `lms get` does not know the GGUF embedders by name and hung on Hugging Face URLs; the files were downloaded with
    `curl` into LM Studio's folder. LM Studio did not index a folder while its own hung job pointed at it.
  - LM Studio loads embedding models with a 2048-token context and `gemma-4-12b-qat` with 8192 by default; it reports
    0 tokens for embedding calls.
  - The configuration binder appends to pre-filled lists (`ModelsPaths`), so list options default to empty.
- **Not done**: no OpenRouter call was made: the lab has no key yet. The cloud profiles are `listed` in models.md.
  When the key is set: `lab chat -p deepseek-flash "Say OK."`, `lab embed -p openai-3-small "x"`, and fill the status.
- **Follow-ups**: I06 checks the Qwen3-Embedding 0.6B Russian weakness and loads embedders with `-c 8192` for chunks
  above 2k tokens; I07 implements `IReranker` over `/rerank` (llama.cpp and OpenRouter share the request shape) and
  warms the server up before timing; I08/I10 load chat models with a larger context.
- Session: S03.

---

**Previous:** [I01](I01-skeleton-corpus.md) · **Next:** [I03](I03-golden-set.md) ·
**See also:** [Journal: M1](../../journal/m1-foundation.md) · [Spec 02: architecture](../../spec/02-architecture.md) · [ADR-0004](../../adr/0004-ai-cache-sqlite.md) · [Models](../../research/models.md) · [Roadmap](../roadmap.md)
