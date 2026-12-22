import { defineConfig, devices } from "@playwright/test";

// Smoke test of the deployed stack (I21, spec 15 §5): the Docker images behind the edge proxy, PostgreSQL with the
// imported books, and the API answering from the CI cache offline (deploy/compose.smoke.yaml), so no model is called.
// No web server is started here: the stack must be running.
//   E2E_BASE_URL=http://127.0.0.1:8088 npm run e2e:stack
export default defineConfig({
  testDir: "./e2e/stack",
  timeout: 60_000,
  expect: { timeout: 20_000 },
  // One worker: the tests share one database and the conversation list.
  workers: 1,
  forbidOnly: !!process.env.CI,
  retries: 0,
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: process.env.E2E_BASE_URL ?? "http://127.0.0.1:8088",
    locale: "en-US",
    trace: "retain-on-failure",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
});
