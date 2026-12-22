import type { RouteObject } from "react-router";
import { ChatPage } from "@/pages/ChatPage";
import { LibraryPage } from "@/pages/LibraryPage";
import { NotFoundPage } from "@/pages/NotFoundPage";
import { ReadPage } from "@/pages/ReadPage";
import { SignInPage } from "@/pages/SignInPage";
import { AppLayout } from "./AppLayout";

// Spec 10 §2: the chat (a new conversation or a stored one), the library, the reader of a chapter and the sign-in
// page (I18).
export const routes: RouteObject[] = [
  {
    element: <AppLayout />,
    children: [
      { index: true, element: <ChatPage /> },
      { path: "c/:conversationId", element: <ChatPage /> },
      { path: "library", element: <LibraryPage /> },
      // The chapter id has slashes: /read/oz/en/c02?p=oz/en/c02/p005
      { path: "read/*", element: <ReadPage /> },
      // ?next=<path to return to>, &mode=register for a new account.
      { path: "sign-in", element: <SignInPage /> },
      { path: "*", element: <NotFoundPage /> },
    ],
  },
];
