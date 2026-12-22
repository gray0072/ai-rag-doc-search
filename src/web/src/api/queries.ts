import { queryOptions } from "@tanstack/react-query";
import { apiFetch, idPath } from "./client";
import type { Chapter, Conversation, ConversationListItem, LibraryBook } from "./types";

// Query keys and fetchers of the read endpoints, shared by the pages and the tests.

export const booksQuery = queryOptions({
  queryKey: ["books"],
  queryFn: ({ signal }) => apiFetch<LibraryBook[]>("/api/books", { signal }),
  // The library changes only with an import.
  staleTime: 5 * 60_000,
});

export function chapterQuery(id: string) {
  return queryOptions({
    queryKey: ["chapter", id],
    queryFn: ({ signal }) => apiFetch<Chapter>(`/api/chapters/${idPath(id)}`, { signal }),
    staleTime: 5 * 60_000,
  });
}

export const conversationsQuery = queryOptions({
  queryKey: ["conversations"],
  queryFn: ({ signal }) => apiFetch<ConversationListItem[]>("/api/conversations", { signal }),
});

export function conversationQuery(id: string) {
  return queryOptions({
    queryKey: ["conversation", id],
    queryFn: ({ signal }) =>
      apiFetch<Conversation>(`/api/conversations/${encodeURIComponent(id)}`, { signal }),
    // A 404 is an answer, not a network hiccup.
    retry: false,
  });
}

export function deleteConversation(id: string): Promise<void> {
  return apiFetch<undefined>(`/api/conversations/${encodeURIComponent(id)}`, {
    method: "DELETE",
  });
}
