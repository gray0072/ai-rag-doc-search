import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { aUser, someBooks } from "@/test/fixtures";
import { json, mockApi } from "@/test/mockApi";
import { first, renderApp } from "@/test/renderApp";

// The app header comes first (jsdom counts the <header> of a library card as a banner too).
const header = () => first(screen.getAllByRole("banner"));

describe("AppLayout header", () => {
  it("offers a visitor to sign in and come back", async () => {
    mockApi({ "GET /api/books": json(someBooks()) });
    renderApp("/library");

    const link = await within(header()).findByRole("link", { name: "Sign in" });
    expect(link).toHaveAttribute("href", "/sign-in?next=%2Flibrary");
    expect(within(header()).queryByRole("button", { name: "Sign out" })).not.toBeInTheDocument();
  });

  it("shows the signed-in user with an admin badge", async () => {
    mockApi({
      "GET /api/auth/me": json(aUser({ roles: ["admin"], groups: ["editors"] })),
      "GET /api/books": json(someBooks()),
    });
    renderApp("/library");

    expect(await within(header()).findByText("reader@example.com")).toBeInTheDocument();
    expect(within(header()).getByText("admin")).toBeInTheDocument();
    expect(within(header()).getByRole("button", { name: "Sign out" })).toBeInTheDocument();
    expect(within(header()).queryByRole("link", { name: "Sign in" })).not.toBeInTheDocument();
  });

  it("signs out, goes to a new chat and offers to sign in again", async () => {
    const api = mockApi({
      "GET /api/auth/me": json(aUser()),
      "GET /api/books": json(someBooks()),
      "GET /api/conversations": json([]),
      "POST /api/auth/logout": new Response(null, { status: 204 }),
    });
    const { user, router } = renderApp("/library");

    await user.click(await within(header()).findByRole("button", { name: "Sign out" }));

    expect(await within(header()).findByRole("link", { name: "Sign in" })).toBeInTheDocument();
    expect(within(header()).queryByText("reader@example.com")).not.toBeInTheDocument();
    expect(router.state.location.pathname).toBe("/");
    expect(api.requests.some((r) => r.method === "POST" && r.url.endsWith("/logout"))).toBe(true);
    await waitFor(() => {
      expect(screen.getByRole("heading", { name: "Ask the books" })).toBeInTheDocument();
    });
  });
});
