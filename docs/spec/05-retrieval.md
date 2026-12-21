# 05 — Retrieval

> [Docs](../README.md) › [Spec](00-overview.md) › 05

## 1. Pipeline

```
question
  → [book filter]            none | given | routed (classifier picks the book, or "all")
  → [query transformation]   none | rewrite | multi-query | HyDE | translate-to-en | step-back
  → candidates               dense and/or BM25, top N each (N ≈ 50)
  → [fusion]                 RRF (k) or weighted scores, for hybrid
  → [rerank]                 none | cross-encoder | LLM listwise, on the top M (M ≈ 20–50)
  → [diversify]              none | MMR (λ)
  → [expand]                 none | parent | ±n neighbor paragraphs
  → cut                      top k and/or token budget
```

Every stage records its scores and timing per question, so reports can show where a relevant chunk was lost. The
result of the pipeline also keeps the candidate list before the reranker (`RetrievalResult.Candidates`), so the service
can show each hit's candidate rank and similarity ([09 §4](09-service.md#post-apisearch)).

## 2. Dense search

- Cosine similarity, exact, in memory ([ADR-0002](../adr/0002-research-lab-first.md)). At ≤ 20k vectors an exact scan
  takes well under a millisecond; FilmSearch measured HNSW in pgvector as practically exact at this scale, so an ANN
  index is not a research variable here.
- Embedding prefixes (task instructions) belong to the model and are part of the embedding profile, as in FilmSearch
  (`QueryPrefix`, `DocumentPrefix`); a configuration can switch them off (`index.prefixes: false`). EXP-04: they help
  EmbeddingGemma and e5 a little, and **hurt Qwen3-Embedding** (served as GGUF by LM Studio) at every size, so Qwen3
  runs without its instruction.
- Matryoshka models (EmbeddingGemma, Qwen3-Embedding, OpenAI text-embedding-3, Gemini) can be truncated to fewer
  dimensions (`index.dimensions`; the index renormalizes). EXP-04: 256 dimensions cost 4–9 points, mostly on Russian
  and Swedish questions; Gemini at 768 loses nothing. The lab keeps full vectors (~1k chunks); truncation is a
  storage choice for a service.
- The service (M5) runs the same pipeline with the candidates from pgvector instead of memory
  ([09 §4](09-service.md#vector-query)); its vector storage is an exact scan by default, with an HNSW index on `halfvec` behind a setting
  ([ADR-0009](../adr/0009-vector-storage-pgvector.md)).

## 3. Keyword search (BM25)

- BM25 (`k1`, `b` tunable) over tokens with lower-casing and stemming per language (English Porter/Snowball; Russian and
  Swedish Snowball for EXP-11). **Own implementation** (decided in I07: it is 100 lines, exact and fast enough, ~0.1 ms
  per query; a library such as Lucene.NET would add a large dependency for nothing EXP-05 needs): Okapi BM25 with the
  Lucene idf, words of letters and digits, possessive `’s` removed, Lucene's 33 English stop words, the original Porter
  stemmer (`Core/Text/EnglishAnalyzer`, `Core/Retrieval/Bm25Retriever`).
- **Russian and Swedish (I11)**: own implementations of the Snowball Russian and Swedish stemmers with the Snowball stop
  word lists (`Core/Text/RussianStemmer`, `SwedishStemmer`, `TextAnalyzers`), for the same reason as Porter: small,
  exact, no Lucene. An index with several languages is one BM25 index per language (own idf and average length); the
  query is analyzed once per language and each chunk is scored with the terms of its own language.
- EXP-05: `k1` and `b` do not matter on this corpus (English dev recall@B2000 0.70–0.74 over k1 0.6–2.0 × b 0.3–1.0);
  the Lucene defaults 1.2 / 0.75 stay.
- Fiction has strong rare words (Kalidah, Hathi, Mock Turtle, Bandar-log) where keywords beat vectors, and paraphrased
  questions ("the cat that disappears leaving its grin") where vectors win. Hybrid should get both; EXP-05 measures it.
- A Russian or Swedish question against the English text gets nothing from BM25 unless the query is translated first.
  EXP-11: translated (`translate-to-en`), Russian BM25 goes from 0.00 to 0.72 recall@10 (English BM25: 0.74), but hybrid
  stays worse than dense Gemini in every language.

## 4. Hybrid

- Reciprocal Rank Fusion: `score = Σ wᵢ / (k + rank)`; FilmSearch tuned `k` on its catalog. Here `k`, the weights and
  the candidate depth were tuned again on the dev split (`retrieval.mode: hybrid`, `retrieval.fusion`).
- Weighted fusion of min-max normalized scores as the alternative.
- **Result of EXP-05**: hybrid is worse than dense Gemini retrieval in every variant on dev (RRF k 60: −0.08
  recall@B2000) and at best equal (weighted fusion, dense weight 0.7; equal on test too). Gemini already finds rare
  names; BM25 adds noise, most for Swedish questions. The baseline has no BM25 ([ADR-0006](../adr/0006-llm-listwise-reranking.md)).

## 5. Reranking

A reranker reads the question and each candidate together, which a bi-encoder embedding cannot do. Candidates
(I02 checked which run; ids, speed and prices in [models](../research/models.md#rerankers)):

| Kind | Candidates | How it runs |
|---|---|---|
| Cross-encoder, local | `bge-reranker-v2-m3` (multilingual), `Qwen3-Reranker-0.6B` / `4B`, Jina reranker v2 multilingual | LM Studio has no rerank endpoint; a llama.cpp `llama-server --reranking` process (`/v1/rerank`) serves GGUF rerankers locally (I02: bge-reranker-v2-m3 and Qwen3-Reranker-0.6B work, ~0.5 s for 20 paragraphs). |
| Cross-encoder, cloud | Cohere Rerank 5, Qwen3-Reranker-8B, others | OpenRouter's `/rerank` endpoint (same key as chat; list under `/rerank/models`), so no extra provider account. |
| LLM listwise | The chat models of [06 §4](06-answering.md#4-chat-models) | The model gets the question and 20 numbered passages and returns the ids in order (JSON Schema). Slow, but needs no extra server. |

Measured per reranker: retrieval gain, latency per question, cost. A reranker is adopted only if it beats the
pipeline without it on the test split by more than the confidence interval.

Configuration: `retrieval.rerank` with `method` `cross-encoder` (a rerank profile; scores cached per question and
passage) or `llm` (a chat profile and the prompt `rerank-listwise.v1`: JSON Schema, one retry with the errors, then the
usable part of the ranking followed by the rest in input order, counted in the report). The first `depth` candidates
are reordered; the rest follow unchanged.

**Result of EXP-06** ([findings](../research/findings.md), [ADR-0006](../adr/0006-llm-listwise-reranking.md)): the
baseline reranks the top 20 with LLM listwise `deepseek-flash` (test recall@B2000 0.91 vs 0.82, MRR 0.86 vs 0.71;
~0.75 s and $0.24 per 1000 queries). Both local cross-encoders make retrieval worse on top of Gemini, Cohere Rerank 5
fast is equal to none, Qwen3-Reranker-8B helps only the top ranks; a small local LLM (Gemma 4 E4B) returns incomplete
rankings. Depth 50 adds nothing over 20.

## 6. Query transformations

| Id | What | Expected effect |
|---|---|---|
| `rewrite` | An LLM turns a conversational or vague question into a search query. | Helps vague questions; may drift. |
| `multi-query` | An LLM writes 3–5 variants; results are fused with RRF. | Recall up, cost and latency up. |
| `hyde` | An LLM writes a hypothetical answer passage; its embedding is the query. | Bridges question style and narrative style ("Who…?" vs "The Lion said…"). |
| `step-back` | An LLM writes a more general question first ("What happens in the Emerald City?"). | Context for multi-hop questions. |
| `translate-to-en` | An LLM translates a ru or sv question to English. | Enables BM25 and maybe beats the multilingual embedding (EXP-11). |

Implementation (I09): `retrieval.query` with a chat profile and a versioned prompt per method (`query-rewrite.v1`,
`query-multi.v1`, `query-hyde.v1`, `query-step-back.v1`). The model writes the texts in English, the language of the
index (so a ru or sv question is also translated: compare per language). Each text is searched on its own and the
lists are fused with RRF (k 60); `original: true` (default for `multi-query` and `step-back`) adds the question as asked.
The book router and the reranker read the question as asked. HyDE passages go through the query encoder (with
Gemini, which has no prefixes, this is the same as the document encoder).

**Result (EXP-09): the default stays "the question as asked".** On dev no transformation changed retrieval with the
reranker (step-back and HyDE alone were slightly worse) and each costs 1–3 s per query. On test, `multi-query` (5,
with the question) was better with the reranker (recall@B2000 +0.04, MRR +0.07) and HyDE with the question was better
without it; dev, near its ceiling, did not show this, so it is a candidate for the final combination (I13), not a
default ([findings](../research/findings.md)).

**`translate-to-en` (I11, EXP-11)**: prompt `query-translate-to-en.v1`, a faithful translation with the names of the
English original; an English question is searched as asked without a call. Result: not a default. With Gemini and the
reranker, ru and sv questions already retrieve as well as English ones on dev; on test it is slightly better (ru and
sv recall@10 0.89 → 0.93) and the answers do not change. With a weaker embedding (EmbeddingGemma) it closes the
Swedish gap (recall@10 0.65 → 0.75, English 0.76): use it with local embeddings.

**Translated editions (I11, EXP-11)**: an index may hold translations (`editions` with `alice/ru`, …);
`retrieval.editionLanguages` limits a question to the editions in its language (`question`) or to those and the English
originals (`question+en`); default `any`. Result: not used. Answers from the translations are worse (test correctness
−0.09), because the translations change content (most the free Russian *Alice*); with the original in the same ranking
the answer model still prefers the passages in the question's language.

## 7. Book routing

Questions usually concern one book. Options: search all books (baseline), a given filter (upper bound: the evaluation
knows the book), or routing by an LLM classifier or by the books of the top hits (`retrieval.books`: `oracle`, `router`
with the prompt `book-router.v1`, `vote`). The filter is applied before the top k is taken.

**Result of EXP-05**: even the oracle filter gains nothing with Gemini; the LLM router is right on 96–97% of queries and
misroutes 2% on test. The baseline searches all books. Routing may matter again for a larger library or a weaker
retriever.

## 8. Embedding model candidates

From the FilmSearch I05/I06 benchmark (same laptop): EmbeddingGemma 300M handled en/ru/sv well (top-1 10/10/8 on a
small test, translation pairs 10/10), nomic-embed-text v1.5 is effectively English-only (Russian top-1 2/10). Candidates
for EXP-04 (exact ids, prefixes, speed and status from I02 in [models](../research/models.md#embedding-models)):

| Model | Where | Dimensions | Notes |
|---|---|---|---|
| `text-embedding-embeddinggemma-300m` | LM Studio | 768 (Matryoshka 512/256/128) | FilmSearch default; multilingual; 2k context. |
| `text-embedding-nomic-embed-text-v1.5` | LM Studio | 768 | English baseline; long context. |
| Qwen3-Embedding 0.6B / 4B / 8B | LM Studio (GGUF), 8B also on OpenRouter | 1024 / 2560 / 4096 (Matryoshka) | Strong on multilingual benchmarks; instruction prefix on the query. 8B is slow on 8 GB VRAM. |
| BGE-M3 | LM Studio (GGUF) | 1024 | Multilingual, 8k context; dense only through the OpenAI-compatible API. |
| multilingual-e5-large-instruct | LM Studio (GGUF) | 1024 | `query:` / `passage:` style prefixes; 512-token limit. |
| OpenAI `text-embedding-3-small` / `-large` | OpenRouter | 1536 / 3072 (Matryoshka) | Cheap cloud baseline. |
| Google Gemini embedding | OpenRouter | 3072 (Matryoshka) | Strong multilingual cloud candidate. |

**Result of EXP-04** ([findings](../research/findings.md), [ADR-0005](../adr/0005-research-baseline-cloud-embedding.md)):
the baseline uses `gemini-embedding` (test recall@B2000 0.82 vs 0.71 for EmbeddingGemma); EmbeddingGemma stays the
offline default of the lab; Qwen3-Embedding-8B without the instruction is the best local model (0.85 on test, equal
to Gemini; 4.7 GB of VRAM). nomic fails ru/sv; Qwen3-0.6B, OpenAI 3-small and e5 are clearly weaker.

Selection criteria, in this order: test-split recall at a fixed token budget, cross-lingual recall (ru/sv questions),
index build time on the laptop, query latency, cost, context length (must fit the largest chunk).

---

**Previous:** [04 — Chunking](04-chunking.md) · **Next:** [06 — Answering](06-answering.md)
