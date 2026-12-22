import { describe, expect, it } from "vitest";
import { aConversation, agentEvents, answerText } from "@/test/fixtures";
import { applyEvent, newTurn, turnFromStored } from "./turn";

describe("applyEvent", () => {
  it("folds a whole agent stream into a finished turn", () => {
    const turn = agentEvents().reduce(applyEvent, newTurn("local-1", "Why did the axe cut him?"));

    expect(turn.status).toBe("done");
    expect(turn.method).toBe("agent");
    expect(turn.language).toBe("en");
    expect(turn.steps.map((s) => s.type)).toEqual(["model", "search", "read", "model"]);
    expect(turn.answer?.text).toBe(answerText);
    expect(turn.citations.map((c) => c.id)).toEqual(["oz/en/c06/p012", "oz/en/c06/p011"]);
    expect(turn.usage?.totalMs).toBe(3456.7);
    expect(turn.key).toBe("local-1");
  });

  it("keeps the turn streaming until done", () => {
    const events = agentEvents().slice(0, -1);
    const turn = events.reduce(applyEvent, newTurn("k", "q"));

    expect(turn.status).toBe("streaming");
  });

  it("records an error event and the rewrite of a follow-up", () => {
    let turn = newTurn("k", "How long was he?");
    turn = applyEvent(turn, {
      type: "rewrite",
      data: { standaloneQuestion: "How long was Kaa?" },
    });
    turn = applyEvent(turn, {
      type: "error",
      data: { code: "timeout", message: "The answer took too long." },
    });

    expect(turn.standaloneQuestion).toBe("How long was Kaa?");
    expect(turn.status).toBe("error");
    expect(turn.error?.code).toBe("timeout");
  });
});

describe("turnFromStored", () => {
  it("shows a stored turn as done, without steps", () => {
    const stored = aConversation().turns[0];
    if (!stored) throw new Error("fixture");

    const turn = turnFromStored(stored);

    expect(turn).toMatchObject({
      key: stored.id,
      status: "done",
      steps: [],
      answer: { answerable: true, text: answerText, failed: false },
      usage: { inputTokens: 3600, outputTokens: 130, costUsd: 0.0012 },
    });
  });
});
