import { ExternalLink, X } from "lucide-react";
import { Link } from "react-router";
import { Button } from "@/components/ui/button";
import { ChapterView } from "./ChapterView";

export interface ReadingTarget {
  chapterId: string;
  /** The cited paragraph; null after the reader moved to another chapter. */
  paragraphId: string | null;
}

interface ReadingPaneProps {
  target: ReadingTarget;
  onNavigate: (target: ReadingTarget) => void;
  onClose: () => void;
}

/** The reading pane next to the chat: the chapter of a citation with the cited paragraph highlighted. */
export function ReadingPane({ target, onNavigate, onClose }: ReadingPaneProps) {
  const libraryUrl = `/read/${target.chapterId}${target.paragraphId ? `?p=${encodeURIComponent(target.paragraphId)}` : ""}`;
  return (
    <aside aria-label="Reading pane" className="flex h-full flex-col bg-stone-50">
      <div className="flex items-center justify-between border-b px-4 py-2">
        <span className="font-mono text-xs text-muted-foreground">
          {target.paragraphId ?? target.chapterId}
        </span>
        <div className="flex items-center gap-1">
          <Button variant="ghost" size="icon-sm" asChild>
            <Link to={libraryUrl} aria-label="Open in the library" title="Open in the library">
              <ExternalLink />
            </Link>
          </Button>
          <Button
            variant="ghost"
            size="icon-sm"
            onClick={onClose}
            aria-label="Close the reading pane"
          >
            <X />
          </Button>
        </div>
      </div>
      <div className="min-h-0 flex-1 overflow-y-auto px-5 py-4">
        <ChapterView
          chapterId={target.chapterId}
          highlight={target.paragraphId}
          onNavigate={(chapterId) => {
            onNavigate({ chapterId, paragraphId: null });
          }}
        />
      </div>
    </aside>
  );
}
