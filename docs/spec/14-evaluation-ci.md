# 14 — Evaluation in CI and on live answers

> [Docs](../README.md) › [Spec](00-overview.md) › 14

From I20 ([plan](../plan/iterations/I20-evaluation-ci.md), decision [ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md),
requirements [FR-S30..S33](01-requirements.md#service)). The evaluation harness of [spec 07](07-evaluation.md) runs in
two new places: in CI on every push and pull request, replayed from a cache, and on the answers the service gave to
real questions. How to use it when changing a model or a prompt:
[handbook](../handbook/change-a-model-or-prompt.md).

## 1. Why a replay

A golden-set run calls models: query embeddings, the reranker, the answer model, the judge. With real calls a CI run
would cost money on every push (~$0.2 for the agent on dev) and would not be deterministic. But every one of these
calls is already in the AI cache ([ADR-0004](../adr/0004-ai-cache-sqlite.md)), keyed by everything that changes its
output (model, prompt text, messages, tools, options). So CI **replays** the run from a cache that holds exactly the
responses the run needs:

- an unchanged pipeline gives exactly the committed numbers, for $0, in ~20 s after the build;
- a change of any model input (a prompt, a model, a profile option, a chunking, a retrieval setting, a golden
  question) needs a response the cache does not have: the run fails with a **cache miss**, so no such change reaches
  `main` without a measured run;
- a change that sends the same model inputs (metric code, citation checks, result handling, `k`) is measured by the
  replay and compared with the reference.

The replay tests the code against the models' answers of the day the cache was made. It does not notice a provider
that changes a model behind the same id; the live sampling (§4) and a paid run do.

## 2. The CI suite: `lab eval ci`

`evals/ci/suite.json` (JSON with comments, unknown keys refused):

| Key | Value now | Meaning |
|---|---|---|
| `split` | `dev` | Only `dev` is allowed: CI looks at dev on every change, so a gate on test would tune on test (spec 07 §6). |
| `languages` | en, ru, sv | Question languages of every run. |
| `judge` | `claude-haiku` | Chat profile of the answer judge (another family than the answer model, spec 07 §5). |
| `parallel` | 4 | Answers at a time. |
| `runs` | see below | `name`, `kind` (`retrieval` or `answers`), `config` (a pipeline file, relative to the repository root) and `gates` (metric names of spec 07). |

| Run | Kind | Configuration | Gates |
|---|---|---|---|
| `retrieval` | retrieval | `recommended.json` | recall@10, full@10, recall@B2000, MRR |
| `agent` | answers | `recommended.json` (the service's default) | correctness, faithfulness, citation-recall, refused-unanswerable, refused-answerable, language |
| `rag` | answers | `baseline.json` (the service's `method: rag`) | the same |

`lab eval ci` runs the suite over the golden questions of the split (61 dev questions × 3 languages = 183 queries per
run), writes one report per run (`ci-<run>.md` and `.json`, the format of `eval retrieval` / `eval answers`) into
`--reports` (default `.cache/ci/reports`), compares each gate with the reference (§3), prints a Markdown summary and
appends it to `--summary <file>` (CI: `$GITHUB_STEP_SUMMARY`).

| Option | Meaning |
|---|---|
| `--suite <file>` | The suite (default `evals/ci/suite.json`). |
| `--reference <file>` | The reference (default `evals/ci/reference.json`); the cache manifest `cache.json` is in the same folder. |
| `--update-reference` | Write this run's gated metrics as the new reference; the gates then do not fail the command. |
| `--export-cache <folder>` | Write every cache entry this run read or wrote as the new CI cache file in the folder, and the manifest. |
| `--summary <file>` | Append the summary. |
| `--file`, `--reports`, `--books` | As in the other `eval` commands. |

Exit codes: 0 passed (or the reference was updated); **1** a gate failed; **2** invalid input (suite, configuration,
golden set); 3 another error; **4** offline cache miss (the first misses are listed with method, URL, model and the
start of the input).

The command does not know whether it runs in CI. Offline mode and the cache file come from the configuration:

- **Offline mode** `AI:Offline` (`DOCSEARCH_AI__Offline=true`): the innermost HTTP handler of every AI client is
  `OfflineHandler` (`DocSearch.AI.Caching`); a request that reaches it is a cache miss, recorded in
  `AiProviders.CacheMisses` and failed with `AiCacheMissException`. No request leaves the process; no API key is needed.
- **The cache file** `AI:CachePath` (`DOCSEARCH_AI__CachePath`). Online, against the owner's full cache, the same
  command is the **paid dev run** of a change: cache misses call the providers and are paid (the run line shows the new
  cost).

## 3. The CI cache, the reference and the gates

**The CI cache.** `SqliteAiCache.StartRecording()` records the key of every entry a run reads or writes;
`ExportAsync` writes these entries, in key order, into a new SQLite file (no journal, vacuumed) and gzips it. The same
entries give the same bytes. `lab eval ci --export-cache <folder>` names the file by its content,
`ai-cache-ci-<first 12 hex digits of its SHA-256>.db.gz`, and writes the manifest `evals/ci/cache.json`:

```json
{
  "file": "ai-cache-ci-23d8b9864cc4.db.gz",
  "sha256": "23d8b986…",
  "bytes": 17089993,
  "release": "ci-cache",
  "date": "2026-12-22",
  "commit": "4e30667",
  "entries": [ { "kind": "chat", "model": "anthropic/claude-haiku-5.5", "count": 648 }, … ]
}
```

The file (16.3 MB: 1,431 Gemini vectors of 3,072 floats, 1,758 chat responses) is an asset of the GitHub pre-release
`ci-cache`, not a file of the repository ([ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md)). `tools/eval/ci-cache.sh`:

| Command | What it does |
|---|---|
| `download` | Downloads the manifest's file from the release into `.cache/ci/` (once), checks its SHA-256, unpacks it to `.cache/ci/ai-cache-ci.db`. |
| `eval [options]` | `download`, then `lab eval ci` with `DOCSEARCH_AI__Offline=true` and `DOCSEARCH_AI__CachePath=.cache/ci/ai-cache-ci.db`, the options passed on. This is the CI step. |
| `publish` | Uploads the manifest's file to the release (creates the release the first time; an asset that exists is left as it is). |

**The CI job** (`eval` in `.github/workflows/ci.yml`, next to the `.NET` job): checkout, .NET, a Release build of the
lab, `bash tools/eval/ci-cache.sh eval --summary "$GITHUB_STEP_SUMMARY"` with `GH_TOKEN`, and the reports as the
artifact `ai-evaluation-reports` (14 days).

**The reference** (`evals/ci/reference.json`, indented JSON, written by `--update-reference`): date, commit, golden set
version and hash, split, languages, judge, and per run and gated metric the mean, its 95% interval, the number of
questions and **the value of every question** (the mean over its languages, 6 decimals).

**The gate rule.** For each gated metric, the paired differences (now − reference) over the questions get a 95%
percentile bootstrap interval (1,000 resamples, fixed seed; `Bootstrap.Difference`, spec 07 §6). The metric's direction
decides which side is worse (lower is better for refused-answerable, hallucinated, uncited, misquotes and tokens@k).

| Verdict | When | Fails |
|---|---|---|
| `same` | No question changed (an unchanged pipeline). | no |
| `no difference` | Questions changed, the interval contains 0. | no |
| `better` | The interval is wholly on the better side. | no |
| `worse` | The interval is wholly on the worse side. | **yes** |
| `no reference` | The reference has no value for the run and metric. | **yes** |
| `other questions` | The questions differ from the reference's (the golden set or the split changed). | **yes** |

Why an interval and not a fixed threshold: a fixed floor fails when one question changes and misses a drop that stays
above it; the interval asks the question the research asks of every result, "is it more than noise over these
questions?" (NFR-4). With 61 dev questions a gate fails when about four questions lose a full point each, net. Smaller
changes are listed (`Questions changed`) and show question by question in the diff of the reference when it is
updated.

## 4. Live answers: `lab eval live`

The golden set measures questions the owner wrote. Real users ask other questions. `lab eval live --api <url>` samples
the answers the service stored (I15 conversations) and judges them **without a reference answer**:

1. Sign in as an administrator (I18: conversations belong to their owners, [spec 12 §5](12-users-access.md#5-anonymous-visitors-and-conversations)):
   `POST /api/auth/login` with `--email` (or `DOCSEARCH_ADMIN_EMAIL`) and the password from the environment variable
   that `--password-env` names (default `DOCSEARCH_ADMIN_PASSWORD`; never on the command line). The lab sends the
   `ds_auth` cookie itself, because .NET's cookie container does not send a `Secure` cookie over plain http. Then
   `GET /api/admin/conversations` (the latest 50 of every owner) and `GET /api/admin/conversations/{id}` for those
   updated in the window (`--days`, default 7); the turns created in the window.
2. A fixed sample of `-n` turns (default 40): the turns in the order of the SHA-256 of their ids, so a repeated run
   reads the same turns.
3. Per turn: `refused` (not answerable), `uncited` (an answer without a citation), `language` (the answer's detected
   language is the question's), `follow-up` (rewritten before it was answered), `cost-usd` (as the service priced it),
   and for answers with citations the faithfulness judge (`judge-faithfulness.v1`, `-j`, default `claude-haiku`) over
   the **cited paragraphs** as the passages: `faithfulness` (share of supported claims) and `unsupported` (any
   unsupported claim). A turn does not store its whole context, so this is a lower bound: a claim supported by a
   passage the answer did not cite counts as unsupported.
4. A report `<date>_<label>.md` and `.json` (default label `live-<days>d`) in `--reports` (default `.cache/live`, not
   committed: it contains users' questions): the metrics with 95% intervals over the sampled turns, method × language,
   and the turns to read (unsupported claims, refusals, answers without citations or in another language, judge
   problems).

Cost: one judge call per sampled answer with citations (~$0.0003 each with `claude-haiku`; cached, so a repeated run is
free). It is meant to run weekly against the running service: by hand from a development machine against the
deployment ([deployment runbook §7](../runbooks/deployment.md#7-quality-of-live-answers), I21); a scheduled workflow
needs a public URL. It changes no default: a finding becomes a golden question, a prompt change or an experiment, measured as usual.

## 5. Requirements

FR-S30..S33 in [spec 01](01-requirements.md#service). The rules for refreshing the cache and the reference are in the
[handbook](../handbook/change-a-model-or-prompt.md).

---

**Next:** [15 — Deployment](15-deployment.md) ·
**See also:** [07 — Evaluation](07-evaluation.md) · [09 — Service](09-service.md) · [ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md) · [evals/README.md](../../evals/README.md)
