// A stub of the DocSearch API for the Playwright smoke test and offline screenshots (I16, spec 10 §8). It serves
// responses recorded from the real service (e2e/stub-api/data, written by `npm run stub-api:record`) and needs nothing else: no .NET,
// database or models.
//
//   node e2e/stub-api/server.mjs [port]      (default 4190)
//
// GET  /health, /api/books, /api/chapters/{id}, /api/conversations, /api/conversations/{id}
// POST /api/ask                         SSE (Accept: text/event-stream): the recorded events, one every 150 ms
// DELETE /api/conversations/{id}
// A conversation exists after its question was asked (in memory, per process).
import { readFileSync, existsSync } from "node:fs";
import { createServer } from "node:http";
import path from "node:path";

const port = Number(process.argv[2] ?? 4190);
const dataDir = path.join(import.meta.dirname, "data");
const eventDelayMs = Number(process.env.STUB_EVENT_DELAY_MS ?? 150);

const readJson = (name) => JSON.parse(readFileSync(path.join(dataDir, name), "utf8"));

const books = readJson("books.json");
/** Recorded answers: one SSE stream per question; the first is the answer to any other question. */
const answers = readJson("answers.json").map((answer) => ({
  ...answer,
  events: parseEvents(readFileSync(path.join(dataDir, answer.file), "utf8")),
}));
/** id → { id, title, turns, updatedAt, conversation } */
const conversations = new Map();

function parseEvents(text) {
  return text
    .replace(/\r\n/g, "\n")
    .split("\n\n")
    .map((block) => block.trim())
    .filter((block) => block !== "")
    .map((block) => {
      const event = /^event: (.*)$/m.exec(block)?.[1] ?? "message";
      const data = /^data: (.*)$/m.exec(block)?.[1] ?? "{}";
      return { event, data };
    });
}

function send(response, status, body, contentType = "application/json") {
  response.writeHead(status, { "Content-Type": `${contentType}; charset=utf-8` });
  response.end(typeof body === "string" ? body : JSON.stringify(body));
}

function problem(response, status, code, title) {
  send(response, status, { status, title, code }, "application/problem+json");
}

async function readBody(request) {
  const chunks = [];
  for await (const chunk of request) chunks.push(chunk);
  return Buffer.concat(chunks).toString("utf8");
}

const delay = (ms) => new Promise((resolve) => setTimeout(resolve, ms));

async function ask(request, response) {
  let body;
  try {
    body = JSON.parse(await readBody(request));
  } catch {
    return problem(response, 400, "invalidJson", "The body is not JSON.");
  }
  const question = typeof body.question === "string" ? body.question.trim() : "";
  if (question === "") {
    return problem(response, 400, "questionRequired", "The question is required.");
  }
  if (body.conversationId && !conversations.has(body.conversationId)) {
    return problem(response, 404, "conversationNotFound", "The conversation was not found.");
  }
  const answer = answers.find((a) => a.question === question) ?? answers[0];
  if (!(request.headers.accept ?? "").includes("text/event-stream")) {
    return problem(response, 406, "streamOnly", "The stub answers only with a stream.");
  }

  // A follow-up stays in its conversation; a new question gets the recorded conversation id.
  const started = JSON.parse(answer.events[0].data);
  const conversationId = body.conversationId ?? started.conversationId;
  response.writeHead(200, {
    "Content-Type": "text/event-stream; charset=utf-8",
    "Cache-Control": "no-cache",
  });
  for (const { event, data } of answer.events) {
    let payload = data;
    if (event === "started") {
      payload = JSON.stringify({ ...started, question, conversationId });
    }
    if (event === "answer") {
      const existing = conversations.get(conversationId);
      conversations.set(conversationId, {
        id: conversationId,
        title: existing?.title ?? question.slice(0, 80),
        turns: (existing?.turns ?? 0) + 1,
        updatedAt: new Date().toISOString(),
        conversation: answer.conversation ? readJson(answer.conversation) : null,
      });
    }
    response.write(`event: ${event}\ndata: ${payload}\n\n`);
    await delay(eventDelayMs);
  }
  response.end();
}

const server = createServer((request, response) => {
  const url = new URL(request.url ?? "/", "http://localhost");
  const pathname = decodeURIComponent(url.pathname);
  const route = `${request.method} ${pathname}`;

  if (route === "GET /health") return send(response, 200, "Healthy", "text/plain");
  if (route === "GET /api/books") return send(response, 200, books);
  if (request.method === "GET" && pathname.startsWith("/api/chapters/")) {
    const id = pathname.slice("/api/chapters/".length);
    const file = path.join(dataDir, "chapters", `${id.replaceAll("/", "_")}.json`);
    return existsSync(file) && /^[a-z0-9-]+\/[a-z]{2}\/c\d+$/.test(id)
      ? send(response, 200, readFileSync(file, "utf8"))
      : problem(response, 404, "chapterNotFound", "The chapter was not found.");
  }
  if (route === "GET /api/conversations") {
    const list = [...conversations.values()]
      .sort((a, b) => b.updatedAt.localeCompare(a.updatedAt))
      .map(({ id, title, turns, updatedAt }) => ({ id, title, turns, updatedAt }));
    return send(response, 200, list);
  }
  if (pathname.startsWith("/api/conversations/")) {
    const id = pathname.slice("/api/conversations/".length);
    const item = conversations.get(id);
    if (!item)
      return problem(response, 404, "conversationNotFound", "The conversation was not found.");
    if (request.method === "DELETE") {
      conversations.delete(id);
      response.writeHead(204).end();
      return;
    }
    if (request.method === "GET" && item.conversation) {
      return send(response, 200, { ...item.conversation, id, title: item.title });
    }
  }
  if (route === "POST /api/ask") {
    ask(request, response).catch((error) => {
      console.error(error);
      response.destroy();
    });
    return;
  }
  problem(response, 404, "notFound", `No stub for ${route}.`);
});

server.listen(port, "127.0.0.1", () => {
  console.log(`DocSearch stub API on http://127.0.0.1:${String(port)}`);
});
