# Evaluations

> [Docs](../docs/README.md) › Evaluations

The harness that every research decision goes through ([spec 07](../docs/spec/07-evaluation.md)): a golden set with
evidence spans, configuration files, and reports with confidence intervals.

| Folder | What |
|---|---|
| [datasets/](datasets/README.md) | The golden set (`golden.jsonl`, v1: 150 questions × en/ru/sv) and how it was made |
| [configs/](configs/) | Pipeline configurations: [baseline.json](configs/baseline.json) and one folder per experiment (`exp-01/`, …) |
| [reports/](reports/) | Reports of runs, `YYYY-MM-DD_EXP-NN_<label>.md` (read this) and `.json` (every query, for `lab eval diff`); [test-runs.md](reports/test-runs.md) logs every run on the test split |

## Configurations

A configuration names the editions to index, the chunking, the embedding profile and the retrieval mode. A file may
name a `base` file and override parts of it; `--set path=value` overrides single values on the command line, and the
run name gets the overrides appended. Unknown keys are errors. Spec: [02 §4](../docs/spec/02-architecture.md#4-configuration).

```jsonc
{
  "base": "../baseline.json",
  "name": "bm25",
  "retrieval": { "mode": "bm25" }      // dense | bm25 | hybrid | random | oracle
}
```

| Key | Default | Meaning |
|---|---|---|
| `editions` | — | Edition ids to index (`oz/en`, `alice/en`, `jungle-book/en`) |
| `index.chunking` | — | A strategy and its parameters (tokens of `o200k_base`), see below |
| `index.headers` | `none` | Header of the embedded text; `book-chapter` and `llm-context` come in I09 |
| `index.embedding` | — | Embedding profile (`AI:EmbeddingProfiles`); needed by `dense` |
| `index.dimensions` | profile's | Keep the first n dimensions (Matryoshka truncation; the index renormalizes). Only for profiles with `Matryoshka: true` |
| `index.prefixes` | `true` | Add the profile's query and document prefixes; `false` embeds the bare texts (EXP-04) |
| `retrieval.mode` | — | `dense` (cosine over embeddings), `bm25` (keywords, English Porter stemmer), `hybrid` (dense + BM25, fused), `random` (floor), `oracle` (the chunks that hold the evidence: ceiling and harness check) |
| `retrieval.k` | 10 | Chunks passed on (to the answer model, from I08) |
| `retrieval.depth` | 100 | Chunks a search returns; the metrics use them all (recall@B4000 of chunks under 50 tokens needs more than 50) |
| `retrieval.bm25` | `{ "k1": 1.2, "b": 0.75 }` | BM25 parameters |
| `retrieval.fusion` | `{ "method": "rrf", "k": 60, "denseWeight": 0.5, "candidates": 50 }` | Only `hybrid`: `rrf` (Σ w / (k + rank)) or `weighted` (min-max normalized scores); `denseWeight` is the dense share (0.5 = plain RRF); `candidates` per list |
| `retrieval.books` | absent (all books) | Book filter: `{ "filter": "oracle" }` (the evidence's book: upper bound), `{ "filter": "vote", "votes": 5, "share": 0.6 }` (the book of the top hits), `{ "filter": "router", "profile": "<chat profile>", "prompt": "book-router.v1" }` (an LLM names the book or `all`) |
| `retrieval.rerank` | absent (none) | `{ "method": "cross-encoder", "profile": "<AI:RerankProfiles>", "depth": 20 }` or `{ "method": "llm", "profile": "<chat profile>", "depth": 20, "prompt": "rerank-listwise.v1" }`; the first `depth` candidates are reordered, the rest follow |
| `retrieval.seed` | 1 | Seed of `random` |

Chunking strategies ([spec 04](../docs/spec/04-chunking.md#2-strategies)); a parameter left out gets the default
shown, a parameter of another strategy is an error, and a `chunking` object with another `strategy` replaces the one
of its `base` file:

| Strategy | Parameters (defaults) | Chunks |
|---|---|---|
| `fixed` | `size` 512, `overlap` 0 | Token windows, cut anywhere |
| `sentence-pack` | `maxTokens` 256, `overlapSentences` 0 | Whole sentences up to the size |
| `paragraph-pack` | `maxTokens` 512, `overlapParagraphs` 0 | Whole paragraphs up to the size; a long paragraph split by sentences |
| `paragraph` | `minTokens` 64, `maxTokens` 512 | One paragraph; short ones merged with the next |
| `sentence-window` | `window` 2 | One sentence indexed; returned with `window` sentences on each side |
| `parent-child` | `childTokens` 128, `parentTokens` 1024 | Children indexed; their `paragraph-pack` parent returned once |
| `semantic` | `breakpointPercentile` 95, `minTokens` 64, `maxTokens` 512 | Cut where neighboring sentences differ most; embeds every sentence (needs `index.embedding`) |

## Commands

```bash
dotnet run --project src/DocSearch.Lab -- index build -c evals/configs/baseline.json      # chunk + embed (cached), statistics
dotnet run --project src/DocSearch.Lab -- index bench -c evals/configs/exp-04/base.json -p qwen3-emb-4b -p bge-m3   # cold build time, query latency, USD
dotnet run --project src/DocSearch.Lab -- chunks inspect -c evals/configs/exp-02/paragraph-pack-512.json --chapter oz/en/c05 [-w 120]
dotnet run --project src/DocSearch.Lab -- search "Who gave the Lion courage?" -c evals/configs/baseline.json -k 5
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -c evals/configs/exp-01/dense.json
dotnet run --project src/DocSearch.Lab -- eval retrieval -c a.json -c b.json -s test -b dense -e EXP-05 --label hybrid-test
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/baseline.json --set index.chunking.size=256 -l en
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/baseline.json --set 'index.chunking={"strategy":"sentence-window","window":1}'
dotnet run --project src/DocSearch.Lab -- eval diff evals/reports/<a>.json#dense evals/reports/<b>.json#hybrid [-m recall@B2000]
dotnet run --project src/DocSearch.Lab -- eval closed-book -p deepseek-flash -n 30       # answers without retrieval, a sheet to grade
```

- `index bench` embeds the chunks of a configuration and the questions of a split (one by one) for each profile
  without reading the cache (it writes it, so an evaluation afterwards is warm), and prints build time, chunks/s,
  query latency (median / p95), provider tokens and USD as a Markdown table. LM Studio loads a model on its first
  request: that call is timed apart (`First call`).
- `eval retrieval --cold` skips the cache read for query-time model calls (query embeddings, book router, reranker)
  after a warm-up of three queries, so the "Latency per stage" table shows real calls; the index still comes from the
  cache. Without it, cached stages show cache reads. Local rerankers run in llama.cpp's server (see AGENTS.md).
- `eval retrieval` runs each configuration over the questions of a split (`-s dev`, the default; `test`; `all`) in the
  languages of `-l` (default en ru sv) and prints the main table. With `-e EXP-NN` it writes the report to
  `evals/reports/`; `--label` names it, `-b` picks the baseline run (default: the first).
- **Tune on `dev`, conclude on `test`.** Every run on `test` is appended to `reports/test-runs.md`.
- The dense mode needs LM Studio (or the provider of the embedding profile) only for texts that are not in the cache
  (`.cache/ai-cache.db`). With a warm cache, an evaluation of all 450 queries takes seconds.

## Metrics

Retrieval is scored against **evidence spans**, not chunk ids: a chunk covers a span when it holds at least half of its
characters ([07 §3](../docs/spec/07-evaluation.md#3-matching-chunks-to-evidence)). Answerable questions only; a
question's languages are averaged first, then the mean and its 95% bootstrap interval are taken over questions
(1000 resamples, fixed seed).

| Metric | Meaning |
|---|---|
| `recall@k` (k = 1, 3, 5, 10, 20) | Share of the question's evidence spans covered by the top k chunks |
| `full@k` | 1 when all spans are covered: the honest metric for aggregation and multi-hop questions |
| `recall@Bn` (n = 500, 1000, 1500, 2000, 3000, 4000) | Recall of the chunks that fit into n tokens, taken in rank order until one does not fit: **compares chunk sizes fairly** |
| `mrr` | 1 / rank of the first chunk that covers any span (0 if none in the list) |
| `tokens@k` | Tokens of the top k chunks: the cost side of recall |
| `density@B2000` | Evidence characters / retrieved characters within 2000 tokens |
| Latency | Per stage (`embed`, `search`), median and p95 over queries |

Paired comparisons (`lab eval diff`, and the comparison table of a report) take the difference per question and
bootstrap it: an interval that contains 0 means **no difference**.
