import { BookOpenText, BrainCircuit, Loader2, Search } from "lucide-react";
import { formatMs, formatTokens } from "@/lib/format";
import type { TurnStep } from "./turn";

function plural(count: number, word: string): string {
  return `${String(count)} ${word}${count === 1 ? "" : "s"}`;
}

// A model call that could call tools may answer instead: its text is then the answer JSON (which the answer event
// shows), not a note worth showing.
function looksLikeJson(text: string): boolean {
  const trimmed = text.trim();
  return trimmed.startsWith("{") || trimmed.startsWith("```");
}

function answered(step: Extract<TurnStep, { type: "model" }>): boolean {
  return step.kind === "answer" || (step.text !== null && looksLikeJson(step.text));
}

function StepLine({ step }: { step: TurnStep }) {
  switch (step.type) {
    case "search":
      return (
        <>
          <Search className="mt-0.5 size-3.5 shrink-0 text-sky-700" />
          <span>
            Searched <q className="text-foreground">{step.query ?? "?"}</q>
            {step.book ? ` in ${step.book}` : ""}
            {step.error ? (
              <span className="text-destructive"> · {step.error}</span>
            ) : (
              ` · ${plural(step.passages.length, "new passage")}`
            )}
            {` · ${formatMs(step.ms)}`}
          </span>
        </>
      );
    case "read":
      return (
        <>
          <BookOpenText className="mt-0.5 size-3.5 shrink-0 text-emerald-700" />
          <span>
            Read <span className="font-mono text-foreground">{step.id ?? "?"}</span>
            {step.n !== null && step.n !== 0
              ? ` (${step.n > 0 ? "+" : ""}${String(step.n)} paragraphs)`
              : ""}
            {step.error ? (
              <span className="text-destructive"> · {step.error}</span>
            ) : (
              ` · ${plural(step.passages.length, "new passage")}`
            )}
            {` · ${formatMs(step.ms)}`}
          </span>
        </>
      );
    case "model":
      return (
        <>
          <BrainCircuit className="mt-0.5 size-3.5 shrink-0 text-violet-700" />
          <span>
            {answered(step)
              ? `Round ${String(step.step)}: the model wrote the answer`
              : `Round ${String(step.step)}: the model chose its next tools`}
            {` · ${formatTokens(step.inputTokens)} tokens in · ${formatMs(step.ms)}`}
            {step.text && !looksLikeJson(step.text) ? (
              <span className="block text-foreground italic">{step.text}</span>
            ) : null}
          </span>
        </>
      );
  }
}

interface StepListProps {
  steps: readonly TurnStep[];
  /** The answer is still being worked on: shows what is happening now. */
  working: boolean;
  /** The answer event came: only the citations and the usage are left. */
  answered: boolean;
}

/**
 * The agent's work as the stream reports it (spec 10 §4): each search with its query, each read, each model call.
 * The answer model needs several calls and searches before it answers (~4 s), so this list is what makes the wait
 * readable (ADR-0010).
 */
export function StepList({ steps, working, answered }: StepListProps) {
  return (
    <ol aria-label="Steps" className="space-y-1 text-xs text-muted-foreground">
      {steps.map((step, index) => (
        <li key={index} className="flex items-start gap-2">
          <StepLine step={step} />
        </li>
      ))}
      {working ? (
        <li className="flex items-center gap-2" role="status">
          <Loader2 className="size-3.5 animate-spin" />
          {answered
            ? "Checking the citations…"
            : steps.length === 0
              ? "Starting…"
              : "Searching the books…"}
        </li>
      ) : null}
    </ol>
  );
}
