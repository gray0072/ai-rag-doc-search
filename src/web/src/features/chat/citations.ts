import type { Citation } from "@/api/types";

// The answer text ends each sentence with the ids of its paragraphs in square brackets: "He wanted brains
// [oz/en/c03/p040]." or "[oz/en/c03/p040, oz/en/c03/p041]". The patterns are the ones of GroundedAnswer (Core).
const id = String.raw`[a-z0-9]+(?:-[a-z0-9]+)*/[a-z]{2}/c\d{2,3}/p\d{3,4}`;
const bracket = new RegExp(String.raw`\s*\[(${id}(?:\s*[,;]\s*${id})*)\]`, "g");
const idPattern = new RegExp(id, "g");

/** A piece of an answer: plain text, or a citation chip. */
export type AnswerSegment =
  | { kind: "text"; text: string }
  | {
      kind: "citation";
      id: string;
      /** 1-based number of the citation in the `citations` list; null for an id the API did not accept. */
      number: number | null;
      citation: Citation | null;
    };

/**
 * Splits an answer into text and numbered citation chips. A chip's number is the position of its id in `citations`
 * (the API lists the valid ids in order of first mention), so chips and the sources list agree. An id the API did not
 * accept (not in the model's context: `invalidCitations`) becomes a chip without a number. The space before a bracket
 * is dropped, as the lab's display does.
 */
export function splitAnswer(text: string, citations: readonly Citation[]): AnswerSegment[] {
  const numbers = new Map(citations.map((c, index) => [c.id, index + 1]));
  const byId = new Map(citations.map((c) => [c.id, c]));
  const segments: AnswerSegment[] = [];
  let last = 0;

  for (const match of text.matchAll(bracket)) {
    if (match.index > last) {
      segments.push({ kind: "text", text: text.slice(last, match.index) });
    }
    for (const cited of (match[1] ?? "").match(idPattern) ?? []) {
      segments.push({
        kind: "citation",
        id: cited,
        number: numbers.get(cited) ?? null,
        citation: byId.get(cited) ?? null,
      });
    }
    last = match.index + match[0].length;
  }
  if (last < text.length) {
    segments.push({ kind: "text", text: text.slice(last) });
  }
  return segments;
}

/** The answer without its citation brackets (a short preview). */
export function stripCitations(text: string): string {
  return text.replace(bracket, "");
}
