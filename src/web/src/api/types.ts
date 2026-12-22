// The API contract the web app uses (spec 09 §4, spec 10 §3), camelCase JSON. Written by hand from the C# records in
// src/DocSearch.Api/Modules (ADR-0011: the API is small and changes in parallel iterations; the SSE event data is
// not in the OpenAPI document anyway). A change of a record is a change here, checked by the typecheck of the tests.

export type Method = "agent" | "rag";
export type Language = "en" | "ru" | "sv";

/** Body of POST /api/ask (AskRequest). */
export interface AskRequest {
  question: string;
  method?: Method;
  books?: string[];
  language?: Language;
  conversationId?: string;
}

/** AskAnswer: the answer, also the data of the `answer` event. */
export interface AskAnswer {
  answerable: boolean;
  text: string;
  language: string;
  failed: boolean;
}

/** AskChapter. */
export interface ChapterRef {
  id: string;
  number: number;
  title: string;
}

/** AskCitation: a valid cited paragraph, resolved. */
export interface Citation {
  id: string;
  book: string;
  edition: string;
  bookTitle: string;
  chapter: ChapterRef;
  start: number;
  end: number;
  text: string;
}

/** AskTiming. */
export interface Timing {
  stage: string;
  ms: number;
}

// Event data of the stream (Accept: text/event-stream), spec 09 §4.

export interface StartedEvent {
  question: string;
  language: string;
  method: string;
  conversationId: string;
  turnId: string;
}

export interface RewriteEvent {
  standaloneQuestion: string | null;
}

export interface ModelEvent {
  step: number;
  kind: "tools" | "answer";
  ms: number;
  inputTokens: number;
  outputTokens: number;
  text: string | null;
}

export interface SearchEvent {
  step: number;
  query: string | null;
  book: string | null;
  passages: string[];
  tokens: number;
  ms: number;
  error: string | null;
}

export interface ReadEvent {
  step: number;
  id: string | null;
  n: number | null;
  passages: string[];
  tokens: number;
  ms: number;
  error: string | null;
}

export interface CitationsEvent {
  citations: Citation[];
  invalidCitations: string[];
  uncited: boolean;
  misquotes: string[];
}

export interface UsageEvent {
  modelCalls: number;
  inputTokens: number;
  outputTokens: number;
  cachedInputTokens: number;
  costUsd: number | null;
  timings: Timing[];
  totalMs: number;
  problems: string[] | null;
}

export interface ErrorEvent {
  code: string;
  message: string;
}

/** One event of the answer stream, typed by its SSE event name. */
export type AskEvent =
  | { type: "started"; data: StartedEvent }
  | { type: "rewrite"; data: RewriteEvent }
  | { type: "model"; data: ModelEvent }
  | { type: "search"; data: SearchEvent }
  | { type: "read"; data: ReadEvent }
  | { type: "answer"; data: AskAnswer }
  | { type: "citations"; data: CitationsEvent }
  | { type: "usage"; data: UsageEvent }
  | { type: "done"; data: Record<string, never> }
  | { type: "error"; data: ErrorEvent };

export type AskEventType = AskEvent["type"];

// Conversations (spec 09 §4).

export interface ConversationListItem {
  id: string;
  title: string;
  turns: number;
  updatedAt: string;
}

export interface ConversationTurn {
  id: string;
  seq: number;
  question: string;
  standaloneQuestion: string | null;
  language: string;
  method: string;
  answer: { answerable: boolean; text: string };
  citations: Citation[];
  usage: { inputTokens: number; outputTokens: number; costUsd: number | null };
  createdAt: string;
}

export interface Conversation {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
  turns: ConversationTurn[];
}

// Library (spec 10 §3): GET /api/books and GET /api/chapters/{id}.

export interface LibraryChapterSummary {
  id: string;
  number: number;
  title: string;
  paragraphs: number;
}

export interface LibraryBook {
  book: string;
  edition: string;
  language: string;
  title: string;
  author: string | null;
  translator: string | null;
  version: number;
  paragraphs: number;
  chapters: LibraryChapterSummary[];
}

export interface ChapterParagraph {
  id: string;
  kind: "prose" | "verse";
  start: number;
  end: number;
  text: string;
}

export interface ChapterLink {
  id: string;
  number: number;
  title: string;
}

export interface Chapter {
  id: string;
  book: string;
  edition: string;
  language: string;
  bookTitle: string;
  number: number;
  title: string;
  paragraphs: ChapterParagraph[];
  previous: ChapterLink | null;
  next: ChapterLink | null;
}

// Users and access (I18, spec 12): records of DocSearch.Api.Modules.Auth. The session is an HttpOnly cookie
// (`ds_auth`) that the browser sends with every same-origin request; the app never sees it.

/** CurrentUser: GET /api/auth/me, and the answer of login and register. Anonymous: `authenticated: false`. */
export interface CurrentUser {
  authenticated: boolean;
  email: string | null;
  /** Role names, e.g. `["admin"]`. */
  roles: string[];
  /** Names of the user's groups (documents are shared with groups). */
  groups: string[];
}

/** LoginRequest: body of POST /api/auth/login. */
export interface LoginRequest {
  email: string;
  password: string;
}

/** RegisterRequest: body of POST /api/auth/register (password of 8–128 characters, no composition rules). */
export interface RegisterRequest {
  email: string;
  password: string;
}

/** RFC 9457 Problem Details with the API's `code` extension. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  code?: string;
  errors?: Record<string, string[]>;
}
