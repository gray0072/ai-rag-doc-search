# I22 — Documentation and project showcase

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I22 · ← [I21](I21-deployment.md)

| | |
|---|---|
| **Status** | done |
| **Milestone** | M6 Showcase |
| **Depends on** | I16 (screenshots); best after I21 |
| **Parallel with** | — |
| **Spec** | spec 09 (service, from I14) |

## Goal
A newcomer opens the repository and understands in a minute what DocSearch is and what the research found, sees it
working, runs it, and continues in the part of the documentation made for them: the guide (what was measured and why),
the build journal (what really happened, plan versus fact) or the handbook for their role. The same Markdown is a
website on GitHub Pages. The model is FilmSearch I21 ([plan](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/plan/iterations/I21-documentation.md),
[website](https://gray0072.github.io/ai-rag-film-search/)): its structure and its site tooling are reused.

## You will learn
Technical writing for several audiences, information architecture, docs-as-code (one Markdown source, a static site
built and link-checked in CI), and explaining AI decisions with evidence: every number of the showcase links its
report or the Result of an iteration.

## Information architecture

One source: Markdown in the repository, readable on GitHub (Mermaid renders there too). GitHub Pages is a second view
of the same files (navigation, local search, dark mode), built by a workflow. Nothing is written twice.

```text
README.md                    showcase: what it is, screenshots, research in numbers, architecture, quick start, docs by question, status
docs/
  README.md                  documentation hub: by role, by question, map of every section (the site's home page)
  learning-path.md           an order of reading for a learner
  images/screenshots/        PNG screenshots of the real stack (src/web/scripts/screenshots.mjs)
  images/social-preview.png  1280 x 640, for the repository's social preview
  guide/                     the guide "RAG over long documents" (chapters 01-15, built on EXP-01..13)
  journal/                   plan versus fact: README (table, numbers, problem index) and one file per milestone M1-M5 (+ I22)
  handbook/                  a page per role, local setup, configuration reference, change-a-model-or-prompt
  spec/ adr/ plan/ research/ runbooks/ prompts/   existing, linked from the hub
tools/docs-site/             VitePress config, Mermaid component, link checker (FilmSearch's, same version pins)
.github/workflows/docs.yml   link check and build on pushes and pull requests; deploy to Pages from main
```

Rules for every page: a breadcrumb line at the top and a "See also" (or Previous / Next) line at the bottom; relative
links only; Mermaid for diagrams; simple English; no number without a source. Iteration plans keep Previous / Next in
the breadcrumb line; generated reports (`evals/reports/`) and the prompt history (written by the main session) are left
as they are.

## Tasks
- [x] This plan; status in the roadmap.
- [x] Guide: chapter 14's "Later iterations" replaced by what I16-I21 built and measured; chapter 15 with the I16-I21
  spend, the I19 cost per request and the budgets; links to the handbook, journal, website, spec 10-15, ADR-0011..0016
  and the runbooks.
- [x] Screenshots of the real stack (AppHost, AI cache, golden dev questions): chat, answer with citations, reading
  pane, Russian question, refusal, library, reader, sign-in; small PNGs in `docs/images/screenshots/`.
- [x] Run the never-run sign-in step of the compose stack smoke test (I18 + I21): the stack with the smoke overlay,
  `npm run e2e:stack`, fix what fails, clean up.
- [x] README rewrite.
- [x] Documentation hub by role and by question (every existing link kept).
- [x] Build journal `docs/journal/` for I00-I22.
- [x] Handbook: role pages, local setup, configuration reference; learning path.
- [x] VitePress site in `tools/docs-site`, `.github/workflows/docs.yml`, homepage, social preview image; review against
  the GitHub Pages checklist.
- [x] Breadcrumbs and "See also" on every page under `docs/`; link check in CI.
- [x] Result, roadmap, spec overview "Next" line, README status.

## Out of scope
- Changes to application behavior, the measured pipeline, prompts or cache keys (except a fix found by the stack smoke
  test).
- GitHub repository settings (Pages, social preview, topics): steps for the owner in the Result.
- Translating the documentation.

## Acceptance criteria
- [x] The README shows the project in screenshots of the real app and gets a developer to a running app.
- [x] From the README every role finds its page in one click; every docs page links onward.
- [x] The journal covers I00-I22 with problems and solutions, linked to plans, sessions and reports.
- [x] The docs site builds locally with the CI commands; the link check passes and runs in CI.
- [x] The stack smoke test, sign-in step included, passes against the compose stack.

## Result

Done in one session (S18, with three helper agents in parallel for the journal, the handbook and the guide plus page
footers). A newcomer now gets the showcase README, a documentation hub by role and by question, the 15-chapter guide,
a build journal for I00–I21, a handbook with six role pages, local setup and a configuration reference, a learning
path, and a website built from the same Markdown. No application behavior changed.

**What was built**
- [README](../../../README.md): live link, screenshots of the real app, the research in numbers, how it works, a
  Mermaid architecture diagram, features by iteration, tech stack, quick start (AppHost and Docker Compose), build and
  deploy, project structure, documentation by question, status as a checklist. [SPEC.md](../../../SPEC.md): a one-page
  working spec (stack with versions, features, layout, state, deployment) that points into `docs/spec/`.
- [Documentation hub](../../README.md) by role (learner, AI engineer, developer, operator, administrator, product
  owner, reader) and by question (20 questions); the earlier section table is kept with every link.
- [Guide](../../guide/README.md): the uncommitted chapters 01–15 of this iteration, plus chapter 14's section on
  I16–I21 (what each built and measured, the CRLF rerank-key bug that the I21 smoke test found), chapter 15's cost per
  answer in the service, budgets and the I14–I21 spend, and links to the handbook, journal, website, specs 10–15,
  ADR-0011..0016 and the runbooks.
- [Journal](../../journal/README.md): README (numbers, a session timeline, plan versus fact for I00–I22, tests over
  time, problems and solutions) and one file per milestone M1–M5 with a section per iteration.
- [Handbook](../../handbook/README.md): roles and a capability × role matrix, pages for the reader, product owner,
  administrator, operator, developer and AI engineer, [local setup](../../handbook/local-setup.md), the
  [configuration reference](../../handbook/configuration.md) (pipeline files, the lab's and the API's `appsettings.json`
  sections AI, Pipeline, Corpus, Search, Answers, Jobs, Documents, Budgets, Telemetry, Auth and the others the code
  binds, user secrets, the compose `.env`); [learning path](../../learning-path.md).
- Website: [tools/docs-site](../../../tools/docs-site/README.md) (FilmSearch's VitePress setup with the same pins,
  VitePress 1.6.4 and Mermaid 12.2.0; base `/ai-rag-doc-search/`, local search, GitHub anchors, links outside `docs/`
  rewritten to GitHub), [Docs workflow](../../../.github/workflows/docs.yml) (link check and build on pushes and pull
  requests that touch Markdown, deploy to Pages from `main`). The hub is the site's home page, as in FilmSearch.
- Breadcrumbs and a "See also" (or Previous / Next) line on every page under `docs/` except the prompt history, which
  the main session writes; footers also on `evals/README.md`, `data/books/README.md` and `tools/corpus/README.md`
  (50 files changed by the footer pass).
- [Social preview image](../../images/social-preview.png) (1280 × 640, 270 KB), rendered from
  `tools/docs-site/social-preview.html` with the web app's Playwright.

**Numbers**

| | |
|---|---|
| Markdown pages under `docs/` | 117 (new: 16 guide, 6 journal, 9 handbook, learning path) |
| Relative links checked | 2,845 in 219 Markdown files of the repository, 0 broken (`node tools/docs-site/check-links.mjs`) |
| Site build (Windows laptop) | 383 s cold, 102–121 s with the VitePress cache; output 17 MB |
| Screenshots | 8 PNGs, 1440 × 900, 545 KB together: `chat-empty`, `chat-answer`, `chat-reading-pane`, `chat-russian`, `chat-refusal`, `library`, `reader`, `sign-in` |
| Screenshot run | 3 agent answers, every model call a cache hit ($0); the 3 conversations it made were deleted by the script |
| Stack smoke test | compose stack with the smoke overlay healthy 145 s after the start of the build; `npm run e2e:stack` 5 of 5 passed in 10.2 s, the I18 sign-in step included |
| Cloud spend | $0 (screenshots from the cache, the smoke stack offline from the CI cache; the helper agents called no model) |

**Deviations from the plan**
- The stack smoke test needed no fix: the sign-in step written in I18 passed on its first run against the compose
  stack (built locally, images `docsearch-{api,web}:smoke`, removed afterwards with `docker compose down -v`).
- `src/web/scripts/screenshots.mjs` gained a `sign-in` shot and now deletes the conversations of its run (its visitor's
  `ds_anon` cookie), so a run leaves nothing in the service; spec 10 §8 and AGENTS.md say so.
- The GitHub Pages checklist (`/github-pages`) is written for a small Vite + React + MUI app deployed to Pages. Applied:
  the live link as the README's first line, how it works, tech stack, build and deploy, project structure, a roadmap
  checklist, a root `SPEC.md`. Not applied, on purpose: `base` in `src/web/vite.config.ts` and the `gh-pages` package
  (Pages hosts the docs site, which has its base; the web app needs the API and ships as a Docker image), the
  `peaceiris/actions-gh-pages` workflow (the official `deploy-pages` action of FilmSearch's working setup does the
  same with the source "GitHub Actions"), the MUI rules (no MUI; VitePress has the GitHub link and the light/dark
  switch that follows the system).
- Small fixes found while writing: the deployment runbook said a backup is about 30 MB, I21 measured 15 MB;
  `DASHBOARD_PORT` was used by `compose.yaml` but missing from `deploy/.env.example` and spec 15 §4 (both added).

**Open issues** (found by the handbook pass; all four fixed by the review below)
- Spec 09 §5 lists no `Jobs:*`, `Documents:MaxUploadBytes` or `DataProtection:KeysPath` rows (the configuration
  reference has them).
- Spec 02 §6 says chat responses are cached only without tools; since I12 calls with tools are cached too.
- The prompts README in `src/DocSearch.AI/Prompts` lists `agent` v1 only; `agent.v2` exists and is used.
- The research summary says the dev split has 55 questions; `golden.jsonl` has 61 dev questions (to check against the
  split's definition before a change).

**Review (S18)** of I16–I22 after the merge (one commit, `I16-I22: fix review findings`). Found and fixed:
- I19 × I15/I18 (the most severe): deleting a conversation deleted its turns and with them the day's spend, so a
  client could reset its budget (and the service budget). Budgets now sum a separate table `spend` (migration
  `I19_AddSpend`); see the I19 Result.
- I17 × I19: `DocumentIndexer` counted its embedding usage from a mark in the shared ledger (concurrent searches
  counted in) and the service's ledger kept every AI call forever; the run now uses an `AiUsageScope` and the service's
  ledger keeps no entries.
- I20: `reference.json` and `cache.json` were written with CRLF on Windows (now LF); `ci-cache.sh` reuses no stale
  unpacked cache.
- I21: the release workflow takes the tag name through the environment, `backup.sh` leaves no partial dump, the
  `.env.example` warns about Secure cookies over plain HTTP.
- I22: the docs workflow no longer cancels a running Pages deployment on main; Dependabot also updates
  `tools/docs-site`; the four open issues above (spec 09 §5, spec 02 §6, the prompts README; the summary's "dev 55"
  was the answerable dev questions: now "61 dev (55 answerable)"); AGENTS.md (paragraph versions and access, I21 done
  items, the project paragraph) and spec 12 §9.
- Checked and found fine: access filtering on every read path (the vector SQL in both the exact and the HNSW form, the
  agent's `search` and `read`, RAG, citations, paragraphs with `?version=`, books and chapters, conversations and
  ratings of another owner, the follow-up rewrite, admin lists behind the `admin` policy); the served version in
  `LibraryReader`, `ParagraphReader` and the vector query; cache-key texts use `\n` (no `AppendLine` or
  `Environment.NewLine` in prompts, tool results or agent context); the web app's types and SSE events against the API
  records (only optional fields of I19 are not read: `traceId`, `paid`, `feedback`); workflow paths, triggers (`v*`
  does not match `ci-cache`), pinned image tags and the Docker naming rules.
- Not fixed: the anonymous budget is one shared client unless `X-Client-Id` is sent (by design, spec 13 §4); failed or
  cancelled answers are not counted in the budgets (documented soft cap).

**Steps for the owner** (repository settings are not changed by the agent)
1. Push `main`.
2. Publish the I20 CI cache asset: `bash tools/eval/ci-cache.sh publish` (the CI evaluation and the release smoke test
   download it).
3. Settings → Pages → Source: **GitHub Actions**; then run the Docs workflow (or push) and check
   https://gray0072.github.io/ai-rag-doc-search/.
4. Repository About: website = the Pages URL; topics (for example `rag`, `retrieval-augmented-generation`, `dotnet`,
   `pgvector`, `llm`, `evaluation`, `aspire`); Settings → Social preview: upload `docs/images/social-preview.png`.

**Session:** [S18](../../prompts/sessions/2026-12-22_S18_service-to-showcase.md).
