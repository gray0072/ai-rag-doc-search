import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Plus, Trash2 } from "lucide-react";
import { NavLink } from "react-router";
import { errorMessage } from "@/api/client";
import { conversationsQuery, deleteConversation } from "@/api/queries";
import { Button } from "@/components/ui/button";
import { formatDate } from "@/lib/format";
import { cn } from "@/lib/utils";

interface ConversationListProps {
  activeId: string | null;
  onNew: () => void;
  onDeleted: (id: string) => void;
}

/** The latest conversations (GET /api/conversations): open one, start a new one, delete one. */
export function ConversationList({ activeId, onNew, onDeleted }: ConversationListProps) {
  const queryClient = useQueryClient();
  const conversations = useQuery(conversationsQuery);
  const remove = useMutation({
    mutationFn: deleteConversation,
    onSuccess: (_, id) => {
      queryClient.removeQueries({ queryKey: ["conversation", id] });
      void queryClient.invalidateQueries({ queryKey: ["conversations"] });
      onDeleted(id);
    },
  });

  return (
    <nav aria-label="Conversations" className="flex h-full flex-col">
      <div className="flex items-center justify-between px-3 py-3">
        <h2 className="text-xs font-medium tracking-wide text-muted-foreground uppercase">
          Conversations
        </h2>
        <Button variant="outline" size="xs" onClick={onNew}>
          <Plus />
          New
        </Button>
      </div>
      <div className="min-h-0 flex-1 overflow-y-auto px-2 pb-3">
        {conversations.isPending ? (
          <p className="px-2 text-xs text-muted-foreground">Loading…</p>
        ) : conversations.isError ? (
          <p className="px-2 text-xs text-destructive">{errorMessage(conversations.error)}</p>
        ) : conversations.data.length === 0 ? (
          <p className="px-2 text-xs text-muted-foreground">No conversations yet.</p>
        ) : (
          <ul className="space-y-0.5">
            {conversations.data.map((conversation) => (
              <li key={conversation.id} className="group relative">
                <NavLink
                  to={`/c/${conversation.id}`}
                  className={cn(
                    "block rounded-md py-1.5 pr-8 pl-2 text-sm transition-colors hover:bg-secondary",
                    conversation.id === activeId && "bg-secondary",
                  )}
                >
                  <span className="line-clamp-2">{conversation.title}</span>
                  <span className="text-[11px] text-muted-foreground">
                    {formatDate(conversation.updatedAt)} ·{" "}
                    {conversation.turns === 1 ? "1 turn" : `${String(conversation.turns)} turns`}
                  </span>
                </NavLink>
                <Button
                  variant="ghost"
                  size="icon-xs"
                  aria-label={`Delete conversation: ${conversation.title}`}
                  className="absolute top-1.5 right-1 opacity-0 group-hover:opacity-100 focus-visible:opacity-100"
                  disabled={remove.isPending}
                  onClick={() => {
                    remove.mutate(conversation.id);
                  }}
                >
                  <Trash2 />
                </Button>
              </li>
            ))}
          </ul>
        )}
        {remove.isError ? (
          <p className="px-2 pt-2 text-xs text-destructive">{errorMessage(remove.error)}</p>
        ) : null}
      </div>
    </nav>
  );
}
