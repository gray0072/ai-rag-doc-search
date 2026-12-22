import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it, vi } from "vitest";
import { agentEvents, aCitation } from "@/test/fixtures";
import { first } from "@/test/renderApp";
import { TurnCard } from "./TurnCard";
import { applyEvent, newTurn, type TurnView } from "./turn";

function finishedTurn(): TurnView {
  return agentEvents().reduce(applyEvent, newTurn("k", "Why did the axe cut him?"));
}

describe("TurnCard", () => {
  it("renders numbered citation chips that open their paragraph", async () => {
    const onOpen = vi.fn();
    render(<TurnCard turn={finishedTurn()} onOpenCitation={onOpen} />);

    const chips = screen.getAllByRole("button", { name: /^Source \d/ });
    expect(chips.map((chip) => chip.textContent)).toEqual(["1", "2", "1"]);

    await userEvent.click(first(screen.getAllByRole("button", { name: /^Source 2:/ })));
    expect(onOpen).toHaveBeenCalledWith(expect.objectContaining({ id: "oz/en/c06/p011" }));
  });

  it("lists the sources with book and chapter", async () => {
    const onOpen = vi.fn();
    render(<TurnCard turn={finishedTurn()} onOpenCitation={onOpen} />);

    const sources = screen.getByRole("region", { name: "Sources" });
    expect(sources).toHaveTextContent("The Wonderful Wizard of Oz · The Cowardly Lion");
    await userEvent.click(
      first(screen.getAllByRole("button", { name: /Thereupon the Wicked Witch/ })),
    );
    expect(onOpen).toHaveBeenCalledWith(expect.objectContaining({ id: "oz/en/c06/p012" }));
  });

  it("collapses the steps and shows the usage when done", () => {
    render(<TurnCard turn={finishedTurn()} onOpenCitation={vi.fn()} />);

    expect(screen.getByText("4 steps")).toBeInTheDocument();
    expect(
      screen.getByText(/2 model calls · 3,600 in \/ 130 out tokens · \$0\.0012 · 3\.5 s/),
    ).toBeInTheDocument();
  });

  it("shows the steps while the answer streams", () => {
    const turn = agentEvents().slice(0, 3).reduce(applyEvent, newTurn("k", "q"));
    render(<TurnCard turn={turn} onOpenCitation={vi.fn()} />);

    const steps = screen.getByRole("list", { name: "Steps" });
    expect(steps).toHaveTextContent("Searched Tin Woodman axe enchanted in oz · 2 new passages");
    expect(screen.getByRole("status")).toHaveTextContent("Searching the books…");
  });

  it("shows a refusal as a note, not as an answer", () => {
    const turn: TurnView = {
      ...finishedTurn(),
      answer: {
        answerable: false,
        text: "The passages do not say what Dorothy's surname was.",
        language: "en",
        failed: false,
      },
      citations: [],
    };
    render(<TurnCard turn={turn} onOpenCitation={vi.fn()} />);

    expect(screen.getByRole("note")).toHaveTextContent("The books do not answer this question.");
    expect(screen.queryByRole("region", { name: "Sources" })).not.toBeInTheDocument();
  });

  it("marks a cited id that the API did not accept", () => {
    const turn: TurnView = {
      ...finishedTurn(),
      answer: {
        answerable: true,
        text: "He wanted brains [oz/en/c03/p040].",
        language: "en",
        failed: false,
      },
      citations: [aCitation()],
      invalidCitations: ["oz/en/c03/p040"],
    };
    render(<TurnCard turn={turn} onOpenCitation={vi.fn()} />);

    expect(
      screen.getByTitle(/Not among the passages the model read: oz\/en\/c03\/p040/),
    ).toBeInTheDocument();
  });

  it("shows an error of the stream", () => {
    const turn: TurnView = {
      ...newTurn("k", "q"),
      status: "error",
      error: { code: "timeout", message: "The answer took too long." },
    };
    render(<TurnCard turn={turn} onOpenCitation={vi.fn()} />);

    expect(screen.getByRole("alert")).toHaveTextContent("The answer took too long.");
  });
});
