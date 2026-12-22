import { useQueryClient } from "@tanstack/react-query";
import { useCallback, useRef, useState } from "react";
import { ApiError, errorMessage } from "@/api/client";
import type { Conversation, Language, Method } from "@/api/types";
import { askStream } from "./askStream";
import { applyEvent, newTurn, turnFromStored, type TurnView } from "./turn";

export interface AskOptions {
  method: Method;
  /** null: the API detects the language from the text. */
  language: Language | null;
}

interface ChatState {
  /** The conversation the next question continues; null: the next question starts one. */
  conversationId: string | null;
  turns: TurnView[];
}

/**
 * The chat of one conversation: asks with the SSE stream and folds its events into the last turn. A question asked
 * while a conversation is open is a follow-up (`conversationId`): the API rewrites it into a standalone question
 * first (spec 09 §4). The conversation is stored only when its first answer is complete, so a failed first question
 * leaves no conversation behind (and the next question starts a new one).
 */
export function useChat(onStored?: (conversationId: string) => void) {
  const [state, setState] = useState<ChatState>({ conversationId: null, turns: [] });
  // The conversation the next question continues, readable inside `ask` without a stale closure.
  const conversationRef = useRef<string | null>(null);
  const abortRef = useRef<AbortController | null>(null);
  const queryClient = useQueryClient();

  const setConversation = useCallback((conversationId: string | null) => {
    conversationRef.current = conversationId;
    setState((s) => ({ ...s, conversationId }));
  }, []);

  const update = useCallback((key: string, change: (turn: TurnView) => TurnView) => {
    setState((s) => ({ ...s, turns: s.turns.map((t) => (t.key === key ? change(t) : t)) }));
  }, []);

  const ask = useCallback(
    async (question: string, options: AskOptions) => {
      const text = question.trim();
      if (text === "" || abortRef.current) {
        return;
      }
      const controller = new AbortController();
      abortRef.current = controller;
      const followUpOf = conversationRef.current;
      const key = `local-${String(Date.now())}-${String(Math.random()).slice(2, 8)}`;
      setState((s) => ({ ...s, turns: [...s.turns, newTurn(key, text)] }));

      let startedId: string | null = null;
      let storedId: string | null = null;
      try {
        for await (const event of askStream(
          {
            question: text,
            method: options.method,
            ...(options.language ? { language: options.language } : {}),
            ...(followUpOf ? { conversationId: followUpOf } : {}),
          },
          controller.signal,
        )) {
          update(key, (turn) => applyEvent(turn, event));
          if (event.type === "started") {
            startedId = event.data.conversationId;
            setConversation(startedId);
          } else if (event.type === "answer") {
            // The turn is stored before the answer event is sent (spec 09 §4).
            storedId = startedId;
          }
        }
        // A stream that ends without `done` or `error` was cut.
        update(key, (turn) =>
          turn.status === "streaming"
            ? {
                ...turn,
                status: "error",
                error: {
                  code: "cut",
                  message: "The connection was closed before the answer.",
                },
              }
            : turn,
        );
      } catch (error) {
        const cancelled = controller.signal.aborted;
        update(key, (turn) => ({
          ...turn,
          status: cancelled ? "cancelled" : "error",
          error: cancelled
            ? null
            : {
                code: error instanceof ApiError ? (error.code ?? "http") : "network",
                message: errorMessage(error),
              },
        }));
      } finally {
        abortRef.current = null;
        // A first question whose answer was not stored leaves no conversation: the next question starts a new one.
        if (storedId === null && followUpOf === null) {
          setConversation(null);
        }
        if (storedId !== null) {
          void queryClient.invalidateQueries({ queryKey: ["conversations"] });
          void queryClient.invalidateQueries({ queryKey: ["conversation", storedId] });
          onStored?.(storedId);
        }
      }
    },
    [onStored, queryClient, setConversation, update],
  );

  const stop = useCallback(() => {
    abortRef.current?.abort();
  }, []);

  /** Shows a stored conversation; the next question is its follow-up. */
  const load = useCallback((conversation: Conversation) => {
    abortRef.current?.abort();
    conversationRef.current = conversation.id;
    setState({
      conversationId: conversation.id,
      turns: conversation.turns.map(turnFromStored),
    });
  }, []);

  /** Starts over: the next question starts a new conversation. */
  const reset = useCallback(() => {
    abortRef.current?.abort();
    conversationRef.current = null;
    setState({ conversationId: null, turns: [] });
  }, []);

  return {
    conversationId: state.conversationId,
    turns: state.turns,
    busy: state.turns.some((t) => t.status === "streaming"),
    ask,
    stop,
    load,
    reset,
  };
}
