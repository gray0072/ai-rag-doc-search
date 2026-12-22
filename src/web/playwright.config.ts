import { defineConfig, devices } from "@playwright/test";

// Smoke tests of the built app (I16): `vite preview` serves dist/ and proxies /api to the stub API
// (e2e/stub-api/server.mjs: recorded books, a chapter and a streamed answer). No .NET, database or models; runs in CI.
//   npm run build && npm run e2e
const webPort = 4173;
const stubPort = 4190;

export default defineConfig({
  testDir: "./e2e",
  // The smoke test of the Docker stack (I21) has its own config: playwright.stack.config.ts.
  testIgnore: "stack/**",
  timeout: 30_000,
  expect: { timeout: 10_000 },
  fullyParallel: true,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: process.env.CI ? [["list"], ["html", { open: "never" }]] : "list",
  use: {
    baseURL: `http://127.0.0.1:${String(webPort)}`,
    locale: "en-US",
    trace: "retain-on-failure",
  },
  projects: [{ name: "chromium", use: { ...devices["Desktop Chrome"] } }],
  webServer: [
    {
      command: `node e2e/stub-api/server.mjs ${String(stubPort)}`,
      url: `http://127.0.0.1:${String(stubPort)}/health`,
      reuseExistingServer: !process.env.CI,
    },
    {
      command: `npx vite preview --port ${String(webPort)} --strictPort --host 127.0.0.1`,
      url: `http://127.0.0.1:${String(webPort)}/`,
      reuseExistingServer: !process.env.CI,
      env: { API_URL: `http://127.0.0.1:${String(stubPort)}` },
    },
  ],
});
