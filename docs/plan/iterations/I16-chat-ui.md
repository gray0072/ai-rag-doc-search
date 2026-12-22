# I16 — Chat UI with citations and a reading pane

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I16 · ← [I15](I15-answers-api.md) · [I17](I17-documents-reindexing.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I15 |
| **Parallel with** | I17, I19, I20 |
| **Spec** | [10 Web app](../../spec/10-web-app.md) (new), [09 Service](../../spec/09-service.md) §4 (the API it uses); [ADR-0011](../../adr/0011-web-app-stack.md) |
| **Requirements** | [FR-S11..S14](../../spec/01-requirements.md#service), FR-S6..S9 (the API it shows), NFR-7 (tests without models) |

## Goal
A web app where a user asks a question in en, ru or sv, sees the agent's searches while it works, reads the answer with
numbered citations, and opens a citation in a reading pane that shows the paragraph highlighted in its chapter. A
library page browses the books without asking. The app runs in the AppHost next to the API and is tested in CI without
the service.

## You will learn
- **Streaming UX for an agent**: reading SSE from a `POST` with `fetch` (no `EventSource`), folding events into a turn
  with a pure reducer, and showing steps instead of tokens when the answer is one checked JSON object (ADR-0010).
- **Citations as a UI contract**: turning `[oz/en/c13/p050]` brackets into numbered chips that match a sources list,
  showing ids the API rejected (hallucinated) differently, and letting the reader check a claim in its chapter.
- **Refusal as a first-class state**: "the books do not answer this" is a result of grounded answering, shown as a
  note, not as an error.
- **Testing an AI UI without AI**: component tests with a scripted stream, and a smoke test against a stub API that
  replays responses recorded from the real service.
- **A frontend in Aspire**: `AddViteApp`, service discovery variables, and a same-origin proxy that keeps SSE intact.

## Design

```mermaid
flowchart LR
    subgraph Browser
        CP[Chat page] --> UC[useChat<br/>askStream + turn reducer]
        CP --> RP[Reading pane<br/>ChapterView]
        LP[Library / Read pages] --> RP2[ChapterView]
    end
    UC -->|POST /api/ask SSE| PX[Vite proxy /api]
    CP -->|GET/DELETE /api/conversations| PX
    RP -->|GET /api/chapters/id| PX
    LP -->|GET /api/books| PX
    PX --> API[DocSearch.Api<br/>+ Library module]
```

- **Stack** ([ADR-0011](../../adr/0011-web-app-stack.md)): FilmSearch's first web stack (Vite, React 19, TypeScript,
  React Router, TanStack Query, shadcn/ui on Tailwind CSS v4, ESLint strict type-checked, Prettier, Vitest, Playwright)
  in `src/web`, without server rendering (no SEO need). API types by hand.
- **Backend** (small, new module `Library`): `GET /api/books` (editions with chapters) and `GET /api/chapters/{**id}`
  (a whole chapter with previous / next), from the database like `ParagraphReader` (latest document version).
- **Chat**: `askStream` (fetch + FilmSearch's SSE parser) → `applyEvent` (pure) → `TurnCard` (steps, answer with
  chips, sources, refusal note, usage). Conversations: list, open (`/c/{id}`), follow-up with `conversationId`, delete.
- **Reading pane**: the whole chapter (one request), the cited paragraph highlighted and scrolled into view,
  previous / next chapter. The same `ChapterView` is the reader page of the library.
- **Tests**: Vitest for the parser, reducer, citations and pages (fetch mocked); Playwright smoke test of the built
  app against a stub API of recorded responses, in a new CI job `web`.

## Tasks

### Step 1: plan and decisions
- [x] Roadmap status, this plan; [ADR-0011](../../adr/0011-web-app-stack.md) (web stack, API types, stub API).
- [x] [Spec 10](../../spec/10-web-app.md) (pages, API, chat, reading pane, library, tests); FR-S11..S14; links from
  spec 00 and spec 09 §1.

### Step 2: library endpoints
- [x] `LibraryReader` (`Infrastructure/Reading`): books with chapters and paragraph counts; a chapter with its
  paragraphs and the previous / next chapter; latest version per edition.
- [x] Module `Library` (`AddLibraryModule` / `MapLibraryEndpoints`): `GET /api/books`, `GET /api/chapters/{**id}`;
  Problem Details `invalidChapterId`, `chapterNotFound`.
- [x] Integration tests against the Markdown corpus (books, a middle / first / last chapter, verse, escaped and
  non-canonical ids, errors, empty database, OpenAPI).

### Step 3: the web app
- [x] Scaffold from FilmSearch (configs, lint rules, shadcn components, the SSE parser and its tests); Vite proxy.
- [x] Chat page: composer (method, language), streamed steps, answer with citation chips, sources, refusal, errors,
  stop, usage; conversations (list, open, follow-up, delete); example questions.
- [x] Reading pane and reader page (`ChapterView`): highlight, scroll, previous / next.
- [x] Library page.

### Step 4: tests, CI, AppHost
- [x] Vitest: parser, stream client, reducer, citations, turn card, chat, library and reader pages.
- [x] Stub API with recorded responses, `stub-api:record`; Playwright smoke test; CI job `web`; Dependabot for npm.
- [x] The web app in the AppHost (`AddViteApp`, `Aspire.Hosting.JavaScript`).
- [x] Screenshots script (`npm run screenshots`) for I22; run once against the real stack.

### Step 5: docs and Result
- [x] README (the web app), AGENTS.md (where, commands, pitfalls), this Result.

## Out of scope
- Sign-in and per-document access (I18); the container image and the smoke test against compose (I21); the README
  screenshots themselves (I22).
- Token streaming of the answer, a UI language other than English, a search-only page.
- Generated API types (ADR-0011 keeps the option).

## Acceptance criteria
- [x] A question in en, ru or sv streams its steps, then shows the answer with numbered chips that match a sources
  list; a chip opens the reading pane with the paragraph highlighted in its chapter; previous / next chapter work.
- [x] A refusal shows as a note; an error before or during the stream shows a message; Stop cancels.
- [x] Conversations: the first answer gives the URL `/c/{id}`, a follow-up sends `conversationId`, the list opens and
  deletes conversations; a reload of `/c/{id}` shows the stored turns.
- [x] The library lists the books and chapters and reads a chapter without asking.
- [x] `npm run lint`, `format:check`, `typecheck`, `test`, `build` and `e2e` pass locally and are the CI `web` job;
  `dotnet build`, `dotnet format --verify-no-changes` and `dotnet test` pass.
- [x] The AppHost starts the web app; a real check through it answers golden questions from the cache.
- [x] Cloud spend under **$0.05**.

## Result
Done in session S18 (2026-12-22), in parallel with I17, I19 and I20 (each in its own worktree). The backend module ran
in a sub-agent next to the web work. One commit.

### What was done
1. **Decisions and spec**: [ADR-0011](../../adr/0011-web-app-stack.md) (Vite + React SPA with the FilmSearch stack,
   hand-written API types, a recorded stub API for tests, English UI); [spec 10](../../spec/10-web-app.md); FR-S11..S14
   in spec 01; one line in spec 09 §1 and two rows in its endpoint table; spec 00, docs hub, ADR index.
2. **Library endpoints**: module `Library` with `GET /api/books` and `GET /api/chapters/{**id}` (`LibraryReader`,
   `ChapterId` parsing with the `ParagraphId` rules, `c002` → `c02`); 30 integration test cases (`LibraryTests`) that
   compare every book and chapter with the Markdown corpus.
3. **Web app** (`src/web`): chat page (composer with method and language, streamed steps, answer with numbered
   citation chips and a sources list, refusal note, struck-out chips for rejected ids, usage line, errors, Stop),
   conversations (list, open, follow-ups, delete; the URL `/c/{id}` once the first answer is stored), reading pane,
   library and reader pages. 2,498 modules, 418 kB JS (134 kB gzip), 34 kB CSS.
4. **Tests and CI**: 34 Vitest tests in 7 files; a stub API (`e2e/stub-api/server.mjs`) with responses recorded from
   the real service (`npm run stub-api:record`: books, 4 answer streams, their conversations, 7 chapters, 232 kB) and
   a Playwright smoke test (3 tests: ask with streamed steps, reading pane and follow-up; refusal; library and reader);
   CI job `web`; Dependabot for npm.
5. **AppHost**: `AddViteApp("web", "../web").WithNpm(install: true).WithReference(api).WaitFor(api)`.
6. **Screenshots script** (`npm run screenshots`): 7 shots (`chat-empty`, `chat-answer`, `chat-reading-pane`,
   `chat-russian`, `chat-refusal`, `library`, `reader`), run once against the AppHost and looked at; not committed
   (I22 runs it).

### Numbers
- .NET tests: 538 → **568** (unit 429, integration 109 → 139: `LibraryTests` +30). Web: 34 Vitest tests, 3 Playwright
  tests (≈ 10 s locally).
- Real check through the AppHost (Vite proxy → API → database): the four example questions answered from the AI
  cache (every chat and embedding call a cache hit); the SSE stream passed the proxy event by event. A follow-up with
  `method: rag` ("How long did the tinsmiths work on him?") was rewritten ("…the Winkies' tinsmiths…the Tin
  Woodman?"), answered with one citation and reloaded from `/c/{id}`.

### Cost
**$0.0004** (limit $0.05): the follow-up of the real check (rewrite $0.000016, a Gemini query embedding $0.000003,
two DeepSeek calls $0.00034). Everything else was a cache hit.

### Deviations and decisions
- **API types by hand**, not generated from the OpenAPI document as in FilmSearch (ADR-0011): I17, I19 and I20 change
  the API at the same time, and the SSE event data is not in the OpenAPI document anyway.
- **Whole chapters** instead of paragraph windows: the reading pane uses the new `GET /api/chapters/{id}`, not
  `GET /api/paragraphs/{id}` (a chapter is at most a few thousand words; the reader of the library needs it anyway).
- **Chapter titles without numbers**: the corpus titles carry their own numbering and Oz starts with an Introduction,
  so "2. Chapter I. The Cyclone" would mislead; the UI shows titles only.
- **Model step text**: a model call that answers instead of calling tools has the answer JSON as its text; the step
  list says "the model wrote the answer" and hides JSON text.
- **Shared-file changes**: `.editorconfig` gives the web file types 2-space indents (Prettier reads it);
  `Directory.Packages.props` adds `Aspire.Hosting.JavaScript` 13.6.5 (reason: `AddViteApp`) and pins **`YamlDotNet`
  18.1.2**: the AppHost's restore failed on `NU1903` (warnings are errors) because YamlDotNet 18.1.0, a transitive
  package of Aspire.Hosting, got a high-severity advisory (GHSA-r5w3-c3gf-w53h) during this session. Without the pin
  `dotnet build` of `main` fails too.
- **npm packages** (reasons in ADR-0011): `react`, `react-dom`, `react-router`, `@tanstack/react-query`, `radix-ui`,
  `class-variance-authority`, `cn`, `lucide-react` (runtime); Vite, Vitest, Testing Library, jsdom, Playwright, ESLint,
  Prettier, Tailwind CSS, TypeScript (dev); FilmSearch's versions. Not taken from FilmSearch: i18next (English UI),
  openapi-* (hand-written types), react-markdown (the answer is plain text with citation brackets).

### Follow-ups
- I18: a sign-in page; the conversation list and the library show only what the user may read; the stub API and the
  smoke test need a signed-in path.
- I21: an image `docsearch-web` that serves `dist/` and proxies `/api` to the API with SSE unbuffered; the Playwright
  smoke test against the composed stack (the smoke spec runs against any base URL with the same data only for the
  stub; a compose smoke needs its own spec or the real questions).
- I22: run `npm run screenshots` against the real stack (after I17–I21) and put the PNGs in the README.
- If the API settles, generate the TypeScript types from the OpenAPI document (ADR-0011, option 2).

---

**Previous:** [I15](I15-answers-api.md) · **Next:** [I17](I17-documents-reindexing.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 10: web app](../../spec/10-web-app.md) · [ADR-0011](../../adr/0011-web-app-stack.md) · [Roadmap](../roadmap.md)
