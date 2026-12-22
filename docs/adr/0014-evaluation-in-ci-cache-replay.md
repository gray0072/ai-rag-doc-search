# ADR-0014 — Evaluation in CI: offline replay of the golden set from a CI cache in a release asset, gates by paired confidence intervals

> [Docs](../README.md) › [ADRs](README.md) › ADR-0014

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I20

## Context
Every quality number of the project comes from the harness: `lab eval retrieval` and `lab eval answers` over the golden
set, with an LLM judge (spec 07). Until I20 these runs were manual. A change to a prompt, a model, a chunking or a
pipeline setting could reach `main` without anyone running them, and the service (I14, I15) now runs the recommended
pipeline for users.

Forces:
- **LLM calls cost money and are not deterministic.** One dev run of the recommended pipeline makes ~5,500 AI calls
  (embeddings, rerank, agent rounds, judge); paid, the agent alone is ~$0.17 per dev run, and a second call of the
  same prompt may answer differently. A CI job on every push cannot pay that, and a job that fails at random is ignored.
- **The answers are already cached.** Every chat call at temperature 0 and every embedding is in the SQLite cache
  ([ADR-0004](0004-ai-cache-sqlite.md)), keyed by everything that changes the output: model, prompt text and version,
  messages, tools, options. The parity runs of I14 and I15 replayed whole evaluations from it for $0.
- **The cache is big.** The owner's `.cache/ai-cache.db` is ~700 MB (every experiment). A dev run of the CI suite needs
  3,189 entries, of which 1,431 are Gemini vectors of 3,072 floats (12 KB each): **16.3 MB gzipped**. Float vectors do
  not compress (gzip 93%, byte-shuffling 85%). The repository is 8.7 MB.
- **Small differences are noise.** With 61 dev questions a 95% interval is often ±3–8 points wide (NFR-4). A fixed
  threshold ("recall must stay above 0.94") fails on one changed question or misses a real drop.
- FilmSearch, the sibling project, runs only the deterministic parts in CI (dataset validation, metric code) and its
  full suites locally ([FilmSearch guide 11](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/guide/11-evaluation.md));
  it requires a before/after report for every AI change (its NFR-9). DocSearch reuses that rule and adds the replay.

## Options
1. **Run the suite with real models in CI** (a secret key). Pros: tests the real providers. Cons: costs money per push,
   is not deterministic, needs the key in CI and in forks' pull requests (not possible).
2. **Only deterministic parts in CI** (FilmSearch). Pros: free, simple. Cons: a prompt or pipeline change is never
   measured unless the author remembers to.
3. **Replay the suite offline from a cache of exactly the responses it needs**, and fail on a cache miss. Pros: free,
   deterministic, the same code path as the real run; a change of any model input shows up as a miss, so a change
   cannot pass unmeasured. Cons: the cache must be refreshed (one paid run) whenever a model input changes; it
   replays the models of the day the cache was made, it does not test today's provider.
   Where the cache lives:
   - a. **committed** in the repository: self-contained, but +16 MB per refresh in the history of an 8.7 MB repository;
   - b. **Git LFS**: the free bandwidth (1 GB a month) runs out at ~60 CI runs;
   - c. **an Actions cache or artifact**: expires (7 or 90 days), so an old commit could not be replayed;
   - d. **a GitHub release asset**, named by its content and pinned by a committed manifest (file, SHA-256): the
     repository stays small, every commit names the exact file it was made with, downloads are free and fast.
4. **Thresholds**: a fixed floor per metric, a fixed allowed drop, or a **paired bootstrap interval** of (now −
   reference) over the questions, with a committed reference that stores every question's value.

## Decision
Option 3 with 3d and the paired interval:

- **Offline mode** (`AI:Offline`, `DOCSEARCH_AI__Offline=true`): the innermost HTTP handler of every AI client is
  `OfflineHandler`, so no request leaves the process; a request that gets past the caches is recorded and fails with
  `AiCacheMissException`; no API key is needed. `lab eval ci` stops with exit code 4 and names the call.
- **The CI cache** is exported by the run itself: the cache records every key a run reads or writes
  (`SqliteAiCache.StartRecording`), and `lab eval ci --export-cache .cache/ci` writes exactly those entries, sorted and
  compacted, gzipped, as `ai-cache-ci-<sha12>.db.gz`; the same entries give the same bytes, so the file can be rebuilt
  from the full cache at any time and checked against the manifest `evals/ci/cache.json`. It is an asset of the GitHub
  pre-release `ci-cache` (`bash tools/eval/ci-cache.sh publish`). Assets are never replaced, only added; old ones stay
  as long as a commit on `main` names them.
- **The suite** (`evals/ci/suite.json`): the dev split in en, ru, sv; retrieval of `recommended.json`; answers of
  `recommended.json` (the agent) and of `baseline.json` (RAG, the service's `method: rag`), judged by `claude-haiku`.
- **The gate rule**: a gated metric fails when the paired 95% bootstrap interval of (now − reference) over the
  questions lies wholly on the worse side of zero, the research's own rule for "a real difference" (NFR-4). The
  reference (`evals/ci/reference.json`) stores the mean, its interval and each question's value (its languages
  averaged). An unchanged pipeline replays the reference exactly (`same`); a few questions that move either way are
  `no difference` and are listed; with 61 questions about four questions that each lose a full point, net, fail a gate.
- **Refresh rule**: a change that alters a model input (prompt, model, profile option, chunking, retrieval setting,
  golden question) makes CI fail with a cache miss. The author runs one paid dev run locally with the full cache
  (`lab eval ci --update-reference --export-cache .cache/ci`), publishes the file, and commits the new reference and
  manifest with the change: the reviewer sees every question that moved in the reference diff.

## Consequences
- Easier: no change to the pipeline reaches `main` without its dev numbers; CI costs $0; the replay takes ~20 s after the
  build (the lab ~17 s on the owner's laptop); the step summary shows every gate; a contributor without a key can still run the replay.
- Harder: an AI change needs a paid local run and a publish step before the push (documented in the handbook page
  *How to change a model or a prompt safely*). Publishing needs write access to the repository's releases: a pull
  request from a fork cannot refresh the cache itself; the maintainer does.
- The replay checks the code against the models' answers of the day the cache was made; it does not notice a provider
  that changes a model behind the same id. The weekly `lab eval live` sampling of real answers (spec 14 §4) and a paid
  `lab eval ci` run without the CI cache cover that.
- The gate does not see a drop smaller than its interval; the reference diff shows each question that changed, and the
  research reports (`evals/reports/`) remain the place for conclusions on `test`.
- The dense scores are float dot products (`TensorPrimitives`), summed in another order on a CPU with another SIMD
  width (the owner's Zen 5 uses 512-bit vectors, most runners 256-bit). A flipped near-tie in the top 20 would change
  the rerank prompt and miss. Checked in I20: the replay with AVX-512 and with AVX2 switched off
  (`DOTNET_EnableAVX512F=0`, `DOTNET_EnableAVX2=0`) gave all gates `same` with no miss, as pgvector's own summation
  did in the I14/I15 parity runs. If CI ever misses a rerank call that replays locally, this is the first suspect.
- Watch: the asset size (16.3 MB now; ~12 KB per new query vector). If the release assets grow large, delete assets
  that no commit on `main` names.
- Reversal: drop the `eval` job from `.github/workflows/ci.yml`; the lab commands stay useful locally.

---

**Previous:** [ADR-0013](0013-observability-genai-traces.md) · **Next:** [ADR-0015](0015-users-and-document-access.md) ·
**See also:** [Spec 14: evaluation in CI](../spec/14-evaluation-ci.md) · [I20 plan](../plan/iterations/I20-evaluation-ci.md) ·
[ADR-0004: AI cache](0004-ai-cache-sqlite.md) · [Guide: from the lab to a service](../guide/14-from-lab-to-service.md) · [All ADRs](README.md)
