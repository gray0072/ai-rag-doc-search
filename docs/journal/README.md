# Build journal: plan vs fact

> [Docs](../README.md) › Journal

The [roadmap](../plan/roadmap.md) says what was planned. This journal says what happened: what each iteration really
built, where it deviated from the plan, which problems came up and how they were solved, with links to the plan, the
session's prompts, the commit and the evaluation reports. It is written from the "Result" sections of the
[iteration plans](../plan/iterations/) and the [session logs](../prompts/README.md). Every number here is copied from
one of them; follow the link of the iteration to see the source.

DocSearch was built research first: four milestones of experiments in a console lab (M1–M4, I00–I13), then the
recommended pipeline as a service (M5, I14–I21), then this documentation (M6, I22).

## In numbers

| | |
|---|---|
| Calendar time | 2026-12-09 to 2026-12-22: sessions on 6 days ([git log](https://github.com/gray0072/ai-rag-doc-search/commits/main), [prompt history](../prompts/README.md)) |
| Sessions with a coding agent | 18 (S01–S18, Claude Code); S16–S18 ran one agent per step or per iteration, some in parallel worktrees |
| Iterations | I00–I21 done except I03, whose owner review is still open; I22 (this documentation) in progress ([roadmap](../plan/roadmap.md)) |
| Architecture decisions | 16 [ADRs](../adr/README.md) (0001–0016) |
| Evaluation reports | 63 Markdown reports in [evals/reports](../../evals/reports/) (EXP-01..13 and the M5 parity runs), plus the log of test-split runs |
| .NET tests | 66 after I01, 397 after I13 (the end of the research), 646 after I18 (the end of M5) |
| Web tests after I18 | 51 Vitest unit tests, 5 Playwright smoke tests against a stub API, 4 stack smoke tests (I21) |
| Cloud spend, research | about $18.9 of OpenRouter usage at the end of I13 ([summary](../research/summary.md#cost)) |
| Cloud spend, service | about $0.12 for I14–I21 (sum of the iteration Results; most runs read the AI cache) |
| Retrieval quality (test) | dense EmbeddingGemma recall@10 0.76 (EXP-01) → recommended pipeline recall@B2000 0.90, MRR 0.87 (EXP-13) |
| Answer quality (test) | closed-book 0.59 → single-shot RAG 0.92 → agent 0.95 correctness ([summary](../research/summary.md)) |
| Service parity (dev) | 183 of 183 queries identical to the lab, for retrieval (I14) and for answers (I15), again after I17 and I18 |

```mermaid
timeline
    title Sessions per day
    2026-12-09 : S01 preparation : S02 skeleton and corpus
    2026-12-10 : S03 AI providers and caches : S04 golden set : S05 evaluation runner : S06 chunking
    2026-12-11 : S07 embeddings : S08 hybrid and rerankers : S09 grounded answers
    2026-12-15 : S10 enrichment and query transformations
    2026-12-21 : S11 long context : S12 cross-lingual : S13 agent : S14 final combination : S15 M5 plan : S16 service skeleton
    2026-12-22 : S17 answers API : S18 I16 to I22
```

## Plan vs fact

| Milestone | Iteration | Planned sessions | Fact | Main deviation from the plan |
|---|---|---|---|---|
| [M1](m1-foundation.md) | [I00 Preparation](m1-foundation.md#i00--preparation) | 1 | S01 | No public-domain ru/sv *Oz*; the Russian *Alice* is a 1923 adaptation |
| | [I01 Skeleton and corpus](m1-foundation.md#i01--solution-skeleton-and-corpus-model) | 1 | S02 | The loader drops the `_` emphasis of the Gutenberg texts |
| | [I02 AI providers and caches](m1-foundation.md#i02--ai-providers-caches-model-inventory) | 1 | S03 | Providers split from profiles; own retry handler; no cloud call yet (no key) |
| | [I03 Golden set](m1-foundation.md#i03--golden-set-v1) | 2 (owner review) | S04 | Questions selected and reviewed by the agent; the owner's review is still open |
| [M2](m2-retrieval-research.md) | [I04 Evaluation runner](m2-retrieval-research.md#i04--retrieval-evaluation-runner-and-baselines) | 1–2 | S05 | Closed-book run with two models, graded by the agent; own BM25 |
| | [I05 Chunking](m2-retrieval-research.md#i05--chunking-study) | 2 | S06 | Default changed to `paragraph-pack` 256, chosen on dev; search depth 100 |
| | [I06 Embeddings](m2-retrieval-research.md#i06--embedding-model-study) | 1–2 | S07 | A cloud model (Gemini) became the baseline embedding |
| | [I07 Hybrid and rerankers](m2-retrieval-research.md#i07--hybrid-search-book-routing-rerankers) | 2 | S08 | The winning reranker is an LLM, not a cross-encoder; hybrid not adopted |
| [M3](m3-answer-research.md) | [I08 Grounded answers](m3-answer-research.md#i08--grounded-answers-and-answer-evaluation) | 2 | S09 | Calibration labels written by the agent; about $2.5 lost to a stale binary |
| | [I09 Enrichment and query](m3-answer-research.md#i09--enrichment-and-query-transformations) | 1–2 | S10 | Nothing adopted; `neighbors` became an answer option |
| | [I10 RAG vs long context](m3-answer-research.md#i10--rag-versus-long-context) | 1 | S11 | Added the `retrieved-chapter` scope and a latency probe |
| [M4](m4-beyond-the-basics.md) | [I11 Cross-lingual](m4-beyond-the-basics.md#i11--cross-lingual-retrieval) | 1–2 | S12 | An explicit chapter map; a `names` metric instead of a manual check |
| | [I12 Agent](m4-beyond-the-basics.md#i12--agentic-multi-hop-retrieval) | 1–2 | S13 | Prompt `agent.v1` failed on dev and was replaced by `agent.v2` |
| | [I13 Final combination](m4-beyond-the-basics.md#i13--final-combination-and-write-up) | 1 | S14 | Factorial on dev first, then test; the agent joined the recommended pipeline |
| [M5](m5-service.md) | M5 plan | — | S15 | Planning session: roadmap of I14–I22 after a review of FilmSearch |
| | [I14 Service skeleton](m5-service.md#i14--service-skeleton-and-search-api) | 2 | S16 | One session; HNSW index kept but off; the review forced its use in `Hnsw` mode |
| | [I15 Answers API](m5-service.md#i15--answers-api) | 2 | S17 | One session; SSE written by hand; first parity run 177 of 183 (a lab-side race) |
| | [I16 Chat UI](m5-service.md#i16--chat-ui) | 2 | S18 | API types written by hand; the reading pane shows whole chapters |
| | [I17 Documents and re-indexing](m5-service.md#i17--documents-and-incremental-re-indexing) | 2 | S18 | The job worker runs inside the API, not as a separate process |
| | [I18 Users and access](m5-service.md#i18--users-and-access-rights) | 1–2 | S18 | No access scope in the cache keys (not needed); no admin pages |
| | [I19 Observability and cost](m5-service.md#i19--observability-cost-and-feedback) | 1 | S18 | Budgets per client header (users came later); no Langfuse |
| | [I20 Evaluation in CI](m5-service.md#i20--evaluation-in-ci) | 1 | S18 | The CI cache is a release asset, not a file in the repository |
| | [I21 Deployment](m5-service.md#i21--containers-and-deployment) | 1–2 | S18 | The stack smoke test found OS-dependent line breaks in the rerank prompt |
| M6 | [I22 Documentation](../plan/iterations/I22-documentation-showcase.md) | 3–4 | S18 (in progress) | — |

No iteration took more than one session, at the low end of the estimate or below it; I16–I21 even shared one (S18).
From I14 on, the main session gave each step (S16, S17) or each iteration (S18) to its own agent; S16 and S17 ended
with a review agent, and in S18 the agents of I16–I21 worked at the same time in separate worktrees. The step commits
of I14 and I15 were squashed into one commit per iteration on `main`.

## Tests over time

| After | I01 | I02 | I03 | I04 | I05 | I06 | I07 | I08 | I09 | I10 | I11 | I12 | I13 | I14 | I15 | I21 | I18 |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| .NET tests | 66 | 97 | 129 | 229 | 264 | 271 | 293 | 320 | 337 | 346 | 379 | 395 | 397 | 447 | 538 | 622 | 646 |

I16, I17, I19 and I20 started from the same 538 tests in parallel worktrees (568, 547, 557 and 557 after each);
622 is the count on `main` after all of them and I21 (455 unit, 167 integration). I18 came last.

## Problems and solutions

Each problem is described in its iteration with the cause and the fix. Grouped by kind.

### Corpus and golden set
- Gutenberg italics (`_text_`) broke quote search → the loader drops the underscores ([I01](m1-foundation.md#i01--solution-skeleton-and-corpus-model))
- Wikimedia answered 429 to Python's `urllib` → `curl` with 2 s spacing ([I00](m1-foundation.md#i00--preparation))
- LLM drafts of golden questions: quotes not word for word, wrong types, wrong answers → a strict validator and hand-written multi-hop questions ([I03](m1-foundation.md#i03--golden-set-v1))
- The drafting prompt's example came back as a question → prompt v2 without copyable examples ([I03](m1-foundation.md#i03--golden-set-v1))
- A local model's translations changed meaning → 29 ru and 23 sv variants corrected by hand ([I03](m1-foundation.md#i03--golden-set-v1))

### AI providers, cost and cache keys
- Every lab run waited ~2.2 s for its first local request → `127.0.0.1` and no proxy for loopback ([I02](m1-foundation.md#i02--ai-providers-caches-model-inventory))
- The same model id on another server can be another quantization → the endpoint is part of every cache key ([I02](m1-foundation.md#i02--ai-providers-caches-model-inventory))
- Claude's reasoning tokens cut JSON answers off → `ExtraBody` with `reasoning.effort: none` ([I08](m3-answer-research.md#i08--grounded-answers-and-answer-evaluation))
- A stale binary judged three runs with Sonnet, and parallel runs got 402 from OpenRouter → about $2.5 lost; later sessions estimate a run before it and use cheap models only ([I08](m3-answer-research.md#i08--grounded-answers-and-answer-evaluation), [I11](m4-beyond-the-basics.md#i11--cross-lingual-retrieval))
- Parallel structured calls threw → read-only JSON options set up front ([I08](m3-answer-research.md#i08--grounded-answers-and-answer-evaluation))
- OpenRouter billed above the configured prices → estimate with a margin ([I10](m3-answer-research.md#i10--rag-versus-long-context), [I12](m4-beyond-the-basics.md#i12--agentic-multi-hop-retrieval), [I13](m4-beyond-the-basics.md#i13--final-combination-and-write-up))
- The service had to send the lab's exact requests to reuse its cache → shared pipeline library, profiles checked equal by a test ([I14](m5-service.md#i14--service-skeleton-and-search-api))
- Concurrent identical cache misses: the first answer parity run had 177 of 183 identical → run again with a warm cache ([I15](m5-service.md#i15--answers-api))
- The rerank prompt had CRLF on Windows and LF on Linux, so every rerank missed the cache in a container → a constant line break ([I21](m5-service.md#i21--containers-and-deployment))

### Evaluation method
- Calibration labels written by a Claude model for a Claude judge → a second judge of another family as a check ([I08](m3-answer-research.md#i08--grounded-answers-and-answer-evaluation))
- A judge cannot read 170k tokens per answer → it reads the cited chapters only ([I10](m3-answer-research.md#i10--rag-versus-long-context))
- The dev split reached its ceiling with the reranker → candidates re-checked on test and in I13 ([I09](m3-answer-research.md#i09--enrichment-and-query-transformations))
- Chapter-level matching put every translated index near 1.00 → compared by answers and a `names` metric ([I11](m4-beyond-the-basics.md#i11--cross-lingual-retrieval))
- Interactions found on dev did not replicate on test → the baseline stayed ([I13](m4-beyond-the-basics.md#i13--final-combination-and-write-up))

### Retrieval and answers
- Qwen3-Embedding was worse with its query instruction → no prefixes for Qwen3 ([I06](m2-retrieval-research.md#i06--embedding-model-study))
- Hybrid search and both local cross-encoders made retrieval worse → not adopted ([I07](m2-retrieval-research.md#i07--hybrid-search-book-routing-rerankers))
- Chunk contexts made the chunks of one scene alike and crowded the top 10 → not adopted ([I09](m3-answer-research.md#i09--enrichment-and-query-transformations))
- Translated editions change content (the Dodo is a parrot) → only the English originals are indexed ([I11](m4-beyond-the-basics.md#i11--cross-lingual-retrieval))
- The agent wrote text before a fenced JSON answer and answered Swedish questions in English → `JsonPart` and `agent.v2` ([I12](m4-beyond-the-basics.md#i12--agentic-multi-hop-retrieval))
- A wrong book route loses the whole-book answer (3% of test queries) → long context only when the document is known ([I13](m4-beyond-the-basics.md#i13--final-combination-and-write-up))

### Service and database
- The planner did not use the HNSW index at 930 vectors → `SET LOCAL` of planner settings inside the `Hnsw` transaction ([I14](m5-service.md#i14--service-skeleton-and-search-api))
- `end` is a reserved word in SQL → `start_offset` / `end_offset` columns ([I14](m5-service.md#i14--service-skeleton-and-search-api))
- HTTP clients created from concurrent first requests without a lock → a lock in `AiProviders` and in `AnswerService` ([I15](m5-service.md#i15--answers-api))
- A title cut inside a surrogate pair made the save of a paid answer fail → cut one character earlier ([I15](m5-service.md#i15--answers-api))
- Parallel worktrees met in shared files and migrations → migrations generated again on top, readers switched to the served version at the merge ([I17](m5-service.md#i17--documents-and-incremental-re-indexing), [I18](m5-service.md#i18--users-and-access-rights), [I19](m5-service.md#i19--observability-cost-and-feedback))
- "The cache key includes the access scope" would have split the cache for nothing → the key already holds the whole model input ([I18](m5-service.md#i18--users-and-access-rights))

### Platform and deployment
- Security advisories broke the restore (warnings are errors) → `YamlDotNet` 18.1.2 pinned, Identity and EF Core moved to 10.0.16 ([I16](m5-service.md#i16--chat-ui), [I18](m5-service.md#i18--users-and-access-rights))
- SQLite on a Docker Desktop bind mount hung on its locks → the cache is copied into a volume ([I21](m5-service.md#i21--containers-and-deployment))
- The chiseled image has no Kerberos library → `GSS Encryption Mode=Disable` ([I21](m5-service.md#i21--containers-and-deployment))
- Could another CPU's float summation change a ranking in CI? → checked with AVX-512 and AVX2 off: every gate the same ([I20](m5-service.md#i20--evaluation-in-ci))

## What carried through the project

1. **Measure before deciding.** Most candidates lost: hybrid search, local cross-encoders, chunk contexts, query
   transformations, translated indexes. The defaults that changed (chunking, embedding, reranker, the agent) changed
   on dev evidence and were confirmed on test.
2. **Read the failures.** The worst questions of every report showed the real causes: a chunk boundary one sentence
   early, a scene crowding the top 10, a translation that renamed the characters.
3. **The cache key is a contract.** It made re-runs free and let the service prove parity with the lab at $0, but any
   byte of difference (an endpoint, a profile option, a line break) split it.
4. **Parity before features.** I14, I15, I17 and I18 ran the lab's evaluation through the API and got 183 of 183
   identical dev queries each time.
5. **Spec first, and update it when it is wrong.** Many Results list the spec sections they corrected in the same
   change.

---

**Start reading:** [M1 Foundation](m1-foundation.md) · **See also:** [Roadmap](../plan/roadmap.md) ·
[Guide](../guide/README.md) · [Handbook](../handbook/README.md) · [Prompt history](../prompts/README.md) ·
[Research summary](../research/summary.md)
