# ADR-0009 — Vector storage in pgvector: exact scan by default, an HNSW index on halfvec behind a setting

> [Docs](../README.md) › [ADRs](README.md) › ADR-0009

- **Status:** Accepted
- **Date:** 2026-12-21
- **Iteration:** I14

## Context
The service stores the chunk vectors in PostgreSQL with pgvector ([spec 09 §2](../spec/09-service.md#2-data-model)):
one table `docs.chunk_embeddings` with an untyped `vector` column, a `model` and a `dimensions` column, so that several
models and chunkings can live side by side (as FilmSearch
[ADR-0008](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0008-vector-storage-per-dimension.md)).
The recommended configuration embeds with Gemini (`google/gemini-embedding-001`, 3072 dimensions).

Forces:
- **pgvector's limits.** A column has no dimension limit that matters here, but an HNSW index on `vector` allows at
  most 2000 dimensions, on `halfvec` (16-bit floats) at most 4000. An index on an untyped column must be a partial
  expression index per dimension, and the query must repeat its expression and predicate.
- **Parity.** The service must retrieve what the lab measured (I14 acceptance: the paired differences of recall@B2000
  and MRR on dev are 0.00). HNSW is approximate: a candidate the graph walk misses never reaches the reranker.
- **Size.** Today 930 chunks of one configuration (the three English books). I17 adds uploaded documents and versions:
  a few books more, a few thousand chunks, not millions.
- AI note: an exact scan compares the question with every vector, so its cost grows with the corpus; HNSW walks a
  proximity graph and reads a few hundred vectors whatever the size, at the price of sometimes missing a neighbor.

## Options
1. **Exact scan** of the full `vector(3072)` values (`e.vector <=> @query`, sorted, top `depth`). Exact, the same
   ranking as the in-memory index. Linear in the number of vectors.
2. **HNSW on `halfvec(3072)`**: `CREATE INDEX … USING hnsw ((vector::halfvec(3072)) halfvec_cosine_ops) WHERE
   dimensions = 3072`; the query takes the top `depth` from the index (`hnsw.ef_search`, iterative scan for filters) and
   orders them by the exact distance of the full vectors. Sub-linear; approximate; half the bytes per vector in the
   index.
3. **Matryoshka truncation to 768 dimensions** (`vector(768)`), then an ordinary HNSW index on `vector`. EXP-04 saw no
   loss for Gemini at 768 (dev +0.00, test −0.01 [−0.03, +0.01]), but it is another configuration: a new embedding of
   the corpus (the cache keys include the dimensions), a new index identity, and a config file that differs from the
   measured `recommended.json`. Not measured again here: at this size it solves no problem, and it would break the
   parity check by construction.

## Measurements
Dev split, 183 queries (61 questions × en/ru/sv), the service with `k` = 100 against the same service in exact mode,
query vectors and rerank answers from the AI cache (scripts sent the questions to `POST /api/search`; the lab's parity
run is the [i14-hnsw report](../../evals/reports/2026-12-21_EXP-M5_i14-hnsw.md)). HNSW `m = 16`, `ef_construction = 64`:
the index of 930 vectors takes 7.4 MB and 1.3 s to build (the table with its TOASTed vectors: 13 MB).

| Mode | Plan | Top-100 overlap with exact (mean / min) | Queries that lose a candidate | Top-20 overlap | `search` stage median / p95 |
|---|---|---|---|---|---|
| Exact (default) | Seq Scan + top-N sort | 1 | — | 1 | 19 / 26 ms |
| Hnsw, the planner's own choice | scan + sort on the halfvec expression (the index is not used at 930 rows) | 0.9998 / 0.99 | 4 (one chunk each, at rank ~100: halfvec precision) | 1.00 | 67 / 83 ms |
| Hnsw, index forced (`enable_seqscan`, `enable_sort` off), `ef_search` 200 | Index Scan using `ix_chunk_embeddings_hnsw_3072` | **0.9981 / 0.97** | 29 (1–3 chunks each, at exact ranks 31–100) | **1.00** | 36 / 75 ms |
| Same, `ef_search` 1000 | index | 0.9995 / 0.99 | 10 | 1.00 | 33 / 41 ms |
| Same, `ef_search` 200, 200 candidates re-sorted exactly | index | 0.9986 / 0.97 | 21 | 1.00 | 47 / 59 ms |

- **Parity through the index** (forced, `ef_search` 200, the lab's `eval retrieval --api`): 183 of 183 queries have
  the same top 10 and the same value of every metric; recall@B2000 0.9429 and MRR 0.9135 in both runs, paired
  differences 0.00 [0.00, 0.00]. Every HNSW top 20 equals the exact top 20, so the reranker saw the same passages and
  its answers came from the cache. The 35 missed chunks were at exact ranks 31–100 (9 of them at rank 100),
  where only the MRR of a question whose first evidence chunk sits there could change; none did.
- **Latency.** At 930 vectors HNSW is not faster: the index scan itself takes 2–3 ms (`EXPLAIN ANALYZE`), but the query
  then reads 100 full vectors (12 KB each, TOAST) for the exact re-sort and joins the chunk texts; the exact scan reads
  all 930 and still takes ~20 ms. Left to itself, the planner estimates the scan as cheaper and skips the index, and a
  scan on the halfvec expression is the slowest variant (930 casts per query).
- Cost of the measurements: $0 (the cache entry counts of DeepSeek chat and Gemini embeddings did not change).

## Decision
- **Exact scan stays the default** (`Search:VectorIndex = Exact`). It is exact, it is the measured ranking, and at
  930 vectors it is as fast as the index (19 ms).
- **The HNSW index exists and is one setting away.** The migration `I14_AddHnswIndex` creates the partial expression
  index `ix_chunk_embeddings_hnsw_3072` on `halfvec(3072)` with `halfvec_cosine_ops`. `Search:VectorIndex = Hnsw` makes
  `VectorQuery` (still the only vector SQL) take the top `depth` from the index in a transaction with
  `SET LOCAL hnsw.ef_search = max(Search:HnswEfSearch, depth)` (default 200, at most 1000) and
  `hnsw.iterative_scan = relaxed_order`, then order the candidates by the exact distance of the full vectors with the
  exact scan's ties. The same transaction sets `enable_seqscan`, `enable_sort` and `jit` off, so the planner takes the
  index (the "index forced" row above): left to itself at this size it scans and sorts the halfvec expression, the
  slowest variant, and the setting would not do what it says. (Before the I14 review the planner decided, and only the
  measurement forced the index through the connection string.) The over-fetch variant was not kept (+0.0005 overlap
  for +10 ms).
- Matryoshka 768: not adopted; it remains the next step if the index must be smaller or a model above 4000 dimensions
  is chosen.
- **Revisit** when one index identity holds about 10,000 chunks or the `search` stage p95 passes 100 ms: then measure
  the HNSW mode again with the same scripts and the parity run, and switch the default if the top 20 stays equal.

## Consequences
- Easier: switching to the index is a configuration change, already tested (plan check and an API search in `Hnsw`
  mode in the integration tests); the parity run measures it with one command.
- Harder: every import writes into the HNSW index although the default does not read it (1.3 s for the whole corpus
  today); the index is raw SQL in a migration and not in the EF Core model snapshot.
- Watch: the index covers only 3072-dimension vectors. Another embedding size in `Hnsw` mode needs its own partial index
  (a migration); without it the query is a scan on the halfvec expression (correct, slower; the planner settings cannot
  conjure an index). Above 4000 dimensions only `Exact` is possible (startup validation refuses `Hnsw`). Deleted or
  replaced vectors leave dead entries in the graph until vacuum (FilmSearch I06 saw fewer rows returned): the I17
  re-indexing must vacuum after large changes. With selective filters on a large corpus the iterative scan stops at
  pgvector's `hnsw.max_scan_tuples` (20,000) and may return fewer than `depth` rows: measure before switching. The
  integration test checks the plan of the `Hnsw` transaction (Index Scan using the index, no Seq Scan).
- Reverse: drop the index with the migration's `Down` and remove the `Hnsw` branch of `VectorQuery`; nothing else
  depends on it.

---

**Previous:** [ADR-0008](0008-service-architecture.md) · **Next:** [ADR-0010](0010-answers-api-streaming-conversations.md) · **See also:** [Spec 09 — Service](../spec/09-service.md) ·
[I14 plan](../plan/iterations/I14-service-skeleton-search-api.md) · [All ADRs](README.md) · [Docs hub](../README.md)
