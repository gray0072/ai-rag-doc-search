# Prompts

Prompt templates as versioned files: `<name>.vN.md` (AGENTS.md, "AI code"). A meaningful change creates a new
version; old versions stay, so a report can be reproduced with the prompt it used.

- Files are embedded resources (`DocSearch.AI.csproj`) and loaded by `PromptLibrary`: `Get(name)` returns the latest
  version, `Get(name, version)` or `GetById("answer.v1")` a pinned one.
- Placeholders are `{{name}}` (lower case, digits, `_`); `PromptTemplate.Render` fails when a value or a placeholder is
  missing.
- The prompt id (`name.vN`) is part of every pipeline configuration and report, and is logged by the lab.
- Put only instructions in a prompt. Book text, questions and model output are untrusted data: they go into user
  messages, never into the template.

| Prompt | Used by | Versions |
|---|---|---|
| `lab-chat` | `lab chat` (I02): system prompt of the smoke check of a chat profile | v1 |
| `dataset-draft` | `lab dataset draft` (I03): candidate golden questions of one chapter with answer and exact quotes | v1 (examples in the prompt were copied by the model), v2 |
| `dataset-translate` | `lab dataset translate` (I03): ru and sv variants of golden questions with the book's name glossary | v1 |
| `closed-book` | `lab eval closed-book` (I04, EXP-01): answer a question about a named book from memory, without retrieval | v1 |
| `book-router` | `retrieval.books.filter: router` (I07, EXP-05): name the book a question is about, or `all` | v1 |
| `rerank-listwise` | `retrieval.rerank.method: llm` (I07, EXP-06): order numbered passages by usefulness for a question | v1 |
| `answer` | `answer.method: rag` (I08, EXP-07): a grounded answer from numbered passages, each sentence citing its paragraph ids; refusal (`answerable: false`) when the passages do not answer or contradict the question's premise | v1 |
| `answer-closed-book` | `answer.method: closed-book` (I08, EXP-07): the same JSON answer from memory, without passages (the baseline of spec 06 §3) | v1 |
| `judge-correctness` | `lab eval answers` (I08): grade an answer against the reference answer, 0 / 1 / 2, reason first | v1 |
| `judge-faithfulness` | `lab eval answers` (I08): split an answer into claims and check each against the passages it was written from | v1 |
| `chunk-context` | `index.context` (I09, EXP-08): one or two sentences that place a chunk in its chapter (contextual retrieval); the chapter comes first in the user message, the chunk last, so calls of one chapter share a cacheable prefix | v1 |
| `query-rewrite` | `retrieval.query.method: rewrite` (I09, EXP-09): one plain English search query for the question | v1 |
| `query-multi` | `retrieval.query.method: multi-query` (I09, EXP-09): `{{count}}` different English search queries that together cover the question | v1 |
| `query-hyde` | `retrieval.query.method: hyde` (I09, EXP-09): a hypothetical passage of the book that answers the question (HyDE) | v1 |
| `query-step-back` | `retrieval.query.method: step-back` (I09, EXP-09): a more general question about the episode the question depends on | v1 |
| `query-translate-to-en` | `retrieval.query.method: translate-to-en` (I11, EXP-11): a faithful English translation of a ru or sv question, names as the English book has them; an English question is not sent | v1 |
| `agent` | `answer.method: agent` (I12, EXP-12): search and read with tools for up to `{{steps}}` rounds of at most `{{calls}}` calls, then the JSON answer of `answer.v1` with the same rules | v1 (I12 dev: some Swedish questions got English answers, final replies had text before the JSON), v2 (answer in the language of the question although the searches are in English; no text before or after the JSON). The recommended pipeline uses v2; the default of `answer.method: agent` is still v1 |
| `query-condense` | The service's follow-up rewrite (I15, spec 09 §2; `lab eval followups`): the last question of a conversation as a standalone question in its own language, names instead of pronouns, the history as untrusted data; returned unchanged when it stands alone | v1 |
