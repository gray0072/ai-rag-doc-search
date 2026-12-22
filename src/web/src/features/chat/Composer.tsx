import { SendHorizontal, Square } from "lucide-react";
import { useState, type SyntheticEvent, type KeyboardEvent } from "react";
import type { Language, Method } from "@/api/types";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import type { AskOptions } from "./useChat";

interface ComposerProps {
  busy: boolean;
  followUp: boolean;
  onAsk: (question: string, options: AskOptions) => void;
  onStop: () => void;
}

const selectClass =
  "h-8 rounded-md border bg-background px-2 text-xs text-foreground outline-none focus-visible:ring-2 focus-visible:ring-ring/50";

/** The question box with the method (agent or RAG) and the language of the question. */
export function Composer({ busy, followUp, onAsk, onStop }: ComposerProps) {
  const [question, setQuestion] = useState("");
  const [method, setMethod] = useState<Method>("agent");
  const [language, setLanguage] = useState<Language | "auto">("auto");

  const submit = (event?: SyntheticEvent) => {
    event?.preventDefault();
    if (busy || question.trim() === "") {
      return;
    }
    onAsk(question, { method, language: language === "auto" ? null : language });
    setQuestion("");
  };

  const onKeyDown = (event: KeyboardEvent<HTMLTextAreaElement>) => {
    // Enter sends, Shift+Enter starts a new line.
    if (event.key === "Enter" && !event.shiftKey && !event.nativeEvent.isComposing) {
      submit(event);
    }
  };

  return (
    <form onSubmit={submit} className="rounded-xl border bg-background p-2 shadow-sm">
      <Textarea
        value={question}
        onChange={(event) => {
          setQuestion(event.target.value);
        }}
        onKeyDown={onKeyDown}
        aria-label="Question"
        placeholder={
          followUp
            ? "Ask a follow-up question…"
            : "Ask about Oz, Alice or The Jungle Book, in English, Russian or Swedish…"
        }
        maxLength={1000}
        rows={2}
        className="min-h-14 resize-none border-0 shadow-none focus-visible:ring-0"
      />
      <div className="flex flex-wrap items-center gap-2 px-1 pt-1">
        <label className="flex items-center gap-1.5 text-xs text-muted-foreground">
          Method
          <select
            className={selectClass}
            value={method}
            onChange={(event) => {
              setMethod(event.target.value as Method);
            }}
          >
            <option value="agent">Agent (searches several times)</option>
            <option value="rag">RAG (one search)</option>
          </select>
        </label>
        <label className="flex items-center gap-1.5 text-xs text-muted-foreground">
          Language
          <select
            className={selectClass}
            value={language}
            onChange={(event) => {
              setLanguage(event.target.value as Language | "auto");
            }}
          >
            <option value="auto">Detect</option>
            <option value="en">English</option>
            <option value="ru">Русский</option>
            <option value="sv">Svenska</option>
          </select>
        </label>
        <div className="ml-auto">
          {busy ? (
            <Button type="button" variant="outline" size="sm" onClick={onStop}>
              <Square className="size-3.5" />
              Stop
            </Button>
          ) : (
            <Button type="submit" size="sm" disabled={question.trim() === ""}>
              <SendHorizontal className="size-4" />
              Ask
            </Button>
          )}
        </div>
      </div>
    </form>
  );
}
