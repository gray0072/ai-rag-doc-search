import type {
  AskAnswer,
  AskEvent,
  Citation,
  ConversationTurn,
  ErrorEvent,
  ModelEvent,
  ReadEvent,
  SearchEvent,
  UsageEvent,
} from "@/api/types";

/** A step the agent (or RAG's one retrieval) took, as the stream reported it. */
export type TurnStep =
  | ({ type: "model" } & ModelEvent)
  | ({ type: "search" } & SearchEvent)
  | ({ type: "read" } & ReadEvent);

export type TurnStatus = "streaming" | "done" | "error" | "cancelled";

/** One question and its answer in the chat: built from the stream's events or from a stored turn. */
export interface TurnView {
  /** Stable key: a local key for a turn asked here, the turn id for a stored turn. */
  key: string;
  question: string;
  method: string | null;
  language: string | null;
  standaloneQuestion: string | null;
  status: TurnStatus;
  steps: TurnStep[];
  answer: AskAnswer | null;
  citations: Citation[];
  invalidCitations: string[];
  uncited: boolean;
  misquotes: string[];
  usage: Partial<UsageEvent> | null;
  error: ErrorEvent | null;
}

/** A turn that was just asked: no events yet. */
export function newTurn(key: string, question: string): TurnView {
  return {
    key,
    question,
    method: null,
    language: null,
    standaloneQuestion: null,
    status: "streaming",
    steps: [],
    answer: null,
    citations: [],
    invalidCitations: [],
    uncited: false,
    misquotes: [],
    usage: null,
    error: null,
  };
}

/** Applies one event of the stream to the turn (pure: returns a new turn). */
export function applyEvent(turn: TurnView, event: AskEvent): TurnView {
  switch (event.type) {
    case "started":
      return { ...turn, method: event.data.method, language: event.data.language };
    case "rewrite":
      return { ...turn, standaloneQuestion: event.data.standaloneQuestion };
    case "model":
      return { ...turn, steps: [...turn.steps, { type: "model", ...event.data }] };
    case "search":
      return { ...turn, steps: [...turn.steps, { type: "search", ...event.data }] };
    case "read":
      return { ...turn, steps: [...turn.steps, { type: "read", ...event.data }] };
    case "answer":
      return { ...turn, answer: event.data };
    case "citations":
      return { ...turn, ...event.data };
    case "usage":
      return { ...turn, usage: event.data };
    case "done":
      return { ...turn, status: "done" };
    case "error":
      return { ...turn, status: "error", error: event.data };
  }
}

/** A stored turn of a conversation (GET /api/conversations/{id}): no steps, the usage without timings. */
export function turnFromStored(stored: ConversationTurn): TurnView {
  return {
    key: stored.id,
    question: stored.question,
    method: stored.method,
    language: stored.language,
    standaloneQuestion: stored.standaloneQuestion,
    status: "done",
    steps: [],
    answer: {
      answerable: stored.answer.answerable,
      text: stored.answer.text,
      language: stored.language,
      failed: false,
    },
    citations: stored.citations,
    invalidCitations: [],
    uncited: false,
    misquotes: [],
    usage: {
      inputTokens: stored.usage.inputTokens,
      outputTokens: stored.usage.outputTokens,
      costUsd: stored.usage.costUsd,
    },
    error: null,
  };
}
