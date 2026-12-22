import { screen, waitFor, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { aUser, someBooks } from "@/test/fixtures";
import { json, mockApi, problem, validationProblem } from "@/test/mockApi";
import { first, renderApp } from "@/test/renderApp";

// The app header comes first (jsdom counts the <header> of a library card as a banner too).
const header = () => first(screen.getAllByRole("banner"));

describe("SignInPage", () => {
  it("signs in, returns to the page it came from and reloads its data", async () => {
    const api = mockApi({
      "GET /api/books": json(someBooks()),
      "POST /api/auth/login": json(aUser()),
    });
    const { user, router } = renderApp("/library");
    await screen.findByRole("article", { name: "The Wonderful Wizard of Oz" });

    await user.click(await within(header()).findByRole("link", { name: "Sign in" }));
    expect(router.state.location.pathname).toBe("/sign-in");
    expect(router.state.location.search).toBe("?next=%2Flibrary");
    expect(screen.getByRole("heading", { name: "Sign in" })).toBeInTheDocument();

    await user.type(screen.getByLabelText("Email"), " reader@example.com ");
    await user.type(screen.getByLabelText("Password"), "correct-horse-battery");
    await user.click(screen.getByRole("button", { name: "Sign in" }));

    await waitFor(() => {
      expect(router.state.location.pathname).toBe("/library");
    });
    expect(await within(header()).findByText("reader@example.com")).toBeInTheDocument();
    expect(within(header()).getByRole("button", { name: "Sign out" })).toBeInTheDocument();
    const loginRequest = api.requests.find((r) => r.url.endsWith("/api/auth/login"));
    expect(loginRequest?.headers.get("Content-Type")).toBe("application/json");
    expect(await loginRequest?.json()).toEqual({
      email: "reader@example.com",
      password: "correct-horse-battery",
    });
    // What the user may read changed: the library is fetched again.
    await waitFor(() => {
      expect(api.requests.filter((r) => r.url.endsWith("/api/books"))).toHaveLength(2);
    });
  });

  it("shows the message of a wrong password and stays", async () => {
    mockApi({ "POST /api/auth/login": problem(401, "invalidCredentials") });
    const { user, router } = renderApp("/sign-in?next=%2Flibrary");

    await user.type(screen.getByLabelText("Email"), "reader@example.com");
    await user.type(screen.getByLabelText("Password"), "wrong-password");
    await user.click(screen.getByRole("button", { name: "Sign in" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "The email or password is incorrect.",
    );
    expect(router.state.location.pathname).toBe("/sign-in");
  });

  it("creates an account and says when the email is taken", async () => {
    const api = mockApi({ "POST /api/auth/register": problem(409, "emailTaken") });
    const { user } = renderApp("/sign-in");

    await user.click(screen.getByRole("link", { name: "Create an account" }));
    expect(await screen.findByRole("heading", { name: "Create account" })).toBeInTheDocument();

    await user.type(screen.getByLabelText("Email"), "reader@example.com");
    await user.type(screen.getByLabelText("Password"), "correct-horse-battery");
    await user.click(screen.getByRole("button", { name: "Create account" }));

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "An account with this email already exists.",
    );
    expect(api.requests.some((r) => r.url.endsWith("/api/auth/register"))).toBe(true);
  });

  it("shows the field errors of a validation problem under their fields", async () => {
    mockApi({
      "POST /api/auth/register": validationProblem({
        Email: ["Email 'reader@example' is invalid."],
        Password: ["Passwords must be at least 8 characters."],
      }),
    });
    const { user } = renderApp("/sign-in?mode=register");

    await user.type(screen.getByLabelText("Email"), "reader@example");
    await user.type(screen.getByLabelText("Password"), "long enough");
    await user.click(screen.getByRole("button", { name: "Create account" }));

    await waitFor(() => {
      expect(screen.getByLabelText("Email")).toHaveAccessibleDescription(
        "Email 'reader@example' is invalid.",
      );
    });
    expect(screen.getByLabelText("Email")).toHaveAttribute("aria-invalid", "true");
    expect(screen.getByLabelText("Password")).toHaveAccessibleDescription(
      /Passwords must be at least 8 characters\./,
    );
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it.each(["//evil.example/", "https://evil.example/", "/\\evil.example"])(
    "ignores a next that is not a path of the app (%s)",
    async (next) => {
      mockApi({
        "GET /api/conversations": json([]),
        "POST /api/auth/login": json(aUser()),
      });
      const { user, router } = renderApp(`/sign-in?${new URLSearchParams({ next }).toString()}`);

      await user.type(screen.getByLabelText("Email"), "reader@example.com");
      await user.type(screen.getByLabelText("Password"), "correct-horse-battery");
      await user.click(screen.getByRole("button", { name: "Sign in" }));

      await waitFor(() => {
        expect(router.state.location.pathname).toBe("/");
      });
      expect(await screen.findByRole("heading", { name: "Ask the books" })).toBeInTheDocument();
    },
  );
});
