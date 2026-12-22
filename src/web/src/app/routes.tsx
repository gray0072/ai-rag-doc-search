import type { RouteObject } from "react-router";
import { ChatPage } from "@/pages/ChatPage";
import { LibraryPage } from "@/pages/LibraryPage";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { ReadPage } from "@/pages/ReadPage";
import { AppLayout } from "./AppLayout";

// Spec 10 §2: the chat (a new conversation or a stored one), the library and the reader of a chapter.
export const routes: RouteObject[] = [
  {
    element: <AppLayout />,
    children: [
      { index: true, element: <ChatPage /> },
      { path: "c/:conversationId", element: <ChatPage /> },
      { path: "library", element: <LibraryPage /> },
      // The chapter id has slashes: /read/oz/en/c02?p=oz/en/c02/p005
      { path: "read/*", element: <ReadPage /> },
      { path: "*", element: <NotFoundPage /> },
    ],
  },
];
