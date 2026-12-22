import { expect, test } from "@playwright/test";

// Smoke test of the built app against the stub API (e2e/stub-api: responses recorded from the real service). It checks
// the paths a user takes: ask, watch the steps, open a source in the reading pane, ask a follow-up, read the library.

const question = "Who threw the Tin Woodman onto the rocks, and who mended him afterwards?";

test("asks a question, streams the steps and opens a source in the reading pane", async ({
  page,
}) => {
  await page.goto("/");
  await expect(page.getByRole("heading", { name: "Ask the books" })).toBeVisible();

  await page.getByRole("textbox", { name: "Question" }).fill(question);
  await page.getByRole("button", { name: "Ask", exact: true }).click();

  const turn = page.getByRole("article", { name: question });
  // The steps show while the answer is being worked on (the stub sends an event every 150 ms).
  await expect(turn.getByRole("list", { name: "Steps" })).toContainText(
    "Tin Woodman thrown onto rocks mended",
  );
  await expect(turn.getByRole("region", { name: "Sources" })).toBeVisible();
  await expect(turn.getByText(/The Winged Monkeys seized the Tin Woodman/)).toBeVisible();
  await expect(page).toHaveURL(/\/c\/[0-9a-f-]{36}$/);

  await turn
    .getByRole("button", { name: /^Source 1:/ })
    .first()
    .click();
  const pane = page.getByRole("complementary", { name: "Reading pane" });
  await expect(
    pane.getByRole("heading", { name: "Chapter XII. The Search for the Wicked Witch" }),
  ).toBeVisible();
  await expect(pane.locator('[data-highlighted="true"]')).toContainText(
    "Some of the Monkeys seized the Tin Woodman",
  );

  // The conversation is in the list, and a follow-up stays in it.
  await expect(page.getByRole("navigation", { name: "Conversations" })).toContainText(question);
  await page.getByRole("textbox", { name: "Question" }).fill("And who carried him back?");
  await page.getByRole("button", { name: "Ask", exact: true }).click();
  await expect(page.getByRole("article")).toHaveCount(2);
});

test("shows a refusal", async ({ page }) => {
  await page.goto("/");
  await page.getByRole("button", { name: /What was Dorothy's surname\?/ }).click();

  await expect(page.getByRole("note")).toContainText("The books do not answer this question.");
});

test("browses the library and reads a chapter", async ({ page }) => {
  await page.goto("/library");

  const oz = page.getByRole("article", { name: "The Wonderful Wizard of Oz" });
  await expect(oz).toContainText("L. Frank Baum");
  await oz.getByRole("link", { name: "Chapter I. The Cyclone" }).click();

  await expect(page).toHaveURL(/\/read\/oz\/en\/c02$/);
  await expect(page.getByRole("heading", { name: "Chapter I. The Cyclone" })).toBeVisible();
  await expect(page.getByRole("button", { name: "Previous chapter" }).first()).toBeEnabled();
});
