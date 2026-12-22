# ADR-0015 — Users and access per document: Identity with cookies, access lists per edition, the filter inside the vector query, no access scope in the AI cache keys

> [Docs](../README.md) › [ADRs](README.md) › ADR-0015

- **Status:** Accepted
- **Date:** 2026-12-22
- **Iteration:** I18

## Context
Until I18 the service had no users: anyone who could call the API read every document and every conversation, and
the admin endpoints (import, documents, jobs, usage, feedback) were mapped only in Development. I17 added uploads of
own documents, which in real use are not public. I18 must let users sign in, give each document a list of readers
(users or groups), and make sure that search, the agent's `search` and `read` tools, RAG, citations and the reading
endpoints never show a document the user may not read ([spec 12](../spec/12-users-access.md), FR-S20..S24).

Forces:
- **RAG leaks in more places than a list page.** A hidden document can reach a user through a search hit, a passage
  in the model's context (and so a sentence of the answer), a citation, the agent's `read` tool, the book list of the
  agent's tool declarations, a follow-up rewrite that reads someone else's history, a paragraph or chapter endpoint,
  an error message that lists books, or a cached model response built from the hidden text.
- **The top k must stay full.** If the vector query takes the top 100 and access is checked afterwards, a user with
  few readable documents gets fewer hits, and the reranker sees a different list than the measured one.
- **Parity.** The lab's numbers hold for the service only while the service sends the same messages and tools (the
  parity runs of I14–I17, the CI replay of I20). The public corpus must keep its cache keys.
- **One developer, one database, a same-site SPA.** FilmSearch solved sign-in for the same stack in its
  [ADR-0010](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0010-authentication-identity-cookie.md)
  (ASP.NET Core Identity, own cookie endpoints, merge of anonymous data, a seeded admin).
- I17 already gave a document a row that stays when its content changes (`editions`, [ADR-0012](0012-documents-versions-job-queue.md)).

## Options

**Authentication**
1. **ASP.NET Core Identity with an HttpOnly cookie and four own endpoints** (`register`, `login`, `logout`, `me`),
   as FilmSearch ADR-0010. Password hashing, lockout and the security stamp come from Identity; the stores are EF Core
   in the existing context. No tokens in JavaScript.
2. **JWT bearer tokens.** Good for third-party clients and many services. For a same-site SPA the token lives in
   JavaScript storage (open to XSS) or needs a cookie anyway, plus refresh logic and revocation. Nothing here needs it.
3. **An external identity provider with OpenID Connect** (Keycloak, Entra ID, Auth0). Production-grade, single sign-on,
   but a service to run or an external account, and its learning value is OIDC, not RAG. Identity can be swapped for
   it later without touching the access model (a user is an id).

**Granularity of access**
1. **Per document (edition)**: a public flag plus reader rows for users or groups, on `editions`. Matches how
   documents are shared at work (a manual, a policy), and every chunk already knows its document.
2. **Per chunk or paragraph.** Finer, but a list per chunk is large, changes with every re-chunking and new version,
   and nobody shares half a chapter.

**Where to filter**
1. **Inside the vector SQL, before `ORDER BY ... LIMIT`**: the readable edition ids are the query's `@editions`.
2. **After retrieval (post-filter)**: simple, but the top k shrinks for users with little access, the reranker sees an
   unmeasured list, and every new read path must remember to filter.
3. **A separate index per user or group**: strong isolation, but the vectors are copied per reader, a grant means
   re-indexing, and it does not scale to many users.

**The AI cache**
1. **Add the access scope (user, groups or readable set) to every cache key**, as the draft plan said. Simple to
   explain, but it splits the cache per scope: the public corpus would no longer share the lab's entries (parity and
   the CI replay would break), and users with equal access would pay twice.
2. **Keep the keys**: each key already holds every input of its call, and the inputs of a request come only from its
   readable set.

## Decision
- **Identity with cookies, as FilmSearch ADR-0010.** `DocSearchDbContext` derives from
  `IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`, tables in schema `identity`, schema version fixed. Cookie
  `ds_auth`: HttpOnly, Secure, SameSite=Lax, 14 days sliding, 401/403 instead of redirects. SameSite=Lax plus JSON
  bodies is the CSRF defence; no antiforgery token. Passwords 8–128 characters without composition rules (NIST),
  lockout after 5 failures for 5 minutes, one error for unknown email and wrong password. Role `admin` with the policy
  `admin` on the whole `/api/admin` group in every environment; the admin account is seeded from `Auth:Admin:Email` and
  `Auth:Admin:Password` (password only in user secrets), under an advisory lock, and an existing account with that
  email gets the role only when the password matches.
- **Access per document.** `editions.is_public` and `docs.edition_readers` (one user or one group per row), groups in
  `docs.groups` / `docs.group_members`. Corpus imports are public (public-domain books), uploads private, existing
  documents public through the migration. Administrators read all; anonymous visitors read public documents; a user
  reads public documents and those granted to them or to one of their groups. One definition of the rule,
  `AccessQueries.ReadableEditions`, composed into every reader's SQL.
- **Filter before ranking, never after.** The readable editions are the `@editions` of the vector query, so the filter
  is inside the SQL before the `LIMIT`, on the exact and the HNSW path. The book filter, the router, the agent's tool
  declarations and `read`, RAG and the citations all work on the same `ReadableSet`.
- **Hidden means not found.** A document the request may not read answers exactly like one that does not exist (404
  `paragraphNotFound` / `chapterNotFound`, 400 `unknownBook` listing only readable books, another owner's
  conversation 404 `conversationNotFound`), so its existence does not leak. A request that may read nothing gets 403
  `noReadableDocuments` on ask, before any model call.
- **A pipeline per readable set.** `SearchService` caches the pipeline and its agents per (served stamp, readable
  edition ids). An anonymous visitor reads the public corpus and gets exactly the pipeline, editions, tool
  declarations and prompts of I14–I17.
- **No scope in the cache keys.** The key of a query embedding is the query text (safe to share); the key of a rerank
  call holds the question and the candidate passages; the keys of agent and RAG answer calls hold the messages with
  the passages and tool results and the tool declarations; the key of a rewrite holds the asker's own history. A
  cached response built from a hidden passage can only be returned to a request that sends that passage, and a
  request without access never does. The leakage suite checks it.
- **Conversations have owners**: the user id, or a random 128-bit `ds_anon` cookie for anonymous visitors (as
  FilmSearch's `fs_sid`). Sign-in moves the anonymous conversations to the account before the auth cookie is issued.
- **Budgets** (I19) count a signed-in user as `user:<id>`.

## Consequences
- Easier: one place defines access, and every read path takes the request's scope, so a new endpoint gets the filter
  by calling the same query. The vector search keeps its full depth and the measured rerank list. The lab's parity
  runs and the CI replay still hold, because they run as anonymous visitors over the public corpus and no cache key
  changed. A leaked document would need a bug in one SQL filter, which the leakage suite tests on every path.
- Harder: the readable set costs one small SQL query per request. Each distinct readable set builds its own pipeline
  (cheap, at most 64 kept per served set). Answers over a readable set with other books than the public corpus have
  other tool declarations, so they do not share the lab's cache. Uploads are private until an administrator shares
  them, which is easy to forget.
- The AI cache is safe only while every model call is keyed by its full input. A future cache keyed by the question
  alone (a semantic answer cache) would leak across users: it would need the readable set in its key.
- Not decided here (I21): HTTPS behind a proxy (the cookies are always `Secure`; browsers and curl accept them from
  `localhost` only over http), persisted and shared data protection keys (else cookies break at a restart or across
  replicas), secrets in production, login rate limits beyond the lockout, email confirmation and password reset.
- Reversal: switching to an external identity provider replaces the Auth module and the Identity tables; the access
  lists keep user ids and need only a mapping. Moving to per-chunk access would add a column the vector query filters
  on, in the same place.

---

**Previous:** [ADR-0014](0014-evaluation-in-ci-cache-replay.md) · **Next:** [ADR-0016](0016-deployment-docker-compose.md) ·
**See also:** [Spec 12: users and access](../spec/12-users-access.md) · [I18 plan](../plan/iterations/I18-users-access-rights.md) ·
[Guide: from the lab to a service](../guide/14-from-lab-to-service.md) · [All ADRs](README.md)
