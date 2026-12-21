# Runs on the test split

Written by `lab eval retrieval` and `lab eval answers` for every run with `--split test` or `all` (spec 07 §6).

| Date | Commit | Experiment | Split | Runs |
|---|---|---|---|---|
| 2026-12-10 | `48c1d1c+dirty` | EXP-01 | test | `random`, `bm25`, `dense`, `oracle` |
| 2026-12-10 | `48c1d1c+dirty` | EXP-01 | test | `random`, `bm25`, `dense`, `oracle` |
| 2026-12-10 | `48c1d1c+dirty` | EXP-01 | test | `random`, `bm25`, `dense`, `oracle` |
| 2026-12-10 | `35f7a14+dirty` | EXP-02 | test | `fixed-512`, `fixed-256`, `sentence-pack-256`, `sentence-pack-512`, `paragraph-pack-256`, `paragraph-pack-512`, `paragraph-64-512`, `sentence-window-1`, `sentence-window-2`, `parent-child-128-512`, `parent-child-128-1024`, `semantic-p95` |
| 2026-12-10 | `35f7a14+dirty` | EXP-03 | test | `fixed-512`, `fixed-128`, `fixed-256-o51`, `paragraph-pack-128`, `paragraph-pack-256`, `paragraph-pack-256-o1`, `parent-child-128-256` |
| 2026-12-11 | `2e2873d+dirty` | EXP-04 | test | `embeddinggemma`, `nomic`, `qwen3-emb-0.6b`, `qwen3-emb-4b`, `qwen3-emb-8b`, `qwen3-emb-8b-no-prefixes`, `bge-m3`, `e5-instruct`, `openai-3-small`, `openai-3-large`, `gemini-embedding`, `gemini-embedding-768`, `qwen3-emb-8b-cloud` |
| 2026-12-11 | `7488af1+dirty` | EXP-06 | test | `none`, `llm-deepseek-flash-20`, `qwen3-reranker-8b-cloud-20`, `hybrid-weighted-w0.7`, `books-router-deepseek` |
| 2026-12-11 | `88d2470+dirty` | EXP-07 | test | `deepseek-flash-b4000`, `deepseek-flash`, `closed-book-deepseek-flash` |
| 2026-12-11 | `88d2470+dirty` | EXP-07 | test | `gemma-12b-qat`, `closed-book-gemma-12b-qat` |
| 2026-12-15 | `04b3fe6+dirty` | EXP-08 | test | `none-dense`, `book-chapter-dense`, `llm-context-deepseek-dense`, `none`, `llm-context-deepseek` |
| 2026-12-15 | `04b3fe6+dirty` | EXP-09 | test | `none`, `hyde+original`, `multi-query-5`, `none-dense`, `hyde+original-dense`, `multi-query-5-dense`, `rewrite-dense` |
| 2026-12-21 | `31b2fd9+dirty` | EXP-10 | test | `rag`, `long-oracle-chapter`, `long-retrieved-chapter`, `long-book`, `long-all` |
| 2026-12-21 | `3ed22c9+dirty` | EXP-11 | test | `en`, `translate`, `translate+original`, `en-dense`, `translate-dense`, `translate+original-dense`, `bm25-translate` |
| 2026-12-21 | `3ed22c9+dirty` | EXP-11 | test | `en`, `translate`, `native` |
| 2026-12-21 | `9971d88+dirty` | EXP-12 | test | `rag`, `multi-query`, `agent-3`, `agent-6` |
| 2026-12-21 | `d60b401+dirty` | EXP-13 | test | `rag`, `agent-6`, `routed-book` |
| 2026-12-21 | `d60b401+dirty` | EXP-13 | test | `pp128-gemini-context-dense`, `pp128-gemini-context-rerank`, `pp128-gemini-none-dense`, `pp128-gemini-none-rerank`, `pp128-qwen3-context-dense`, `pp128-qwen3-context-rerank`, `pp128-qwen3-none-dense`, `pp128-qwen3-none-rerank`, `pp256-gemini-context-dense`, `pp256-gemini-context-rerank`, `pp256-gemini-none-dense`, `pp256-gemini-none-rerank`, `pp256-qwen3-context-dense`, `pp256-qwen3-context-rerank`, `pp256-qwen3-none-dense`, `pp256-qwen3-none-rerank` |
