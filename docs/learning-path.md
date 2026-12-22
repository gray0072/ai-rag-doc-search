# Learning path: from full-stack developer to AI engineer

> [Docs](README.md) › Learning path

What an AI engineer does: builds products on top of foundation models. That means choosing models by measurement,
building retrieval (RAG), designing tools and agents, **measuring quality** with evaluations, and keeping the system
safe, observable and affordable in production. DocSearch covers each of these on one small, real problem: questions
with citations over three long books. This page gives an order of reading through its documentation, with hands-on
commands for each step.

You need to know what an API call to a language model is. No machine learning background is needed. Each stage below
has **Read** (in this order), **See it happen** (what really went wrong and how it was fixed) and **Try** (commands).

**Stages:** [0. Orientation](#stage-0-orientation) · [1. The problem and the method](#stage-1-the-problem-and-the-method) ·
[2. Retrieval](#stage-2-retrieval) · [3. Grounded answers](#stage-3-grounded-answers) ·
[4. What else might help](#stage-4-what-else-might-help) · [5. The decision](#stage-5-the-decision) ·
[6. From the lab to a service](#stage-6-from-the-lab-to-a-service) · [7. Running AI in production](#stage-7-running-ai-in-production) ·
[Skill map](#skill-map) · [Habits](#habits-to-build)

## Before you start

- Set up the repository: [local setup](handbook/local-setup.md). For stages 1–5 you need only the .NET SDK; for 6–7
  also Docker and Node.js.
- **Cost.** The AI cache (`.cache/ai-cache.db`) is not in the repository. On a fresh clone, a command that calls a
  model pays for it once (an OpenRouter key; the lab's local profiles run free in LM Studio). Commands that need no
  model are marked *free*. A second run of the same command reads the cache and costs nothing.

## Stage 0. Orientation

**Read:** the [README](../README.md) (what it is, the results in one table), the [docs hub](README.md), the
[spec overview](spec/00-overview.md), and the [guide's introduction](guide/README.md).

**See it happen:** the [journal](journal/README.md): its table of iterations, plan versus fact, and the problem index.

**Try** (free):

```bash
dotnet run --project src/DocSearch.Lab -- corpus stats                        # the seven editions: chapters, paragraphs, tokens
dotnet run --project src/DocSearch.Lab -- corpus show oz/en/c02/p001 -c 2     # a paragraph id and its neighbors
dotnet run --project src/DocSearch.Lab -- corpus find "silver shoes" -e oz/en
```

## Stage 1. The problem and the method

The most important stage. Everything later is decided by the method learned here.

**Read:**
1. [Guide 1: The problem](guide/01-the-problem.md): long documents, three languages, questions with no answer.
2. [Guide 2: The evaluation method](guide/02-evaluation-method.md): a golden set with evidence spans, recall at a
   token budget, MRR, dev and test, bootstrap confidence intervals, an LLM judge calibrated by hand labels.
3. [Spec 07: Evaluation](spec/07-evaluation.md) and the [research plan](spec/08-research-plan.md): each experiment with
   its hypothesis, written before the run.
4. [The golden set](../evals/datasets/README.md) and [evals/README.md](../evals/README.md): the configuration files
   and the metrics.
5. [ADR-0002: research lab first](adr/0002-research-lab-first.md), [ADR-0004: the AI cache](adr/0004-ai-cache-sqlite.md).

**See it happen:** [journal, M1 Foundation](journal/m1-foundation.md): how the golden set was drafted by a local model
and why every draft needed a reader.

**Try:**

```bash
dotnet run --project src/DocSearch.Lab -- dataset validate                    # free: every quote against the books
dotnet run --project src/DocSearch.Lab -- dataset stats                       # free: the type mix
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/exp-01/bm25.json -s dev   # free: BM25 needs no model
```

It prints the metrics with their confidence intervals. With `-e EXP-01 --label try --reports .cache/my-reports` it also
writes a report; read its worst questions, not only the averages, and compare it with the committed
[EXP-01 report](../evals/reports/2026-12-10_EXP-01_baselines-dev.md).

## Stage 2. Retrieval

**Read:** [Guide 3: Chunking](guide/03-chunking.md) → [4: Embedding models](guide/04-embeddings.md) →
[5: Hybrid search and book routing](guide/05-hybrid-search-and-routing.md) → [6: Rerankers](guide/06-rerankers.md).
Then the specs [04 Chunking](spec/04-chunking.md) and [05 Retrieval](spec/05-retrieval.md),
[ADR-0005](adr/0005-research-baseline-cloud-embedding.md) (cloud embedding) and
[ADR-0006](adr/0006-llm-listwise-reranking.md) (LLM reranking), and one test report per chapter, for example
[EXP-02 strategies](../evals/reports/2026-12-10_EXP-02_strategies-test.md),
[EXP-04 models](../evals/reports/2026-12-11_EXP-04_models-test.md),
[EXP-06 final](../evals/reports/2026-12-11_EXP-06_final-test.md).

**Learn to explain:** why small paragraph-aligned chunks win at a token budget; what a query prefix does; why hybrid
search added nothing *here* and probably will on company documents; why a reranker must reorder more candidates than
the budget holds.

**See it happen:** [journal, M2 Retrieval research](journal/m2-retrieval-research.md).

**Try:**

```bash
dotnet run --project src/DocSearch.Lab -- chunks inspect -c evals/configs/exp-02/paragraph-pack-512.json --chapter oz/en/c05   # free
dotnet run --project src/DocSearch.Lab -- embed "Dorothy" "Дороти" -p gemini-embedding --query     # cosine across languages
dotnet run --project src/DocSearch.Lab -- search "Who gave the Lion courage?" -c evals/configs/baseline.json
dotnet run --project src/DocSearch.Lab -- eval diff <report.json>#<run> <report.json>#<run>         # two runs, query by query
```

## Stage 3. Grounded answers

**Read:** [Guide 7: Grounded answers with citations](guide/07-grounded-answers.md), [spec 06 Answering](spec/06-answering.md),
the [judge agreement report](../evals/reports/2026-12-11_EXP-07_judge-agreement.md), and the prompts
[`answer.v1`](../src/DocSearch.AI/Prompts/answer.v1.md) and [`judge-faithfulness.v1`](../src/DocSearch.AI/Prompts/judge-faithfulness.v1.md).

**Learn to explain:** structured output with a JSON schema, validation and one retry; citation checks against the
context; refusals as a correct result; why the judge must be of another model family; why closed-book answers fall by
a third.

**See it happen:** [journal, M3 Answer research](journal/m3-answer-research.md).

**Try:**

```bash
dotnet run --project src/DocSearch.Lab -- ask "Who gave the Lion courage?" --passages          # the answer and what it was written from
dotnet run --project src/DocSearch.Lab -- ask "What was Dorothy's surname?"                     # a refusal
```

## Stage 4. What else might help

Four ideas that are often recommended. Most of them did not help here, and the chapters show why: negative results
are results.

**Read:** [Guide 8: Enrichment](guide/08-enrichment.md) → [9: Query transformations](guide/09-query-transformations.md)
→ [10: RAG versus long context](guide/10-long-context.md) → [11: Cross-lingual retrieval](guide/11-cross-lingual.md)
→ [12: Agents](guide/12-agents.md).

**Learn to explain:** contextual retrieval and when it pays; HyDE and multi-query; provider-side prompt caching and
why a whole book in context can cost about the same as RAG; one multilingual embedding over the originals instead of
indexing translations; the agent loop with `search` and `read` tools, its round limit and its cost.

**See it happen:** [journal, M4 Beyond the basics](journal/m4-beyond-the-basics.md).

**Try:**

```bash
dotnet run --project src/DocSearch.Lab -- ask "What did Alice eat or drink?" -c evals/configs/exp-12/agent-3.json   # the agent prints its trace
dotnet run --project src/DocSearch.Lab -- ask "Кто подарил Льву смелость?" -c evals/configs/recommended.json        # a Russian question over the English book
```

## Stage 5. The decision

**Read:** [Guide 13: The final combination](guide/13-final-combination.md) (a 2⁴ factorial: do the choices
interact?), the [research summary](research/summary.md), [findings](research/findings.md) and
[ADR-0007: the recommended pipeline](adr/0007-recommended-pipeline.md).

**Learn to explain:** which result is known, which is noise, and what was not tested; what probably transfers to
documents at work and what does not ([summary](research/summary.md#what-transfers-to-documents-at-work)).

## Stage 6. From the lab to a service

**Read:**
1. [Guide 14: From the lab to a service](guide/14-from-lab-to-service.md).
2. [Spec 09: Service](spec/09-service.md), [ADR-0008](adr/0008-service-architecture.md) (one shared pipeline library),
   [ADR-0009](adr/0009-vector-storage-pgvector.md) (pgvector: exact scan or HNSW on `halfvec`),
   [ADR-0010](adr/0010-answers-api-streaming-conversations.md) (streaming steps, conversations by question rewriting).
3. The proof of the port: the [retrieval parity report](../evals/reports/2026-12-21_EXP-M5_i14-parity.md) and the
   [answer parity report](../evals/reports/2026-12-22_EXP-M5_i15-parity.md): the service gives the lab's numbers.
4. [Spec 10: Web app](spec/10-web-app.md), [spec 11: Documents](spec/11-documents.md) (versions, incremental
   re-indexing by content hash), [spec 12: Users and access](spec/12-users-access.md) (an access filter inside the
   vector query, and why the AI cache needs no access scope), with [ADR-0011](adr/0011-web-app-stack.md),
   [ADR-0012](adr/0012-documents-versions-job-queue.md) and [ADR-0015](adr/0015-users-and-document-access.md).
5. The [developer guide](handbook/developer.md) for the code map.

**See it happen:** [journal, M5 Service](journal/m5-service.md).

**Try:** run the AppHost and the web app ([local setup](handbook/local-setup.md#5-run-the-apphost)), ask a question in
the browser, open a citation in the reading pane, then run the parity check:

```bash
dotnet run --project src/DocSearch.Lab -- eval retrieval -c evals/configs/recommended.json -s dev --api http://127.0.0.1:5190
```

## Stage 7. Running AI in production

**Read:**
1. [Guide 15: Cost](guide/15-cost.md).
2. [Spec 13: Observability, cost and feedback](spec/13-observability.md) and [ADR-0013](adr/0013-observability-genai-traces.md):
   GenAI spans, cost per answer, budgets, why content is off by default.
3. [Spec 14: Evaluation in CI](spec/14-evaluation-ci.md) and [ADR-0014](adr/0014-evaluation-in-ci-cache-replay.md):
   the golden set replayed from a cache on every push; live sampling.
4. [How to change a model or a prompt safely](handbook/change-a-model-or-prompt.md) and the
   [AI engineer guide](handbook/ai-engineer.md).
5. [Spec 15: Deployment](spec/15-deployment.md), [ADR-0016](adr/0016-deployment-docker-compose.md), the runbooks
   [deployment](runbooks/deployment.md) and [observability](runbooks/observability.md), and the
   [operator guide](handbook/operator.md).

**Try:**

```bash
bash tools/eval/ci-cache.sh eval     # the CI's AI evaluation, offline from the CI cache (needs gh); free
```

Then open the Aspire dashboard of a running AppHost, ask a question, and read its trace: every model call with its
tokens and cost, every search stage, the SQL ([observability runbook](runbooks/observability.md)).

## Skill map

| # | Skill | Where in DocSearch | What to be able to explain after |
|---|---|---|---|
| 1 | LLM API basics: messages, temperature, tokens, structured output | I02, I08; [guide 7](guide/07-grounded-answers.md) | A chat request and response; why temperature 0 and a JSON schema; how tokens become cost. |
| 2 | Provider abstraction, local versus cloud models | I02, I06; [AI engineer guide](handbook/ai-engineer.md#profiles-and-models); [models](research/models.md) | Profiles over OpenAI-compatible endpoints; switching a model by configuration. |
| 3 | Evaluation design | I03, I04, I08; [guide 2](guide/02-evaluation-method.md) | Evidence spans, recall at a token budget, MRR, dev/test, confidence intervals, a calibrated judge. |
| 4 | Chunking | I05; [guide 3](guide/03-chunking.md) | Why chunk size and alignment matter at a fixed context budget. |
| 5 | Embeddings | I06; [guide 4](guide/04-embeddings.md) | Multilingual vectors, query and document prefixes, Matryoshka truncation, cost of an index. |
| 6 | Hybrid search, routing, rerankers | I07; [guides 5–6](guide/05-hybrid-search-and-routing.md) | Reciprocal rank fusion; when BM25 helps; LLM listwise reranking against cross-encoders. |
| 7 | Grounded answers and refusals | I08; [guide 7](guide/07-grounded-answers.md) | Citations checked against the context; "the book does not say" as a measured behavior. |
| 8 | Contextual retrieval, query transformations | I09; [guides 8–9](guide/08-enrichment.md) | When enrichment and HyDE pay, and how to see that they do not. |
| 9 | Long context and prompt caching | I10; [guide 10](guide/10-long-context.md) | RAG versus the whole document; provider-side caches and their billing. |
| 10 | Cross-lingual retrieval | I11; [guide 11](guide/11-cross-lingual.md) | One multilingual index over originals; why translated indexes hurt. |
| 11 | Agents and tool calling | I12, I13; [guide 12](guide/12-agents.md) | The agent loop, tool schemas, round and token limits, cost against gain. |
| 12 | Experimental design | I13; [guide 13](guide/13-final-combination.md) | Factorial runs, interactions, results that do not replicate. |
| 13 | Shipping RAG as a service | I14, I15; [guide 14](guide/14-from-lab-to-service.md) | pgvector, streaming with SSE, conversations, parity with the lab. |
| 14 | Data pipelines for AI | I17; [spec 11](spec/11-documents.md) | Versions, content hashes, re-embedding only what changed, a job queue. |
| 15 | Security of AI features | I18; [spec 12](spec/12-users-access.md) | Access filters inside retrieval and agent tools; a leakage suite; untrusted text in prompts. |
| 16 | LLMOps: observability and cost | I19; [spec 13](spec/13-observability.md) | GenAI semantic conventions, one trace per answer, cost per request, budgets, feedback. |
| 17 | Evaluation in CI | I20; [spec 14](spec/14-evaluation-ci.md) | Cache replay, gates by confidence intervals, a safe process for prompt and model changes. |
| 18 | Deployment | I21; [spec 15](spec/15-deployment.md) | Images, compose, secrets, a smoke test of the whole stack, backups. |

The plan and the Result of each iteration are in [plan/iterations](plan/iterations/); the [roadmap](plan/roadmap.md)
lists them. Every prompt of the owner is in the [prompt history](prompts/README.md): it shows how the work was asked
for, session by session.

## Habits to build

1. **Measure before and after.** No prompt, model or parameter change without numbers from the harness.
2. **Write the hypothesis first**, then run. Tune on dev, conclude on test.
3. **Read the failures.** After every run, read the worst questions and what was retrieved.
4. **Report cost next to quality**: tokens, latency, USD.
5. **Record negative results.** A reranker that does not help is a finding.
6. **Write down what surprised you** in the iteration Result: that is your learning log (the [journal](journal/README.md)
   is built from them).

## Suggested reading (check for current versions)

- Microsoft.Extensions.AI documentation (learn.microsoft.com, ".NET AI").
- The pgvector README (indexes, filtering, tuning).
- OpenTelemetry semantic conventions for generative AI.
- Chip Huyen, *AI Engineering* (O'Reilly, 2025).
- Anthropic, "Building effective agents" and "Contextual retrieval".
- OWASP Top 10 for LLM Applications.

---

**See also:** [Guide](guide/README.md) · [Journal](journal/README.md) · [Handbook](handbook/README.md) ·
[Research summary](research/summary.md) · [Roadmap](plan/roadmap.md) · [Docs hub](README.md)
