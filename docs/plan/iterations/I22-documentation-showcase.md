# I22 — Documentation and project showcase

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I22 · ← [I21](I21-deployment.md)

| | |
|---|---|
| **Status** | todo |
| **Milestone** | M6 Showcase |
| **Depends on** | I16 (screenshots); best after I21 |
| **Parallel with** | — |
| **Spec** | spec 09 (service, from I14) |

> Draft scope, written when M5 was planned (S15). The detailed plan, the acceptance criteria and the "You will learn"
> section are written at the start of the iteration, from what I14 and the iterations before it found.

## Goal
A newcomer opens the repository and understands in a minute what DocSearch is and what the research found, sees it working, runs it, and continues in the part of the documentation made for them. The same Markdown is a website on GitHub Pages. The model is FilmSearch I21 ([plan](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/plan/iterations/I21-documentation.md), [website](https://gray0072.github.io/ai-rag-film-search/)).

## Draft tasks
- [ ] README rewrite: what it is (a learning project, research first), screenshots of the chat and the reading pane, the research in numbers, architecture diagram, quick start, documentation table by question.
- [ ] Documentation hub `docs/README.md`: by role (learner, AI engineer, developer, operator, product owner) and by question.
- [ ] Guide *RAG over long documents*: chapters from the business problem to production, built on the 13 experiments (chunking, embeddings, hybrid, rerankers, grounded answers, enrichment, query transformations, long context, cross-lingual, agents, evaluation method), each with the evidence from the reports.
- [ ] Build journal: plan versus fact for I00–I21, problems and solutions, numbers, sessions.
- [ ] Handbook: a page per role and a configuration reference.
- [ ] VitePress site in `tools/docs-site` with link check and Mermaid, `.github/workflows/docs.yml`, Pages enabled, homepage and social preview image set; review against the GitHub Pages checklist (`/github-pages`).
- [ ] Breadcrumbs and "See also" on every page; no broken relative links (checked in CI).

## Result
_Filled in at the end of the iteration._
