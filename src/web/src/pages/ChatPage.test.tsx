import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { aChapter, aConversation, agentEvents, conversationId } from "@/test/fixtures";
import { controlledSse, json, mockApi, problem, sseResponse } from "@/test/mockApi";
import { first, renderApp } from "@/test/renderApp";

describe("ChatPage", () => {
  it("streams the steps, then the answer, and opens a citation in the reading pane", async () => {
    const stream = controlledSse();
    const api = mockApi({
      "GET /api/conversations": json([]),
      "POST /api/ask": stream.answer,
      "GET /api/chapters/oz/en/c06": json(aChapter()),
    });
    const { user, router } = renderApp("/");

    await user.type(screen.getByRole("textbox", { name: "Question" }), "Why did the axe cut him?");
    await user.click(screen.getByRole("button", { name: "Ask" }));

    const events = agentEvents();
    stream.send(...events.slice(0, 3));
    expect(await screen.findByText(/Tin Woodman axe enchanted/)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: "Stop" })).toBeInTheDocument();

    stream.send(...events.slice(3));
    stream.close();
    const article = await screen.findByRole("article", { name: "Why did the axe cut him?" });
    await within(article).findByRole("region", { name: "Sources" });
    // The stored conversation gets its URL.
    await waitFor(() => {
      expect(router.state.location.pathname).toBe(`/c/${conversationId}`);
    });

    await user.click(first(within(article).getAllByRole("button", { name: /^Source 1:/ })));
    const pane = await screen.findByRole("complementary", { name: "Reading pane" });
    const highlighted = await within(pane).findByText(
      /Thereupon the Wicked Witch enchanted my axe/,
    );
    expect(highlighted).toHaveAttribute("data-highlighted", "true");
    expect(within(pane).getByRole("heading", { name: "The Cowardly Lion" })).toBeInTheDocument();
    expect(api.unmatched).toEqual([]);
  });

  it("asks a follow-up in the open conversation", async () => {
    const api = mockApi({
      "GET /api/conversations": json([
        {
          id: conversationId,
          title: "Why did the axe cut him?",
          turns: 1,
          updatedAt: "2026-12-22T10:01:00Z",
        },
      ]),
      [`GET /api/conversations/${conversationId}`]: json(aConversation()),
      "POST /api/ask": () => sseResponse(agentEvents()),
    });
    const { user } = renderApp(`/c/${conversationId}`);

    expect(
      await screen.findByRole("article", { name: "Why did the axe cut him?" }),
    ).toBeInTheDocument();
    await user.type(
      screen.getByRole("textbox", { name: "Question" }),
      "And who mended him?{Enter}",
    );

    await waitFor(() => {
      expect(api.requests.some((r) => r.method === "POST")).toBe(true);
    });
    const ask = api.requests.find((r) => r.method === "POST");
    expect(await ask?.json()).toMatchObject({
      question: "And who mended him?",
      conversationId,
      method: "agent",
    });
  });

  it("shows the problem of a refused request", async () => {
    mockApi({
      "GET /api/conversations": json([]),
      "POST /api/ask": problem(503, "indexNotReady"),
    });
    const { user } = renderApp("/");

    await user.type(screen.getByRole("textbox", { name: "Question" }), "Who is Toto?{Enter}");

    expect(await screen.findByRole("alert")).toHaveTextContent("The index is not ready yet");
  });

  it("sends the chosen method and language", async () => {
    const api = mockApi({
      "GET /api/conversations": json([]),
      "POST /api/ask": () => sseResponse(agentEvents()),
    });
    const { user } = renderApp("/");

    await user.selectOptions(screen.getByRole("combobox", { name: "Method" }), "rag");
    await user.selectOptions(screen.getByRole("combobox", { name: "Language" }), "ru");
    await user.type(screen.getByRole("textbox", { name: "Question" }), "Кто такой Тото?{Enter}");

    await waitFor(() => {
      expect(api.requests.some((r) => r.method === "POST")).toBe(true);
    });
    expect(await api.requests.find((r) => r.method === "POST")?.json()).toEqual({
      question: "Кто такой Тото?",
      method: "rag",
      language: "ru",
    });
  });

  it("deletes a conversation from the list", async () => {
    let deleted = false;
    mockApi({
      "GET /api/conversations": () =>
        json(
          deleted
            ? []
            : [
                {
                  id: conversationId,
                  title: "Why did the axe cut him?",
                  turns: 1,
                  updatedAt: "2026-12-22T10:01:00Z",
                },
              ],
        ),
      [`DELETE /api/conversations/${conversationId}`]: () => {
        deleted = true;
        return new Response(null, { status: 204 });
      },
    });
    const { user } = renderApp("/");

    await user.click(
      await screen.findByRole("button", { name: "Delete conversation: Why did the axe cut him?" }),
    );

    expect(await screen.findByText("No conversations yet.")).toBeInTheDocument();
  });
});
