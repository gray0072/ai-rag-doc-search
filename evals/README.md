# Evaluations

> [Docs](../docs/README.md) › Evaluations

The harness that every research decision goes through ([spec 07](../docs/spec/07-evaluation.md)): a golden set with
evidence spans, configuration files, and reports with confidence intervals.

| Folder | What |
|---|---|
| [datasets/](datasets/README.md) | The golden set (`golden.jsonl`, v1: 150 questions × en/ru/sv) and how it was made |
| [configs/](configs/) | Pipeline configurations: [baseline.json](configs/baseline.json) (the research baseline, single-shot RAG), [recommended.json](configs/recommended.json) (the recommended pipeline of EXP-13: the baseline retrieval with agent answers) and one folder per experiment (`exp-01/`, …) |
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
| `index.headers` | `none` | Header line indexed before each chunk (I09): `book-chapter` (`The Wonderful Wizard of Oz › Chapter XV. …`). The answer model never sees it |
| `index.context` | absent (none) | Contextual retrieval (I09): `{ "profile": "<chat profile>", "prompt": "chunk-context.v1", "parallel": 8, "maxTokens": 160 }`; the model reads the whole chapter and the chunk and writes 1–2 sentences that are indexed before the chunk (after the header). Cached per chunk; `parallel` chapters at a time, the chunks of a chapter one after another (the provider can reuse the chapter prefix) |
| `index.embedding` | — | Embedding profile (`AI:EmbeddingProfiles`); needed by `dense` |
| `index.dimensions` | profile's | Keep the first n dimensions (Matryoshka truncation; the index renormalizes). Only for profiles with `Matryoshka: true` |
| `index.prefixes` | `true` | Add the profile's query and document prefixes; `false` embeds the bare texts (EXP-04) |
| `retrieval.mode` | — | `dense` (cosine over embeddings), `bm25` (keywords; English Porter, Russian and Swedish Snowball stemmers, one index per edition language), `hybrid` (dense + BM25, fused), `random` (floor), `oracle` (the chunks that hold the evidence: ceiling and harness check) |
| `retrieval.k` | 10 | Chunks passed on (to the answer model, from I08) |
| `retrieval.depth` | 100 | Chunks a search returns; the metrics use them all (recall@B4000 of chunks under 50 tokens needs more than 50) |
| `retrieval.bm25` | `{ "k1": 1.2, "b": 0.75 }` | BM25 parameters |
| `retrieval.fusion` | `{ "method": "rrf", "k": 60, "denseWeight": 0.5, "candidates": 50 }` | Only `hybrid`: `rrf` (Σ w / (k + rank)) or `weighted` (min-max normalized scores); `denseWeight` is the dense share (0.5 = plain RRF); `candidates` per list |
| `retrieval.query` | absent (the question) | Query transformation (I09): `{ "method": "rewrite" \| "multi-query" \| "hyde" \| "step-back" \| "translate-to-en", "profile": "<chat profile>", "prompt": "query-<method>.v1", "count": 3, "original": false, "fusionK": 60 }`. The texts the model writes (in English) are searched one by one and fused with RRF; `original: true` (default for `multi-query` and `step-back`) searches the question too; `count` only for `multi-query` (prompt `query-multi.v1`). The book router and the reranker read the question as asked |
| `retrieval.editionLanguages` | `any` | Which editions a question searches when `editions` holds translations (I11): `any`, `question` (the editions in the question's language) or `question+en` (those and the English originals, one ranking) |
| `retrieval.books` | absent (all books) | Book filter: `{ "filter": "oracle" }` (the evidence's book: upper bound), `{ "filter": "vote", "votes": 5, "share": 0.6 }` (the book of the top hits), `{ "filter": "router", "profile": "<chat profile>", "prompt": "book-router.v1" }` (an LLM names the book or `all`) |
| `retrieval.rerank` | absent (none) | `{ "method": "cross-encoder", "profile": "<AI:RerankProfiles>", "depth": 20 }` or `{ "method": "llm", "profile": "<chat profile>", "depth": 20, "prompt": "rerank-listwise.v1" }`; the first `depth` candidates are reordered, the rest follow |
| `retrieval.seed` | 1 | Seed of `random` |
| `answer` | absent (retrieval only) | The answer stage (I08): `{ "method": "rag", "profile": "<chat profile>", "prompt": "answer.v1", "contextBudget": 2000, "order": "rank" }` answers from the top `retrieval.k` chunks cut at `contextBudget` tokens (passages rendered with their paragraph ids, headers included; the first chunk that does not fit ends the list), `order` `rank` or `book`, `neighbors` (default 0, I09) adds that many whole paragraphs of the chapter before and after each passage (they count against the budget); `{ "method": "closed-book", "profile": "…", "prompt": "answer-closed-book.v1" }` answers from memory; `{ "method": "long-context", "scope": "book", "profile": "…", "prompt": "answer.v1" }` (I10) answers from whole chapters, one passage per chapter with every paragraph id: `scope` `oracle-chapter` (the chapters of the evidence; the top hit's chapter for a question without evidence), `retrieved-chapter` (the chapter of the top retrieved chunk), `book` (the question's book) or `all` (every edition of the configuration, always in the same order); `{ "method": "agent", "profile": "…", "prompt": "agent.v1", "contextBudget": 2000, "steps": 6 }` (I12) lets the model call `search(query, book?)` (the configuration's retrieval, at most `retrieval.k` new passages within `contextBudget` tokens per search) and `read(id, n)` for up to `steps` rounds, then answer from everything it saw (spec 06 §6) |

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
python -I tools/eval/factorial.py evals/reports/<factorial>.json --levels pp256,gemini,none,rerank --names chunking,embedding,enrichment,reranker [-o <report>.md]  # 2^k main effects and interactions (EXP-13)
dotnet run --project src/DocSearch.Lab -- eval closed-book -p deepseek-flash -n 30       # answers without retrieval, a sheet to grade
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-11/native.json --match chapter --book alice jungle-book   # translations: chapter-level matching
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190 -e EXP-M5 --label i14-parity   # in memory vs the service
```

Answers (I08, [spec 06](../docs/spec/06-answering.md), [07 §5](../docs/spec/07-evaluation.md#5-answer-metrics)):

```bash
dotnet run --project src/DocSearch.Lab -- ask "What did the Wizard give the Scarecrow?" [-c evals/configs/baseline.json] [--set answer.profile=gemma-12b-qat] [--passages]
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/exp-07/deepseek-flash.json -c evals/configs/exp-07/closed-book-deepseek-flash.json [-s dev] [-l en] [-t multi-hop] [-n 20] [-j deepseek-flash | --no-judge] [-p 4] [--cold] [-e EXP-07 --label x]
dotnet run --project src/DocSearch.Lab -- eval labels -r evals/reports/<answers>.json#<run> [-r ...] -n 40 [-o evals/datasets/answer-labels.jsonl]
dotnet run --project src/DocSearch.Lab -- eval judge-agreement [--labels evals/datasets/answer-labels.jsonl] -j claude-haiku -j deepseek-flash [-e EXP-07]
dotnet run --project src/DocSearch.Lab -- eval answers -c evals/configs/recommended.json --api http://127.0.0.1:5190 -s dev -j claude-haiku -e EXP-M5 --label i15-parity   # in memory vs POST /api/ask
```

- `ask` retrieves, assembles the passages, answers with the configuration's answer model and prints the answer with
  its citations as numbers, then the sources (book, chapter, paragraph id, first words); ids that were not in the
  passages are shown as `[?]` and listed.
- `eval answers` answers every question of the split in every language (unanswerable ones too), checks the
  citations, and asks the judge (`-j`, default `claude-haiku`, calibrated in I08; another family than the answer models) for
  correctness against the reference and for faithfulness against the passages. Answers and verdicts are cached, so a
  second run, or a run with another judge, makes no new answer calls. `-p` answers that many queries at a time (time a
  local model with `-p 1`); `--cold` skips the cache read of retrieval and answer calls.
- Long-context runs (I10): the faithfulness judge reads the chapters the answer cites, not the whole book (a claim
  from a chapter that is not cited is unsupported). The report adds the answer cost with the provider's prompt cache
  as it was hit (`With provider cache`, the cached share of the input in brackets) next to the full-price cost, and a
  table of correctness by where the evidence sits in the context (`EvidenceDepth`, start / middle / end).
- `eval answers --api <url>` (I15, [spec 09 §6](../docs/spec/09-service.md#answers-i15)) runs each configuration
  (method `agent` or `rag`) in memory (`<name>`), then through the service's `POST /api/ask` (`<name>@api`; the
  configuration's method, the golden language, no book filter). The API run's context is rebuilt from the response's
  passages (lab chunks by id; `read` passages from their paragraphs; every passage text must equal the lab's
  rendering), its trace from the steps; then it is checked, scored and judged like the in-memory run. The service must
  report the same configuration (name, chunking, embedding, answer profile, prompt; for `rag` the service answers with
  `baseline`, so use `-c evals/configs/baseline.json`). The report adds an `API` header line, the run's `api` field and
  an *API parity* section (same answer text, citations, context, tool calls, metrics; the queries that differ). Not
  with `--cold`; an HTTP error stops the run (exit code 3), a 429 is asked again.
- `eval labels` draws answers (not refusals) from reports into a JSONL file, one per question, with the question, the
  reference, the passages and the answer; a person fills in `correctness` (0, 1, 2), `faithful` (true, false) and
  `labeler`. `eval judge-agreement` judges the labeled answers again and reports Cohen's kappa (correctness) and
  accuracy (faithfulness) per judge; a judge below kappa 0.6 is not used for conclusions.

- `index bench` embeds the chunks of a configuration and the questions of a split (one by one) for each profile
  without reading the cache (it writes it, so an evaluation afterwards is warm), and prints build time, chunks/s,
  query latency (median / p95), provider tokens and USD as a Markdown table. LM Studio loads a model on its first
  request: that call is timed apart (`First call`).
- `eval retrieval --cold` skips the cache read for query-time model calls (query embeddings, book router, reranker)
  after a warm-up of three queries, so the "Latency per stage" table shows real calls; the index still comes from the
  cache. Without it, cached stages show cache reads. Local rerankers run in llama.cpp's server (see AGENTS.md).
- `eval retrieval --match chapter` (I11) counts a chunk when it lies in the evidence chapter, translations mapped by
  [datasets/chapter-map.json](datasets/chapter-map.json): the only way to score an index over translated editions,
  whose paragraphs are not aligned with the English evidence. It applies to every run of the report. `--book alice
  jungle-book` (also in `eval answers`) keeps the questions of the books that have translations.
- `eval retrieval --api <url>` (I14, [spec 09 §6](../docs/spec/09-service.md#6-parity-with-the-lab)) runs each
  configuration twice: in memory (`<name>`) and through the service's `POST /api/search` (`<name>@api`, `k` = depth),
  whose hits are mapped to the lab's chunks by id and scored the same way. The service must report the same
  configuration (name, chunking, embedding profile; a `--set` override is refused), and every hit must be a chunk of
  the lab's chunking with the same offsets. The report adds an `API` header line and an *API parity* section (queries
  with the same top 10 and metrics, the ones that differ). Start the service first (`dotnet run --project
  src/DocSearch.AppHost`); the service's AI calls are not in the report's cost (compare `lab cache stats` before and
  after). Not with `--cold`.
- `eval answers` also reports `names` (I11): of the glossary names ([datasets/glossary.json](datasets/glossary.json))
  that a question uses, the share the answer repeats in the same form.
- `eval retrieval` runs each configuration over the questions of a split (`-s dev`, the default; `test`; `all`) in the
  languages of `-l` (default en ru sv) and prints the main table. With `-e EXP-NN` it writes the report to
  `evals/reports/`; `--label` names it, `-b` picks the baseline run (default: the first).
- **Tune on `dev`, conclude on `test`.** Every run on `test` is appended to `reports/test-runs.md`.
- The dense mode needs LM Studio (or the provider of the embedding profile) only for texts that are not in the cache
  (`.cache/ai-cache.db`). With a warm cache, an evaluation of all 450 queries takes seconds.

CI evaluation and live answers (I20, [spec 14](../docs/spec/14-evaluation-ci.md), [ADR-0014](../docs/adr/0014-evaluation-in-ci-cache-replay.md),
[handbook](../docs/handbook/change-a-model-or-prompt.md)):

```bash
bash tools/eval/ci-cache.sh eval                                                   # exactly the CI step: download the CI cache, replay offline, compare with the reference
dotnet run --project src/DocSearch.Lab -- eval ci                                  # the same suite online with the full cache: the paid dev run of a change
dotnet run --project src/DocSearch.Lab -- eval ci --update-reference --export-cache .cache/ci   # new evals/ci/reference.json, cache.json and CI cache file
bash tools/eval/ci-cache.sh publish                                                # upload the CI cache file to the release ci-cache
dotnet run --project src/DocSearch.Lab -- eval live --api http://127.0.0.1:5190 --email admin@docsearch.local [--days 7] [-n 40] [-j claude-haiku]   # sample and judge the service's stored answers; signs in as the admin, password in $DOCSEARCH_ADMIN_PASSWORD (I18)
```

- `evals/ci/suite.json` names the runs (retrieval of `recommended.json`, answers of the agent and of RAG on dev in en,
  ru, sv, judge `claude-haiku`) and their gated metrics; `evals/ci/reference.json` holds each gated metric's mean, 95%
  interval and per-question values; `evals/ci/cache.json` names the CI cache file (a release asset) and its SHA-256.
- A gate fails (exit code 1) when the paired 95% bootstrap interval of (now − reference) over the questions is wholly
  on the worse side of zero. Offline (`DOCSEARCH_AI__Offline=true`) a missing cache entry stops the run with exit code
  4 and names the call. Reports of `eval ci` go to `.cache/ci/reports/`, of `eval live` to `.cache/live/` (both not
  committed).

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

Answer metrics ([07 §5](../docs/spec/07-evaluation.md#5-answer-metrics)); each is averaged over the queries it
applies to:

| Metric | Over | Meaning |
|---|---|---|
| `correctness` | answerable questions | Judge grade / 2 against the reference (2 correct and complete, 1 partly, 0 wrong); a refusal is 0 |
| `correct` | answerable questions | Share graded 2 |
| `faithfulness` | answers with passages | Share of the answer's claims that the passages support (judge); a true fact that is not in the passages is unsupported |
| `citation-precision` | answers to answerable questions that cite | Share of cited ids that overlap an evidence span or that the judge names as support |
| `citation-recall` | answers to answerable questions | Share of evidence spans whose paragraph is cited |
| `refused-unanswerable` / `refused-answerable` | unanswerable / answerable questions | The refusal pair: high / low is good |
| `language` | all queries | The answer (without citations) is in the language of the question (Cyrillic → ru; Swedish and English by function words) |
| `context-recall` | answerable questions with passages | Share of evidence spans covered by the passages: the retrieval side of an answer |
| `context-full` | the same | 1 when the passages cover every evidence span (an aggregation question needs all of them) |
| `hallucinated`, `uncited`, `misquotes` | answers with passages | Cited ids not in the passages (removed); answers with no valid citation; quotes of 4+ words in English answers not found in the cited paragraphs |

Paired comparisons (`lab eval diff`, and the comparison table of a report) take the difference per question and
bootstrap it: an interval that contains 0 means **no difference**.

---

**See also:** [Spec 07: evaluation](../docs/spec/07-evaluation.md) · [Spec 14: evaluation in CI](../docs/spec/14-evaluation-ci.md) ·
[Findings](../docs/research/findings.md) · [Guide: the evaluation method](../docs/guide/02-evaluation-method.md)
