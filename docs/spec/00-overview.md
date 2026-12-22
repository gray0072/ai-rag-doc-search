# 00 — Overview

> [Docs](../README.md) › Spec

> Product working name: **DocSearch** (code namespace `DocSearch`). Repository: `ai-rag-doc-search`.

## 1. What it is

A question-answering system over long documents. The user asks a question in English, Russian or Swedish; the system
finds the passages that answer it and writes a short answer **with citations** (book, chapter, paragraph, quote). When the
documents do not contain the answer, it says so instead of guessing.

The documents are three public-domain books, standing in for the long texts of real work (manuals, policies, contracts,
wikis):

| Book | Id | Original | Translations in the repo |
|---|---|---|---|
| *The Wonderful Wizard of Oz* (L. Frank Baum, 1900) | `oz` | en | — (no public-domain ru or sv translation exists) |
| *Alice's Adventures in Wonderland* (Lewis Carroll, 1865) | `alice` | en | ru (Д’Актиль 1923, a free adaptation), sv (Nino Runeberg 1921) |
| *The Jungle Book* (Rudyard Kipling, 1894) | `jungle-book` | en | ru (Чистякова-Вэр 1916, most songs missing), sv (Tom Wilson 1915) |

The books are in [data/books/](../../data/books/README.md) as Markdown, readable as they are. Details: [03 — Corpus](03-corpus.md).

## 2. Why: learning goals

This is the second learning project after [ai-rag-film-search](https://github.com/gray0072/ai-rag-film-search)
(FilmSearch). FilmSearch searched a **catalog of short records**: one movie, one embedding, the answer is a list of
movies with facts from the database. Here the source is **long continuous text**: it must be cut into pieces, the answer
is built from several pieces, and every claim must be traceable to the text.

The project is **research first**. The main output is not a service but measured answers to questions like:

- How to cut a long text into chunks, and how big they should be?
- Which embedding model, reranker and chat model to use, local or cloud, and what each costs in quality, latency and money?
- What do hybrid search, reranking, query rewriting and contextual chunk descriptions add, measured, not believed?
- When is RAG needed at all, if a whole book fits into the context window of a modern model?
- How to make the model cite its sources and refuse when the text has no answer?

| Skill | Where in the project |
|---|---|
| Document ingestion and a citable text model | Corpus loader, paragraph ids and character offsets ([03](03-corpus.md)) |
| Chunking strategies | [04 — Chunking](04-chunking.md), experiments EXP-02, EXP-03, EXP-08 |
| Embedding and reranker model selection | [05 — Retrieval](05-retrieval.md), EXP-04, EXP-06 |
| Hybrid search, query transformations | [05 — Retrieval](05-retrieval.md), EXP-05, EXP-09 |
| Grounded answers, citations, refusal | [06 — Answering](06-answering.md), EXP-07 |
| RAG versus long context | EXP-10 |
| Cross-lingual retrieval | EXP-11 |
| Multi-hop and agentic retrieval | EXP-12 |
| Evaluation methodology | [07 — Evaluation](07-evaluation.md): golden set with evidence spans, retrieval and answer metrics, LLM as judge, dev/test split, confidence intervals |
| Running experiments like research | [08 — Research plan](08-research-plan.md), [findings](../research/findings.md) |

### How this transfers to work

"Chat with our documents" is the most common enterprise RAG task. The books have the same hard parts as company documents:
long structured text with chapters, named entities, facts spread over several places, pronouns that need context,
questions that have no answer in the text, and a reader who asks in another language than the text is written in. The
experiment reports give numbers for the decisions a team has to make (chunk size, model, reranker, RAG or long context),
and the code is a template that can be pointed at real documents. Production concerns of such a system (access rights per
document, incremental re-indexing, an API and UI, observability) are built in M5 ([roadmap](../plan/roadmap.md)).

## 3. Languages

- **English** for code, docs, commit messages and the evidence of the golden set (the originals are English).
- **Questions** come in English, Russian and Swedish. Every golden question has all three variants.
- **Answers** are written in the language of the question; quotes are taken from the text that was searched.
- The **translations** are for reading and for one experiment (EXP-11: is it better to search a translation in the
  question's language, or the English original with a multilingual model?). They are not aligned paragraph by paragraph
  with the originals, and the Russian *Alice* is a free adaptation, so they are never the evidence of a golden question.
- **Result of EXP-11**: a Russian or Swedish question searches the English original with the multilingual embedding and
  is answered in its own language; indexing the translations makes answers worse (they change content), and translating
  the question first is needed only with a weaker embedding model ([findings](../research/findings.md)).

## 4. Scope

### In scope (now)
- Corpus: the three books, normalized to Markdown, loaded into a model of book → chapter → paragraph with stable ids.
- A console **lab** (`DocSearch.Lab`) that builds indexes with a given configuration, answers questions and runs experiments.
- Chunking strategies, embedding models, keyword (BM25), hybrid search, reranking, query transformations.
- Answers with citations and refusal, through local (LM Studio) or cloud (OpenRouter) models.
- An evaluation harness: golden set, retrieval metrics, answer metrics with an LLM judge, reports in `evals/reports/`.

### The service (milestone M5, done) and the showcase (M6, done; [roadmap](../plan/roadmap.md): I14–I22)
- The research is done ([summary](../research/summary.md)); the recommended pipeline moves into a service:
  [09 — Service](09-service.md), [ADR-0008](../adr/0008-service-architecture.md).
- I14 (done): .NET Aspire, PostgreSQL + pgvector, ingestion of the books, a search API with the same numbers as
  the lab ([parity report](../../evals/reports/2026-12-21_EXP-M5_i14-parity.md), [ADR-0009](../adr/0009-vector-storage-pgvector.md)).
- I15 (done): an answers API with the agent or RAG, SSE progress events, resolved citations, paragraphs and
  conversations with follow-up rewriting, with the lab's answers on all 183 dev queries
  ([09 §4](09-service.md#post-apiask), [ADR-0010](../adr/0010-answers-api-streaming-conversations.md),
  [parity report](../../evals/reports/2026-12-22_EXP-M5_i15-parity.md)).
- I16 (done): a web app (Vite + React) with the chat, streamed steps, numbered citations, a reading pane and a
  library ([10 — Web app](10-web-app.md), [ADR-0011](../adr/0011-web-app-stack.md)).
- I17 (done): documents with versions, upload of Markdown, incremental re-indexing by content hash and a job queue in
  PostgreSQL ([11 — Documents](11-documents.md), [ADR-0012](../adr/0012-documents-versions-job-queue.md)).
- I18 (done): users with email and password (ASP.NET Core Identity, an HttpOnly cookie), an admin role on every
  `/api/admin` endpoint, access lists per document (public, users, groups), enforced on every read path with the
  filter inside the vector query, and conversations per owner; a leakage suite proves it
  ([12 — Users and access](12-users-access.md), [ADR-0015](../adr/0015-users-and-document-access.md)).
- I19 (done): one trace per answer, cost per answer and per day, budgets and feedback
  ([13 — Observability](13-observability.md), [ADR-0013](../adr/0013-observability-genai-traces.md)).
- I20 (done): the golden set replayed offline in CI with gates by paired confidence intervals, and sampling of live
  answers ([14 — Evaluation in CI](14-evaluation-ci.md), [ADR-0014](../adr/0014-evaluation-in-ci-cache-replay.md)).
- I21 (done): Docker images of the API and the web app, one compose file with PostgreSQL, a Caddy reverse proxy with
  TLS, a release workflow that smoke-tests the stack offline before it pushes the images, and scripts for deploy,
  rollback, backup and restore ([15 — Deployment](15-deployment.md), [ADR-0016](../adr/0016-deployment-docker-compose.md)).
- I22 (done): the documentation showcase: a README with screenshots, the [documentation hub](../README.md) by role
  and by question, the [guide](../guide/README.md), the [build journal](../journal/README.md), the
  [handbook](../handbook/README.md) and the [website](https://gray0072.github.io/ai-rag-doc-search/).
- Next: nothing is planned; open items are the owner's review of the golden set (I03) and a public demo server.

### Out of scope
- Copyrighted translations in the repository (see [ADR-0003](../adr/0003-corpus-public-domain-editions.md)); a
  gitignored folder `data/books/private/` is for the owner's own copies.
- Fine-tuning models.
- PDF and Word parsing in the first milestones (the books are clean text). It can come back as an experiment with a PDF
  edition of one book.

## 5. Main scenarios

1. **Fact question.** "What did the Scarecrow want to ask Oz for?" → "Brains [oz/en/c03/p041]."
2. **Question in another language.** "Почему Маугли ушёл к людям?" → an answer in Russian with citations from the English
   original (or from the Russian translation, depending on the configuration).
3. **Spread-out question.** "What did each of Dorothy's companions receive from the Wizard?" → an answer gathered from
   several paragraphs of chapter XVI, each part cited.
4. **No answer in the text.** "What was the name of Dorothy's school teacher?" → "The book does not say."
5. **Ambiguous question across books.** "Who is the Queen in the story?" → the system asks or answers per book (*Alice*'s
   Queen of Hearts; *Oz* has queens of the field mice), never mixes them.
6. **Experiment.** The owner runs `lab eval` with two configurations (e.g. 256- vs 512-token chunks) and gets a report
   with metrics, confidence intervals and the worst cases.

## 6. Glossary

| Term | Meaning |
|---|---|
| Book, edition | A book is a work (`oz`); an edition is one language version of it (`oz/en`). |
| Paragraph | The smallest citable unit: a prose paragraph or a verse block. Id `oz/en/c03/p041`. |
| Chunk | A piece of text that is embedded and retrieved. Built from paragraphs by a chunking strategy; may be smaller (sentences) or larger (several paragraphs) than a paragraph. |
| Evidence | A quote from an English edition that supports a golden answer. Resolved to a character span when the dataset is loaded. |
| Golden set | Questions with reference answers and evidence, used for evaluation ([07](07-evaluation.md)). |
| Index configuration | Everything that defines an index: chunking strategy and parameters, embedding model and prefixes, contextualization. Its hash names the cache. |
| Pipeline configuration | Index configuration + retrieval (mode, k, reranker, query transformations) + answering (model, prompt version, context budget). |
| Experiment | A comparison of pipeline configurations on the golden set with a written question and hypothesis ([08](08-research-plan.md)). |
| Profile | A named AI model configuration (endpoint, model id, parameters), as in FilmSearch. |

## 7. Spec documents

| # | Document |
|---|---|
| 01 | [Requirements](01-requirements.md): functional and non-functional |
| 02 | [Architecture](02-architecture.md): stack, components, solution layout, configuration |
| 03 | [Corpus](03-corpus.md): books, editions, normalization, text model, ids, licensing |
| 04 | [Chunking](04-chunking.md): strategies and their parameters |
| 05 | [Retrieval](05-retrieval.md): embeddings, BM25, hybrid, reranking, query transformations, candidate models |
| 06 | [Answering](06-answering.md): grounded answers, citations, refusal, chat models, long-context baseline |
| 07 | [Evaluation](07-evaluation.md): golden set, metrics, judge, reports |
| 08 | [Research plan](08-research-plan.md): the experiments, their questions, variables and hypotheses |
| 09 | [Service](09-service.md): data model, ingestion, search, answers and conversations API, configuration of the service (M5) |
| 10 | [Web app](10-web-app.md): chat with streamed steps and numbered citations, reading pane, library (M5, I16) |
| 11 | [Documents](11-documents.md): document versions, incremental re-indexing, the job queue, the admin API (I17) |
| 12 | [Users and access](12-users-access.md): sign-in, the admin role, access lists per document, how every read path enforces them, conversations per owner (I18) |
| 13 | [Observability](13-observability.md): one trace per answer, metrics, cost per answer and per day, budgets, feedback (I19) |
| 14 | [Evaluation in CI and on live answers](14-evaluation-ci.md): offline replay of the golden set from a CI cache, gates by paired confidence intervals, sampling of live answers (I20) |
| 15 | [Deployment](15-deployment.md): Docker images, the compose stack behind a reverse proxy, configuration and secrets, the release workflow with its smoke test, deploy and backup scripts (I21) |

---

**Next:** [01 — Requirements](01-requirements.md) ·
**See also:** [Docs hub](../README.md) · [Roadmap](../plan/roadmap.md) · [ADRs](../adr/README.md)
