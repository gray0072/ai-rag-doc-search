import type {
  AskEvent,
  Chapter,
  Citation,
  Conversation,
  CurrentUser,
  LibraryBook,
} from "@/api/types";

// Test data in the shapes of the API (spec 09 §4, spec 10 §3), with text of the Oz edition.

export const conversationId = "0193f000-0000-7000-8000-0000000000c1";
export const turnId = "0193f000-0000-7000-8000-0000000000t1";

export function aCitation(overrides: Partial<Citation> = {}): Citation {
  return {
    id: "oz/en/c06/p012",
    book: "oz",
    edition: "oz/en",
    bookTitle: "The Wonderful Wizard of Oz",
    chapter: { id: "oz/en/c06", number: 6, title: "The Cowardly Lion" },
    start: 100,
    end: 200,
    text: "Thereupon the Wicked Witch enchanted my axe, and when I was chopping away at my best one day it slipped and cut off my left leg.",
    ...overrides,
  };
}

export function aSecondCitation(): Citation {
  return aCitation({
    id: "oz/en/c06/p011",
    start: 0,
    end: 99,
    text: "for she had promised the old woman I should not marry the pretty Munchkin girl.",
  });
}

export const answerText =
  "The Wicked Witch of the East enchanted his axe [oz/en/c06/p012], because she had promised an old woman he would not marry the Munchkin girl [oz/en/c06/p011; oz/en/c06/p012].";

/** The events of a streamed agent answer, in the order of spec 09 §4. */
export function agentEvents(): AskEvent[] {
  return [
    {
      type: "started",
      data: {
        question: "Why did the axe cut him?",
        language: "en",
        method: "agent",
        conversationId,
        turnId,
      },
    },
    {
      type: "model",
      data: { step: 1, kind: "tools", ms: 900, inputTokens: 1200, outputTokens: 40, text: null },
    },
    {
      type: "search",
      data: {
        step: 1,
        query: "Tin Woodman axe enchanted",
        book: "oz",
        passages: ["oz/en/c05#7", "oz/en/c06#3"],
        tokens: 600,
        ms: 812.3,
        error: null,
      },
    },
    {
      type: "read",
      data: {
        step: 2,
        id: "oz/en/c06/p010",
        n: 3,
        passages: ["read:oz/en/c06/p010..oz/en/c06/p013"],
        tokens: 300,
        ms: 2.1,
        error: null,
      },
    },
    {
      type: "model",
      data: { step: 3, kind: "answer", ms: 1100, inputTokens: 2400, outputTokens: 90, text: null },
    },
    {
      type: "answer",
      data: { answerable: true, text: answerText, language: "en", failed: false },
    },
    {
      type: "citations",
      data: {
        citations: [aCitation(), aSecondCitation()],
        invalidCitations: [],
        uncited: false,
        misquotes: [],
      },
    },
    {
      type: "usage",
      data: {
        modelCalls: 2,
        inputTokens: 3600,
        outputTokens: 130,
        cachedInputTokens: 0,
        costUsd: 0.0012,
        timings: [
          { stage: "model", ms: 2000 },
          { stage: "tools", ms: 814.4 },
        ],
        totalMs: 3456.7,
        problems: null,
      },
    },
    { type: "done", data: {} },
  ];
}

export function aChapter(overrides: Partial<Chapter> = {}): Chapter {
  return {
    id: "oz/en/c06",
    book: "oz",
    edition: "oz/en",
    language: "en",
    bookTitle: "The Wonderful Wizard of Oz",
    number: 6,
    title: "The Cowardly Lion",
    paragraphs: [
      {
        id: "oz/en/c06/p011",
        kind: "prose",
        start: 0,
        end: 99,
        text: "for she had promised the old woman I should not marry the pretty Munchkin girl.",
      },
      {
        id: "oz/en/c06/p012",
        kind: "prose",
        start: 100,
        end: 200,
        text: "Thereupon the Wicked Witch enchanted my axe, and when I was chopping away at my best one day it slipped and cut off my left leg.",
      },
      {
        id: "oz/en/c06/p013",
        kind: "verse",
        start: 201,
        end: 240,
        text: "A line of verse\nand another line",
      },
    ],
    previous: { id: "oz/en/c05", number: 5, title: "The Rescue of the Tin Woodman" },
    next: { id: "oz/en/c07", number: 7, title: "The Journey to the Great Oz" },
    ...overrides,
  };
}

export function someBooks(): LibraryBook[] {
  return [
    {
      book: "alice",
      edition: "alice/en",
      language: "en",
      title: "Alice's Adventures in Wonderland",
      author: "Lewis Carroll",
      translator: null,
      version: 1,
      paragraphs: 830,
      chapters: [
        { id: "alice/en/c01", number: 1, title: "Down the Rabbit-Hole", paragraphs: 30 },
        { id: "alice/en/c02", number: 2, title: "The Pool of Tears", paragraphs: 32 },
      ],
    },
    {
      book: "oz",
      edition: "oz/en",
      language: "en",
      title: "The Wonderful Wizard of Oz",
      author: "L. Frank Baum",
      translator: null,
      version: 2,
      paragraphs: 1100,
      chapters: [
        { id: "oz/en/c01", number: 1, title: "The Cyclone", paragraphs: 25 },
        { id: "oz/en/c06", number: 6, title: "The Cowardly Lion", paragraphs: 40 },
      ],
    },
  ];
}

export function aConversation(): Conversation {
  return {
    id: conversationId,
    title: "Why did the axe cut him?",
    createdAt: "2026-12-22T10:00:00Z",
    updatedAt: "2026-12-22T10:01:00Z",
    turns: [
      {
        id: turnId,
        seq: 1,
        question: "Why did the axe cut him?",
        standaloneQuestion: null,
        language: "en",
        method: "agent",
        answer: { answerable: true, text: answerText },
        citations: [aCitation(), aSecondCitation()],
        usage: { inputTokens: 3600, outputTokens: 130, costUsd: 0.0012 },
        createdAt: "2026-12-22T10:01:00Z",
      },
    ],
  };
}

/** `GET /api/auth/me` of a visitor who is not signed in (I18). */
export const anonymousMe: CurrentUser = {
  authenticated: false,
  email: null,
  roles: [],
  groups: [],
};

/** A signed-in user of `GET /api/auth/me`, login and register (I18). */
export function aUser(overrides: Partial<CurrentUser> = {}): CurrentUser {
  return { authenticated: true, email: "reader@example.com", roles: [], groups: [], ...overrides };
}
