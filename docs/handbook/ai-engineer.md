# AI engineer guide

> [Docs](../README.md) › [Handbook](README.md) › AI engineer

For the person who owns the AI behavior of DocSearch: which models answer, which prompts they get, how retrieval is
configured, how the AI cache works, and how a change is measured before it reaches users. The research that set the
current choices is in the [guide](../guide/README.md) and the [research summary](../research/summary.md); the rules
are in [AGENTS.md, "Research rules" and "AI code"](../../AGENTS.md#research-rules).

**Contents:** [The pipeline the service runs](#the-pipeline-the-service-runs) · [Profiles and models](#profiles-and-models) ·
[Prompts](#prompts) · [The AI cache and its keys](#the-ai-cache-and-its-keys) · [The lab and the harness](#the-lab-and-the-harness) ·
[Evaluation in CI](#evaluation-in-ci) · [Live answers](#live-answers) · [The safe change process](#the-safe-change-process) ·
[Cost rules](#cost-rules)

## The pipeline the service runs

The API loads one pipeline file at startup, `Pipeline:ConfigFile` = `evals/configs/recommended.json`
([ADR-0007](../adr/0007-recommended-pipeline.md)), in the same format and with the same loader as the lab:

| Stage | Setting in the file | Value |
|---|---|---|
| Editions | `editions` | `oz/en`, `alice/en`, `jungle-book/en` |
| Chunking | `index.chunking` | `paragraph-pack`, `maxTokens` 256, `overlapParagraphs` 1 |
| Embedding | `index.embedding` | `gemini-embedding` (3072 dimensions) |
| Retrieval | `retrieval` | `dense`, `k` 10, `depth` 100 |
| Rerank | `retrieval.rerank` | `llm`, `deepseek-flash`, `depth` 20, `rerank-listwise.v1` |
| Answer | `answer` | `agent`, `deepseek-flash`, `agent.v2`, `contextBudget` 2000, `steps` 6 |

`method: rag` of `POST /api/ask` uses the `answer` section of `Pipeline:RagConfigFile` = `evals/configs/baseline.json`
(`rag`, `answer.v1`, 2000 tokens, rank order), which must have the same editions, index and retrieval (checked at
startup). The service refuses modes that need an in-memory index (`bm25`, `hybrid`, `random`, `oracle`) and other
answer methods ([spec 09 §5](../spec/09-service.md#5-configuration)). Follow-ups are rewritten with
`query-condense.v1` and the answer profile. Every key of a pipeline file: [configuration reference](configuration.md#pipeline-files-evalsconfigsjson).

## Profiles and models

A **provider** is an OpenAI-compatible endpoint (`lmstudio`, `openrouter`, `llamacpp`); a **profile** is one model on
a provider with its options. Pipeline files name profiles, so switching a model is a configuration change. The lab's
`src/DocSearch.Lab/appsettings.json` has every profile of the research; the API's `src/DocSearch.Api/appsettings.json`
holds only the two the service uses, **with the same values** (the unit test `ServiceSettingsTests` fails otherwise):

| Profile | Kind | Model | Used for |
|---|---|---|---|
| `gemini-embedding` | embedding | `google/gemini-embedding-001` (3072 dimensions, Matryoshka) | chunks and queries |
| `deepseek-flash` | chat | `deepseek/deepseek-v4.1-flash-1017`, temperature 0, `ReasoningEffort` `None` | rerank, agent, RAG, follow-up rewrite |
| `claude-haiku` | chat | `anthropic/claude-haiku-5.5` (lab only) | the answer judge (another family than the answer model) |

Local profiles (LM Studio: `gemma-e4b`, `gemma-12b-qat`, `embeddinggemma`, `qwen3-emb-8b`, …; llama.cpp rerankers) and
cloud candidates are in the lab file. Their exact ids and status: [models](../research/models.md). Prices per model
are in `AI:Pricing` (USD per million tokens, with `CachedInputPerMTokUsd` for provider-side prompt caching); a model
without a price costs $0 in the reports.

Owner's budget rule ([AGENTS.md](../../AGENTS.md#research-rules)): only cheap models at the level of DeepSeek V4.1
Flash; estimate the cost of a run before it.

## Prompts

Prompts are versioned files `src/DocSearch.AI/Prompts/<name>.vN.md`, loaded by `PromptLibrary`
([prompts README](../../src/DocSearch.AI/Prompts/README.md)). The prompt id (`agent.v2`) is part of the pipeline file,
of every report and of the cache key (through the message text).

- A meaningful change is a **new file** and a new id in the configuration; a released prompt is never edited in place.
- Only instructions go into a prompt. Book text, questions, history and model output are untrusted data: they go into
  user messages, never into the template.
- The service uses `agent.v2`, `answer.v1`, `rerank-listwise.v1` and `query-condense.v1`; the judge prompts are
  `judge-correctness.v1` and `judge-faithfulness.v1`.

## The AI cache and its keys

Every embedding and every chat response at temperature 0 is stored in one SQLite file, `.cache/ai-cache.db`
(`AI:CachePath`; [ADR-0004](../adr/0004-ai-cache-sqlite.md), [spec 02 §6](../spec/02-architecture.md#6-caching)). The
lab and the AppHost's API share it, so a question the lab answered costs the service nothing.

| Kind | Key |
|---|---|
| Embedding | endpoint + model id + dimensions + the input with its prefix |
| Chat response | endpoint + model id + messages + tools + output-changing options (temperature, output limit, reasoning effort, response format, `ExtraBody`) |
| Chunk context | model id + prompt version + chunk hash + chapter hash |

Consequences:

- **Anything that changes what the model sees misses the cache**: a prompt, a profile option, a chunking, a tool
  declaration, even a line ending (I21 found a CRLF/LF difference in the rerank message).
- **If an import starts paying for embeddings, a key differs**: compare the API's profile with the lab's.
- **Access rights are not in the keys**: a response depends only on what the model saw, and the access filter decides
  what it sees ([spec 12 §7](../spec/12-users-access.md#7-access-and-the-ai-cache)).
- `AI:Offline` = true (env `DOCSEARCH_AI__Offline` for the lab, `AI__Offline` in compose) makes every miss an error:
  that is how CI and the stack smoke test run without keys.
- `lab cache stats` shows the entries per kind and model. Deleting the file is safe; it only costs money to refill.

## The lab and the harness

The lab (`src/DocSearch.Lab`) builds in-memory indexes from the cached embeddings and runs the harness of
[spec 07](../spec/07-evaluation.md) over the golden set (`evals/datasets/golden.jsonl`: 150 questions × en/ru/sv,
61 dev and 89 test). All commands: [AGENTS.md, "Commands"](../../AGENTS.md#commands) and
[evals/README.md](../../evals/README.md).

```bash
dotnet run --project src/DocSearch.Lab -- search "Who gave the Lion courage?" -c evals/configs/recommended.json
dotnet run --project src/DocSearch.Lab -- ask "What did Alice eat or drink?" -c evals/configs/recommended.json   # prints the agent's trace
dotnet run --project src/DocSearch.Lab -- eval retrieval -c a.json -c b.json -s dev        # recall@B2000, MRR, … with 95% CIs
dotnet run --project src/DocSearch.Lab -- eval answers -c a.json -c b.json -s dev -j claude-haiku   # judged answers
dotnet run --project src/DocSearch.Lab -- eval diff <report.json>#<run> <report.json>#<run>
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190   # parity with the service
```

Rules of the research: write the hypothesis before the run; tune on dev, conclude on test (every test run is logged in
`evals/reports/test-runs.md`); a difference inside the 95% interval is "no difference"; report cost next to quality;
read the worst questions, not only the averages. A new default needs a report in `evals/reports/` and a row in
[findings](../research/findings.md).

## Evaluation in CI

The CI job "AI evaluation replay" runs `lab eval ci` over `evals/ci/suite.json`: retrieval of `recommended.json`, the
agent and RAG answers, judged by `claude-haiku`, on the 61 dev questions × 3 languages. Every model response comes from
a small **CI cache** (a release asset named in `evals/ci/cache.json`), so the job is free and deterministic. Gates
compare each metric with `evals/ci/reference.json` by paired confidence intervals ([spec 14](../spec/14-evaluation-ci.md),
[ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md)).

| Result | Meaning |
|---|---|
| Passed, gates `same` | Nothing the models see changed. |
| Exit 4, a cache miss | A model input changed: the change needs a paid dev run and a new CI cache. |
| Exit 1, a gate `worse` | A metric dropped beyond its interval. |

Locally: `bash tools/eval/ci-cache.sh eval`.

## Live answers

Once a week, sample what the service really answered: `lab eval live` signs in as the admin, reads the stored
conversations, judges the answers that cite something against their cited paragraphs, and writes a report to
`.cache/live/` (never committed: it holds users' questions). A pattern there becomes a golden question, a prompt
change or an experiment ([spec 14 §4](../spec/14-evaluation-ci.md), [change a model or a prompt, "Live answers"](change-a-model-or-prompt.md#live-answers)).

## The safe change process

Every change of a model, a prompt or a pipeline setting follows
[How to change a model or a prompt safely](change-a-model-or-prompt.md): write down what you expect, make the change
(a new prompt version; a profile in **both** appsettings files), run the free checks and the replay (expect exit 4),
estimate the cost, run the paid dev run with `lab eval ci`, decide, update the reference and the CI cache, publish the
cache, check as CI will, commit. A judge change is a model change too.

To switch the service to another chunking or embedding model: build the new index next to the served one with
`POST /api/admin/reindex` ([administrator guide](administrator.md#re-import-and-re-index)), then set
`Pipeline:ConfigFile` to the measured file and restart.

## Cost rules

- Uncached agent answer: 2–6 model calls and a few seconds, about $0.001 with its searches; a search about $0.0002
  ([README](../../README.md)). A whole CI suite from an empty cache: about $0.50
  ([change a model or a prompt](change-a-model-or-prompt.md)).
- OpenRouter billing was often 1.5–4× the configured price; long-context answers were billed 2–4× when they missed
  the provider cache ([summary, "Cost"](../research/summary.md#cost)).
- The service stores what each answer paid and its trace id; read a trace to see every model call with its tokens and
  cost ([observability runbook](../runbooks/observability.md)).

---

**See also:** [Change a model or a prompt](change-a-model-or-prompt.md) · [Configuration reference](configuration.md) ·
[Developer guide](developer.md) · [evals/README.md](../../evals/README.md) · [Models](../research/models.md) ·
[Guide](../guide/README.md) · [Spec 07 Evaluation](../spec/07-evaluation.md) · [Handbook](README.md)
