import { screen, within } from "@testing-library/react";
import { describe, expect, it } from "vitest";
import { aChapter, someBooks } from "@/test/fixtures";
import { json, mockApi } from "@/test/mockApi";
import { first, renderApp } from "@/test/renderApp";

describe("LibraryPage", () => {
  it("lists the books with their chapters and opens a chapter", async () => {
    mockApi({
      "GET /api/books": json(someBooks()),
      "GET /api/chapters/oz/en/c06": json(aChapter()),
    });
    const { user, router } = renderApp("/library");

    const oz = await screen.findByRole("article", { name: "The Wonderful Wizard of Oz" });
    expect(oz).toHaveTextContent("L. Frank Baum");
    expect(oz).toHaveTextContent("English · 2 chapters · 1,100 paragraphs · version 2");

    await user.click(within(oz).getByRole("link", { name: /The Cowardly Lion/ }));

    expect(router.state.location.pathname).toBe("/read/oz/en/c06");
    expect(await screen.findByRole("heading", { name: "The Cowardly Lion" })).toBeInTheDocument();
  });

  it("says so when nothing is imported", async () => {
    mockApi({ "GET /api/books": json([]) });
    renderApp("/library");

    expect(await screen.findByText(/No books are imported yet/)).toBeInTheDocument();
  });
});

describe("ReadPage", () => {
  it("highlights the paragraph of ?p= and moves to the next chapter", async () => {
    mockApi({
      "GET /api/chapters/oz/en/c06": json(aChapter()),
      "GET /api/chapters/oz/en/c07": json(
        aChapter({
          id: "oz/en/c07",
          number: 7,
          title: "The Journey to the Great Oz",
          previous: { id: "oz/en/c06", number: 6, title: "The Cowardly Lion" },
          next: null,
        }),
      ),
    });
    const { user, router } = renderApp("/read/oz/en/c06?p=oz/en/c06/p011");

    expect(await screen.findByText(/for she had promised the old woman/)).toHaveAttribute(
      "data-highlighted",
      "true",
    );
    // Verse keeps its lines.
    expect(screen.getByText(/A line of verse/)).toHaveClass("whitespace-pre-line");

    await user.click(first(screen.getAllByRole("button", { name: "Next chapter" })));

    expect(router.state.location.pathname).toBe("/read/oz/en/c07");
    expect(
      await screen.findByRole("heading", { name: "The Journey to the Great Oz" }),
    ).toBeInTheDocument();
    expect(screen.getAllByRole("button", { name: "Next chapter" })[0]).toBeDisabled();
  });

  it("shows a chapter the library does not have", async () => {
    mockApi({});
    renderApp("/read/alice/ru/c01");

    expect(await screen.findByRole("alert")).toBeInTheDocument();
  });
});
