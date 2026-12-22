// Records the responses the stub API serves (e2e/stub-api/data) from a running service: the books, four answers as
// SSE (golden dev questions in en, ru, sv and a refusal: cache hits, $0), their stored conversations and the chapters
// they cite (plus the second chapter of each book). The conversations it creates are deleted at the end.
//
//   npm run stub-api:record -- [base url]      (default http://127.0.0.1:5190, the API itself)
import { mkdirSync, writeFileSync } from "node:fs";
import path from "node:path";

const base = process.argv[2] ?? "http://127.0.0.1:5190";
const dataDir = path.join(import.meta.dirname, "data");
mkdirSync(path.join(dataDir, "chapters"), { recursive: true });
mkdirSync(path.join(dataDir, "answers"), { recursive: true });

const questions = [
  {
    name: "en-multi-hop",
    question: "Who threw the Tin Woodman onto the rocks, and who mended him afterwards?",
    language: "en",
  },
  {
    name: "ru-multi-hop",
    question: "Кто получил Змеиное слово для Маугли и почему Балу не мог сделать это сам?",
    language: "ru",
  },
  {
    name: "sv-multi-hop",
    question:
      "Vilken jurymedlem slutade med att skriva med ett finger istället för en penna, och varför?",
    language: "sv",
  },
  { name: "en-refusal", question: "What was Dorothy's surname?", language: "en" },
];

const books = await (await fetch(`${base}/api/books`)).json();
writeFileSync(path.join(dataDir, "books.json"), JSON.stringify(books, null, 2) + "\n");

const chapterIds = new Set(books.map((b) => b.chapters[1].id));
const answers = [];
const created = [];
for (const q of questions) {
  const response = await fetch(`${base}/api/ask`, {
    method: "POST",
    headers: { "Content-Type": "application/json", Accept: "text/event-stream" },
    body: JSON.stringify({ question: q.question, language: q.language }),
  });
  const text = await response.text();
  const file = `answers/${q.name}.sse`;
  writeFileSync(path.join(dataDir, file), text.replace(/\r\n/g, "\n"));
  const started = JSON.parse(/event: started\ndata: (.*)/.exec(text)[1]);
  created.push(started.conversationId);
  const citations = /event: citations\ndata: (.*)/.exec(text);
  if (citations) {
    for (const c of JSON.parse(citations[1]).citations) chapterIds.add(c.chapter.id);
  }
  const conversation = await (
    await fetch(`${base}/api/conversations/${started.conversationId}`)
  ).json();
  const conversationFile = `answers/${q.name}.conversation.json`;
  writeFileSync(path.join(dataDir, conversationFile), JSON.stringify(conversation, null, 2) + "\n");
  answers.push({ question: q.question, file, conversation: conversationFile });
  console.log(q.name, text.length, "bytes");
}
writeFileSync(path.join(dataDir, "answers.json"), JSON.stringify(answers, null, 2) + "\n");

for (const id of chapterIds) {
  const chapter = await (await fetch(`${base}/api/chapters/${id}`)).json();
  writeFileSync(
    path.join(dataDir, "chapters", `${id.replaceAll("/", "_")}.json`),
    JSON.stringify(chapter, null, 2) + "\n",
  );
  console.log("chapter", id);
}

for (const id of created) {
  await fetch(`${base}/api/conversations/${id}`, { method: "DELETE" });
}
console.log("deleted", created.length, "conversations");
