# Reader guide

> [Docs](../README.md) › [Handbook](README.md) › Reader

For anyone who asks DocSearch questions in the browser. No technical knowledge is needed. DocSearch answers questions
about three books — *The Wonderful Wizard of Oz*, *Alice's Adventures in Wonderland* and *The Jungle Book* — and shows
the exact paragraphs each answer comes from. An administrator can add more documents; you see the ones you may read.

**Contents:** [Ask a question](#ask-a-question) · [Read the answer](#read-the-answer) ·
[Check a source](#check-a-source-the-reading-pane) · ["The books do not answer this question"](#the-books-do-not-answer-this-question) ·
[Follow-up questions](#follow-up-questions) · [Languages](#languages) · [The library](#the-library) ·
[Sign in](#sign-in-and-accounts) · [Rate an answer](#rate-an-answer) · [When something goes wrong](#when-something-goes-wrong)

## Ask a question

Open the web app. The header has **Ask** (the chat) and **Library**. An empty chat shows a question box and four
example questions: click one to try it.

![The empty chat with example questions](../images/screenshots/chat-empty.png)

1. Type your question in the box, at most 1000 characters. **Enter** sends it; **Shift+Enter** starts a new line.
2. Two options under the box:
   - **Method**: **Agent (searches several times)** is the default and the best measured choice. It may search the
     books a few times and read paragraphs around what it found. **RAG (one search)** searches once and answers; it is
     faster and cheaper, and as good for simple fact questions.
   - **Language**: **Detect** (the default) finds the language of your question. Pick English, Русский or Svenska if
     the detection is wrong (very short questions).
3. Click **Ask**. While it works, you see its steps: each search with its query, each paragraph it reads, and a line
   such as "Searching the books…". **Stop** cancels the question; nothing is stored then.

An answer usually takes a few seconds. A question that was asked before is answered faster, from a cache.

## Read the answer

![An answer with numbered sources](../images/screenshots/chat-answer.png)

- The answer ends its sentences with **numbered chips**. Each number is a source: a paragraph of a book.
- The **Sources** list under the answer has the same numbers, with the book and the chapter.
- When the answer is done, its steps fold into one line ("N steps"). Click it to see them again.
- A small line under the answer shows the method, the language, the time and what the answer cost.
- A **struck-out "?" chip** means the model named a paragraph it had not read. That sentence has no checked source:
  treat it with care.

## Check a source: the reading pane

Click a chip or a source. The **reading pane** opens on the right (on a small screen it covers the chat). It shows the
**whole chapter**, with the cited paragraph highlighted in the middle, so you can read what comes before and after.

![A source opened in the reading pane](../images/screenshots/chat-reading-pane.png)

- **Previous** and **next** buttons move to the neighboring chapters.
- **Open in the library** opens the same chapter as its own page, which you can bookmark or share.
- The close button closes the pane.

Always check an important answer this way. The model is told to answer only from the books, and the measured answers
are correct about 95 times in 100 ([research summary](../research/summary.md)), but not always.

## "The books do not answer this question"

![A question the books do not answer](../images/screenshots/chat-refusal.png)

When the books do not say what you asked, DocSearch tells you so instead of guessing: the answer shows the note **"The
books do not answer this question."**, often with a short explanation and sources for what the books *do* say. This
is a correct result, not an error. Example: "What was Dorothy's surname?" — the book never says.

If you see **"The model gave no usable answer."**, the model failed to produce an answer. Ask again, perhaps in other
words.

## Follow-up questions

The left column lists your recent conversations. **New** starts a new one; the trash button deletes one.

Inside a conversation you can ask a follow-up such as "And what did Oz give him?". DocSearch first rewrites it into a
full question using the earlier turns, and shows it as **"Answered as: …"**. If the rewrite is wrong, ask the full
question instead.

A conversation has its own address (`/c/...`): reload the page or come back later, and it is still there.

## Languages

Ask in **English, Russian or Swedish**. The answer comes in the language of your question. The sources are paragraphs
of the English books (the search works across languages), so the quoted text is in English.

![A question in Russian](../images/screenshots/chat-russian.png)

The web app itself (buttons, messages) is in English.

## The library

**Library** shows one card per book: title, author, language, the number of chapters and paragraphs, and its chapters
as links. A chapter opens in the **reader**, where previous and next buttons move through the book. You can read
without asking anything.

![The library](../images/screenshots/library.png)

![A chapter in the reader](../images/screenshots/reader.png)

## Sign in and accounts

Without an account you can ask questions and read the public books. Your conversations are kept for you in this
browser.

![The sign-in page](../images/screenshots/sign-in.png)

- **Sign in** in the header opens the sign-in page. **Create an account** switches it to registration: an email and a
  password of at least 8 characters.
- An account keeps your conversations, also on another device. The conversations you had before signing in move to
  your account.
- An administrator can share more documents with your account or with a group you belong to. You see only the
  documents you may read: a document you may not read looks exactly like one that does not exist.
- **Sign out** in the header ends the session. After 5 wrong passwords the account is locked for 5 minutes.
- On some installations registration is closed; then ask an administrator for an account.

## Rate an answer

The web app has no rating buttons yet. Ratings ("up" or "down" with a reason) can be sent through the API
(`POST /api/conversations/{id}/turns/{turn}/feedback`, [spec 13 §4](../spec/13-observability.md#4-cost-budgets-and-feedback)),
and the team reads them to find wrong answers.

## When something goes wrong

| Message | What it means | What to do |
|---|---|---|
| "The index is not ready yet: the books are still being imported." | The service has just started. | Try again in a minute. |
| "The service is answering other questions right now." | Too many questions at the same moment. | Try again in a few seconds. |
| "… daily budget of … USD is spent …" | The daily spending limit of the service, or your own, is reached. | The message says when questions are answered again (the next UTC day). |
| "The answer took too long." | The answer hit its time limit. | Try again or ask a simpler question. |
| "The AI model cannot be reached right now." | The AI provider does not answer. | Try again later. |
| "This chapter is not in the library, or you have no access to it." | The document was removed, or it is not shared with you. | Sign in, or ask an administrator. |
| "You cannot read any document yet." | No document is shared with you. | Sign in, or ask an administrator for access. |

---

**See also:** [Product owner guide](product-owner.md) · [Administrator guide](administrator.md) ·
[Spec 10 Web app](../spec/10-web-app.md) · [Handbook](README.md) · [Docs hub](../README.md)
