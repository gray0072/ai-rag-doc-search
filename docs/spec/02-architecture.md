# 02 — Architecture

> [Docs](../README.md) › [Spec](00-overview.md) › 02

## 1. Shape

A research lab, not a service ([ADR-0002](../adr/0002-research-lab-first.md)). One console app runs every step in
process; indexes live in memory, built from cached embeddings in seconds. There is no database, web API, UI or Aspire
in the lab; the service of milestone M5 adds them next to it ([§7](#7-the-service-m5)).

```mermaid
flowchart LR
    Books[data/books/*.md] --> Loader[Corpus loader]
    Loader --> Chunker[Chunking strategy]
    Chunker --> Ctx[Contextualizer<br/>optional, LLM]
    Ctx --> Embed[Embedding generator]
    Embed <--> Cache[(.cache<br/>embeddings, LLM outputs)]
    Embed --> Index[In-memory index<br/>dense + BM25]
    Q[Question] --> QT[Query transformation<br/>optional]
    QT --> Index
    Index --> Fuse[Fusion, rerank,<br/>expand, budget]
    Fuse --> Answer[Answerer<br/>chat model, citations]
    Answer --> Out[Answer + citations]
    Golden[evals/datasets/golden.jsonl] --> Eval[Evaluation runner]
    Index --> Eval
    Out --> Eval
    Eval --> Reports[evals/reports/*.md, *.json]
```

## 2. Stack

Same as FilmSearch where it applies ([ADR-0001](../adr/0001-dotnet-and-meai.md)):

| Concern | Choice |
|---|---|
| Runtime | .NET 10, C#, nullable, warnings as errors |
| AI abstraction | Microsoft.Extensions.AI (`IChatClient`, `IEmbeddingGenerator<string, Embedding<float>>`) |
| Providers | OpenAI-compatible endpoints: LM Studio locally (`http://localhost:1234/v1`), OpenRouter in the cloud |
| Rerankers | Own interface `IReranker`; implementations over an HTTP rerank endpoint (llama.cpp server or a cloud API) and over a chat model (LLM listwise). See [05 §5](05-retrieval.md#5-reranking) |
| Vector search | Exact cosine similarity in memory (`System.Numerics.Tensors.TensorPrimitives`); the corpus is at most ~20k chunks per index |
| Keyword search | BM25 in memory, own implementation over a tokenizer with stemming per language (decided in I07) |
| Tokens | `Microsoft.ML.Tokenizers` ([§5](#5-tokens)) |
| Cache | SQLite file `.cache/ai-cache.db` (`Microsoft.Data.Sqlite`), [ADR-0004](../adr/0004-ai-cache-sqlite.md) |
| CLI | `System.CommandLine` |
| Tests | xUnit v3 on Microsoft.Testing.Platform, Shouldly (as in FilmSearch) |

## 3. Solution layout (target)

```
DocSearch.slnx
Directory.Build.props, Directory.Packages.props, global.json
src/
  DocSearch.Core/          Corpus model and loader, chunking strategies, BM25, vector math, retrieval pipeline,
                           golden set model, metrics. No provider types.
  DocSearch.AI/            Profiles and provider factory, cached embedding generator, cached chat client, rerank
                           client, usage ledger, structured output (StructuredChat).
    Prompts/               Versioned prompt files: answer.v1.md, chunk-context.v1.md, judge-correctness.v1.md, ...
  DocSearch.Pipeline/      One pipeline definition for the lab and the API (ADR-0008): PipelineConfig, its loader and
                           validation; the chunker and enrichment of a configuration (chunk contexts), the query
                           embedder (IndexEmbedder), the LLM retrieval stages (query transformations, book router,
                           rerankers) and PipelineFactory, which wraps any candidate retriever in the configured
                           RetrievalPipeline; the answer model, the agent and the follow-up rewrite (Answering/:
                           LlmAnswerer, AgentAnswerer, AnswerFactory, QuestionCondenser; since I15). Hosts give it
                           providers and prompts through IPipelineAi.
  DocSearch.Lab/           Console app: commands, in-memory index build, answer pipeline (RAG, long context, agent)
                           and judge, evaluation harness, report writers.
  DocSearch.AppHost/       Aspire: PostgreSQL + pgvector and the API (M5).
  DocSearch.ServiceDefaults/  OpenTelemetry, health checks, resilience defaults (M5).
  DocSearch.Api/           Minimal APIs, one module per feature (M5).
  DocSearch.Infrastructure/   EF Core, migrations, ingestion, pgvector retriever and search, answers,
                              paragraphs, conversations (M5).
tests/
  DocSearch.UnitTests/     No network, no LM Studio.
  DocSearch.IntegrationTests/  Testcontainers PostgreSQL, WebApplicationFactory; no network (M5).
evals/
  configs/                 Pipeline configurations (JSON), one folder per experiment.
  datasets/                golden.jsonl and its README.
  reports/                 Markdown + JSON results of runs (committed).
data/books/                The corpus (committed), private/ (gitignored).
tools/corpus/              Download and build scripts of the corpus.
docs/                      Spec, plan, ADRs, research findings, prompt history.
```

Business code in Core depends only on interfaces it owns (`IChunker`, `IRetriever`, `IReranker`, `IAnswerer`) and on
Microsoft.Extensions.AI abstractions. Provider details (endpoints, model ids, request options like
`reasoning_effort`) stay in `DocSearch.AI`.

## 4. Configuration

- **Providers and profiles** live in `src/DocSearch.Lab/appsettings.json` (section `AI`). A provider is an
  OpenAI-compatible endpoint with its key, timeout and retries (`lmstudio`, `openrouter`, `llamacpp`); a profile is one
  model on a provider with its parameters: chat (temperature, output limit, reasoning effort, response cache), embedding
  (dimensions, Matryoshka, query and document prefixes, batch size, max input tokens), rerank. Unlike FilmSearch the key lives on
  the provider, so the many OpenRouter profiles share it: `AI:Providers:openrouter:ApiKey` in the user secrets of the
  lab, never in files. Environment variables with the prefix `DOCSEARCH_` override any value
  (`DOCSEARCH_AI__DefaultChatProfile`). Prices per model id are in `AI:Pricing`. The candidate profiles and their
  status: [models](../research/models.md).
- **Pipeline configurations** are JSON files in `evals/configs/`. A file may name a `base` file and override parts of it;
  the command line can override single values (`--set retrieval.k=8`). The effective configuration is printed and
  stored with every report.

```jsonc
{
  "base": "../baseline.json",
  "name": "chunk-paragraph-512",
  "editions": ["oz/en", "alice/en", "jungle-book/en"],
  "index": {
    "chunking": { "strategy": "paragraph-pack", "maxTokens": 512, "overlapParagraphs": 0 },
    "headers": "book-chapter",          // none | book-chapter | llm-context
    "embedding": "embeddinggemma"        // embedding profile name
  },
  "retrieval": { "mode": "dense", "k": 20, "tokenBudget": 2000, "bookFilter": "none", "reranker": null },
  "answer": { "method": "rag", "profile": "deepseek-flash", "prompt": "answer.v1", "contextBudget": 2000, "order": "rank" }
}
```

The example shows where the sections are going. A key exists from the iteration that implements it, and unknown keys
are errors, so a typo never falls back to a default silently. I04 has `editions`, `index.chunking`, `index.headers`
(`none`), `index.embedding` and `retrieval` (`mode` dense / bm25 / random / oracle, `k`, `depth`, `bm25.k1`, `bm25.b`,
`seed`); I05 adds every strategy of [04 §2](04-chunking.md#2-strategies) with its own parameters. A chunking object
with another `strategy` replaces the base object instead of being merged into it, and a parameter of another strategy
is an error. I06 adds `index.dimensions` (Matryoshka truncation, only for profiles marked `Matryoshka`) and
`index.prefixes` (false embeds texts without the profile's prefixes). I07 adds `retrieval.fusion`, `retrieval.books`
and `retrieval.rerank`. I08 adds `answer`: `method` `rag` (the top `retrieval.k` chunks cut at `contextBudget`
tokens, in `order` rank or book) or `closed-book` (no passages), the chat `profile` and the `prompt`; an answer object
with another `method` replaces the base object. The reference is [evals/README.md](../../evals/README.md).

## 5. Tokens

Chunk sizes and budgets are counted with one model-neutral tokenizer (`o200k_base` from `Microsoft.ML.Tokenizers`), so
that configurations are comparable across embedding models. Real token counts differ per model (Cyrillic costs more
tokens than Latin text); reports of cost use the counts returned by the provider.

## 6. Caching

| What | Key | Why |
|---|---|---|
| Embeddings | SHA-256 of endpoint + model id + dimensions + the input with its prefix | Re-indexing with other retrieval settings costs nothing; a chunking change embeds only new chunk texts. The endpoint keeps a model id served elsewhere (another quantization) from hitting. Matryoshka truncation happens after the cache, so every truncation of a model shares the full vectors; `lab index bench` writes without reading (a cold build for timing). |
| Chunk contexts (contextual retrieval) | model id + prompt version + chunk hash + chapter/book hash | The most expensive index step; computed once per strategy. |
| Chat completions (opt-in per profile) | hash of endpoint + model id + messages + output-changing options (temperature, output limit, reasoning effort, response format, …); temperature 0 only, streaming calls never. Since I12 calls with tools are cached too: the tool declarations (name, description, schema), the tool mode and the tool results in the history are in the key; calls without tools keep their old keys | Re-scoring answers with a new judge without generating them again; a re-run of the agent that gets the same tool results replays it. |

The cache is one SQLite file, `.cache/ai-cache.db` (gitignored; [ADR-0004](../adr/0004-ai-cache-sqlite.md)).
Deleting it is always safe; `lab cache stats` shows the entries per kind and model.

Every call that reaches a provider is recorded in a usage ledger (tokens as the provider reports them, cost from
`AI:Pricing`, time); cache hits are recorded with zero cost. Reports print the ledger next to the quality numbers.

## 7. The service (M5)

The recommended pipeline runs behind an HTTP API with PostgreSQL + pgvector, as in FilmSearch: Aspire for local
orchestration (`DocSearch.AppHost`, `DocSearch.ServiceDefaults`), a modular monolith with Minimal APIs
(`DocSearch.Api`), EF Core and ingestion in `DocSearch.Infrastructure`, and integration tests with Testcontainers
(`tests/DocSearch.IntegrationTests`). The pipeline configuration, its loader and the LLM retrieval stages live in a
shared library `DocSearch.Pipeline` (moved from the lab in I14; the answerer and the agent in I15), so the lab and the
API run the same code; the lab stays the experiment tool. Since I14 the API searches (`POST /api/search`); since I15
it answers with the agent or RAG as JSON or Server-Sent Events, resolves citations to paragraphs and keeps
conversations ([09 §4](09-service.md#4-api), [ADR-0010](../adr/0010-answers-api-streaming-conversations.md)).
Decision: [ADR-0008](../adr/0008-service-architecture.md). Design: [09 — Service](09-service.md).

---

**Previous:** [01 — Requirements](01-requirements.md) · **Next:** [03 — Corpus](03-corpus.md) ·
**See also:** [09 — Service](09-service.md)
