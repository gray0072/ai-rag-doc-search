import { describe, expect, it } from "vitest";
import { ApiError } from "@/api/client";
import type { AskEvent } from "@/api/types";
import { agentEvents } from "@/test/fixtures";
import { mockApi, problem, sseResponse } from "@/test/mockApi";
import { askStream } from "./askStream";

async function collect(stream: AsyncGenerator<AskEvent>): Promise<AskEvent[]> {
  const events: AskEvent[] = [];
  for await (const event of stream) {
    events.push(event);
  }
  return events;
}

describe("askStream", () => {
  it("posts the question for a stream and yields typed events", async () => {
    const api = mockApi({ "POST /api/ask": sseResponse(agentEvents()) });

    const events = await collect(
      askStream({ question: "Why did the axe cut him?", method: "agent", conversationId: "c1" }),
    );

    expect(events.map((e) => e.type)).toEqual(agentEvents().map((e) => e.type));
    const request = api.requests[0];
    expect(request?.headers.get("Accept")).toBe("text/event-stream");
    expect(await request?.json()).toEqual({
      question: "Why did the axe cut him?",
      method: "agent",
      conversationId: "c1",
    });
  });

  it("throws the Problem Details of an error before the stream", async () => {
    mockApi({ "POST /api/ask": problem(429, "tooManyRequests") });

    const error = await collect(askStream({ question: "q" })).catch((e: unknown) => e);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).code).toBe("tooManyRequests");
    expect((error as ApiError).status).toBe(429);
  });

  it("skips events it does not know", async () => {
    mockApi({
      "POST /api/ask": new Response("event: future\ndata: {}\n\nevent: done\ndata: {}\n\n", {
        headers: { "Content-Type": "text/event-stream" },
      }),
    });

    const events = await collect(askStream({ question: "q" }));

    expect(events).toEqual([{ type: "done", data: {} }]);
  });
});
