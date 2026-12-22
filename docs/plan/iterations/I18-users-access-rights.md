# I18 — Users and access rights per document

> [Docs](../../README.md) › [Roadmap](../roadmap.md) › I18 · ← [I17](I17-documents-reindexing.md) · [I19](I19-observability-cost.md) →

| | |
|---|---|
| **Status** | done |
| **Milestone** | M5 Service |
| **Depends on** | I15, I17 |
| **Parallel with** | I19 |
| **Spec** | [12 Users and access](../../spec/12-users-access.md) (new), [09 Service](../../spec/09-service.md), [11 Documents](../../spec/11-documents.md), [13 Observability](../../spec/13-observability.md), [10 Web app](../../spec/10-web-app.md); [ADR-0015](../../adr/0015-users-and-document-access.md) |
| **Requirements** | [FR-S20..S24](../../spec/01-requirements.md#service) |

## Goal
Users sign in; each document has readers (users or groups) or is public; search, the agent's `search` and `read` tools,
RAG, citations, paragraphs, the library and conversations never show a document the requester may not read. A leakage
test suite proves it. The admin endpoints need the admin role in every environment.

## You will learn
- **ASP.NET Core Identity with cookies for a SPA on the same origin** (FilmSearch ADR-0010): `AddIdentityCore` + EF
  Core stores + `SignInManager`, an HttpOnly, Secure, SameSite=Lax cookie, 401/403 instead of redirects. Why no JWT:
  a token in browser storage can be read by any script; a cookie the browser keeps cannot.
- **Filter before you rank.** Access is a `WHERE` inside the vector query, before `LIMIT depth`. Filtering the top
  100 afterwards would leave a reader with fewer (or zero) hits and would let timing and counts hint at hidden text.
- **Hidden = missing.** A document the requester may not read answers exactly like one that does not exist (404,
  `unknownBook`), so its name and existence do not leak either.
- **Why a shared AI cache does not leak** when every cache key contains the full model input: a cached answer built
  from hidden passages can only be read by a request that sends the same hidden passages.
- **The agent's tools are a read path too**: the tool declarations (the book enum), `search`, `read` and the citation
  check all get the same readable set.

## Design
- **Identity** in `DocSearchDbContext` (`IdentityDbContext<AppUser, IdentityRole<Guid>, Guid>`, tables in the schema
  `identity`, schema version 2 fixed so design time and runtime agree). Cookie `ds_auth`, 14 days sliding; password
  8–128 characters (NIST, no composition rules), lockout 5 / 5 minutes. `POST /api/auth/register|login|logout`,
  `GET /api/auth/me`. `Auth:AllowRegistration`.
- **Admin role** `admin`, policy `admin` on the group `/api/admin` (`MapAdminGroup()`): import, reindex, documents,
  jobs, usage, feedback, conversations, users, groups, access. Seeded at startup from `Auth:Admin:Email` and
  `Auth:Admin:Password` (user secrets); an existing account is promoted only when the password matches.
- **Access model**: `editions.is_public` (corpus import public, upload private, existing rows public by the
  migration), `docs.edition_readers` (one user or one group per row), `docs.groups`, `docs.group_members`.
  `AccessScope(UserId?, IsAdmin)`; `AccessQueries.ReadableEditions(db, scope)` is one `IQueryable` (admin: all;
  anonymous: public; user: public, own grants, grants of own groups).
- **Search and answers**: `SearchService.ReadableAsync(scope)` gives a `ReadableSet` (served editions the scope may
  read); pipelines are cached per readable set (index stamp + edition ids) and pass the edition ids to `VectorQuery`
  as `@editions` (exact and HNSW paths). The agent is built over the readable editions (tools, book enum, `read`);
  RAG retrieves from the same pipeline; citations resolve with the scope. Anonymous = the public corpus = the
  pipeline, editions and tool declarations of I14–I17, so the parity runs and the cache keys do not change.
- **Reading**: `ParagraphReader` (also `?version=N`), `LibraryReader` (`/api/books`, `/api/chapters/{id}`) filter by
  the readable editions; hidden is 404 like missing.
- **Conversations per owner**: the user id, or a random 128-bit `ds_anon` cookie for anonymous visitors (issued by the
  first ask that starts a conversation). Sign-in moves the anonymous conversations to the account. Pre-I18 rows have
  owner `Guid.Empty` (admins only). Feedback only by the owner.
- **I19 client id**: `UserClientIdResolver` (`user:<id>` when signed in, else the `X-Client-Id` header or
  `anonymous`), registered before the modules (`TryAdd` there).
- **Lab `eval live`** signs in as the admin (`--email`, `--password-env`); `eval retrieval|answers --api` stay anonymous.
- **Web app**: sign-in page (sign in or register), user menu with sign-out, stub API and smoke test for the signed-in path.

## Tasks
### Step 1: identity and access model
- [x] Identity package, `AppUser`, `IdentitySetup`, `AdminAccountSeeder`; DbContext on `IdentityDbContext`.
- [x] Records and configurations: `is_public`, `edition_readers`, `groups`, `group_members`, conversation `owner_id`.
- [x] Migration `I18_UsersAndAccess` after I19's (LF; existing editions public).
- [x] `AccessScope`, `AccessQueries`, `AccessAdmin` (groups, members, grants, public flag).
### Step 2: every read path
- [x] Search: readable sets, pipelines per set, the filter in the vector SQL, `unknownBook` for hidden books.
- [x] Answers: agent and RAG over the readable set, 403 `noReadableDocuments`, citations with the scope.
- [x] Paragraphs, chapters, library; conversations and feedback per owner; admin conversation endpoints.
### Step 3: API
- [x] `AuthModule` (register, login, logout, me, admin policy, `MapAdminGroup`), `Visitor`, `AnonymousCookie`,
  `UserClientIdResolver`; `AccessModule`; every admin module behind the role (also usage and feedback of I19).
- [x] `Program.cs`: auth before the modules, `UseAuthentication`/`UseAuthorization`, seeding after the migrations;
  `appsettings` `Auth`.
### Step 4: tests
- [x] Test factory: one anonymous visitor per factory, admin, user and browser clients; existing tests use the admin
  client for `/api/admin/...`.
- [x] Leakage suite `AccessTests` (24 cases) including the AI cache check; auth flow; admin 401/403; cookie keys.
- [x] Lab `eval live` sign-in (unit test with a fake API).
### Step 5: web app
- [x] Sign-in page, user menu, sign-out; API client and types; stub API and Playwright smoke.
### Step 6: parity and docs
- [x] Retrieval and answer parity on dev as an anonymous client against an own API and database.
- [x] Spec 12, FR-S20..S24, specs 00/09/10/11/13/14, ADR-0015, README, AGENTS.md, roadmap.

## Out of scope
- HTTPS termination and forwarded headers (I21 has them; I18 adds the keys volume and the admin settings, see "Merge
  with I21").
- Email confirmation, password reset, external sign-in (OpenID Connect), rate limits on sign-in beyond the lockout.
- Admin pages in the web app (the admin API is enough for the demo); access per chapter or paragraph.

## Acceptance criteria
- Every `/api/admin/...` endpoint answers 401 without a user and 403 without the role, in every environment.
- An anonymous visitor and a user without a grant get nothing of a private document from any read path; a user with
  a direct or group grant gets it; a revocation takes effect on the next request; admins read everything.
- A model answer cached for a reader is never returned to a visitor who may not read its passages.
- Retrieval and answer parity on dev as an anonymous client: 183 of 183 identical.
- `dotnet build`, `dotnet format --verify-no-changes`, `dotnet test`, and the web checks (lint, format, typecheck,
  unit tests, build, Playwright smoke) green.

## Result

### What was done
- **Infrastructure**: `Identity/` (`AppUser`, `Roles`, `AuthLimits`, `IdentitySetup`, `AdminAccountSeeder`),
  `Access/` (`AccessScope`, `AccessQueries.ReadableEditions`, `AccessAdmin`), `Persistence/Configurations/AccessConfigurations.cs`,
  migration `20261222160815_I18_UsersAndAccess` (on top of I19's). `SearchService` (`ReadableSet`, pipelines and agents
  per readable set), `AnswerService`, `ParagraphReader`, `LibraryReader`, `ConversationStore` (owner, move),
  `DocumentIndexer` (public flag on new editions).
- **API**: `Hosting/Visitor.cs` (`Visitor`, `AnonymousCookie`, `UserClientIdResolver`), `Modules/Auth`, `Modules/Access`;
  all admin endpoints under `MapAdminGroup()`; search, ask, paragraphs, library, conversations, feedback take the
  visitor's scope or owner; `noReadableDocuments`.
- **Lab**: `eval live` signs in as the admin.
- **Web**: `/sign-in` page, `UserMenu`, `auth.ts`, `Input`/`Label` components, error messages; stub API with sessions;
  unit tests 34 → 51, Playwright smoke 3 → 5.
- **Tests**: `DocSearchApiFactory` visitors and sign-in helpers; `AccessTests` (24); existing integration tests moved
  to the admin client; the Production import test now checks 401/403; migration test lists the new tables.
- **Docs**: [spec 12](../../spec/12-users-access.md), FR-S20..S24, specs 00, 01, 09, 10, 11, 13, 14,
  [ADR-0015](../../adr/0015-users-and-document-access.md), runbook, handbook, `evals/README.md`, README, AGENTS.md.

### Acceptance criteria, checked
- Admin 401/403 for eight admin paths (`AccessTests.Admin_endpoints_need_the_admin_role`), import in Production
  (`IngestionTests`).
- Leakage suite: search (also the `books` filter), agent (passages, `read`, tool declarations, citations), RAG,
  follow-up, conversations, feedback, paragraphs (also `?version=1`), chapters, library — for anonymous and another
  user; reader by grant, by group and admin; revocation and leaving a group; nothing readable → 403 / no hits.
- AI cache: a reader asks first, an anonymous visitor the same question: one new rerank and one new answer call, no
  request body with the secret.
- Parity on dev as an anonymous client (own container `docsearch-i18-postgres`, API on port 5390, the main cache):
  retrieval **183 of 183** identical (top 10 and every metric); answers (`-j claude-haiku`) **183 of 183** identical (answer text, citations, context, tool calls,
  metrics).
- Checks: `dotnet build` (0 warnings), `dotnet format --verify-no-changes`, `dotnet test` green: **646 tests** (622 on `main` before I18);
  web lint, format, typecheck, 51 unit tests, build, 5 Playwright smoke tests green.

### Deviations from the plan
- The draft said "the answer cache key includes the access scope". It does not: every cache key already holds the
  whole model input (passages, tool results, tool declarations, history), so a key built from hidden passages is only
  hit by a request that sends them. Adding the scope would have split the cache between users and broken the lab
  parity for nothing. ADR-0015 and spec 12 §7 explain it; the leakage suite checks it.
- No admin pages in the web app: the admin API (and curl) is enough for the demo.
- Feedback on another owner's (or an unknown) conversation is 404 `conversationNotFound` (I19 gave `turnNotFound`
  for an unknown one).
- Search with no readable document answers 200 with no hits (no model call); only ask answers 403.
- All Microsoft 10.0.15 packages moved to 10.0.16 (see "New packages").

### Decisions
- [ADR-0015](../../adr/0015-users-and-document-access.md): Identity + cookies as FilmSearch; access per edition (public
  flag + user/group readers); anonymous visitors read public documents (so the parity runs stay anonymous); the filter
  inside the vector SQL; hidden = missing; pipelines per readable set; no scope in cache keys.
- Anonymous conversations get an owner through a random HttpOnly cookie, so a conversation id alone (it is in URLs and
  logs) is not a key to someone else's history.
- `X-Client-Id` cannot claim a user (`:` is not allowed in a header client id), so budgets of a user cannot be spent
  or read by an anonymous caller.

### Numbers
- Tests: 646 after I18, 622 on `main` before it (with I19 and I21): +24 integration tests in `AccessTests` (23 for
  access and sign-in, 1 for the cookie keys folder); existing tests changed, not added (the unit `eval live` test, the
  Production import test, the admin clients). Web unit 34 → 51, smoke 3 → 5.
- Import of a fresh database for the parity API: 930 chunks, 930 cache hits, 0 provider requests, $0.
- Parity: retrieval 183/183 identical (dev, 55 answerable questions × 3 languages; recall@10 0.95 both runs);
  answers 183/183 identical (agent, judged by `claude-haiku`). Every embedding, rerank, answer and judge call of
  both runs and of the API was a cache hit; the API's dev query latency was 177 / 930 ms (median / p95) on a machine
  busy with the integration tests.

### New packages
- `Microsoft.AspNetCore.Identity.EntityFrameworkCore` 10.0.16: users, roles, password hashing and lockout with EF Core
  stores (ADR-0015). 10.0.15 has advisory GHSA-47j5-f64q-w7xc (NU1902 fails the restore), so 10.0.16; its EF Core
  10.0.16 dependency made every Microsoft 10.0.15 package (EF Core, extensions, OpenApi, Mvc.Testing, Sqlite) move to
  10.0.16 to avoid NU1109 downgrades; `dotnet-ef` 10.0.16.

### Follow-ups
- Deployment: a deployment on plain HTTP under a real name loses the `Secure` cookies (documented in spec 15 §3);
  the data protection keys are not encrypted at rest; sign-in rate limiting beyond the lockout; consider
  `ALLOW_REGISTRATION=false` on a public demo. The stack smoke test's new sign-in step was typechecked and linted but
  not run here (no compose stack in this session): the first release run checks it.
- I22: show the sign-in and a private document in the showcase; spec 12 has the curl flow.
- Admin pages in the web app; per-user search history is per owner already.

### Cost
- $0: the parity runs and the API import read only the AI cache (0 provider requests, checked in the lab and API
  logs); the tests use the fake provider.

### Session
- S18 (agent session in a worktree, in parallel with I19, I20, I21).

**Merge with I19**: rebased on `main` after I19; the migration comes after `I19_AddTurnCostAndFeedback`;
`UserClientIdResolver` is registered before the modules; `/api/admin/usage` and `/api/admin/feedback` need the admin
role.

**Merge with I21** (on `main` while I18 was built): rebased again; the deployment gets what I18 needs —
`ADMIN_EMAIL`, `ADMIN_PASSWORD`, `ALLOW_REGISTRATION` in `deploy/.env.example` and `compose.yaml` (from the
environment, never in files); the volume `dataprotection-keys` at `/var/lib/docsearch/keys` (`DataProtection:KeysPath`,
set in the image; an integration test checks that a second host over the same folder accepts the first host's cookie);
a sign-in step in the stack smoke test with the admin of `compose.smoke.yaml`; lines in spec 15 and the deployment
runbook (HTTPS for sign-in, admin password rotation, the keys volume). `LlmListwiseReranker.LineBreak` (I21) is
unchanged.

---

**Previous:** [I17](I17-documents-reindexing.md) · **Next:** [I19](I19-observability-cost.md) ·
**See also:** [Journal: M5](../../journal/m5-service.md) · [Spec 12: users and access](../../spec/12-users-access.md) · [ADR-0015](../../adr/0015-users-and-document-access.md) · [Roadmap](../roadmap.md)
