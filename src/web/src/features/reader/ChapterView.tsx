import { useQuery } from "@tanstack/react-query";
import { ChevronLeft, ChevronRight } from "lucide-react";
import { useEffect, useRef } from "react";
import { errorMessage } from "@/api/client";
import { chapterQuery } from "@/api/queries";
import type { ChapterLink } from "@/api/types";
import { Button } from "@/components/ui/button";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

interface ChapterViewProps {
  chapterId: string;
  /** The paragraph to highlight and scroll to (a citation); null: the top of the chapter. */
  highlight?: string | null;
  onNavigate: (chapterId: string) => void;
}

function ChapterNav({
  previous,
  next,
  onNavigate,
}: {
  previous: ChapterLink | null;
  next: ChapterLink | null;
  onNavigate: (chapterId: string) => void;
}) {
  return (
    <div className="flex items-center justify-between gap-2">
      <Button
        variant="ghost"
        size="sm"
        disabled={!previous}
        title={previous?.title}
        onClick={() => {
          if (previous) onNavigate(previous.id);
        }}
      >
        <ChevronLeft />
        Previous chapter
      </Button>
      <Button
        variant="ghost"
        size="sm"
        disabled={!next}
        title={next?.title}
        onClick={() => {
          if (next) onNavigate(next.id);
        }}
      >
        Next chapter
        <ChevronRight />
      </Button>
    </div>
  );
}

/**
 * A whole chapter from the database (GET /api/chapters/{id}) with one paragraph highlighted: the cited paragraph is
 * read in its context, not as a lone snippet (spec 10 §5). Verse keeps its lines.
 */
export function ChapterView({ chapterId, highlight = null, onNavigate }: ChapterViewProps) {
  const chapter = useQuery(chapterQuery(chapterId));
  const highlightRef = useRef<HTMLParagraphElement>(null);
  const topRef = useRef<HTMLDivElement>(null);

  // Scroll to the cited paragraph when it (or the chapter) changes; to the top for a chapter without one.
  useEffect(() => {
    if (!chapter.data) {
      return;
    }
    const target = highlight ? highlightRef.current : topRef.current;
    target?.scrollIntoView({ block: highlight ? "center" : "start" });
  }, [chapter.data, highlight]);

  if (chapter.isPending) {
    return (
      <div className="space-y-3" aria-busy="true">
        <Skeleton className="h-6 w-2/3" />
        <Skeleton className="h-24 w-full" />
        <Skeleton className="h-24 w-full" />
      </div>
    );
  }
  if (chapter.isError) {
    return (
      <p role="alert" className="text-sm text-destructive">
        {errorMessage(chapter.error)}
      </p>
    );
  }

  const data = chapter.data;
  return (
    <div ref={topRef} lang={data.language} className="space-y-4">
      <header className="space-y-1">
        <p className="text-xs text-muted-foreground">{data.bookTitle}</p>
        <h2 className="font-serif text-xl font-semibold">{data.title}</h2>
      </header>
      <ChapterNav previous={data.previous} next={data.next} onNavigate={onNavigate} />
      <div className="space-y-3 font-serif text-[15px] leading-7">
        {data.paragraphs.map((paragraph) => {
          const target = paragraph.id === highlight;
          return (
            <p
              key={paragraph.id}
              id={paragraph.id}
              ref={target ? highlightRef : undefined}
              data-highlighted={target ? "true" : undefined}
              title={paragraph.id}
              className={cn(
                "rounded-md transition-colors",
                paragraph.kind === "verse" && "pl-6 whitespace-pre-line italic",
                target && "-mx-2 bg-amber-100 px-2 py-1 ring-1 ring-amber-300",
              )}
            >
              {paragraph.text}
            </p>
          );
        })}
      </div>
      <ChapterNav previous={data.previous} next={data.next} onNavigate={onNavigate} />
    </div>
  );
}
