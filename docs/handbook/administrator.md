# Administrator guide

> [Docs](../README.md) › [Handbook](README.md) › Administrator

For the person who manages the content and the people of a DocSearch installation: documents and their versions,
uploads, re-indexing, background jobs, users, groups, access lists, and the usage and feedback reports. Everything here
is an HTTP endpoint under `/api/admin` (there is no admin page in the web app yet). The contracts are in
[spec 11](../spec/11-documents.md) (documents, jobs) and [spec 12](../spec/12-users-access.md) (users, access).

**Contents:** [The admin account](#the-admin-account) · [Documents and versions](#documents-and-versions) ·
[Upload a document](#upload-a-document) · [Re-import and re-index](#re-import-and-re-index) · [Jobs](#jobs) ·
[Access, users and groups](#access-users-and-groups) · [Usage, feedback and conversations](#usage-feedback-and-conversations) ·
[Endpoint list](#endpoint-list)

## The admin account

There is one admin account per installation. It is created (or promoted) when the API starts, from
`Auth:Admin:Email` and `Auth:Admin:Password` ([spec 12 §2](../spec/12-users-access.md#2-users-and-sign-in)):

- **Locally** the email is `admin@docsearch.local` (`appsettings.Development.json`); the password is a user secret:
  `dotnet user-secrets set Auth:Admin:Password <password> --project src/DocSearch.Api`.
- **In the compose stack** both come from `ADMIN_EMAIL` and `ADMIN_PASSWORD` in `deploy/.env`.
- Without a password there is no admin, and every `/api/admin` call answers 401 (not signed in) or 403 (no `admin`
  role).
- An existing account with the admin email gets the role only when the configured password matches it.

Sign in once and keep the session cookie `ds_auth` in a file (curl sends the `Secure` cookie to `127.0.0.1` and
`localhost` over plain HTTP):

```bash
curl -c admin.jar -X POST http://127.0.0.1:5190/api/auth/login -H "Content-Type: application/json" \
  -d '{"email":"admin@docsearch.local","password":"<password>"}'
```

All examples below use `-b admin.jar` and the local API address. In the compose stack use the site address instead
(`https://docs.example.com/api/...`). The web app shows a small **admin** badge next to the email of the admin account.

## Documents and versions

A **document** is an edition such as `oz/en` (`{book}/{language}`). It has one or more **versions**. One version is
**served**: search, answers and citations use it. Older versions are **retired**: not searched, but their paragraphs
stay readable with `?version=N` until you delete them ([spec 11 §1](../spec/11-documents.md#1-terms)).

```bash
curl -b admin.jar http://127.0.0.1:5190/api/admin/documents              # all documents: served version, origin, versions
curl -b admin.jar http://127.0.0.1:5190/api/admin/documents/oz/en        # one document and its versions, newest first
curl "http://127.0.0.1:5190/api/paragraphs/oz/en/c12/p020?version=1"     # a paragraph of an older version
curl -b admin.jar -X DELETE http://127.0.0.1:5190/api/admin/documents/oz/en/versions/1   # delete a retired version
curl -b admin.jar -X DELETE http://127.0.0.1:5190/api/admin/documents/manual/en           # delete a document with all versions
```

- The served version cannot be deleted (409 `versionServed`).
- Deleting a corpus book (`oz/en`, `alice/en`, `jungle-book/en`) is not final: the next import brings it back.
- Stored conversations keep only the cited paragraph ids; they show the citation from the served version.

## Upload a document

Upload the Markdown of an edition with `PUT` (body `text/markdown`, UTF-8, at most `Documents:MaxUploadBytes`, 5 MB).
The format is the corpus format of [spec 03](../spec/03-corpus.md): the books in [data/books](../../data/books/README.md)
are examples.

```bash
curl -b admin.jar -X PUT "http://127.0.0.1:5190/api/admin/documents/manual/en?wait=true" \
  -H "Content-Type: text/markdown" --data-binary @manual.md
```

- **A new document** becomes version 1. It is **private**: only administrators read it until you share it
  ([below](#access-users-and-groups)).
- **A new version** of an existing document is written next to the old one and served in one transaction: readers see
  the old version or the new one, never a mix. Only chunks whose text is new are embedded (one changed paragraph of
  *Oz*: 1 of 279 chunks, $0.00003). The access list stays.
- **The same text again** writes nothing (`unchanged`).
- The import of the books folder never overwrites a version you uploaded (`keptUpload`).
- Errors: 400 `invalidEdition` (book: lower-case letters, digits and `-`, at most 40 characters; language: two
  lower-case letters), `markdownRequired`, `invalidMarkdown` (with `line` and `reason`); 413 `documentTooLarge`;
  409 `jobActive` (a job for this document is running).

The answer of the job is a report: per document the outcome (`added`, `updated`, `unchanged`, `keptUpload`), chunks
kept, embeddings reused, and the paragraph changes against the old version.

## Re-import and re-index

- `POST /api/admin/import` imports the books folder again (the API also does this on start). It waits and returns the
  report; when nothing changed, nothing is written. 409 `importRunning` while one runs.
- `POST /api/admin/reindex` with `{ "configFile": "evals/configs/x.json" }` builds the index of another pipeline file
  (another chunking or embedding model) **next to** the served one. Users see no change. The switch is a setting
  (`Pipeline:ConfigFile`) and a restart, done by the operator after the AI engineer has measured the file
  ([spec 11 §5](../spec/11-documents.md#another-chunking-or-embedding-model-side-by-side)). 400
  `invalidConfiguration` when the file cannot be loaded or checked.

## Jobs

Every write of documents is a **job** of a queue in PostgreSQL: `import`, `upload`, `reindex`, `delete`. The endpoint
answers **202** with the job and its address at once, or, with `?wait=true`, **200** with the finished job. One job
runs at a time; a second job for the same target gets 409 with the id of the active one.

```bash
curl -b admin.jar http://127.0.0.1:5190/api/admin/jobs            # the latest 50 jobs
curl -b admin.jar http://127.0.0.1:5190/api/admin/jobs/<id>       # state, progress { stage, done, total }, result, error
```

States: `queued`, `running`, `succeeded`, `failed`. A job whose worker stops is taken over after `Jobs:LeaseSeconds`
and failed after `Jobs:MaxAttempts` starts ([spec 11 §3](../spec/11-documents.md#3-jobs)); the operator owns these
settings.

## Access, users and groups

Who reads what ([spec 12 §3](../spec/12-users-access.md#3-document-access)):

| Who | Reads |
|---|---|
| Administrator | every document |
| Anonymous visitor | public documents |
| Signed-in user | public documents, documents granted to the user, documents granted to a group of the user |

Defaults: books of the corpus import are **public**; uploads are **private**. A new version keeps the access list. A
change counts from the reader's next request. A document a user may not read behaves exactly like one that does not
exist, in search, answers, citations, the library and paragraphs.

Users create their own accounts in the web app (unless the operator closed registration). You manage groups and
grants:

```bash
curl -b admin.jar http://127.0.0.1:5190/api/admin/users                                  # users with roles and groups
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/groups/support                  # create a group
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/groups/support/members/ann@example.com
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access \
  -H "Content-Type: application/json" -d '{"groups":["support"]}'                       # replace the group readers
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access/users/bob@example.com   # grant one user
curl -b admin.jar -X PUT http://127.0.0.1:5190/api/admin/documents/manual/en/access \
  -H "Content-Type: application/json" -d '{"public":true}'                              # or make it public
curl -b admin.jar http://127.0.0.1:5190/api/admin/documents/manual/en/access             # the access list
```

In `PUT .../access` an omitted field stays as it is, and a given list **replaces** the readers of its kind. Revoking a
user (`DELETE .../access/users/{email}`) does not stop them reading through a group or a public document.

## Usage, feedback and conversations

| Endpoint | What |
|---|---|
| `GET /api/admin/usage?days=7&top=10` | Today's budgets and spend, one row per UTC day (answers, clients, provider calls, cache hits, tokens, cost, paid), and the answers that paid the most, with trace ids ([spec 13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback)) |
| `GET /api/admin/feedback?rating=down&limit=50` | The latest ratings with question, answer, method, client, cost and trace id: the start of the [observability runbook](../runbooks/observability.md) |
| `GET /api/admin/conversations`, `GET /api/admin/conversations/{id}` | Every owner's conversations (the latest 50); `lab eval live` reads them |

Users' questions are user data: read them only to find and fix problems.

## Endpoint list

| Method | Path | Spec |
|---|---|---|
| POST | `/api/admin/import` | [09 §3](../spec/09-service.md#3-ingestion) |
| GET | `/api/admin/documents`, `/api/admin/documents/{book}/{language}` | [11 §6](../spec/11-documents.md#6-admin-api) |
| PUT, DELETE | `/api/admin/documents/{book}/{language}` | 11 §6 |
| DELETE | `/api/admin/documents/{book}/{language}/versions/{version}` | 11 §6 |
| POST | `/api/admin/reindex` | 11 §6 |
| GET | `/api/admin/jobs`, `/api/admin/jobs/{id}` | 11 §6 |
| GET | `/api/admin/users`, `/api/admin/groups` | [12 §4](../spec/12-users-access.md#4-admin-api) |
| PUT, DELETE | `/api/admin/groups/{name}`, `/api/admin/groups/{name}/members/{email}` | 12 §4 |
| GET, PUT | `/api/admin/documents/{book}/{language}/access` | 12 §4 |
| PUT, DELETE | `/api/admin/documents/{book}/{language}/access/users/{email}`, `.../access/groups/{name}` | 12 §4 |
| GET | `/api/admin/usage`, `/api/admin/feedback` | [13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback) |
| GET | `/api/admin/conversations`, `/api/admin/conversations/{id}` | [12 §5](../spec/12-users-access.md#5-anonymous-visitors-and-conversations) |

In Development the API also serves its OpenAPI document at `/openapi/v1.json`.

---

**See also:** [Operator guide](operator.md) · [Product owner guide](product-owner.md) · [Reader guide](reader.md) ·
[Spec 11 Documents](../spec/11-documents.md) · [Spec 12 Users and access](../spec/12-users-access.md) ·
[ADR-0012](../adr/0012-documents-versions-job-queue.md) · [ADR-0015](../adr/0015-users-and-document-access.md) ·
[Handbook](README.md)
