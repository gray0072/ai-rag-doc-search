import { vi } from "vitest";
import type { AskEvent } from "@/api/types";
import { anonymousMe } from "./fixtures";

type Answer = Response | ((request: Request) => Response | Promise<Response>);

/** The encoding of one event, as the API writes it (`event:` line, one `data:` line, blank line). */
export function encodeEvent(event: AskEvent): string {
  return `event: ${event.type}\ndata: ${JSON.stringify(event.data)}\n\n`;
}

/** A complete `text/event-stream` response with the events. */
export function sseResponse(events: AskEvent[]): Response {
  return new Response(events.map(encodeEvent).join(""), {
    headers: { "Content-Type": "text/event-stream" },
  });
}

/**
 * A stream the test writes to step by step (`send`, `close`), to check the UI between events. Aborting the request
 * (the Stop button) ends the body with an AbortError, as a real fetch does.
 */
export function controlledSse() {
  const encoder = new TextEncoder();
  let controller: ReadableStreamDefaultController<Uint8Array> | undefined;
  const body = new ReadableStream<Uint8Array>({
    start(c) {
      controller = c;
    },
  });
  return {
    answer: (request: Request) => {
      request.signal.addEventListener("abort", () => {
        controller?.error(new DOMException("The operation was aborted.", "AbortError"));
      });
      return new Response(body, { headers: { "Content-Type": "text/event-stream" } });
    },
    send(...events: AskEvent[]) {
      for (const event of events) {
        controller?.enqueue(encoder.encode(encodeEvent(event)));
      }
    },
    close() {
      controller?.close();
    },
  };
}

export function json(body: unknown, status = 200): Response {
  return new Response(JSON.stringify(body), {
    status,
    headers: { "Content-Type": "application/json" },
  });
}

export function problem(status: number, code: string, title = "Problem"): Response {
  return new Response(JSON.stringify({ status, title, code }), {
    status,
    headers: { "Content-Type": "application/problem+json" },
  });
}

/** A validation problem (400) with messages per field, as ASP.NET Core writes it. */
export function validationProblem(errors: Record<string, string[]>): Response {
  return new Response(
    JSON.stringify({ status: 400, title: "One or more validation errors occurred.", errors }),
    { status: 400, headers: { "Content-Type": "application/problem+json" } },
  );
}

/**
 * Replaces `fetch` with a router of canned answers: `"GET /api/books"` → a response (or a function of the request).
 * Paths match exactly, without the query string. Unknown routes answer 404 and are recorded in `unmatched`.
 * `GET /api/auth/me` answers the anonymous visitor unless the routes say otherwise (the header asks on every page).
 */
export function mockApi(apiRoutes: Record<string, Answer>) {
  const routes: Record<string, Answer> = { "GET /api/auth/me": json(anonymousMe), ...apiRoutes };
  const requests: Request[] = [];
  const unmatched: string[] = [];
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const request =
      input instanceof Request
        ? input
        : new Request(new URL(input instanceof URL ? input.href : input, "http://localhost"), init);
    requests.push(request);
    const url = new URL(request.url);
    const key = `${request.method} ${decodeURIComponent(url.pathname)}`;
    const answer = routes[key];
    if (!answer) {
      unmatched.push(key);
      return problem(404, "notMocked", key);
    }
    return typeof answer === "function" ? await answer(request) : answer.clone();
  });
  vi.stubGlobal("fetch", fetchMock);
  return { requests, unmatched, fetchMock };
}
