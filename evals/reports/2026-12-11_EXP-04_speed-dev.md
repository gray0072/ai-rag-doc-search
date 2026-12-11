# EXP-04 — Embedding speed and cost

| | |
|---|---|
| Date | 2026-12-11 |
| Command | `lab index bench -c evals/configs/exp-04/base.json -p <11 profiles>` (split dev) |
| Machine | RTX 4070 Laptop GPU 8 GB, on mains power; LM Studio 0.4 (models loaded on demand, 2048-token context); OpenRouter over the internet from Sweden |

Cold build: every chunk of the three English books sent to the model (the cache is written, not read), in batches of
the profile (32 local; 128 OpenAI, 64 Gemini and Qwen cloud). First call: the first request of the profile, which
loads a local model (EmbeddingGemma was already loaded). Query: one golden question per request, en/ru/sv, with the
query prefix. Tokens (o200k): the neutral tokenizer over the embedded texts with their prefixes; provider tokens are
what OpenRouter billed (LM Studio reports none). USD: the cold build of the corpus at the prices of `AI:Pricing`;
183 queries cost < $0.0002 on every cloud model.

Configuration `exp-04-base` (paragraph-pack-256-o1, oz/en, alice/en, jungle-book/en): 930 chunks; 183 queries of the dev split, embedded one by one; prefixes on.

| Profile | Model | Provider | Dim | Tokens (o200k) | First call | Build | Chunks/s | Query median / p95 | Provider tokens | Build USD |
|---|---|---|---:|---:|---:|---:|---:|---|---:|---:|
| embeddinggemma | `text-embedding-embeddinggemma-300m` | lmstudio | 768 | 192,690 | 0.2 s | 15.6 s | 59 | 24 / 34 ms | — | local |
| nomic | `text-embedding-nomic-embed-text-v1.5` | lmstudio | 768 | 189,900 | 0.9 s | 8.8 s | 105 | 15 / 19 ms | — | local |
| qwen3-emb-0.6b | `text-embedding-qwen3-embedding-0.6b` | lmstudio | 1024 | 186,875 | 1.5 s | 22.1 s | 42 | 29 / 38 ms | — | local |
| qwen3-emb-4b | `text-embedding-qwen3-embedding-4b` | lmstudio | 2560 | 186,875 | 3.3 s | 73.9 s | 13 | 37 / 42 ms | — | local |
| qwen3-emb-8b | `text-embedding-qwen3-embedding-8b` | lmstudio | 4096 | 186,875 | 4.4 s | 120.2 s | 8 | 54 / 64 ms | — | local |
| bge-m3 | `text-embedding-bge-m3` | lmstudio | 1024 | 186,875 | 2.7 s | 17.3 s | 54 | 19 / 26 ms | — | local |
| e5-instruct | `text-embedding-multilingual-e5-large-instruct` | lmstudio | 1024 | 186,875 | 2.1 s | 17.1 s | 54 | 18 / 24 ms | — | local |
| openai-3-small | `openai/text-embedding-3-small` | openrouter | 1536 | 186,875 | 0.7 s | 6.9 s | 135 | 383 / 533 ms | 188,264 | 0.0038 |
| openai-3-large | `openai/text-embedding-3-large` | openrouter | 3072 | 186,875 | 0.4 s | 11.1 s | 84 | 365 / 462 ms | 188,264 | 0.0245 |
| gemini-embedding | `google/gemini-embedding-001` | openrouter | 3072 | 186,875 | 1.0 s | 49.2 s | 19 | 327 / 986 ms | 189,209 | 0.0284 |
| qwen3-emb-8b-cloud | `qwen/qwen3-embedding-8b` | openrouter | 4096 | 186,875 | 0.7 s | 94.4 s | 10 | 951 / 36128 ms | 189,203 | 0.0019 |

Notes:
- Local build time grows with model size: 9–22 s for the ≤ 0.6B models, 74 s for Qwen3-4B, 120 s for Qwen3-8B
  (Q4_K_M, the whole model fits the 8 GB GPU). Query latency is 15–54 ms locally, dominated by the model, not HTTP.
- Cloud queries cost 330–950 ms each (network and provider queueing) — 10–40× a local query. `qwen/qwen3-embedding-8b`
  on OpenRouter had a p95 of 36 s (a few requests waited tens of seconds at the provider); one transient connection
  error was retried during the OpenAI runs.
- Corpus cost of a cloud build: $0.002 (Qwen3-8B), $0.004 (OpenAI small), $0.025 (OpenAI large), $0.028 (Gemini).
  Re-embedding is rare (cache), so cost is not a selection criterion at this corpus size.
