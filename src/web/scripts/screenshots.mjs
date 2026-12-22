// Screenshots of the web app for the documentation (I16; the README of I22 uses them). It drives a running app:
// the AppHost's web URL (real API, models from the AI cache) or the stub API (`npm run stub-api` and
// `API_URL=http://127.0.0.1:4190 npm run dev`).
//
//   BASE_URL=http://localhost:<web port> npm run screenshots [-- name…]
//
// BASE_URL defaults to http://localhost:5173 (`npm run dev`). OUT_DIR defaults to docs/images/screenshots of the
// repository. Names limit which files are written (e.g. `-- chat-answer library`); the whole flow still runs. The
// questions are dev questions of the golden set, so the real service answers them from the cache ($0). The
// conversations of a run belong to its own anonymous visitor (the ds_anon cookie) and are deleted at the end (I22).
import { mkdirSync } from "node:fs";
import path from "node:path";
import { chromium } from "@playwright/test";

const baseURL = process.env.BASE_URL ?? "http://localhost:5173";
const outDir = path.resolve(
  process.env.OUT_DIR ?? path.join(import.meta.dirname, "../../../docs/images/screenshots"),
);
const only = new Set(process.argv.slice(2));
const answerTimeout = 120_000;

mkdirSync(outDir, { recursive: true });
const browser = await chromium.launch();
const context = await browser.newContext({
  baseURL,
  viewport: { width: 1440, height: 900 },
  locale: "en-US",
  deviceScaleFactor: 1,
  colorScheme: "light",
});
const page = await context.newPage();

async function shot(name) {
  if (only.size > 0 && !only.has(name)) return;
  await page.waitForTimeout(300);
  await page.screenshot({ path: path.join(outDir, `${name}.png`) });
  console.log(`saved ${name}.png`);
}

/** Asks a question in a new conversation and waits for the answer (the usage line ends a finished turn). */
async function ask(question) {
  await page.goto("/");
  await page.getByRole("textbox", { name: "Question" }).fill(question);
  await page.getByRole("button", { name: "Ask", exact: true }).click();
  const turn = page.getByRole("article", { name: question });
  await turn.locator("footer").waitFor({ timeout: answerTimeout });
  return turn;
}

try {
  await page.goto("/");
  await page.getByRole("heading", { name: "Ask the books" }).waitFor();
  await shot("chat-empty");

  // A multi-hop answer with numbered sources; then its steps and the reading pane of the first source.
  const turn = await ask(
    "Who threw the Tin Woodman onto the rocks, and who mended him afterwards?",
  );
  await shot("chat-answer");
  await turn.getByText(/^\d+ steps?$/).click();
  await turn
    .getByRole("button", { name: /^Source 1:/ })
    .first()
    .click();
  await page.locator('[data-highlighted="true"]').waitFor();
  await shot("chat-reading-pane");

  // A question in Russian: the agent searches the English book and answers in Russian.
  await ask("Кто получил Змеиное слово для Маугли и почему Балу не мог сделать это сам?");
  await shot("chat-russian");

  // A question the book does not answer: a refusal, not a guess.
  await ask("What was Dorothy's surname?");
  await shot("chat-refusal");

  await page.goto("/library");
  await page.getByRole("article").first().waitFor();
  await shot("library");

  await page.goto("/read/oz/en/c14?p=oz/en/c14/p010");
  await page.locator('[data-highlighted="true"]').waitFor();
  await shot("reader");

  await page.goto("/sign-in");
  await page.getByLabel("Email").waitFor();
  await shot("sign-in");
} finally {
  await deleteConversations();
  await browser.close();
}

/** Deletes the conversations of this run's visitor, so the screenshots leave nothing in the service. */
async function deleteConversations() {
  const response = await context.request.get("/api/conversations");
  if (!response.ok()) return;
  const items = await response.json();
  for (const conversation of items) {
    await context.request.delete(`/api/conversations/${conversation.id}`);
  }
  console.log(`deleted ${items.length} conversation(s)`);
}
