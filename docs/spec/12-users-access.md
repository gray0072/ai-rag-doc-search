# 12 — Users and access rights per document

> [Docs](../README.md) › [Spec](00-overview.md) › 12

Who may read which document, and how every read path of the service enforces it. Milestone M5, iteration
[I18](../plan/iterations/I18-users-access-rights.md); decision in [ADR-0015](../adr/0015-users-and-document-access.md);
requirements FR-S20..S24 in [01](01-requirements.md#service). It extends [09 — Service](09-service.md) (the API and
the conversations) and [11 — Documents](11-documents.md) (a document is one row of `editions`). The web app's sign-in
page and header are in [10 — Web app](10-web-app.md).

## 1. Terms

| Term | Meaning |
|---|---|
| User | An account with an email and a password (ASP.NET Core Identity). The email is the login name. |
| Administrator | A user with the role `admin`. Reads every document and calls `/api/admin/...`. |
| Anonymous visitor | A request without the auth cookie. Reads the public documents only. |
| Group | A named set of users. A group can be a reader of a document for all its members. |
| Public document | `editions.is_public = true`: everyone may read it, anonymous visitors too. |
| Reader | A user or a group named in the access list of a document (`docs.edition_readers`). |
| Readable set | The served documents one request may read (`ReadableSet`, §3). Everything the request searches, reads or cites is in it. |
| Owner | Who owns a conversation: the user id, or the anonymous id of the `ds_anon` cookie (§5). |

Access is per **document** (an edition, `oz/en`), not per version, chapter or chunk: a reader of a document may read
every version of it (`?version=N` too).

## 2. Users and sign-in

ASP.NET Core Identity with the EF Core stores in `DocSearchDbContext` (one context, one migration history), as in
FilmSearch [ADR-0010](https://github.com/gray0072/ai-rag-film-search/blob/main/docs/adr/0010-authentication-identity-cookie.md).
The code: `DocSearch.Infrastructure/Identity` (`AppUser`, `IdentitySetup`, `AdminAccountSeeder`) and the module
`DocSearch.Api/Modules/Auth` (`AuthModule`, `AuthContracts`); the visitor of a request is `Visitor`
(`DocSearch.Api/Hosting/Visitor.cs`).

**Tables.** Schema `identity`, snake_case: `users`, `roles`, `user_roles`, `user_claims`, `user_logins`,
`user_tokens`, `role_claims` (Identity schema version 2, fixed in the context, so the design-time model and the
runtime model are the same). `users` has one own column, `created_at`. Ids are `Guid` v7.

**Session cookie** `ds_auth` (the Identity application cookie): HttpOnly, Secure, SameSite=Lax, 14 days, sliding. The
API never redirects to a login page: a request without a valid cookie gets 401, a user without the needed role 403.
There is no JWT and no antiforgery token. The CSRF defence is SameSite=Lax: the browser does not send the cookie with a
cross-site POST, PUT or DELETE. A second barrier: the writes take JSON (or `text/markdown`) bodies or use PUT and
DELETE, which a cross-site HTML form cannot send (as FilmSearch).

**Passwords** (NIST SP 800-63B): 8–128 characters, no composition rules (they make passwords harder to remember, not
stronger). **Lockout**: 5 failed sign-ins lock the account for 5 minutes. Emails are not confirmed (there is no mail
sender): an email is only a login name and is unique.

**Endpoints** (module `Auth`, `/api/auth`):

| Method | Path | Body | Response |
|---|---|---|---|
| POST | `/api/auth/register` | `{ email, password }` | 200 `CurrentUser`, signed in (the cookie is set). 400 validation problem (`errors` per field `Email` / `Password`); 403 `registrationClosed` (`Auth:AllowRegistration` is false); 409 `emailTaken`. |
| POST | `/api/auth/login` | `{ email, password }` | 200 `CurrentUser`, the cookie is set. 401 `invalidCredentials` (unknown email or wrong password: the two are not told apart), 401 `lockedOut`; 400 validation problem. |
| POST | `/api/auth/logout` | — | 204. Deletes `ds_auth` and `ds_anon`: the next anonymous request starts with no conversations. |
| GET | `/api/auth/me` | — | 200 `CurrentUser`: `{ authenticated, email, roles, groups }`; for an anonymous visitor `authenticated: false`, `email: null`, empty lists (never 401). |

Register and login move the conversations of the anonymous visitor to the account before the cookie is issued (§5).

**Roles.** One role, `admin` (`Roles.Admin`). The authorization policy `admin` (authenticated user with the role) is on
the whole route group `/api/admin` (`AuthModule.MapAdminGroup`), in **every environment**. Before I18 the admin
endpoints were mapped only in Development and `Testing`; now they are always mapped and always protected: import,
documents, versions, re-index, jobs (spec 11 §6), usage and feedback (spec 13 §4), the conversations of all owners
(§5), users, groups and access lists (§4).

**Admin account.** At startup, after the migrations, `AdminAccountSeeder` creates the role `admin` and the account of
`Auth:Admin:Email` with `Auth:Admin:Password`:

- The password lives only in user secrets or a secret store, never in a file:
  `dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api`. `appsettings.Development.json`
  has only the email, `admin@docsearch.local`. Without a password the seeder creates the role, logs a warning and no
  account.
- An account that already exists with that email gets the role only when the configured password matches. Someone who
  registered the admin email first does not become an administrator (the API logs a warning).
- The seeder runs under a PostgreSQL advisory lock, so several API processes (or test hosts) on one database seed one
  at a time.
- More administrators: not in I18 (no endpoint grants the role). One admin account per deployment.

## 3. Document access

### Model

| Table | Columns | Keys and indexes |
|---|---|---|
| `editions` (changed) | plus `is_public` (boolean) | |
| `groups` (new) | `id`, `name` (1–64 letters, digits, `.`, `_`, `-`), `created_at` | unique `name` |
| `group_members` (new) | `group_id`, `user_id`, `added_at` | key (`group_id`, `user_id`); index `user_id`; cascade with the group and the user |
| `edition_readers` (new) | `id`, `edition_id`, `user_id` (null for a group), `group_id` (null for a user), `granted_at` | check: exactly one of `user_id` and `group_id`; unique (`edition_id`, `user_id`) and (`edition_id`, `group_id`); cascade with the edition, the user and the group |
| `conversations` (changed) | plus `owner_id` (uuid, §5) | index (`owner_id`, `updated_at`) |

Migration `I18_UsersAndAccess` (schema `docs` for these, `identity` for the Identity tables).

**Defaults.**
- A document created by a corpus import (`data/books`, origin `corpus`) is **public**: the books are public domain.
- A document created by an upload (`PUT /api/admin/documents/...`, origin `upload`) is **private**: only
  administrators read it until an administrator makes it public or grants readers.
- A new version never changes the access list: the list hangs on the `editions` row, which stays.
- The migration makes every existing document public: before I18 everyone could read everything, so nothing a user
  could read before disappears.

### Who reads what

`AccessScope` (`DocSearch.Infrastructure/Access`) is who reads: a user id and whether the user is an administrator,
or `AccessScope.Anonymous`. `AccessQueries.ReadableEditions(db, scope)` is the only definition of the rule, one
`IQueryable` that EF Core composes into each reader's SQL:

| Scope | Readable documents |
|---|---|
| Administrator | All. |
| Anonymous visitor | `is_public`. |
| User | `is_public`, or an `edition_readers` row names the user, or names a group the user is in. |

A grant or a revocation counts from the next request: the filter is SQL, nothing is cached per user.

`SearchService.ReadableAsync(scope)` cuts the served set (spec 11 §5) to the readable editions, in the
configuration's order: the `ReadableSet` of the request. Before the first import (no document in the database) every
edition of the configuration counts as readable (they are the public corpus; search answers 503 `indexNotReady` then
anyway).

### Every read path filters

The rule: **a document the request may not read is treated as a document that does not exist.** The response is the
same as for a missing id, so a hidden document's existence does not leak.

| Path | How access is enforced | Hidden document |
|---|---|---|
| `POST /api/search` | The readable editions are the `@editions` of the vector query (spec 09 §4), so the filter is inside the SQL, **before** `ORDER BY distance LIMIT depth`. With `Search:VectorIndex = Hnsw` the filter is in the inner query that walks the index (iterative scan), as the book filter is. The top `depth` stays full of readable chunks. The `books` filter accepts only readable books. | Never a hit. A hidden book in `books`: 400 `unknownBook`, and the message lists only readable books. |
| `POST /api/ask`, agent | The agent's `search` tool is the same search over the readable set; its `read` tool opens only readable editions; its tool declarations list only readable books (the `book` enum). | Never in a passage, a `read` result or a tool declaration. `books` as in search. |
| `POST /api/ask`, RAG | The retrieval is the same search over the readable set. | Never in the context. |
| Citations of an answer | Resolved from the editions of the readable set. A valid citation was in the context, so it is readable. | Cannot be cited (not in the context). |
| Follow-up rewrite | The history is read only from a conversation the asker owns (§5). | Another owner's history never enters the prompt. |
| `GET /api/paragraphs/{id}` (also `?version=N`) | `ParagraphReader` joins `ReadableEditions`. | 404 `paragraphNotFound`. |
| `GET /api/books` | `LibraryReader.ListAsync(scope)`. | Not listed. |
| `GET /api/chapters/{id}` | `LibraryReader.ReadChapterAsync(id, scope)`. | 404 `chapterNotFound`. |
| `GET /api/conversations/{id}` | Only the owner's conversations; the stored citations are resolved with the reader's scope (`ParagraphReader.ResolveAsync`). | A citation of a document the reader may no longer read drops out of the list. |
| Feedback | Only the owner of a conversation rates its turns. | Another owner's conversation: 404 `conversationNotFound`. |

A request that may read **no** document gets: search, an empty hit list (no model is called); ask, **403**
`noReadableDocuments` before any model call ("No document is public; sign in…" for an anonymous visitor, "No document
is shared with this account." for a user).

**One pipeline per readable set.** The retrieval pipeline (vector query, rerank, router) and the agents are built per
readable set and cached in `SearchService` (key: the served stamp and the readable edition ids; at most 64 sets per
served set, then the cache starts again; they are cheap to build). The agents hang on their pipeline, one per book
filter. Requests with the same readable set share them. An anonymous visitor, and any user who reads exactly the
public corpus, gets the pipeline, the editions, the tool declarations and the prompts of I14–I17. So the lab's parity
runs (anonymous clients) still match the lab: no cache key changed.

## 4. Admin API

Module `Access` (`DocSearch.Api/Modules/Access/AccessModule.cs`, code in `AccessAdmin`), under `/api/admin` with the
admin role. Users are named by email, groups by name, documents by `{book}/{language}`. A change counts from the
readers' next request. Errors are Problem Details with a `code`: 404 `documentNotFound`, `userNotFound`,
`groupNotFound`; 400 `invalidGroupName`.

| Method | Path | Description |
|---|---|---|
| GET | `/api/admin/users` | The users: `id`, `email`, `roles`, `groups`, `createdAt`. |
| GET | `/api/admin/groups` | The groups: `id`, `name`, `members` (emails), `createdAt`. |
| PUT | `/api/admin/groups/{name}` | Create a group (nothing to do when it exists); returns the group. 400 `invalidGroupName`. |
| DELETE | `/api/admin/groups/{name}` | Delete a group with its memberships and its grants. 204; 404 `groupNotFound`. |
| PUT | `/api/admin/groups/{name}/members/{email}` | Add a user to a group; returns the group. |
| DELETE | `/api/admin/groups/{name}/members/{email}` | Remove a user from a group; returns the group. |
| GET | `/api/admin/documents/{book}/{language}/access` | The access list: `{ edition, public, users: [{ id, name, grantedAt }], groups: [...] }` (`name` is the email or the group name). |
| PUT | `/api/admin/documents/{book}/{language}/access` | Body `{ public?, users?, groups? }` (emails, group names). An omitted field stays as it is; a given list **replaces** the readers of its kind. One transaction. Returns the access list. |
| PUT | `/api/admin/documents/{book}/{language}/access/users/{email}` | Grant a user (nothing to do when granted). Returns the access list. |
| DELETE | `/api/admin/documents/{book}/{language}/access/users/{email}` | Revoke a user's grant. The user may still read through a group or a public document. |
| PUT | `/api/admin/documents/{book}/{language}/access/groups/{name}` | Grant a group. |
| DELETE | `/api/admin/documents/{book}/{language}/access/groups/{name}` | Revoke a group's grant. |

Other admin endpoints of the service, all behind the same role since I18:

| Method | Path | Spec |
|---|---|---|
| POST | `/api/admin/import` | 09 §3 |
| GET, PUT, DELETE, POST | `/api/admin/documents/...`, `/api/admin/reindex`, `/api/admin/jobs/...` | 11 §6 |
| GET | `/api/admin/usage`, `/api/admin/feedback` | 13 §4 |
| GET | `/api/admin/conversations`, `/api/admin/conversations/{id}` | §5 |

Example (curl keeps the cookie in a jar; curl sends a `Secure` cookie over plain http only to `localhost` and
`127.0.0.1`):

```bash
curl -c .cache/admin.jar -X POST http://127.0.0.1:5190/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"admin@docsearch.local","password":"<password>"}'
curl -b .cache/admin.jar -X PUT "http://127.0.0.1:5190/api/admin/documents/manual/en?wait=true" \
  -H "Content-Type: text/markdown" --data-binary @manual.md                       # private after upload
curl -b .cache/admin.jar -X PUT http://127.0.0.1:5190/api/admin/groups/support
curl -b .cache/admin.jar -X PUT http://127.0.0.1:5190/api/admin/groups/support/members/ann@example.com
curl -b .cache/admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access \
  -H "Content-Type: application/json" -d '{"groups":["support"]}'
```

## 5. Anonymous visitors and conversations

Every conversation has an **owner** (`conversations.owner_id`): the user id of a signed-in user, or the anonymous id
of an anonymous visitor. Only the owner lists, reads, continues, rates and deletes it; another owner's conversation is
404 `conversationNotFound`, the same answer as an id that does not exist.

- **The anonymous id** is the cookie `ds_anon` (as FilmSearch's `fs_sid`): 128 random bits from a cryptographic RNG,
  HttpOnly, Secure, SameSite=Lax, one year. It is issued with the response of the first ask that starts a
  conversation; listing conversations issues nothing (a visitor without the cookie has none). It owns conversations
  only: it is not a credential for documents, an anonymous visitor reads public documents only.
- **Sign-in moves them.** Register and login first move the conversations of the request's `ds_anon` to the account,
  then issue `ds_auth`, then delete `ds_anon` (a failed move signs nobody in). Only an anonymous request moves
  anything: signing in as B while signed in as A moves nothing. The moved turns read only public documents, so the
  account may read all they cite.
- **Sign-out** deletes both cookies: the next anonymous request is a new visitor with no conversations.
- **Conversations from before I18** have the owner `Guid.Empty`: no visitor owns them; administrators read them.
- **Administrators** read every owner's conversations under `GET /api/admin/conversations` (the latest 50) and
  `GET /api/admin/conversations/{id}` (citations resolved with full access). `lab eval live` reads these (spec 14 §4).
- **Budgets (I19).** The client id of a signed-in user is `user:<id>` (`UserClientIdResolver`, registered before the
  modules): the `X-Client-Id` header is then ignored, so a user cannot spend another client's budget or escape their
  own. An anonymous visitor keeps the header, or `anonymous`. No header can claim `user:…`, because `:` is not allowed in
  it (spec 13 §4).

## 6. Configuration

| Key | Default | Meaning |
|---|---|---|
| `Auth:AllowRegistration` | `true` | Anyone may create an account (it reads the public documents and what an administrator grants it). `false`: 403 `registrationClosed`. |
| `Auth:Admin:Email` | none (`admin@docsearch.local` in Development) | The seeded admin account (§2). |
| `Auth:Admin:Password` | user secrets of `DocSearch.Api` | Never in files. Without it no admin account is created. |

The integration tests seed `admin@docsearch.test` with a test password (`DocSearchApiFactory`).

`lab eval live` signs in as an administrator: `--email` (or the environment variable `DOCSEARCH_ADMIN_EMAIL`), the
password from the environment variable named by `--password-env` (default `DOCSEARCH_ADMIN_PASSWORD`; never on the
command line). `lab eval retrieval --api` and `lab eval answers --api` stay anonymous: they measure the public corpus.

## 7. Access and the AI cache

The AI cache (spec 02 §6, [ADR-0004](../adr/0004-ai-cache-sqlite.md)) is shared by all users. I18 adds **no access
scope to the cache keys**, and that is safe: the key of every model call already holds everything its output depends
on, and everything that comes from a document is part of that input.

| Call | What its key holds | Why a user without access cannot hit an entry built from a hidden document |
|---|---|---|
| Query embedding | The query text (and the model, prefix, options). | The vector of a text tells nothing about any document. Sharing it is safe. |
| Rerank | The question and the candidate passages. | The candidates come from the requester's readable set. A hidden passage is never in their request. |
| Agent and RAG answer calls | The messages (the passages and tool results the model read) and the tool declarations (which list the readable books). | An entry built from hidden passages can be read only by a request that sends the same hidden passages. |
| Follow-up rewrite | The asker's own history and the follow-up. | The history comes only from a conversation the asker owns. |

So a cached answer is returned only to a request that sent exactly the same passages. The plan's first idea, "the
answer cache key includes the access scope", is not needed: it would only split the cache (the public-corpus answers
would no longer match the lab's) and protect nothing that the key does not already protect. The leakage suite checks
it: a user with a grant asks first, then an anonymous visitor asks the same question; the anonymous calls are new
provider calls whose messages do not contain the hidden text.

AI note: the danger would be a cache keyed by the *question only* (a "semantic cache" of answers). DocSearch never
caches by the question alone, so the access filter before retrieval is enough.

## 8. Leakage suite

Integration tests (`tests/DocSearch.IntegrationTests/AccessTests.cs`, 24 cases; Testcontainers PostgreSQL, the fake
provider) prove FR-S23. An administrator uploads a private document (`vault/en`) with a unique fact that no public book
has (a door code). The probe question is the hidden paragraph with the code replaced: its fake embedding is nearly the
hidden chunk's, so a reader's search ranks that chunk first, while the question itself carries no secret. Then:

- An anonymous visitor and a signed-in user without a grant get nothing of it in: search (also with `books` naming it:
  400 `unknownBook`), the agent (its passages, `read` results and tool declarations), RAG, a follow-up, `GET
  /api/paragraphs/{id}` (also `?version=N`), `GET /api/chapters/{id}`, `GET /api/books`; and they cannot read,
  continue or rate another owner's conversation.
- A user with a grant (direct or through a group) gets it; after the grant is revoked (or the user leaves the group) it
  is gone again from the next request.
- An administrator sees everything; every `/api/admin/...` endpoint answers 401 to an anonymous visitor and 403 to a
  user without the role.
- A visitor who may read no document gets 403 `noReadableDocuments` from ask, no hits from search and an empty library,
  with no model call.
- Sign-in moves the anonymous visitor's conversations to the account; sign-out ends the session.
- The AI cache check of §7: a reader asks first, then an anonymous visitor asks the same question; the visitor's rerank
  and answer calls are new provider calls, and no request body of theirs holds the secret.

## 9. Not in I18 (I21 and later)

- **HTTPS and a reverse proxy.** The cookies are always `Secure`. Browsers and curl accept them from `localhost` and
  `127.0.0.1` over http (the dev setup); a deployment must serve the app over https, and behind a TLS-terminating proxy
  the API needs the forwarded headers configured. Done in I21: Caddy serves HTTPS and the API trusts its forwarded
  headers ([15 §3](15-deployment.md#3-edge-proxy)).
- **Data protection keys.** The cookie is encrypted with ASP.NET Core data protection keys. In a container that is
  replaced, or with several replicas, the keys must be persisted and shared, else every sign-in breaks at a restart.
  Done in I21: `DataProtection:KeysPath` (a volume in compose); without it the host's default key ring is used
  ([15 §2](15-deployment.md#2-images)).
- **Secrets in production**: `Auth:Admin:Password` and the OpenRouter key from a secret store.
- **Rate limits on login** beyond the account lockout (per IP), email confirmation, password reset, granting the admin
  role to other users, and admin pages in the web app.

## 10. Requirements

[FR-S20..S24](01-requirements.md#service) in spec 01.

---

**See also:** [09 — Service](09-service.md) · [11 — Documents](11-documents.md) · [10 — Web app](10-web-app.md) ·
[ADR-0015](../adr/0015-users-and-document-access.md) · [I18 plan](../plan/iterations/I18-users-access-rights.md)
