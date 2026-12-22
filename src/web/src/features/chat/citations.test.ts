import { describe, expect, it } from "vitest";
import { aCitation, aSecondCitation, answerText } from "@/test/fixtures";
import { splitAnswer, stripCitations } from "./citations";

describe("splitAnswer", () => {
  it("numbers chips by the order of the citations list and keeps the text between them", () => {
    const segments = splitAnswer(answerText, [aCitation(), aSecondCitation()]);

    expect(segments.map((s) => (s.kind === "text" ? s.text : `[${String(s.number)}]`))).toEqual([
      "The Wicked Witch of the East enchanted his axe",
      "[1]",
      ", because she had promised an old woman he would not marry the Munchkin girl",
      "[2]",
      "[1]",
      ".",
    ]);
  });

  it("gives an id that is not among the citations a chip without a number", () => {
    const segments = splitAnswer("He wanted brains [oz/en/c03/p040].", []);

    expect(segments[1]).toEqual({
      kind: "citation",
      id: "oz/en/c03/p040",
      number: null,
      citation: null,
    });
  });

  it("reads comma and semicolon lists and book ids with hyphens", () => {
    const segments = splitAnswer("Kaa did [jungle-book/en/c02/p0101, jungle-book/en/c02/p0102].", [
      aCitation({ id: "jungle-book/en/c02/p0102" }),
    ]);

    expect(segments.filter((s) => s.kind === "citation").map((s) => s.number)).toEqual([null, 1]);
  });

  it("leaves brackets that are not paragraph ids as text", () => {
    const segments = splitAnswer("A [note] and [oz/en] stay.", []);

    expect(segments).toEqual([{ kind: "text", text: "A [note] and [oz/en] stay." }]);
  });

  it("returns the whole text when there are no citations", () => {
    expect(splitAnswer("The passages do not say.", [])).toEqual([
      { kind: "text", text: "The passages do not say." },
    ]);
  });
});

describe("stripCitations", () => {
  it("removes the brackets and the space before them", () => {
    expect(stripCitations("He wanted brains [oz/en/c03/p040].")).toBe("He wanted brains.");
  });
});
