import { ApiError, readProblem } from "@/api/client";
import type { AskEvent, AskEventType, AskRequest } from "@/api/types";
import { readServerSentEvents } from "./sse";

const eventTypes = new Set<AskEventType>([
  "started",
  "rewrite",
  "model",
  "search",
  "read",
  "answer",
  "citations",
  "usage",
  "done",
  "error",
]);

/**
 * POST /api/ask with `Accept: text/event-stream` and yields the typed events as they arrive (spec 09 §4).
 * `EventSource` cannot send a POST body, so this reads the `fetch` body with the SSE parser. Errors checked before
 * the stream starts (validation, 404, 429, 503) come back as Problem Details and are thrown as {@link ApiError};
 * a failure after the start is an `error` event. Unknown event names are skipped (the API may add events).
 */
export async function* askStream(
  request: AskRequest,
  signal?: AbortSignal,
): AsyncGenerator<AskEvent> {
  const response = await fetch("/api/ask", {
    method: "POST",
    headers: { "Content-Type": "application/json", Accept: "text/event-stream" },
    body: JSON.stringify(request),
    signal,
  });
  if (!response.ok) {
    throw await readProblem(response);
  }
  if (!response.body || !response.headers.get("Content-Type")?.startsWith("text/event-stream")) {
    throw new ApiError({ status: response.status, title: "The answer was not a stream." });
  }

  for await (const message of readServerSentEvents(response.body)) {
    if (!eventTypes.has(message.event as AskEventType)) {
      continue;
    }
    yield { type: message.event, data: JSON.parse(message.data) as unknown } as AskEvent;
  }
}
