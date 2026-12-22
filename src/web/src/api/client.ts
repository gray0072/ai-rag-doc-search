import type { ProblemDetails } from "./types";

/** A failed API call: the Problem Details of the response (or one made up for a body that is not one). */
export class ApiError extends Error {
  readonly problem: ProblemDetails;

  constructor(problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `API error ${String(problem.status ?? "")}`.trim());
    this.name = "ApiError";
    this.problem = problem;
  }

  get status(): number | undefined {
    return this.problem.status;
  }

  get code(): string | undefined {
    return this.problem.code;
  }
}

/** Reads the Problem Details of a failed response; an empty or non-JSON body becomes a problem with the status. */
export async function readProblem(response: Response): Promise<ApiError> {
  let problem: ProblemDetails = { status: response.status, title: response.statusText };
  try {
    const body: unknown = await response.json();
    if (typeof body === "object" && body !== null) {
      problem = { status: response.status, ...(body as ProblemDetails) };
    }
  } catch {
    // Not JSON: keep the status.
  }
  return new ApiError(problem);
}

/** Path segments of a corpus id (`oz/en/c02`) with each segment escaped: the API routes take the slashes as they are. */
export function idPath(id: string): string {
  return id.split("/").map(encodeURIComponent).join("/");
}

/** Calls the API on the app's own origin (the dev server or the proxy forwards /api) and reads its JSON answer. */
export async function apiFetch<T>(path: string, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  headers.set("Accept", "application/json");
  const response = await fetch(path, { ...init, headers });
  if (!response.ok) {
    throw await readProblem(response);
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return (await response.json()) as T;
}

/** POST a JSON body to the API and read the JSON answer (`undefined` for 204 No Content). */
export function apiPost<T>(path: string, body?: unknown, init?: RequestInit): Promise<T> {
  const headers = new Headers(init?.headers);
  if (body !== undefined) {
    headers.set("Content-Type", "application/json");
  }
  return apiFetch<T>(path, {
    ...init,
    method: "POST",
    headers,
    body: body === undefined ? undefined : JSON.stringify(body),
  });
}

/** A short, user-facing message for an error of the API or the network. */
export function errorMessage(error: unknown): string {
  if (error instanceof ApiError) {
    switch (error.code) {
      case "invalidCredentials":
        return "The email or password is incorrect.";
      case "lockedOut":
        return "Too many failed sign-ins. Try again in 5 minutes.";
      case "emailTaken":
        return "An account with this email already exists. Sign in instead.";
      case "registrationClosed":
        return "Registration is closed. Ask an administrator for an account.";
      case "noReadableDocuments":
        return "You cannot read any document yet. Sign in, or ask an administrator for access.";
      case "paragraphNotFound":
        return "This paragraph is not in the library, or you have no access to it.";
      case "indexNotReady":
        return "The index is not ready yet: the books are still being imported. Try again in a minute.";
      case "tooManyRequests":
        return "The service is answering other questions right now. Try again in a few seconds.";
      case "conversationNotFound":
        return "This conversation no longer exists.";
      case "chapterNotFound":
        // Also a chapter of a document the user may not read (I18): the API does not tell the two apart.
        return "This chapter is not in the library, or you have no access to it.";
      case "answerTimeout":
      case "timeout":
        return "The answer took too long. Try again or ask a simpler question.";
      case "embeddingUnavailable":
      case "answerModelUnavailable":
        return "The AI model cannot be reached right now. Try again later.";
      default:
        return error.message;
    }
  }
  if (error instanceof Error) {
    return error.message;
  }
  return "Something went wrong.";
}
