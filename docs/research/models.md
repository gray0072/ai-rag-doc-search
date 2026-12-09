# Models

> [Docs](../README.md) › Models

Candidate models with exact ids and their status on the owner's laptop (RTX 4070 Laptop GPU 8 GB VRAM, 63 GB RAM, LM
Studio) and on OpenRouter. Filled in during [I02](../plan/iterations/I02-ai-providers-caches.md); until then the
lists in [spec 05 §8](../spec/05-retrieval.md#8-embedding-model-candidates), [spec 05 §5](../spec/05-retrieval.md#5-reranking)
and [spec 06 §4](../spec/06-answering.md#4-chat-models) are the plan.

Status values: `works`, `not available`, `no API` (loads but the endpoint does not serve it), `too slow`.

## Embedding models

| Model id | Where | Dimensions | Max tokens | Prefixes | Status | Notes |
|---|---|---|---|---|---|---|
| `text-embedding-embeddinggemma-300m` | LM Studio | 768 | 2048 | `task: search result \| query: ` / `title: none \| text: ` | works (FilmSearch) | |
| `text-embedding-nomic-embed-text-v1.5` | LM Studio | 768 | 8192 | `search_query: ` / `search_document: ` | works (FilmSearch) | English only |

## Rerankers

| Model id | Where | Status | Notes |
|---|---|---|---|

## Chat models

| Model id | Where | Context | Status | Notes |
|---|---|---|---|---|
| `google/gemma-4-e4b` | LM Studio | | works (FilmSearch) | |
| `deepseek/deepseek-v4.1-flash-1017` | OpenRouter | | works (FilmSearch) | |
