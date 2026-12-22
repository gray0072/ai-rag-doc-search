# ADR-0011 — Web app: a Vite + React single-page app with the FilmSearch stack, hand-written API types, a stub API for tests

> [Docs](../README.md) › [ADRs](README.md) › ADR-0011

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I16

## Context
I15 put the answers behind `POST /api/ask` (JSON or Server-Sent Events), with resolved citations, paragraphs and
conversations. I16 adds the web app: ask in en, ru or sv, watch the agent's searches, read the answer with numbered
citations, open a citation in its chapter, and browse the books without asking ([spec 10](../spec/10-web-app.md)).

Forces:
- **No public pages.** The app is a tool, not a store: nobody needs to find a chapter page through a search engine,
  and the content is three public-domain books anyone can download. FilmSearch moved to Next.js only for SEO
  ([FilmSearch ADR-0014](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0014-nextjs-web-app-for-seo.md)).
- **Streaming over POST.** The answer stream is SSE on a `POST` with a JSON body. `EventSource` sends only `GET`, so the
  client reads the `fetch` body itself; FilmSearch has a tested parser for that.
- **Reuse.** FilmSearch's first web app (its I02–I20, [FilmSearch ADR-0007](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0007-frontend-stack.md))
  was Vite + React + TypeScript, TanStack Query, shadcn/ui on Tailwind CSS v4, npm, Vitest and Playwright, in
  `src/web`, started by the AppHost with `AddViteApp`. Its configuration, lint rules and pitfalls are known.
- **Parallel iterations.** I17 (documents), I19 (observability) and I20 (evaluation in CI) change the API at the same
  time as I16, each in its own branch. A generated file that every API build rewrites would conflict in every merge.
- **Tests without the service.** CI has no models and no AI cache (NFR-7); a smoke test of the UI must not need the
  .NET API, the database or a model.

## Options

**Framework**
1. **Vite + React single-page app** (FilmSearch ADR-0007): static files in production, a dev server with a proxy, the
   fastest test loop (Vitest uses the same config). No server rendering.
2. Next.js (FilmSearch ADR-0014): server rendering, a Node server in production. Its gain is SEO, which this app does
   not need; its cost is a second runtime in the deployment (I21) and server components that Vitest cannot test.
3. Blazor WebAssembly: one language with the API. Cons: no reuse of FilmSearch's UI code, a large download, and the
   owner's goal includes the usual AI-app frontend stack.

**API types**
1. **Hand-written TypeScript types** (`src/web/src/api/types.ts`) that mirror the C# records. Pros: no generator, no
   generated file to merge; the SSE event data (not in the OpenAPI document at all) is typed the same way. Cons: a
   field renamed in C# is not caught by the compiler; the Vitest tests and the Playwright smoke test (recorded
   responses) catch the shapes the app uses.
2. openapi-typescript from a committed OpenAPI document (FilmSearch): exact types for the JSON endpoints and a CI
   check that they are fresh. Cons: every API change in a parallel branch rewrites the document; SSE events still need
   hand-written types.

**Smoke test API**
1. **A stub API** (`e2e/stub-api/server.mjs`, Node, no packages) that serves responses recorded from the real service,
   with the SSE events paced (150 ms) so the steps show as they do live. The built app runs in `vite preview` with the
   same `/api` proxy as in development.
2. Playwright route interception: no second process, but a fulfilled route returns the whole body at once, so the
   stream is never seen in progress, and the screenshots for the docs could not run without the real service.

## Decision
- **Vite + React 19 + TypeScript single-page app in `src/web`**, with the FilmSearch stack: React Router, TanStack
  Query for the read endpoints, shadcn/ui components (only `button`, `textarea`, `skeleton` so far) on Tailwind CSS
  v4 with lucide icons, npm, ESLint (strict type-checked) and Prettier, Vitest + Testing Library on jsdom, Playwright.
  The answer stream is read with `fetch` and FilmSearch's SSE parser (`features/chat/sse.ts`, copied with its tests).
- **Same origin through a proxy**: the browser calls `/api/...`; the Vite dev server (and `vite preview`) forward it to
  the API (Aspire's service discovery variables, or `API_URL`). No CORS, and the SSE stream passes through unbuffered.
- **Hand-written API types** (`src/api/types.ts`), one file next to the C# contracts, reviewed with them.
- **A recorded stub API for the smoke test** in CI and for offline screenshots; `npm run stub-api:record` refreshes the
  recordings from a running service (golden dev questions: cache hits, $0).
- **English UI only.** Questions and answers are in en, ru and sv; the labels are English. FilmSearch's i18next setup
  is not needed until the UI must speak another language.
- The AppHost starts the dev server (`AddViteApp`, package `Aspire.Hosting.JavaScript`, `WithNpm(install: true)`,
  `WithReference(api)`), as FilmSearch did before Next.js.

## Consequences
- The app is static files: I21 can serve `dist/` from a small web server image (`docsearch-web`) that proxies `/api`
  to the API, the same shape as the dev proxy; SSE needs the proxy's buffering off.
- A change of an API record needs the same change in `src/web/src/api/types.ts` (AGENTS.md pitfall). If the API grows
  or the parallel work settles, generating the types from the OpenAPI document (option 2) is a local change: the
  components import from `@/api/types` only.
- The stub recordings go stale when the API's JSON changes; re-record them with the real stack and review the diff.
- Sign-in (I18) adds a page and a cookie; the same-origin proxy keeps cookies simple. To move to Next.js later (if
  public pages appear), FilmSearch's ADR-0014 is the path: routes and data hooks stay, the router changes.

---

**Previous:** [ADR-0010](0010-answers-api-streaming-conversations.md) · **See also:** [All ADRs](README.md) ·
[Spec 10 — Web app](../spec/10-web-app.md) · [Docs hub](../README.md)
