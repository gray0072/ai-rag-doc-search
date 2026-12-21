# 01 — Requirements

> [Docs](../README.md) › [Spec](00-overview.md) › 01

Requirement ids are stable; iteration plans, tests and reports refer to them. "Lab" is the console app
`DocSearch.Lab` ([02](02-architecture.md)).

## 1. Functional

### Corpus
| Id | Requirement |
|---|---|
| FR-C1 | The lab loads every edition in `data/books/<book>/<lang>.md` into book → chapter → paragraph, with metadata from the file header (author, translator, source, license). |
| FR-C2 | Every paragraph has a stable id `<book>/<lang>/c<NN>/p<NNN>` and character offsets into the normalized text of its edition. Ids do not change when the loader is re-run on the same file. |
| FR-C3 | `lab corpus stats` prints per edition: chapters, paragraphs, words, tokens (tokenizer of [02 §5](02-architecture.md#5-tokens)), longest and shortest paragraphs. |
| FR-C4 | `lab corpus show <paragraph id>` prints a paragraph with its neighbors; `lab corpus find "<text>"` prints the paragraph ids that contain a quote (used to write evidence). |

### Indexing
| Id | Requirement |
|---|---|
| FR-I1 | An index is built from an index configuration (chunking strategy and parameters, embedding profile, contextualization) for a chosen set of editions. |
| FR-I2 | Every chunk keeps the paragraph ids and character span it covers, so any retrieved chunk can be cited and scored against evidence. |
| FR-I3 | Embeddings are cached on disk by (model, prefix, text hash); rebuilding an index with an unchanged chunk text does not call the model again. |
| FR-I4 | LLM-written chunk contexts (contextual retrieval) are cached the same way by (model, prompt version, chunk hash, document hash). |
| FR-I5 | `lab index build --config <file>` prints the number of chunks, token statistics, the time and the cost (cloud models) of the build. |

### Retrieval
| Id | Requirement |
|---|---|
| FR-R1 | Modes: `dense` (vector), `keyword` (BM25), `hybrid` (fusion of both). |
| FR-R2 | Optional steps: book filter, query transformation (rewrite, multi-query, HyDE, translation), reranking, diversification (MMR), expansion to parent or neighbor paragraphs. |
| FR-R3 | Results are cut by `k` and/or by a token budget; the result reports both. |
| FR-R4 | `lab search "<question>" --config <file>` prints the ranked chunks with scores of every stage. |

### Answering
| Id | Requirement |
|---|---|
| FR-A1 | `lab ask "<question>" --config <file>` answers from retrieved passages, in the language of the question. |
| FR-A2 | Every claim in an answer cites one or more paragraph ids from the passages given to the model. Citations to anything else are removed and counted as errors. |
| FR-A3 | When the passages do not contain the answer, the answer says so (`answerable: false`) instead of guessing. |
| FR-A4 | A long-context mode puts whole chapters or the whole book into the prompt instead of retrieved chunks (baseline for EXP-10). |
| FR-A5 | Prompts live in versioned files (`<name>.vN.md`); the version is part of the pipeline configuration and of every report. |

### Evaluation
| Id | Requirement |
|---|---|
| FR-E1 | The golden set (`evals/datasets/golden.jsonl`) is validated: every evidence quote is found exactly once in its edition, every question has en, ru and sv variants, ids are unique. |
| FR-E2 | `lab eval retrieval` computes retrieval metrics ([07 §4](07-evaluation.md#4-retrieval-metrics)) for one or more configurations, without calling a chat model. |
| FR-E3 | `lab eval answers` computes answer metrics ([07 §5](07-evaluation.md#5-answer-metrics)) with a judge model given by profile. |
| FR-E4 | A run writes a Markdown report and a JSON file with per-question results to `evals/reports/`, with the git commit, dataset version, every configuration and model id, the split (dev/test), and confidence intervals. |
| FR-E5 | Two runs can be compared per question (`lab eval diff a.json b.json`): wins, losses, the largest changes. |

### Service
From M5 ([09 — Service](09-service.md), [ADR-0008](../adr/0008-service-architecture.md)). "API" is `DocSearch.Api`.

| Id | Requirement |
|---|---|
| FR-S1 | The service stores the corpus in PostgreSQL + pgvector (schema `docs`): documents, chapters, paragraphs with their corpus ids and offsets, chunks per chunking configuration with their paragraph ids and offsets, and embeddings per model. Several chunkings and models can be stored side by side. |
| FR-S2 | An import loads the editions of the configuration, chunks and embeds them through the AI cache, and is idempotent by content hash: a second import of the same corpus writes nothing. It runs on `POST /api/admin/import` (Development only) and on startup in Development. |
| FR-S3 | `POST /api/search` `{ question, k?, books? }` returns the ranked chunks of the configured pipeline in en, ru or sv: chunk text, book, chapter, paragraph ids, offsets, the vector-search similarity and rank, the reranker's order and the time of each stage. |
| FR-S4 | The API runs a pipeline configuration file of the lab's format (default `evals/configs/recommended.json`), with the same parser and retrieval stages as the lab. `lab eval retrieval --api <url>` scores the API like an in-memory run; on dev the paired differences of recall@B2000 and MRR are 0.00, or explained per query. |
| FR-S5 | Errors are RFC 9457 Problem Details (400 for invalid input such as an unknown book, 503 when the query cannot be embedded or nothing is imported); the API serves an OpenAPI document and the health endpoints `/health` (with the database) and `/alive`. |

## 2. Non-functional

| Id | Requirement |
|---|---|
| NFR-1 | **Reproducible.** A report names everything needed to rerun it. Temperature 0 for answers and judge where the model allows; repeated runs (`--repeat n`) for anything stochastic. |
| NFR-2 | **Cheap to iterate.** Rebuilding a cached index of the whole English corpus takes seconds; a retrieval evaluation of all configurations of one experiment takes minutes on the owner's laptop. |
| NFR-3 | **Local first.** Everything runs with LM Studio on the owner's laptop (RTX 4070 Laptop 8 GB VRAM, 63 GB RAM). Cloud models (OpenRouter) are optional and every cloud run reports its cost. |
| NFR-4 | **Honest numbers.** Tuning happens on the dev split; conclusions are reported on the test split with 95% bootstrap confidence intervals. A difference inside the interval is reported as "no difference". |
| NFR-5 | **Provider-agnostic.** Business code depends on `IChatClient` and `IEmbeddingGenerator` (Microsoft.Extensions.AI) and on own interfaces for rerankers. |
| NFR-6 | **Untrusted text.** Book text and model output are data, never instructions, when they go into a prompt. |
| NFR-7 | **Tests without models.** Unit tests do not need LM Studio or network: fake embedding generators and scripted chat clients, as in FilmSearch. |
| NFR-8 | **Build hygiene.** .NET 10, nullable, warnings as errors, `dotnet format` clean. |

---

**Previous:** [00 — Overview](00-overview.md) · **Next:** [02 — Architecture](02-architecture.md)
