# 10 — Web app

> [Docs](../README.md) › [Spec](00-overview.md) › 10

The browser app over the service of [09](09-service.md): ask a question in en, ru or sv, watch the agent work, read
the answer with numbered citations, open a citation in its chapter, and browse the books without asking. Milestone M5,
from [I16](../plan/iterations/I16-chat-ui.md); the stack is [ADR-0011](../adr/0011-web-app-stack.md) (the FilmSearch
web stack: Vite, React, TypeScript, TanStack Query, shadcn/ui on Tailwind CSS). Requirements FR-S11..S14 in
[01](01-requirements.md#service).

## 1. Shape

```mermaid
flowchart LR
    B[Browser<br/>React app] -->|/api same origin| V[Vite dev server<br/>or vite preview<br/>proxy]
    V --> API[DocSearch.Api]
    API --> PG[(PostgreSQL)]
    HOST[DocSearch.AppHost] --> V
    HOST --> API
    T[Playwright smoke test] --> V2[vite preview] --> S[Stub API<br/>recorded responses]
```

- The app lives in `src/web` (as in FilmSearch). `npm run dev` serves it on port 5173; the AppHost starts it with the
  API (`AddViteApp("web", "../web")`, `npm install` first) and shows its URL in the dashboard.
- The browser calls only its own origin (`/api/...`). The Vite dev server, and `vite preview` for the production
  build, proxy `/api` to the API: the address comes from Aspire's service discovery variables (`API_HTTP`,
  `services__api__http__0`), or `API_URL`, or the API launch profile (`http://127.0.0.1:5190`). No CORS; the SSE
  stream passes through the proxy as it is written.
- The UI is in English; questions and answers are in en, ru or sv (the answer comes in the language of the question).
- Code: `src/api` (types of the contract, `fetch` helpers, query options), `src/features/chat` (stream client, turn
  state, answer and citation rendering, steps, composer, conversation list), `src/features/reader` (chapter view,
  reading pane), `src/features/auth` (I18: the auth calls, the current user, the header's account part), `src/pages`
  (chat, library, reader, sign-in), `src/app` (routes, layout, query client).

## 2. Pages

| Route | Page |
|---|---|
| `/` | Chat, a new conversation: example questions, the question box. |
| `/c/{conversationId}` | Chat of a stored conversation: its turns; the next question is a follow-up. |
| `/library` | The imported books with their chapters. |
| `/read/{chapterId}?p={paragraphId}` | A chapter (`/read/oz/en/c02`), with the paragraph of `p` highlighted. |
| `/sign-in?next={path}` | (I18) Sign in with email and password; `&mode=register` creates an account. |

The header links the chat ("Ask") and the library. An unknown route shows a short "Page not found".

**Header account part (I18).** A visitor sees a "Sign in" link to `/sign-in?next=<current path>`. A signed-in user
sees the email, a small "admin" badge for the role `admin`, and "Sign out". Sign out calls the API, goes to `/` (a
stored conversation belongs to the account) and resets the cached data. While `GET /api/auth/me` is loading the part
is empty, so a signed-in user sees no "Sign in" flash. The tagline ("Answers with citations from the library, asked in
English, Russian or Swedish") shows only on wide screens.

**Sign-in page (I18).** Email and password with labels, a "Sign in" button, and a link "Create an account" that
switches the same page to the register form (`mode=register`, heading "Create account", password hint of 8
characters). The error of the API is shown under the form (`invalidCredentials`, `lockedOut`, `emailTaken`,
`registrationClosed`); the field errors of a validation problem (`errors.Email`, `errors.Password`) are shown under
their fields. After success the app writes the new user into the query cache, resets every other query (books,
chapters, conversations: what the user may read changed) and goes to `next`. `next` is used only when it is a path of
the app (starts with `/`, not `//` or `/\`); otherwise the app goes to `/`. A signed-in user who opens the page is sent
to `next` at once.

## 3. API the app uses

| Call | Use |
|---|---|
| `POST /api/ask` with `Accept: text/event-stream` | Every question (§4). |
| `GET /api/conversations`, `GET` / `DELETE /api/conversations/{id}` | The conversation list, opening and deleting a conversation. |
| `GET /api/books` | The library (new in I16, below). |
| `GET /api/chapters/{id}` | The reading pane and the reader (new in I16, below). |
| `GET /api/auth/me` | (I18) The visitor: `CurrentUser`, `authenticated: false` when anonymous. The header asks on every page load. |
| `POST /api/auth/login`, `POST /api/auth/register` | (I18) The sign-in page: `{ email, password }` → `CurrentUser`, the session cookie is set. |
| `POST /api/auth/logout` | (I18) "Sign out" in the header: 204. |

The auth contract is in [12 — Users and access](12-users-access.md) (I18). The session is the HttpOnly cookie
`ds_auth` (SameSite=Lax): the browser sends it with every same-origin call, the app never reads it. `CurrentUser` is
`{ authenticated, email, roles, groups }`. Signing in or out changes what the visitor may read (documents have access
lists; an anonymous visitor reads only public documents) and whose conversations are listed (an anonymous visitor's
conversations move to the account at sign-in or registration), so the app resets its cached server data after each.

The TypeScript types of these contracts are written by hand in `src/web/src/api/types.ts` from the C# records
([ADR-0011](../adr/0011-web-app-stack.md)); a change of a record changes that file too. A failed call is read as
Problem Details and shown with a short message per `code` (`indexNotReady`, `tooManyRequests`,
`conversationNotFound`, `chapterNotFound`, `answerTimeout` / `timeout`, `embeddingUnavailable`,
`answerModelUnavailable`; I18: `invalidCredentials`, `lockedOut`, `emailTaken`, `registrationClosed`,
`noReadableDocuments`, the 403 of `POST /api/ask` when the user may read no document); other errors show their
`detail` or `title`. Since I18 `chapterNotFound` and `paragraphNotFound` also mean "no access": the API does not tell
the two apart, and the message stays neutral ("not in the library, or you have no access to it").

### Library endpoints (module `Library`, I16)

Read from the database like `GET /api/paragraphs/{id}`: the served version (I17) of each edition (`editions.served_document_id`).
Module `Library` (`AddLibraryModule` / `MapLibraryEndpoints`), query
code `LibraryReader` in `DocSearch.Infrastructure.Reading`.

`GET /api/books` → 200, the editions ordered by edition id; `[]` while nothing is imported:

```jsonc
[
  {
    "book": "oz", "edition": "oz/en", "language": "en",
    "title": "The Wonderful Wizard of Oz", "author": "L. Frank Baum", "translator": null,
    "version": 1,                    // documents.version of the served version (I17)
    "paragraphs": 1109,              // paragraphs of that version
    "chapters": [ { "id": "oz/en/c02", "number": 2, "title": "Chapter I. The Cyclone", "paragraphs": 20 } ]   // by number
  }
]
```

`GET /api/chapters/{id}` (catch-all, `/api/chapters/oz/en/c02`; an escaped id and `c002` are accepted, the response
has the canonical id) → 200:

```jsonc
{
  "id": "oz/en/c02", "book": "oz", "edition": "oz/en", "language": "en",
  "bookTitle": "The Wonderful Wizard of Oz",
  "number": 2, "title": "Chapter I. The Cyclone",
  "paragraphs": [ { "id": "oz/en/c02/p001", "kind": "prose", "start": 1234, "end": 1456, "text": "…" } ],   // the whole chapter, in order
  "previous": { "id": "oz/en/c01", "number": 1, "title": "Introduction" },   // null for the first chapter
  "next": { "id": "oz/en/c03", "number": 3, "title": "Chapter II. The Council with the Munchkins" }           // null for the last
}
```

Errors: 400 `invalidChapterId` (not `<book>/<lang>/c<NN>`), 404 `chapterNotFound` (a well-formed id no imported
edition has, for example a translated edition such as `alice/ru/c01`). Chapter titles carry the book's own numbering
("Chapter I. …"; Oz has an Introduction as chapter 1), so the UI shows the title, not the number. A whole chapter is
at most a few thousand words: one request, no paging.

## 4. Chat

- **Asking.** The question box sends on Enter (Shift+Enter is a new line), at most 1000 characters. Two options:
  the method (`agent`, the default and the measured pipeline, or `rag`, one search) and the language (`Detect`: the
  API detects it; or en, ru, sv). The request is `{ question, method, language?, conversationId? }`, always with
  `Accept: text/event-stream`. `EventSource` cannot `POST`, so the app reads the `fetch` body with an SSE parser
  (FilmSearch's, with its tests: `\n`, `\r\n` and `\r` line ends, chunks split anywhere, multi-byte characters split
  between chunks). Unknown event names are skipped.
- **A turn** is the question and what the stream says about it, folded event by event (`turn.ts`, a pure function):
  `started` (method, language, conversation), `rewrite` (the standalone question of a follow-up, shown as "Answered
  as: …"), `model` / `search` / `read` (the steps), `answer`, `citations`, `usage`, then `done`; or `error`. A stream
  that ends without `done` or `error` is shown as cut. A Problem Details answer before the stream (400, 404, 429, 503)
  is an error of the turn. **Stop** aborts the request (the API then cancels the answer and stores nothing).
- **Steps while it works.** Each `search` shows its query, book filter, new passages and time; each `read` the
  paragraph and the count; each `model` call its round and input tokens. A spinner line says what is happening
  ("Searching the books…", then "Checking the citations…" after the `answer` event). When the turn is done the steps
  fold into "N steps". UX note: the agent needs several model calls and searches before it answers (~4 s cold, EXP-12);
  the answer itself is one event (ADR-0010), so the steps are what makes the wait readable. A model call that answers
  instead of calling tools has the answer JSON as its text: it is shown as "the model wrote the answer", not as text.
- **The answer with citations.** The answer text ends its sentences with paragraph ids in brackets
  (`[oz/en/c13/p050]`, `[a, b]` or `[a; b]`: the pattern of `GroundedAnswer`). Each id becomes a chip whose number is
  its position in the response's `citations` (valid ids in order of first mention), so the chips and the **Sources**
  list below the answer agree. A chip or a source opens the reading pane. An id the API did not accept (not in the
  model's context, `invalidCitations`) is a struck-out `?` chip with the id in its tooltip: the claim has no checked
  source. `uncited` shows a note.
- **Refusal.** `answerable: false` is a note "The books do not answer this question." with the model's text (its
  chips work too); `failed: true` says "The model gave no usable answer." A refusal is a result of grounded answering,
  not an error, so it is not red.
- **Usage line** of a finished turn: method, language, model calls, input / output tokens, cost (what the answer
  costs; a cached answer is not money paid, spec 09 §4), total time, and the `problems` of the answer.
- **Conversations.** The left column lists the latest conversations (`GET /api/conversations`), each with its title,
  time and turns; **New** starts over; a trash button deletes one (a deleted open conversation starts over). The first
  answer of a new conversation is stored before its `answer` event (spec 09 §4): when the stream ends after that, the
  URL becomes `/c/{id}` without reloading the turns, and the list is refreshed. A first question that fails stores
  nothing, so the next question starts a new conversation. A question asked in an open conversation sends its
  `conversationId` (a follow-up). Opening `/c/{id}` reads the stored turns (`GET /api/conversations/{id}`): they have
  the answer, citations and usage, not the steps.
- **Examples.** The empty chat offers four golden dev questions (multi-hop in en, ru, sv and an unanswerable one), so
  a demo against the real service answers from the AI cache.

## 5. Reading pane

A citation opens the right column of the chat (on narrow screens it covers the chat): the whole chapter of the cited
paragraph (`GET /api/chapters/{chapter.id}`), the paragraph highlighted and scrolled to the middle, previous / next
chapter buttons at the top and the bottom, a link to the same view in the reader, and a close button. Moving to
another chapter drops the highlight. Verse keeps its lines. The pane belongs to its conversation: switching
conversations closes it. UX note: a citation is checked by reading it in its context, not as a lone snippet; the
chapter also shows what the model did not read.

## 6. Library and reader

`/library` shows one card per imported edition (title, author, translator, language, chapters, paragraphs, version)
with its chapters as links to the reader. `/read/{chapterId}` is the chapter view of the reading pane on its own page,
with a link back to the library; `?p=` highlights a paragraph (the pane's "open in the library" link). Chapters change
with the previous / next buttons; each is a URL.

## 7. Configuration

| Setting | Where | Meaning |
|---|---|---|
| `API_URL` | environment of `npm run dev` / `vite preview` | The API the proxy forwards `/api` to; overrides the Aspire variables. |
| `API_HTTP`, `services__api__http__0` | set by the AppHost (`WithReference(api)`) | The API's HTTP endpoint. |
| `PORT` | environment | The port of the dev server (Aspire passes `--port`); default 5173 (preview 4173). |

## 8. Tests and screenshots

- **Unit and component tests** (Vitest, Testing Library, jsdom; `npm test`): the SSE parser, the stream client
  (headers, body, Problem Details before the stream, unknown events), the turn reducer, citation splitting and
  numbering, the turn card (chips, sources, refusal, invalid ids, steps while streaming, usage, errors), the chat page
  (a streamed answer step by step, the URL of the stored conversation, the reading pane with the highlighted paragraph,
  a follow-up with `conversationId`, method and language, a 503 before the stream, deleting a conversation), the
  library and the reader (chapter links, highlight, next chapter, a missing chapter); I18: the sign-in page (success
  returns to `next` and reloads the data, `invalidCredentials`, register with `emailTaken`, field errors of a
  validation problem, a `next` that is not a path of the app), the header (a visitor's "Sign in" link, the user with
  the admin badge, sign out) and the messages of the new error codes. `fetch` is replaced by a router of canned
  responses (`src/test/mockApi.ts`); it answers `GET /api/auth/me` with the anonymous visitor unless a test says
  otherwise.
- **Smoke test** (Playwright, `npm run build && npm run e2e`): the production build in `vite preview` against the stub
  API (`e2e/stub-api/server.mjs`, Node only), which serves `books.json`, the recorded chapters and four recorded
  answer streams (an event every 150 ms) and keeps conversations in memory. It asks, sees a search step while the
  answer streams, opens source 1 in the reading pane, asks a follow-up, sees a refusal, and reads a chapter from the
  library. I18: the stub also has `GET /api/auth/me` and `POST /api/auth/login`, `register`, `logout` with users and
  sessions in memory (`reader@example.com` / `correct-horse-battery` exists; the cookie `ds_auth` is HttpOnly,
  SameSite=Lax, not Secure, as the test runs on plain HTTP); it does not filter data by access. The smoke test signs in
  from the header link, sees the email in the header, asks a question and sees the answer, reloads (the cookie keeps
  the session), signs out and sees "Sign in" again; a wrong password shows its message. CI runs it in the `web` job
  (lint, format check, typecheck, Vitest, build, Playwright).
- **Recordings**: `npm run stub-api:record -- [api url]` asks the four example questions of a running service (cache
  hits, $0), stores the streams, the stored conversations and the cited chapters in `e2e/stub-api/data`, and deletes
  the conversations it created.
- **Screenshots** for the docs (I22): `BASE_URL=<web url> npm run screenshots [-- name…]` drives a running app (the
  AppHost's web URL; or the stub API with `API_URL=http://127.0.0.1:4190 npm run dev`) and writes `chat-empty`,
  `chat-answer`, `chat-reading-pane`, `chat-russian`, `chat-refusal`, `library`, `reader` and (I22) `sign-in`
  (1440 × 900, PNG) to `docs/images/screenshots` (`OUT_DIR` overrides). The conversations of a run belong to its own
  anonymous visitor and are deleted at the end (I22).

## 9. Later

- Done in I21 ([15](15-deployment.md)): the image `docsearch-web` (nginx, `dist/` with an SPA fallback, `/api`
  proxied with SSE unbuffered) and a second Playwright spec, `e2e/stack`, against the composed stack.
- Not planned: token streaming of the answer text (ADR-0010), a UI language other than English, search without
  answers in the UI (`POST /api/search` stays an API).

---

**Previous:** [09 — Service](09-service.md) ·
**See also:** [ADR-0011](../adr/0011-web-app-stack.md) · [I16 plan](../plan/iterations/I16-chat-ui.md) ·
[Roadmap](../plan/roadmap.md)
