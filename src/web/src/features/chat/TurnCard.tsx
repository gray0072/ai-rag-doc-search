import { AlertTriangle, CircleSlash, Info } from "lucide-react";
import type { Citation } from "@/api/types";
import { formatMs, formatTokens, formatUsd, languageName } from "@/lib/format";
import { cn } from "@/lib/utils";
import { AnswerText } from "./AnswerText";
import { StepList } from "./StepList";
import type { TurnView } from "./turn";

interface TurnCardProps {
  turn: TurnView;
  /** The citation shown in the reading pane, if any: its source is marked. */
  openCitationId?: string | null;
  onOpenCitation: (citation: Citation) => void;
}

/** One question and its answer: the steps, the answer with citation chips, the sources and the usage. */
export function TurnCard({ turn, openCitationId, onOpenCitation }: TurnCardProps) {
  const working = turn.status === "streaming";
  const answer = turn.answer;

  return (
    <article aria-label={turn.question} className="space-y-3">
      <div className="flex justify-end">
        <div className="max-w-[85%] rounded-2xl rounded-br-sm bg-secondary px-4 py-2 whitespace-pre-line">
          {turn.question}
        </div>
      </div>

      <div className="space-y-3 rounded-xl border bg-card p-4 shadow-xs">
        {turn.standaloneQuestion && turn.standaloneQuestion !== turn.question ? (
          <p className="text-xs text-muted-foreground">
            Answered as: <q className="text-foreground">{turn.standaloneQuestion}</q>
          </p>
        ) : null}

        {turn.steps.length > 0 || working ? (
          working ? (
            <StepList steps={turn.steps} working answered={answer !== null} />
          ) : (
            <details className="group">
              <summary className="cursor-pointer text-xs text-muted-foreground select-none hover:text-foreground">
                {turn.steps.length === 1 ? "1 step" : `${String(turn.steps.length)} steps`}
              </summary>
              <div className="mt-2">
                <StepList steps={turn.steps} working={false} answered />
              </div>
            </details>
          )
        ) : null}

        {answer ? (
          answer.answerable ? (
            <AnswerText
              text={answer.text}
              citations={turn.citations}
              onOpenCitation={onOpenCitation}
            />
          ) : (
            <div
              role="note"
              className="flex gap-2 rounded-lg bg-amber-50 p-3 text-sm text-amber-950 ring-1 ring-amber-200"
            >
              <CircleSlash className="mt-0.5 size-4 shrink-0" />
              <div>
                <p className="font-medium">
                  {answer.failed
                    ? "The model gave no usable answer."
                    : "The books do not answer this question."}
                </p>
                <div className="mt-1">
                  <AnswerText
                    text={answer.text}
                    citations={turn.citations}
                    onOpenCitation={onOpenCitation}
                  />
                </div>
              </div>
            </div>
          )
        ) : null}

        {answer && turn.uncited ? (
          <p className="flex items-center gap-1.5 text-xs text-amber-800">
            <Info className="size-3.5" />
            The answer cites no paragraph the model read: check it in the library.
          </p>
        ) : null}

        {turn.citations.length > 0 ? (
          <section aria-label="Sources">
            <h3 className="mb-1.5 text-xs font-medium tracking-wide text-muted-foreground uppercase">
              Sources
            </h3>
            <ol className="space-y-1.5">
              {turn.citations.map((citation, index) => (
                <li key={citation.id}>
                  <button
                    type="button"
                    onClick={() => {
                      onOpenCitation(citation);
                    }}
                    className={cn(
                      "flex w-full gap-2 rounded-md p-2 text-left text-sm transition-colors hover:bg-secondary",
                      openCitationId === citation.id && "bg-sky-50 ring-1 ring-sky-200",
                    )}
                  >
                    <span className="inline-flex h-5 min-w-5 shrink-0 items-center justify-center rounded-sm bg-sky-100 px-1 text-[11px] font-semibold text-sky-900">
                      {index + 1}
                    </span>
                    <span className="min-w-0">
                      <span className="block font-medium">
                        {citation.bookTitle} · {citation.chapter.title}
                      </span>
                      <span className="line-clamp-2 text-muted-foreground">{citation.text}</span>
                    </span>
                  </button>
                </li>
              ))}
            </ol>
          </section>
        ) : null}

        {turn.status === "error" && turn.error ? (
          <div
            role="alert"
            className="flex gap-2 rounded-lg bg-red-50 p-3 text-sm text-red-900 ring-1 ring-red-200"
          >
            <AlertTriangle className="mt-0.5 size-4 shrink-0" />
            {turn.error.message}
          </div>
        ) : null}
        {turn.status === "cancelled" ? (
          <p className="text-xs text-muted-foreground">Stopped.</p>
        ) : null}

        <UsageLine turn={turn} />
      </div>
    </article>
  );
}

function UsageLine({ turn }: { turn: TurnView }) {
  if (turn.status !== "done" || !turn.usage) {
    return null;
  }
  const { usage } = turn;
  const parts = [
    turn.method === "rag" ? "single-shot RAG" : turn.method === "agent" ? "agent" : null,
    languageName(turn.language) || null,
    usage.modelCalls !== undefined
      ? `${String(usage.modelCalls)} model call${usage.modelCalls === 1 ? "" : "s"}`
      : null,
    usage.inputTokens !== undefined && usage.outputTokens !== undefined
      ? `${formatTokens(usage.inputTokens)} in / ${formatTokens(usage.outputTokens)} out tokens`
      : null,
    formatUsd(usage.costUsd),
    usage.totalMs !== undefined ? formatMs(usage.totalMs) : null,
  ].filter((part): part is string => part !== null);

  return (
    <footer className="space-y-1 border-t pt-2 text-[11px] text-muted-foreground">
      <p>{parts.join(" · ")}</p>
      {usage.problems?.map((problem) => (
        <p key={problem} className="text-amber-800">
          {problem}
        </p>
      ))}
    </footer>
  );
}
