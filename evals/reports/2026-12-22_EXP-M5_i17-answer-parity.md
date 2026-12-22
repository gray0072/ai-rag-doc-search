# EXP-M5 — i17-answer-parity

| | |
|---|---|
| Date | 2026-12-22 |
| Commit | `4e30667+dirty` |
| Dataset | golden set v1, file hash `ded43441ae0f` |
| Split | `dev`: 61 questions (55 answerable, 6 unanswerable), 183 queries in en, ru, sv |
| Judge | none (`--no-judge`): correctness, faithfulness and judged citation support are missing |
| Baseline | `recommended` |
| API | `recommended@api`: `POST http://127.0.0.1:5290/api/ask` (JSON, method `agent`, the golden language, no book filter); the service reported configuration `recommended` (`evals/configs/recommended.json`), chunking `paragraph-pack-256-o1`, embedding `gemini-embedding`, answer profile `deepseek-flash`, prompt `agent.v2`. The service's AI calls are not in the usage table; its context, tool calls and tokens are rebuilt from the response |
| Statistics | mean over questions (a question's languages averaged first), 95% bootstrap CI, 1000 resamples |
| Latency | warm cache: cached calls take a fraction of a millisecond (see Usage); 4 queries at a time |

## Configurations

| Run | Method | Answer model | Prompt | k / budget / order (rag), scope (long-context), steps (agent) | Retrieval |
|---|---|---|---|---|---|
| `recommended` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |
| `recommended@api` | agent | deepseek-flash (`deepseek/deepseek-v4.1-flash-1017`) | `agent.v2` | ≤ 6 rounds; per search ≤ 10 passages / 2,000 new tokens | dense gemini-embedding; rerank llm deepseek-flash @20 |

## Main results

| Run | correctness | correct | faithfulness | citation-precision | citation-recall | refused-unanswerable | refused-answerable | language | names | context-recall | context-full |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `recommended` | — | — | — | **0.59 [0.50, 0.67]** | **0.91 [0.85, 0.97]** | **0.94 [0.83, 1.00]** | **0.01 [0.00, 0.03]** | **0.99 [0.98, 1.00]** | **0.88 [0.79, 0.95]** | **0.95 [0.91, 0.99]** | **0.92 [0.84, 0.98]** |
| `recommended@api` | — | — | — | **0.59 [0.50, 0.67]** | **0.91 [0.85, 0.97]** | **0.94 [0.83, 1.00]** | **0.01 [0.00, 0.03]** | **0.99 [0.98, 1.00]** | **0.88 [0.79, 0.95]** | **0.95 [0.91, 0.99]** | **0.92 [0.84, 0.98]** |

Metrics (spec 07 §5): `correctness` judge grade / 2 (answerable questions; a refusal is 0), `correct` share graded 2, `faithfulness` share of claims the passages support (answers, not refusals), `citation-precision` share of cited ids that overlap the evidence or that the judge names as support, `citation-recall` share of evidence spans with a cited paragraph (both over answers to answerable questions), `refused-unanswerable` / `refused-answerable` the refusal pair (high / low is good), `language` the answer is in the language of the question, `context-recall` share of evidence spans in the passages (the retrieval side; for an agent all passages its tools showed), `context-full` all evidence spans in the passages. Best value in bold.

## Checks, cost and latency

| Run | Fallbacks (invalid output) | Retries | Hallucinated ids | Uncited answers | Misquotes | Passages / tokens per query | Answer tokens in / out per query | Answer latency (median / p95) | End to end without judge (median / p95) | Answer USD per 100 queries | With provider cache (input cached) |
|---|---:|---:|---:|---:|---:|---|---|---|---|---:|---:|
| `recommended` | 0 | 1 | 0 | 0 | 0 | 12.9 / 3,130 | 7,336 / 251 | 3.91 / 12 ms | 26 / 86 ms | 0.0390 | 0.0306 (44%) |
| `recommended@api` | 0 | 1 | 0 | 0 | 0 | 12.9 / 3,130 | 7,336 / 251 | 2.60 / 7.80 ms | 44 / 100 ms | 0.0390 | 0.0306 (44%) |

Fallbacks: answers that stayed invalid after one retry and became the "could not answer" refusal. Hallucinated ids: cited ids that were not in the passages (removed before scoring). Uncited: an answer (not a refusal) with no valid citation. Misquotes: quotes of four or more words in English answers that are not in the cited paragraphs. USD at the configured price per token, cache hits included (what the configuration costs), every input token at the full price; "with provider cache": input tokens the provider read from its prompt cache when the answers were made, at the cached price (the share in brackets).

### Usage of the runs as they happened

| Run | Profile | Model | Operation | Calls | From cache | Input tokens | Output tokens | USD |
|---|---|---|---|---:|---:|---:|---:|---:|
| `recommended` | gemini-embedding | `google/gemini-embedding-001` | embedding | 1,299 | 1,299 | 0 | 0 | no price |
| `recommended` | deepseek-flash | `deepseek/deepseek-v4.1-flash-1017` | chat | 792 | 792 | 0 | 0 | no price |

## Paired comparison with `recommended`

Difference run − baseline over the questions both have; an interval that contains 0 is no difference.

| Run | correctness | faithfulness | citation-recall | refused-unanswerable | refused-answerable |
|---|---|---|---|---|---|
| `recommended@api` | — | — | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] | 0.00 [0.00, 0.00] |

## API parity: `recommended@api` against `recommended`

| Queries | Same answer text | Same citations | Same context (passage ids and texts) | Same tool calls | Same metrics | Differ |
|---:|---:|---:|---:|---:|---:|---:|
| 183 | 183 | 183 | 183 | 183 | 183 | 0 |

Citations: the valid and the hallucinated ids, in order. Context: the passages in prompt order and the hash of the passage block the model read. Tool calls: tool, arguments, new passages and error of every call of an agent. Metrics: every metric of the query, judge verdicts included.

## Per language

| Run | en correctness | en faithfulness | en language | en names | ru correctness | ru faithfulness | ru language | ru names | sv correctness | sv faithfulness | sv language | sv names |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `recommended` | — | — | 1.00 | 0.82 | — | — | 1.00 | 0.91 | — | — | 0.98 | 0.90 |
| `recommended@api` | — | — | 1.00 | 0.82 | — | — | 1.00 | 0.91 | — | — | 0.98 | 0.90 |

## Per type

Correctness for the answerable types, `refused-unanswerable` for `unanswerable` (questions per type in brackets).

| Run | fact (20) | paraphrase (10) | aggregation (10) | multi-hop (6) | unanswerable (6) | detail (6) | cross-book (3) |
|---|---:|---:|---:|---:|---:|---:|---:|
| `recommended` | — | — | — | — | 0.94 | — | — |
| `recommended@api` | — | — | — | — | 0.94 | — | — |

Evidence in the passages per answerable type: `context-full` (every evidence span) / `context-recall`.

| Run | fact | paraphrase | aggregation | multi-hop | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|
| `recommended` | 0.95 / 0.95 | 1.00 / 1.00 | 0.73 / 0.91 | 0.83 / 0.89 | 1.00 / 1.00 | 1.00 / 1.00 |
| `recommended@api` | 0.95 / 0.95 | 1.00 / 1.00 | 0.73 / 0.91 | 0.83 / 0.89 | 1.00 / 1.00 | 1.00 / 1.00 |

## Agent

| Run | Rounds per query (mean / max) | Searches | Reads | Tool errors | Stopped by the limit | Model calls | Context tokens (median / p95) | Model tokens in / out per query | Model time (median / p95) | Tool time (median / p95) |
|---|---|---:|---:|---:|---:|---:|---|---|---|---|
| `recommended` | 1.27 / 6 | 2.02 | 0.09 | 0 | 4 (2%) | 2.28 | 2,840 / 5,776 | 7,336 / 251 | 3.91 / 12 ms | 22 / 71 ms |
| `recommended@api` | 1.27 / 6 | 2.02 | 0.09 | 0 | 4 (2%) | 2.28 | 2,840 / 5,776 | 7,336 / 251 | 2.60 / 7.80 ms | 28 / 70 ms |

Per value a mean over queries. Rounds: model calls that asked for tools (several calls in one round run at the same time). Searches run the configuration's retrieval pipeline (embedding and reranker calls are in the usage table). Model calls: the rounds and the answer call(s).

Rounds / searches / reads per query by type:

| Run | fact | paraphrase | aggregation | multi-hop | unanswerable | detail | cross-book |
|---|---:|---:|---:|---:|---:|---:|---:|
| `recommended` | 1.1 / 1.6 / 0.0 | 1.2 / 1.7 / 0.1 | 1.2 / 2.6 / 0.1 | 1.5 / 2.4 / 0.2 | 2.3 / 3.1 / 0.2 | 1.0 / 1.6 / 0.0 | 1.0 / 1.8 / 0.0 |
| `recommended@api` | 1.1 / 1.6 / 0.0 | 1.2 / 1.7 / 0.1 | 1.2 / 2.6 / 0.1 | 1.5 / 2.4 / 0.2 | 2.3 / 3.1 / 0.2 | 1.0 / 1.6 / 0.0 | 1.0 / 1.8 / 0.0 |

## Failures

### Worst answerable questions of `recommended`

None: every answerable question is correct and complete in every language.

### Worst answerable questions of `recommended@api`

None: every answerable question is correct and complete in every language.

### Unanswerable questions that `recommended` answered (1 of 18 queries)

- jungle-book-040/en (What was the name of Teddy's father in “Rikki-Tikki-Tavi”?): The passages never give Teddy's father a name; he is only called "the big man" and "Teddy's father" [jungle-book/en/c09/p008, jungle-book/en/c09/p010].

### Largest correctness losses of `recommended@api` against `recommended`

None.

## Conclusion

_Written by a person after reading the numbers, and copied into docs/research/findings.md._

## Effective configurations

`recommended`:

```json
{
  "name": "recommended",
  "description": "paragraph-pack 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10; agent answers (DeepSeek V4.1 Flash, agent.v2, 6 rounds, 2000 new tokens per search).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "agent",
    "profile": "deepseek-flash",
    "prompt": "agent.v2",
    "contextBudget": 2000,
    "steps": 6
  }
}
```

`recommended@api`:

```json
{
  "name": "recommended",
  "description": "paragraph-pack 256 + 1 overlap, Gemini embedding, dense, DeepSeek listwise rerank of the top 20, k = 10; agent answers (DeepSeek V4.1 Flash, agent.v2, 6 rounds, 2000 new tokens per search).",
  "editions": [
    "oz/en",
    "alice/en",
    "jungle-book/en"
  ],
  "index": {
    "chunking": {
      "strategy": "paragraph-pack",
      "maxTokens": 256,
      "overlapParagraphs": 1
    },
    "headers": "none",
    "embedding": "gemini-embedding",
    "prefixes": true
  },
  "retrieval": {
    "mode": "dense",
    "k": 10,
    "depth": 100,
    "bm25": {
      "k1": 1.2,
      "b": 0.75
    },
    "rerank": {
      "method": "llm",
      "profile": "deepseek-flash",
      "depth": 20,
      "prompt": "rerank-listwise.v1"
    },
    "seed": 1
  },
  "answer": {
    "method": "agent",
    "profile": "deepseek-flash",
    "prompt": "agent.v2",
    "contextBudget": 2000,
    "steps": 6
  }
}
```

