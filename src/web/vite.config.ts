import fs from "node:fs";
import path from "node:path";
import tailwindcss from "@tailwindcss/vite";
import react from "@vitejs/plugin-react";
import { configDefaults, defineConfig } from "vitest/config";

// The browser calls the API on the app's own origin (/api), and Vite proxies it (ADR-0011): no CORS, and the SSE
// stream of POST /api/ask passes through as it is written. Aspire injects the API address through service discovery
// variables (WithReference(api)); API_URL overrides it (the Playwright smoke test points it at the stub API); without
// either, the API launch profile address is used. Plain HTTP: Node does not trust the ASP.NET Core dev certificate.
const apiUrl =
  process.env.API_URL ??
  process.env.API_HTTP ??
  process.env.services__api__http__0 ??
  process.env.API_HTTPS ??
  process.env.services__api__https__0 ??
  "http://127.0.0.1:5190";

// On Windows the working directory may have a lower-case drive letter (`d:\…`: the VS Code terminal, a process
// started by Aspire). Vite canonicalizes its root but not the alias, so modules imported through "@/…" could be served
// twice (two copies of React). The real path for both keeps one module graph (FilmSearch pitfall).
const webRoot = fs.realpathSync.native(import.meta.dirname);

const proxy = {
  "/api": {
    target: apiUrl,
    changeOrigin: true,
    secure: false,
  },
};

export default defineConfig({
  root: webRoot,
  plugins: [react(), tailwindcss()],
  resolve: {
    alias: {
      "@": path.join(webRoot, "src"),
    },
  },
  server: {
    // Aspire passes the port in PORT; the default is Vite's.
    port: process.env.PORT ? Number(process.env.PORT) : 5173,
    proxy,
  },
  // `vite preview` serves the production build with the same proxy (the Playwright smoke test).
  preview: {
    port: process.env.PORT ? Number(process.env.PORT) : 4173,
    proxy,
  },
  test: {
    environment: "jsdom",
    setupFiles: ["./src/test/setup.ts"],
    css: false,
    // Playwright tests (npm run e2e), not unit tests.
    exclude: [...configDefaults.exclude, "e2e/**"],
  },
});
