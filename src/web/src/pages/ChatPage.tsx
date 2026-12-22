import { useQuery } from "@tanstack/react-query";
import { useCallback, useEffect, useRef, useState } from "react";
import { useNavigate, useParams } from "react-router";
import { errorMessage } from "@/api/client";
import { conversationQuery } from "@/api/queries";
import type { Citation } from "@/api/types";
import { Composer } from "@/features/chat/Composer";
import { ConversationList } from "@/features/chat/ConversationList";
import { exampleQuestions } from "@/features/chat/examples";
import { TurnCard } from "@/features/chat/TurnCard";
import { useChat } from "@/features/chat/useChat";
import { ReadingPane, type ReadingTarget } from "@/features/reader/ReadingPane";
import { cn } from "@/lib/utils";

/**
 * The chat (spec 10 §4): conversations on the left, the turns in the middle, the reading pane of a citation on the
 * right. `/` is a new conversation; `/c/{id}` a stored one, whose next question is a follow-up.
 */
export function ChatPage() {
  const { conversationId: routeId } = useParams();
  const navigate = useNavigate();
  // The reading pane belongs to the conversation it was opened in: switching conversations hides it.
  const [readingState, setReadingState] = useState<{
    conversationId: string | null;
    target: ReadingTarget;
  } | null>(null);

  const onStored = useCallback(
    (id: string) => {
      // The first answer of a new conversation is stored: give it its URL (no reload: the turns are already here).
      if (id !== routeId) {
        void navigate(`/c/${id}`);
      }
    },
    [navigate, routeId],
  );
  const chat = useChat(onStored);
  const { load, reset } = chat;
  const reading = readingState?.conversationId === chat.conversationId ? readingState.target : null;
  const setReading = (target: ReadingTarget | null) => {
    setReadingState(target ? { conversationId: chat.conversationId, target } : null);
  };

  // A stored conversation is read from the API unless it is the one already on the screen.
  const needsLoad = routeId !== undefined && routeId !== chat.conversationId;
  const stored = useQuery({ ...conversationQuery(routeId ?? ""), enabled: needsLoad });
  useEffect(() => {
    if (needsLoad && stored.data?.id === routeId) {
      load(stored.data);
    }
  }, [needsLoad, stored.data, routeId, load]);

  // Leaving a conversation for `/` (the New button, the header link, Back) starts over.
  const previousRoute = useRef(routeId);
  useEffect(() => {
    if (previousRoute.current !== undefined && routeId === undefined) {
      reset();
    }
    previousRoute.current = routeId;
  }, [routeId, reset]);

  // Keep the newest turn in view while it streams.
  const endRef = useRef<HTMLDivElement>(null);
  const lastTurn = chat.turns.at(-1);
  useEffect(() => {
    endRef.current?.scrollIntoView({ block: "end" });
  }, [chat.turns.length, lastTurn?.steps.length, lastTurn?.status]);

  const openCitation = (citation: Citation) => {
    setReading({ chapterId: citation.chapter.id, paragraphId: citation.id });
  };

  const startNew = () => {
    reset();
    setReading(null);
    void navigate("/");
  };

  return (
    <div
      className={cn(
        "grid h-full grid-cols-1 md:grid-cols-[16rem_1fr]",
        reading && "lg:grid-cols-[16rem_1fr_minmax(22rem,36rem)]",
      )}
    >
      <div className="hidden min-h-0 border-r md:block">
        <ConversationList
          activeId={routeId ?? chat.conversationId}
          onNew={startNew}
          onDeleted={(id) => {
            if (id === routeId || id === chat.conversationId) {
              startNew();
            }
          }}
        />
      </div>

      <section aria-label="Chat" className="flex min-h-0 flex-col">
        <div className="min-h-0 flex-1 overflow-y-auto">
          <div className="mx-auto max-w-3xl space-y-8 px-4 py-6">
            {needsLoad && stored.isPending ? (
              <p className="text-sm text-muted-foreground">Loading the conversation…</p>
            ) : needsLoad && stored.isError ? (
              <p role="alert" className="text-sm text-destructive">
                {errorMessage(stored.error)}
              </p>
            ) : chat.turns.length === 0 ? (
              <EmptyChat
                onPick={(question, language) => {
                  void chat.ask(question, { method: "agent", language });
                }}
              />
            ) : (
              chat.turns.map((turn) => (
                <TurnCard
                  key={turn.key}
                  turn={turn}
                  openCitationId={reading?.paragraphId ?? null}
                  onOpenCitation={openCitation}
                />
              ))
            )}
            <div ref={endRef} />
          </div>
        </div>
        <div className="mx-auto w-full max-w-3xl px-4 pb-4">
          <Composer
            busy={chat.busy}
            followUp={chat.conversationId !== null}
            onAsk={(question, options) => {
              void chat.ask(question, options);
            }}
            onStop={chat.stop}
          />
        </div>
      </section>

      {reading ? (
        <div className="fixed inset-0 z-20 min-h-0 border-l bg-background lg:static lg:z-auto">
          <ReadingPane
            target={reading}
            onNavigate={setReading}
            onClose={() => {
              setReading(null);
            }}
          />
        </div>
      ) : null}
    </div>
  );
}

function EmptyChat({
  onPick,
}: {
  onPick: (question: string, language: "en" | "ru" | "sv") => void;
}) {
  return (
    <div className="space-y-6 pt-8">
      <div className="space-y-2">
        <h1 className="text-2xl font-semibold tracking-tight">Ask the books</h1>
        <p className="text-muted-foreground">
          <em>The Wonderful Wizard of Oz</em>, <em>Alice&apos;s Adventures in Wonderland</em> and{" "}
          <em>The Jungle Book</em>. The agent searches the books, reads around what it finds and
          answers with numbered sources; open a source to read the paragraph in its chapter. Ask in
          English, Russian or Swedish: the answer comes in your language.
        </p>
      </div>
      <ul className="grid gap-2 sm:grid-cols-2" aria-label="Example questions">
        {exampleQuestions.map((example) => (
          <li key={example.question}>
            <button
              type="button"
              onClick={() => {
                onPick(example.question, example.language);
              }}
              className="h-full w-full rounded-lg border p-3 text-left text-sm transition-colors hover:bg-secondary"
            >
              <span className="block">{example.question}</span>
              <span className="mt-1 block text-xs text-muted-foreground">{example.note}</span>
            </button>
          </li>
        ))}
      </ul>
    </div>
  );
}
