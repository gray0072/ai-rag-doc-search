# How to change a model or a prompt safely

> [Docs](../README.md) › [Handbook](README.md) › Change a model or a prompt

For the AI engineer: the steps that take a change of a model, a prompt or a pipeline setting from an idea to `main`
with its numbers. The rules behind them: [spec 14](../spec/14-evaluation-ci.md),
[ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md); the research method: [spec 07](../spec/07-evaluation.md).

## What CI checks

Every push and pull request runs the job **AI evaluation replay** (`eval` in `.github/workflows/ci.yml`). It replays
the dev questions of the golden set (61 questions × en, ru, sv) through three runs of `evals/ci/suite.json`: retrieval
of `recommended.json`, answers of the agent (`recommended.json`) and of RAG (`baseline.json`), judged by
`claude-haiku`. Every model response comes from the **CI cache**, a small file of exactly the responses this run needs;
no provider is called and no key is needed.

The job ends in one of three ways:

| Result | What it means | What to do |
|---|---|---|
| Passed, gates `same` | The change did not touch what the models see, and the numbers are the reference's. | Nothing. |
| Exit 4, *Offline run stopped: … had no cached response* | The change alters a model input: a prompt, a model, a profile option, a chunking, a retrieval setting, a golden question. The replay cannot know the new answer. | The paid dev run below. |
| Exit 1, a gate `worse` | A metric dropped beyond its 95% interval over the questions (the step summary and the `ai-evaluation-reports` artifact show which questions). | Fix the change, or decide that the loss is worth it and update the reference with a reason. |

A gate also shows `no difference` when a few questions moved: read them in the report, they are real changes, just
not more than noise over 61 questions.

## The safe change, step by step

1. **Write down what you expect** before you run anything (the research rule): which metric should move, by how much,
   at what cost. Put it in the iteration plan or the pull request.
2. **Make the change.** A prompt change is a new file `src/DocSearch.AI/Prompts/<name>.vN.md` and the new version in
   the configuration (never edit a released prompt in place). A model change is a profile in
   `src/DocSearch.Lab/appsettings.json` **and** `src/DocSearch.Api/appsettings.json` (the same values, or the cache
   keys split; `ServiceSettingsTests` checks it). A pipeline change is the configuration file.
3. **Check it is free so far**: `dotnet build`, `dotnet test`, and the replay with the current CI cache:
   ```bash
   bash tools/eval/ci-cache.sh eval
   ```
   It fails with exit 4 when the change needs new model calls; the message names the first call (method, URL, model,
   the start of the input). That is the expected result of a model or prompt change.
4. **Estimate the cost** of the paid run: only the misses are paid. The whole suite from an empty cache is about
   $0.50 (answers ~$0.25, of which the agent ~$0.17; judge ~$0.13; rerank calls ~$0.10; embeddings ~$0.03). A change
   that touches one run pays only that run's new calls: a new agent prompt pays the agent's answers, the rerank calls
   of its new searches and the judge of its new answers (~$0.30). Mind the cloud budget rule of AGENTS.md.
5. **Run the paid dev run** with your full cache (`.cache/ai-cache.db`, the default `AI:CachePath`), online:
   ```bash
   dotnet run --project src/DocSearch.Lab -- eval ci
   ```
   The summary compares every gate with the committed reference; the run lines show the new cost. Read the reports
   in `.cache/ci/reports/` (`ci-<run>.md`: the worst questions, what was retrieved, the judge's reasons).
6. **Decide.** If the numbers are what you expected (or better), make them the new reference and the new CI cache —
   the same command again is all cache hits now, so it costs nothing:
   ```bash
   dotnet run --project src/DocSearch.Lab -- eval ci --update-reference --export-cache .cache/ci
   ```
   It writes `evals/ci/reference.json`, `evals/ci/cache.json` and `.cache/ci/ai-cache-ci-<sha12>.db.gz`.
   A change that moves a research default also needs its report in `evals/reports/` and a row in
   [findings](../research/findings.md) (AGENTS.md, "Measure before deciding").
7. **Publish the CI cache** (needs write access to the repository's releases; `gh` logged in):
   ```bash
   bash tools/eval/ci-cache.sh publish
   ```
8. **Check it exactly as CI will**: delete `.cache/ci/` and run `bash tools/eval/ci-cache.sh eval`. It downloads the
   file you published, checks its SHA-256 and passes with every gate `same`.
9. **Commit** the change with `evals/ci/reference.json` and `evals/ci/cache.json`. In the review, the diff of the
   reference shows every question whose value moved.

## Rules

- **Never lower the reference to make CI green** without a reason in the commit or the plan: the reference diff is
  the record of every accepted loss.
- **Tune on dev, conclude on test.** CI looks only at dev. A decision about a default still needs the test run of the
  research (`lab eval answers -s test`, logged in `evals/reports/test-runs.md`).
- **Refresh only through `lab eval ci --export-cache`.** It exports exactly what the suite reads, sorted, so the file is
  reproducible: the same full cache gives the same SHA-256. Do not copy the full cache into CI.
- **Do not delete release assets** that a commit on `main` names in `evals/ci/cache.json`: old commits must stay
  replayable.
- **A judge change is a model change**: the verdicts are cached responses too, and the judge must stay of another
  family than the answer models.
- **A golden-set fix** (a wrong quote, an ambiguous question) changes the questions: run step 6 (new reference, new
  cache) and bump the dataset version as AGENTS.md says.
- **Watch the size** of the CI cache (16.3 MB in I20; a Gemini query vector is 12 KB). A new run in the suite adds its
  calls; a run with another embedding model adds the whole index (~11 MB).

## Live answers

The replay checks the questions we wrote. Once a week, sample what the service really answered:

```bash
export DOCSEARCH_ADMIN_PASSWORD='<Auth:Admin:Password>'   # it reads every user's conversations as the admin (I18)
dotnet run --project src/DocSearch.Lab -- eval live --api http://127.0.0.1:5190 --email admin@docsearch.local [--days 7] [-n 40] [-j claude-haiku]
```

It reads the stored conversations, judges the answers that cite something against their cited paragraphs, and writes
a report to `.cache/live/` (not committed: it holds users' questions). Read the turns it lists: unsupported claims,
refusals, answers without citations or in another language. A pattern there becomes a golden question, a prompt
change or an experiment — and then goes through the steps above.

---

**See also:** [AI engineer guide](ai-engineer.md) · [Configuration reference](configuration.md) · [spec 14](../spec/14-evaluation-ci.md) · [ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md) · [evals/README.md](../../evals/README.md) · [AGENTS.md](../../AGENTS.md) · [Handbook](README.md)
