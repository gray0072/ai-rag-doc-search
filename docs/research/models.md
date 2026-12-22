# Models

> [Docs](../README.md) › Models

Candidate models with exact ids and their status on the owner's laptop (RTX 4070 Laptop GPU 8 GB VRAM, 63 GB RAM, LM
Studio 0.4, llama.cpp b13132) and on OpenRouter. Inventory of [I02](../plan/iterations/I02-ai-providers-caches.md),
2026-12-10. The profile column names the profile in `src/DocSearch.Lab/appsettings.json`; experiments refer to
profiles, not to model ids.

Status values: `works` (called through the lab), `listed` (the provider offers it; not called yet), `not available`,
`no API` (loads but the endpoint does not serve it), `too slow`.

How to read the checks: they show that a model works and is fast enough. They do **not** rank the models: EXP-04 (I06)
measures retrieval quality on the golden set.

## Embedding models

**Pair check** (`lab embed`, documents, no query prefix): cosine of one Oz sentence in English to its Russian and
Swedish translation and to an unrelated Alice sentence. A multilingual model puts both translations well above the
unrelated sentence; the absolute level differs per model (e5 is high everywhere), so compare within a row.
**16 paragraphs**: one request with 16 Oz paragraphs (≈ 3k tokens, ≈ 640 characters each), warm model, cache miss.

| Profile | Model id | Where | Dim | Max tokens (model / loaded) | Quant | Prefixes (query / document) | Pair check en→ru / en→sv / unrelated | 16 paragraphs | Status |
|---|---|---|---:|---|---|---|---|---:|---|
| `embeddinggemma` | `text-embedding-embeddinggemma-300m` | LM Studio | 768 | 2048 / 2048 | Q8_0 | `task: search result \| query: ` / `title: none \| text: ` | 0.81 / 0.77 / 0.34 | 0.52 s | works |
| `nomic` | `text-embedding-nomic-embed-text-v1.5` | LM Studio | 768 | 2048 / 2048 | Q4_K_M | `search_query: ` / `search_document: ` | 0.61 / 0.70 / **0.65** | 0.35 s | works, English only (Russian below unrelated) |
| `qwen3-emb-0.6b` | `text-embedding-qwen3-embedding-0.6b` | LM Studio | 1024 | 32768 / 2048 | Q8_0 | `Instruct: … \nQuery: ` / none | 0.54 / 0.71 / 0.42 | 0.64 s | works; weak Russian pair (see notes) |
| `qwen3-emb-4b` | `text-embedding-qwen3-embedding-4b` | LM Studio | 2560 | 40960 / 2048 | Q4_K_M | `Instruct: … \nQuery: ` / none | 0.80 / 0.75 / 0.49 | 1.13 s | works |
| `qwen3-emb-8b` | `text-embedding-qwen3-embedding-8b` | LM Studio | 4096 | 40960 / 2048 | Q4_K_M | `Instruct: … \nQuery: ` / none | 0.74 / 0.71 / 0.59 | 1.73 s | works (≈ 4 min for the corpus) |
| `bge-m3` | `text-embedding-bge-m3` | LM Studio | 1024 | 8192 / 2048 | Q8_0 | none / none | 0.73 / 0.90 / 0.46 | 0.56 s | works (dense only) |
| `e5-instruct` | `text-embedding-multilingual-e5-large-instruct` | LM Studio | 1024 | 512 | Q8_0 | `Instruct: … \nQuery: ` / none | 0.89 / 0.94 / 0.79 | 0.49 s | works; 512-token limit |
| `openai-3-small` | `openai/text-embedding-3-small` | OpenRouter | 1536 | 8192 | — | none | — | — | works (I06), $0.02 / M tokens |
| `openai-3-large` | `openai/text-embedding-3-large` | OpenRouter | 3072 | 8192 | — | none | — | — | works (I06), $0.13 / M tokens |
| `gemini-embedding` | `google/gemini-embedding-001` | OpenRouter | 3072 | 20000 | — | none | — | — | works (I06), $0.15 / M tokens; **baseline** |
| `qwen3-emb-8b-cloud` | `qwen/qwen3-embedding-8b` | OpenRouter | 4096 | 40960 | — | as local | — | — | works (I06), $0.01 / M tokens; slow tail (p95 36–50 s per query) |

Profiles `qwen3-emb-0.6b-card` and `qwen3-emb-8b-card` are the same models with the model card's default instruction
(`Instruct: Given a web search query, retrieve relevant passages that answer the query\nQuery:`), added in I06 to
check the wording. Profiles marked `Matryoshka` in the configuration (EmbeddingGemma, Qwen3, OpenAI 3, Gemini) may be
truncated with `index.dimensions`.

**EXP-04 (I06): quality, speed and cost** on the golden set, chunking `paragraph-pack-256-o1`. Recall@B2000 over
en/ru/sv questions, test split; build: cold embedding of the 930 chunks of the English books (190k tokens); query:
median / p95 of 183 single dev questions ([speed report](../../evals/reports/2026-12-11_EXP-04_speed-dev.md),
[test report](../../evals/reports/2026-12-11_EXP-04_models-test.md)).

| Profile | Recall@B2000 (test) | en / ru / sv | Build | Query | Corpus USD |
|---|---:|---|---:|---|---:|
| `qwen3-emb-8b`, no prefix | 0.85 | 0.85 / 0.86 / 0.84 | 120 s | 54 / 64 ms | local |
| `gemini-embedding` | 0.82 | 0.86 / 0.81 / 0.79 | 49 s | 327 / 986 ms | 0.028 |
| `qwen3-emb-8b` (instruction) | 0.81 | | 120 s | 54 / 64 ms | local |
| `qwen3-emb-8b-cloud` (instruction) | 0.81 | | 94 s | 951 ms / 36 s | 0.002 |
| `openai-3-large` | 0.79 | | 11 s | 365 / 462 ms | 0.025 |
| `qwen3-emb-4b` (instruction) | 0.76 | | 74 s | 37 / 42 ms | local |
| `bge-m3` | 0.73 | | 17 s | 19 / 26 ms | local |
| `embeddinggemma` | 0.71 | 0.78 / 0.77 / 0.58 | 16 s | 24 / 34 ms | local |
| `e5-instruct` | 0.69 | | 17 s | 18 / 24 ms | local |
| `openai-3-small` | 0.62 | | 7 s | 383 / 533 ms | 0.004 |
| `qwen3-emb-0.6b` (instruction) | 0.56 | | 22 s | 29 / 38 ms | local |
| `nomic` | 0.30 | | 9 s | 15 / 19 ms | local |

Also on disk, not candidates: `text-embedding-mxbai-embed-large-v1` (English, 512 tokens). Also on OpenRouter:
`cohere/embed-v4`, `cohere/embed-5-*`, `mistralai/mistral-embed-2312`, `perplexity/pplx-embed-*`,
`nvidia/nemotron-3.5-embed-*:free`, `qwen/qwen3-embedding-4b`.

Notes:
- **Loaded context.** LM Studio loads every embedding model with a 2048-token context, whatever the model supports.
  Chunks above ~2000 tokens (EXP-02 tries up to 2048, whole chapters in EXP-10) need `lms load <model> -c 8192`;
  otherwise the request fails or is cut. EmbeddingGemma and nomic cannot go above 2048, e5 not above 512.
- **No token counts.** LM Studio returns `usage.prompt_tokens = 0` for embeddings. Local embeddings are free; build
  reports count tokens with the lab's own tokenizer.
- **Qwen3-Embedding** pools the last token; the model card asks for `<|endoftext|>` at the end of the input. Adding it
  by hand changes the vector a little (cosine 0.992 to the vector without it) and does not change the weak Russian pair
  of the 0.6B model (0.53). I06: the 0.6B model is weak on Russian and Swedish questions too (dev recall@B2000 en 0.65,
  ru 0.53, sv 0.39), and all Qwen3 sizes retrieve better **without** the query instruction (EXP-04).
- **Instruction prefix** of the Qwen3 and e5 query profiles: `Instruct: Given a question about a book, retrieve
  passages of the book that answer the question\nQuery: ` (Qwen3) and `Instruct: Given a question, retrieve passages
  that answer the question\nQuery: ` (e5). Documents get no prefix. The instruction is in English for questions in
  every language, as both model cards recommend.
- **Model files.** `lms get <name>` does not know the Qwen3, BGE and e5 GGUFs by name; with a Hugging Face URL the
  download hung in LM Studio's queue. The files were downloaded with `curl` from Hugging Face into
  `D:\LM\Models\<publisher>\<repo>\` (LM Studio's models folder): `Qwen/Qwen3-Embedding-{0.6B,4B,8B}-GGUF`,
  `gpustack/bge-m3-GGUF`, `Ralriki/multilingual-e5-large-instruct-GGUF`. LM Studio did not index a folder while its
  own hung download job pointed at it; restarting the LM Studio service (or a new folder, as for
  `docsearch/Qwen3-Embedding-8B-GGUF`) fixed it.

## Rerankers

LM Studio lists the reranker GGUFs (bge as an embedding model, Qwen3 as an LLM) but has no rerank endpoint: `no API`.
They run in llama.cpp's server, installed with `winget install ggml.llamacpp` (build b13132, Vulkan backend: uses the
RTX GPU). Profile provider `llamacpp` = `http://127.0.0.1:8012/v1`; one model per server process:

```powershell
llama-server -m D:\LM\Models\gpustack\bge-reranker-v2-m3-GGUF\bge-reranker-v2-m3-Q8_0.gguf --reranking --port 8012 -ngl 99 -c 8192 -ub 8192 -b 8192
# POST http://127.0.0.1:8012/v1/rerank {"query": "...", "documents": ["...", ...], "top_n": 20}
#   → {"results": [{"index": 2, "relevance_score": ...}, ...], "usage": {"prompt_tokens": ...}}
```

**20 paragraphs**: the question "What did Dorothy wear on her feet?" against 20 Oz paragraphs (≈ 750 characters each),
warm. The first request of a new batch shape takes 3–10 s (Vulkan compiles shaders), so I07 warms the server up
before it measures latency.

| Profile | Model | Where | 20 paragraphs | Scores | Status |
|---|---|---|---:|---|---|
| `bge-reranker-v2-m3` | `gpustack/bge-reranker-v2-m3-GGUF` Q8_0 | llama-server | 0.41 s (4.0k tokens) | logits (−11 … +1) | works |
| `qwen3-reranker-0.6b` | `ggml-org/Qwen3-Reranker-0.6B-Q8_0-GGUF` | llama-server | 0.54 s (5.0k tokens) | probability 0 … 1 | works |
| `cohere-rerank-5-fast` | `cohere/rerank-5-fast` | OpenRouter `/rerank` | — | — | listed, $0.02 / M tokens |
| `qwen3-reranker-8b-cloud` | `qwen/qwen3-reranker-8b` | OpenRouter `/rerank` | — | — | listed, $0.2 / M tokens |

Both local rerankers put the silver-shoes paragraph first, and ranked a Russian translation of it above unrelated
English text (cross-lingual reranking works). OpenRouter also lists `cohere/rerank-5-pro`, `cohere/rerank-4-*`,
`cohere/rerank-v3.5`, `mongodb/rerank-*`, `amazon/rerank-v1` and `nvidia/nemotron-3.5-rerank-8b:free` under
`/rerank/models`. Jina reranker v2 was not tried.

**EXP-06 (I07)**, dev split, reranking the top 20 of dense Gemini retrieval (recall@B2000 0.89, MRR 0.71 without a
reranker), cold latency of the rerank stage (median / p95) and cost per 1000 queries
([reports](../../evals/reports/), `2026-12-11_EXP-06_*-dev.md`):

| Reranker | recall@B2000 | MRR | Rerank latency | USD / 1000 queries | Verdict |
|---|---:|---:|---|---:|---|
| `bge-reranker-v2-m3` (llama-server) | 0.79 | 0.63 | 293 / 327 ms | local | worse than none |
| `qwen3-reranker-0.6b` (llama-server) | 0.80 | 0.59 | 439 / 478 ms | local | worse than none |
| `cohere-rerank-5-fast` | 0.86 | 0.75 | 335 / 404 ms | 0.09 | no difference |
| `qwen3-reranker-8b-cloud` | 0.91 | 0.79 | 375 / 903 ms | 1.2 | recall@5 +0.08, rest no difference |
| LLM listwise `deepseek-flash` | 0.94 | 0.91 | 752 / 1749 ms | 0.24 | better on every metric |
| LLM listwise `claude-haiku` | 0.94 | 0.89 | 1327 / 3097 ms | 0.79 | as good, slower and dearer |

LLM listwise uses the chat profiles of [Chat models](#chat-models) with the prompt `rerank-listwise.v1`.

## Chat models

**Check** (`lab chat`, prompt `lab-chat.v1`, temperature 0, warm model): "Say OK." and one closed-book question about
Dorothy in Russian and in Swedish. Times are for the whole call (prefill + generation). The closed-book answers contain
invented details (a bicycle, a "happy life"): that is what grounding (I08) is for.

| Profile | Model id | Where | Context (model / loaded by default) | Quant | Load | "OK" | ru answer | sv answer | Status |
|---|---|---|---|---|---:|---:|---:|---:|---|
| `gemma-e4b` | `google/gemma-4-e4b` | LM Studio | 131072 / 32000 | Q4_K_M | 7.3 s | 0.8 s | 1.1 s (39 tokens) | 0.7 s | works |
| `gemma-12b-qat` | `google/gemma-4-12b-qat` | LM Studio | 262144 / **8192** | Q4_0 (QAT) | 9.4 s | 1.0 s | 3.3 s (51 tokens) | 2.1 s | works |
| `gemma-26b-a4b-qat` | `google/gemma-4-26b-a4b-qat` | LM Studio | 262144 / loaded with 32768 | Q4_0 (QAT), MoE 4B active | — | — | — | — | works; I03 drafting and translation of the golden set: ≈ 17 tokens/s with partial CPU offload (15.6 GB), 40–90 s per chapter |
| `gpt-oss-20b` | `openai/gpt-oss-20b` | LM Studio | 131072 / 131072 | MXFP4 | 14.7 s | 2.2 s | 2.9 s (71 tokens) | 2.0 s | works; reasoning `Low` (it cannot be switched off; reasoning tokens count as output) |
| `deepseek-flash` | `deepseek/deepseek-v4.1-flash-1017` | OpenRouter | 1048576 | — | — | — | — | — | works (I04: 30 closed-book answers in 24 s, 2.4k input / 0.8k output tokens, $0.0003); $0.045 / $0.25 per M until I08; since 2026-12-15 $0.036 input, $0.01 cached input (DeepSeek caches a repeated prompt prefix automatically), $0.5 output per M (I09: 930 chunk contexts for $0.13, 68% of the input read from the prompt cache); I10: answers from 58k–177k-token contexts in 1.1–1.3 s with 99–100% of the input from the provider cache; OpenRouter lists 60+ providers at $0.02–1.2 per M input, and uncached long prompts were billed $0.08–0.15 per M |
| `claude-haiku` | `anthropic/claude-haiku-5.5` | OpenRouter | 1000000 | — | — | — | — | — | works; thinking off through `ExtraBody` since I08; $0.1 / $0.5 per M ($0.01 cached input) |
| `gpt-6-luna` | `openai/gpt-6-luna` | OpenRouter | 1050000 | — | — | — | — | — | works (I08), $0.1 / $0.5 per M |
| `claude-sonnet` | `anthropic/claude-sonnet-5.5` | OpenRouter | 1000000 | — | — | — | — | — | works (I08 judge calibration), $2 / $10 per M; reasoning cannot be switched off: the profile sends effort `low` |
| `claude-haiku-think` | `anthropic/claude-haiku-5.5` | OpenRouter | 1000000 | — | — | — | — | — | the provider's default adaptive thinking (I07 reranking runs); `claude-haiku` switches it off since I08 |
| `deepseek-flash-think` | `deepseek/deepseek-v4.1-flash-1017` | OpenRouter | 1048576 | — | — | — | — | — | reasoning `Medium`, 8192 output tokens (I08, EXP-07 thinking runs) |

Notes:
- **I03 comparison** (drafting golden questions, one Oz chapter, prompt `dataset-draft.v1`): `gemma-12b-qat` 5 of 6
  drafts with exact quotes, a retry, 75 s; `gemma-26b-a4b-qat` 6 of 6, one call, 40 s. The 26B MoE model is as fast as
  the 12B dense one on this GPU and was used for the golden set.
- **Loaded context.** LM Studio loads `gemma-4-12b-qat` with 8192 tokens by default: too small for long-context runs
  (I10) and tight for RAG prompts with a 4k budget plus parallel slots. Load with `lms load <model> -c 32768` (and
  `--parallel N` for parallel runs: the slots share one KV cache).
- LM Studio reports prompt and completion tokens for chat (not for embeddings).
- **Answer quality** (I08, EXP-07; [findings](findings.md)): `deepseek-flash`, `claude-haiku` and `gpt-6-luna` answer
  equally well from retrieved passages; `gemma-12b-qat` is as correct locally (~15 s per answer); `gemma-e4b` and
  `gpt-oss-20b` are clearly worse.
- **Claude thinking on OpenRouter** (I08). Claude Haiku 5.5 thinks adaptively unless told otherwise; the reasoning
  tokens count against `max_tokens`, so with 1024 output tokens 12 of 183 JSON answers were cut off (finish reason
  `length`). The OpenAI-style `reasoning_effort: none` still left ~560 reasoning tokens; OpenRouter's
  `"reasoning": {"effort": "none"}` gives 0. Chat profiles can send such provider fields with `ExtraBody` (field name →
  JSON text; part of the response cache key). Claude Sonnet 5.5 rejects `none` with "Reasoning is mandatory for this
  endpoint".
- The OpenRouter profiles were not called in I02: the lab has no OpenRouter key yet
  (`dotnet user-secrets set AI:Providers:openrouter:ApiKey <key> --project src/DocSearch.Lab`). Their ids, context
  lengths and prices are from OpenRouter's model lists on 2026-12-10.

---

**See also:** [Findings](findings.md) · [ADR-0005](../adr/0005-research-baseline-cloud-embedding.md) ·
[Guide: embeddings](../guide/04-embeddings.md) · [Guide: cost](../guide/15-cost.md)
