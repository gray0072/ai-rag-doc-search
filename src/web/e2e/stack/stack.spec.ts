import { expect, test } from "@playwright/test";

// Smoke test of the deployed stack (I21, spec 15 §5): what a user and an operator check after a deploy. The question
// is a golden dev question, so the offline API answers it from the CI cache (deploy/compose.smoke.yaml); against a
// live deployment it costs one answer (about $0.001) the first time.

const question = "Who threw the Tin Woodman onto the rocks, and who mended him afterwards?";

interface SearchResponse {
  hits: { book: string; reranked: boolean; paragraphIds: string[] }[];
  problems: string[] | null;
}

test("the API is healthy behind the proxy and the web app has its headers", async ({ request }) => {
  const health = await request.get("/health");
  expect(health.status()).toBe(200);
  expect(await health.text()).toBe("Healthy");

  const home = await request.get("/");
  expect(home.status()).toBe(200);
  expect(home.headers()["x-content-type-options"]).toBe("nosniff");
  expect(home.headers()["content-type"]).toContain("text/html");
});

test("searches the imported books", async ({ request }) => {
  const response = await request.post("/api/search", { data: { question, k: 5 } });
  expect(response.status()).toBe(200);

  const body = (await response.json()) as SearchResponse;
  expect(body.problems).toBeNull();
  expect(body.hits).toHaveLength(5);
  expect(body.hits[0]?.book).toBe("oz");
  expect(body.hits[0]?.reranked).toBe(true);
});

test("asks in the chat, streams the answer and opens a source in the reading pane", async ({
  page,
}) => {
  await page.goto("/");
  await expect(page.getByRole("heading", { name: "Ask the books" })).toBeVisible();

  await page.getByRole("textbox", { name: "Question" }).fill(question);
  await page.getByRole("button", { name: "Ask", exact: true }).click();

  const turn = page.getByRole("article", { name: question });
  await expect(turn.getByRole("region", { name: "Sources" })).toBeVisible();
  await expect(turn).toContainText("Tin Woodman");
  await expect(page).toHaveURL(/\/c\/[0-9a-f-]{36}$/);

  await turn
    .getByRole("button", { name: /^Source 1:/ })
    .first()
    .click();
  const pane = page.getByRole("complementary", { name: "Reading pane" });
  await expect(pane.locator('[data-highlighted="true"]')).toBeVisible();

  // The conversation is stored: a reload of its URL (a route of the app, served as index.html) shows it again.
  await page.reload();
  await expect(page.getByRole("article", { name: question })).toBeVisible();
  await expect(page.getByRole("navigation", { name: "Conversations" })).toContainText(question);
});

test("browses the library and opens a chapter by its URL", async ({ page }) => {
  await page.goto("/library");

  const oz = page.getByRole("article", { name: "The Wonderful Wizard of Oz" });
  await expect(oz).toContainText("L. Frank Baum");
  await expect(
    page.getByRole("article", { name: "Alice's Adventures in Wonderland" }),
  ).toBeVisible();
  await expect(page.getByRole("article", { name: "The Jungle Book" })).toBeVisible();

  await page.goto("/read/oz/en/c02");
  await expect(page.getByRole("heading", { name: "Chapter I. The Cyclone" })).toBeVisible();
});

test("signs in as the admin behind the proxy and reads an admin endpoint", async ({ page }) => {
  // The admin of deploy/compose.smoke.yaml (I18). The cookies are Secure: Chromium keeps them on 127.0.0.1 over HTTP,
  // and behind a domain over HTTPS.
  await page.goto("/sign-in");
  await page.getByLabel("Email").fill("smoke-admin@docsearch.test");
  await page.getByLabel("Password").fill("smoke-admin-password");
  await page.getByRole("button", { name: "Sign in" }).click();

  const header = page.getByRole("banner");
  await expect(header).toContainText("smoke-admin@docsearch.test");
  const documents = await page.request.get("/api/admin/documents");
  expect(documents.status()).toBe(200);

  await header.getByRole("button", { name: "Sign out" }).click();
  await expect(header.getByRole("link", { name: "Sign in" })).toBeVisible();
  expect((await page.request.get("/api/admin/documents")).status()).toBe(401);
});
