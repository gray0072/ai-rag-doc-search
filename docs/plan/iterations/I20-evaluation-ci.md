# I20 — Evaluation in CI and on live answers

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I20 · ← [I19](I19-observability-cost.md) · [I21](I21-deployment.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I19 |
| **Spec** | [14 Evaluation in CI and on live answers](../../spec/14-evaluation-ci.md) (new), [07 Evaluation](../../spec/07-evaluation.md); [ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md), [ADR-0004](../../adr/0004-ai-cache-sqlite.md) |
| **Requirements** | [FR-S30..S33](../../spec/01-requirements.md#service), NFR-1, NFR-4, NFR-7 |

## Goal
A change to a prompt, model or pipeline setting cannot reach `main` without its numbers: the golden set replays on
cached responses in CI (free, deterministic), and a paid dev run is one command before a model change. Live answers
are sampled and judged.

## You will learn
- **Replay as a regression test for LLM systems**: an AI cache keyed by every input of a call turns a non-deterministic,
  paid evaluation into a deterministic, free one. A cache miss is not an error to hide but the signal that a change
  touched what the model sees.
- **Statistical gates instead of fixed thresholds**: why "recall ≥ 0.94" is the wrong test for 61 questions, and how a
  paired bootstrap interval over the questions decides "worse" the same way the research decides "better".
- **Reproducible evaluation artifacts**: a small cache exported from a run's own reads, sorted and content-addressed,
  pinned by a manifest with its SHA-256, so every commit names the exact file it was measured with.
- **Where large binary test data lives** (repository, LFS, Actions cache, release assets) and what each costs.
- **Monitoring answers without a reference**: what a judge can still say about real users' answers (faithfulness to
  the cited text, refusals, language), and what it cannot.

## Design

```mermaid
flowchart LR
    S[evals/ci/suite.json<br/>retrieval, agent, rag on dev] --> CI[lab eval ci]
    C[(CI cache<br/>release asset ci-cache)] -->|ci-cache.sh download<br/>SHA-256 of cache.json| CI
    CI -->|AI:Offline| O[OfflineHandler<br/>miss: exit 4]
    CI --> R[reports .cache/ci/reports]
    CI --> G{gates vs<br/>evals/ci/reference.json}
    G -->|paired 95% CI worse| F[exit 1]
    G --> P[passed]
    FULL[(full cache<br/>.cache/ai-cache.db)] -->|paid dev run| CI2[lab eval ci<br/>--update-reference<br/>--export-cache]
    CI2 --> REF[reference.json, cache.json]
    CI2 --> C
    API[service<br/>GET /api/conversations] --> L[lab eval live]
    L --> J[judge: faithfulness<br/>to the cited paragraphs]
    L --> LR[report .cache/live]
```

- **Offline mode** (step 2): `AI:Offline` replaces the innermost HTTP handler of every AI client by `OfflineHandler`;
  the caches sit in front of it, so a request that reaches it is a miss. It is recorded (`AiProviders.CacheMisses`)
  and fails with `AiCacheMissException`; the API key check is skipped.
- **Recording and export** (step 2): `SqliteAiCache.StartRecording()` records every key read or written;
  `ExportAsync` writes these entries sorted into a new, vacuumed SQLite file, gzipped; the same entries give the same
  bytes.
- **The suite and the gates** (step 3): `lab eval ci` runs the runs of `evals/ci/suite.json` with the same code as
  `eval retrieval` and `eval answers`, writes their reports, and compares each gated metric with the reference by a
  paired bootstrap over the questions (`CiGates`).
- **The CI cache** (step 4): a GitHub release asset named by its content, pinned by `evals/ci/cache.json`;
  `tools/eval/ci-cache.sh` downloads, checks, unpacks and replays (the CI step), or publishes.
- **Live answers** (step 5): `lab eval live` reads the service's conversations and judges a fixed sample of turns.
- AI note: the replay sends the models exactly what the run sends; it reads, never predicts. So it can only be as
  fresh as the day the cache was made; the live sampling and a paid run check today's models.

## Tasks

### Step 1: docs first
- [x] This plan; roadmap status.
- [x] [ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md): where the CI cache lives (repository, LFS, Actions
  cache, release asset) and the gate rule (fixed threshold or paired interval).
- [x] [Spec 14](../../spec/14-evaluation-ci.md) (new): the suite, offline mode, the CI cache, the reference and the gates,
  live sampling; FR-S30..S33 in spec 01; a line in spec 00.

### Step 2: offline mode and the CI cache in `DocSearch.AI`
- [x] `AiOptions.Offline`, `OfflineHandler`, `AiCacheMissException`, `AiCacheMisses`; no key check offline.
- [x] `SqliteAiCache.StartRecording`, `RecordedKeys`, `ExportAsync` (sorted, vacuumed, gzipped), `UnpackAsync`.
- [x] Unit tests: a cached response is served offline, a miss fails and is recorded and reaches no provider; a cloud
  profile needs no key offline; the export holds exactly the recorded entries and is byte-identical when repeated.

### Step 3: `lab eval ci`
- [x] `CiSuite` (strict JSON with comments, validated: dev only, known metrics), `CiReference` (indented, per-question
  values), `CiGates` (paired bootstrap, metric direction, verdicts), `CiCommands` (runs, reports, summary, exit codes
  1 and 4, `--update-reference`, `--export-cache`, `--summary`).
- [x] `evals/ci/suite.json`: retrieval of `recommended.json`; answers of `recommended.json` (agent) and `baseline.json`
  (RAG); judge `claude-haiku`; dev, en ru sv.
- [x] A free dry run against the full cache, offline (every response cached?), then the first reference and CI cache.
- [x] Unit tests: the gate rule (same, no difference, worse, better, lower is better, no reference, other questions);
  invalid suites; an end-to-end run with the fake provider (online run → reference and CI cache → offline replay all
  `same` with no request → a regression exits 1 → a changed input exits 4); the committed suite, reference and
  manifest agree.

### Step 4: CI
- [x] `tools/eval/ci-cache.sh download | eval | publish`.
- [x] Job `eval` in `.github/workflows/ci.yml`: build the lab, replay with `GH_TOKEN`, the step summary, the reports as
  an artifact.
- [x] Run the CI step locally exactly as CI does; show it fail on a deliberately broken setting (exit 1) and on a
  changed model input (exit 4), then revert.

### Step 5: live answers
- [x] `lab eval live --api <url>`: conversations of the window, a fixed sample, refusals, uncited answers, language,
  follow-ups, cost, faithfulness to the cited paragraphs by the judge; Markdown and JSON report in `.cache/live/`.
- [x] Unit test with a fake conversations API and the fake provider as the judge.

### Step 6: docs and Result
- [x] Handbook page [How to change a model or a prompt safely](../../handbook/change-a-model-or-prompt.md);
  `evals/README.md`; README (the CI evaluation command); AGENTS.md (commands, pitfalls); this Result; roadmap.

## Out of scope
- A scheduled run of `lab eval live` (the service is not deployed; I21 can schedule it next to the deployment).
- Paid runs in CI, and evaluation on the test split in CI (tune on dev, conclude on test).
- Storing a turn's whole context for a full faithfulness check of live answers (a schema change of I15's turns);
  user feedback (thumbs) as a signal (I19).
- Pruning old CI cache assets (none is old yet).

## Acceptance criteria
- [x] The CI job replays retrieval and the answers of the agent and RAG on dev from the CI cache, offline, with no API
  key, for $0, and passes with every gate `same` on the unchanged pipeline (shown locally with the same script).
- [x] A deliberately worse setting fails the job (exit 1) with the gates and the changed questions in the summary; a
  changed model input fails it with exit code 4 and names the call.
- [x] The gate rule is explained (spec 14 §3, ADR-0014) and tested.
- [x] The CI cache is exported by one command, is reproducible (the same SHA-256 twice), and its location and refresh
  rules are decided in ADR-0014 and written in the handbook.
- [x] A paid dev run before a model change is one documented command (`lab eval ci`, then `--update-reference
  --export-cache`).
- [x] `lab eval live` samples stored answers and writes a report, tested with a fake API and a fake judge.
- [x] Build, format and all tests green locally.
- [x] Cloud spend within $0.30.

## Open questions
- Commit the CI cache or keep it outside the repository? Decided ([ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md)):
  a release asset pinned by a committed manifest; the file is 16.3 MB, the repository 8.7 MB.
- Which runs gate? Decided: the service's two answer methods over its retrieval (the recommended agent and RAG), on dev
  in all three languages, with the calibrated judge.
- A fixed threshold or an interval? Decided: the paired 95% bootstrap interval over the questions, the research's rule.
- How to judge live answers without a reference? Decided: faithfulness to the cited paragraphs (a lower bound, the
  turn does not store its whole context), refusals, citations, language.

## Result
Done in session S18 (2026-12-22), in its own worktree next to I16, I17 and I19, as one commit.

### What was done
1. **Docs first**: [ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md), [spec 14](../../spec/14-evaluation-ci.md),
   FR-S30..S33, this plan.
2. **Offline mode and the CI cache** (`DocSearch.AI`): `AiOptions.Offline`, `OfflineHandler`, `AiCacheMissException`,
   `AiProviders.CacheMisses`; `SqliteAiCache.StartRecording` / `ExportAsync` / `UnpackAsync`.
3. **`lab eval ci`** (`CiSuite`, `CiReference`, `CiGates`, `CiCommands`), `evals/ci/suite.json`, the first
   `evals/ci/reference.json` and `evals/ci/cache.json`. `EvalCommands.Run` and `AnswerCommands.Run` became internal
   helpers shared with it (no behavior change).
4. **CI**: `tools/eval/ci-cache.sh`, job `eval` in `.github/workflows/ci.yml` (added next to the existing job).
5. **`lab eval live`** (`LiveCommands`).
6. **Docs**: the handbook page, `evals/README.md`, README, AGENTS.md, spec 00, the ADR index, roadmap.

### Numbers
| | |
|---|---|
| Suite | 3 runs × 183 dev queries (61 questions × en, ru, sv): retrieval `recommended`, answers `agent` (`recommended`) and `rag` (`baseline`), judge `claude-haiku` |
| AI calls of one replay | 5,519, all from the cache: retrieval 1,296, agent 2,418, RAG 1,805 |
| CI cache | 3,189 entries (1,431 Gemini vectors, 1,110 DeepSeek chat, 648 Claude Haiku chat), **16.3 MB** gzipped (`ai-cache-ci-23d8b9864cc4.db.gz`); exported twice from the full cache: the same SHA-256 |
| Replay time | the lab 17.5 s, the whole CI step 21.6 s after a Release build (owner's laptop); the runs themselves 4.4 s, 3.3 s and 2.5 s |
| Tests | 538 → 557 (unit: `OfflineCacheTests` 7, `CiCommandsTests` 12); integration tests unchanged |
| Cloud spend | **$0.00**: every response of the suite was already in the full cache (the dry run was offline) |

Reference values (dev, mean over questions; the gates):

| Run | Gate | Value |
|---|---|---|
| retrieval | recall@10 / full@10 / recall@B2000 / MRR | 0.946 / 0.915 / 0.943 / 0.914 |
| agent | correctness / faithfulness / citation-recall | 0.967 / 0.984 / 0.911 |
| agent | refused-unanswerable / refused-answerable / language | 0.944 / 0.012 / 0.995 |
| rag | correctness / faithfulness / citation-recall | 0.942 / 0.993 / 0.890 |
| rag | refused-unanswerable / refused-answerable / language | 1.000 / 0.012 / 1.000 |

The intervals are in `evals/ci/reference.json`. The numbers equal the I15 parity runs of the same configurations.

Checks of the CI step, run locally exactly as CI runs it (`bash tools/eval/ci-cache.sh eval`):
- unchanged: exit 0, all 16 gates `same`;
- a worse setting (a suite whose `retrieval` run uses `recommended.json` without the reranker): exit 1, all four
  retrieval gates `worse` (MRR 0.914 → 0.710, −0.203 [−0.282, −0.127], 31 questions changed; recall@10 −0.037
  [−0.070, −0.011], 7 questions);
- another CPU: with `DOTNET_EnableAVX512F=0` (as on a 256-bit runner; the owner's Zen 5 sums the dense dot products
  with 512-bit vectors) and with AVX2 also off, exit 0 and all 16 gates `same`: the float summation order does not
  flip any top-20 order of the suite;
- a changed model input (`recommended.json` with rerank depth 15 instead of 20): exit 4, "Offline run stopped: 1 AI
  call(s) had no cached response", naming the DeepSeek rerank call and its question. Both reverted.

### Deviations from the plan
- The draft named `lab cache export`; the export is `lab eval ci --export-cache` instead: the run that needs the
  entries records them, so a separate list of keys is not needed.
- The CI cache is not in the repository but a release asset ([ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md)):
  16.3 MB would double the repository at each refresh. **The asset is not published yet** (the iteration does not push
  or change GitHub): before the first push of this commit, run `bash tools/eval/ci-cache.sh publish` (the file is
  rebuilt for $0 with `DOCSEARCH_AI__Offline=true dotnet run --project src/DocSearch.Lab -- eval ci --export-cache
  .cache/ci` in a checkout with the full cache, and must come out with the SHA-256 of `evals/ci/cache.json`).
- `Directory.Packages.props` pins `YamlDotNet` 18.1.2 (transitive from `Aspire.Hosting`): the build failed with NU1903
  (advisory GHSA-r5w3-c3gf-w53h on 18.1.0) on 2026-12-22, unrelated to I20 but blocking every build.
- `lab eval live` writes its reports to `.cache/live/`, not `evals/reports/`: they hold users' questions.

### Decisions
- [ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md): offline replay from a CI cache in a release asset, the
  paired-interval gate, the refresh rule.
- The CI looks at dev only (the suite refuses another split): a gate on test would be read on every change.
- No new package or tool: gzip and SHA-256 come from .NET; `gh`, `gzip` and `sha256sum` are on the runner.

### Follow-ups
- I21: schedule `lab eval live` against the deployed service (weekly) and keep its reports out of the repository;
  the release workflow must not treat the tag `ci-cache` as a version (it is not `v*`).
- I22: link the handbook page and spec 14 from the documentation hub; the handbook folder starts with this page.
- I19: user feedback (thumbs down) could choose the live turns to judge first.
- A turn could store the ids of its context passages, so the live judge sees the whole context (a schema change).

### Review (S18)

- `lab eval ci --update-reference` / `--export-cache` wrote `evals/ci/reference.json` and `cache.json` with CRLF on
  Windows (`System.Text.Json` indents with `Environment.NewLine`). `CiReference.Json` now sets `NewLine = "\n"`; the
  test checks both files have no CR.
- `tools/eval/ci-cache.sh` unpacked the cache only when the `.gz` was newer than the `.db`, so a local replay could use
  a `.db` changed by a local run; it now unpacks every time.
- Checked and fine: every text that goes into a cache key (prompts, tool results, agent context, judge messages) uses
  `\n` or the fixed `LlmListwiseReranker.LineBreak`; prompt files are LF by `.gitattributes`.
- Not fixed (owner action): the pre-release `ci-cache` with the file named in `evals/ci/cache.json` is not on GitHub
  yet; run `bash tools/eval/ci-cache.sh publish` before the push, or the `eval` job and the release smoke test fail.

---

**Previous:** [I19](I19-observability-cost.md) · **Next:** [I21](I21-deployment.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 14: evaluation in CI](../../spec/14-evaluation-ci.md) · [ADR-0014](../../adr/0014-evaluation-in-ci-cache-replay.md) · [Roadmap](../roadmap.md)
