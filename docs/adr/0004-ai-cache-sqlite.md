# ADR-0004 — On-disk AI cache in one SQLite file

> [Docs](../README.md) › [ADRs](README.md) › ADR-0004

- **Status:** Accepted
- **Date:** 2026-12-10
- **Iteration:** I02

## Context
Experiments rebuild indexes many times: other chunk sizes, other headers, other models. Embedding the corpus with a
local 8B model takes minutes, with a cloud model it costs money, and an answer evaluation calls a chat model hundreds
of times. Spec 02 §6 asks for a cache whose key holds everything that changes the output, and left the store to I02.
An index build writes about 10k vectors at once (7 editions, ~400k tokens) and an experiment reads them back in one go.

## Options
1. **One SQLite file** (`Microsoft.Data.Sqlite`): a table of (kind, key) → value with the model id next to it.
   Transactions, batched reads, one file to delete; the native SQLite library comes with the package (Windows and the
   Linux CI). An extra package.
2. **One file per entry** (`.cache/embeddings/<hash>.bin`): no package, but ~10k small files per model and
   configuration, slow on Windows (antivirus, NTFS), no atomic batch, hard to inspect.
3. **One file per index** (all vectors of a configuration in one binary file): fast, but a chunking change embeds the
   whole corpus again, which is what the cache should prevent: shared chunk texts must hit.
4. **`IDistributedCache` + Microsoft.Extensions.AI's `DistributedCachingEmbeddingGenerator` / `DistributedCachingChatClient`**:
   ready-made, but the key is a hash of the serialized request without the endpoint, batching is not ours, and there is
   no file-backed `IDistributedCache` in the box (it would be SQLite again, through an adapter).

## Decision
Option 1, with our own decorators: `CachingEmbeddingGenerator` (key = SHA-256 over endpoint, model id, dimensions and
the full input including the prefix; misses de-duplicated and sent in batches; each batch stored as it returns) and
`ResponseCachingChatClient` (opt-in per profile, temperature 0 and no tools only; key = hash of endpoint, model,
messages and the options that change the output). The file is `.cache/ai-cache.db` (gitignored); vectors are stored
as raw float32 bytes.

## Consequences
- A second run of the same configuration sends nothing to the model; a new chunking embeds only new chunk texts.
- The endpoint is part of the key: the same model id on another server (another quantization) is a miss, never a
  wrong hit. Moving LM Studio to another port re-embeds everything once.
- Deleting the file is always safe. Entries of one model can be removed with
  `DELETE FROM entries WHERE model = '…'` (`lab cache stats` shows the counts).
- One connection behind a lock: fine for a console app; parallel embedding requests wait for each other only while
  reading or writing the cache, not while the model works.
- To reverse: implement the two decorators over another store; nothing outside `DocSearch.AI.Caching` knows SQLite.

---

**Previous:** [ADR-0003](0003-corpus-public-domain-editions.md) · **Next:** [ADR-0005](0005-research-baseline-cloud-embedding.md) ·
**See also:** [Spec 02: architecture](../spec/02-architecture.md) · [I02 plan](../plan/iterations/I02-ai-providers-caches.md) · [Guide: cost](../guide/15-cost.md) · [ADR-0014](0014-evaluation-in-ci-cache-replay.md)
