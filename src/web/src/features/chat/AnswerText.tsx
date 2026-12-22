import type { Citation } from "@/api/types";
import { splitAnswer } from "./citations";

interface AnswerTextProps {
  text: string;
  citations: readonly Citation[];
  onOpenCitation: (citation: Citation) => void;
}

/**
 * The answer with its citation brackets turned into numbered chips. A chip opens its paragraph in the reading pane.
 * An id the API did not accept (not in the model's context) is a struck-out chip without a number: the claim has no
 * checked source.
 */
export function AnswerText({ text, citations, onOpenCitation }: AnswerTextProps) {
  const segments = splitAnswer(text, citations);
  return (
    <p className="leading-7 whitespace-pre-line">
      {segments.map((segment, index) => {
        if (segment.kind === "text") {
          return <span key={index}>{segment.text}</span>;
        }
        const { citation, number } = segment;
        if (citation === null || number === null) {
          return (
            <span
              key={index}
              title={`Not among the passages the model read: ${segment.id}`}
              className="mx-0.5 inline-flex h-5 items-center rounded-sm border border-dashed border-destructive/50 px-1 align-text-top text-[11px] text-destructive line-through"
            >
              ?
            </span>
          );
        }
        return (
          <button
            key={index}
            type="button"
            onClick={() => {
              onOpenCitation(citation);
            }}
            aria-label={`Source ${String(number)}: ${citation.bookTitle}, ${citation.chapter.title}`}
            title={`${citation.bookTitle} · ${citation.chapter.title} · ${citation.id}`}
            className="mx-0.5 inline-flex h-5 min-w-5 cursor-pointer items-center justify-center rounded-sm bg-sky-100 px-1 align-text-top text-[11px] font-semibold text-sky-900 transition-colors hover:bg-sky-200 focus-visible:ring-2 focus-visible:ring-sky-400 focus-visible:outline-none"
          >
            {number}
          </button>
        );
      })}
    </p>
  );
}
