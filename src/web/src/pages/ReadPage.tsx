import { ChevronLeft } from "lucide-react";
import { Link, useNavigate, useParams, useSearchParams } from "react-router";
import { ChapterView } from "@/features/reader/ChapterView";

/** A chapter on its own page (spec 10 §6): `/read/oz/en/c02`, `?p=oz/en/c02/p005` highlights a paragraph. */
export function ReadPage() {
  const params = useParams();
  const [search] = useSearchParams();
  const navigate = useNavigate();
  const chapterId = params["*"] ?? "";

  return (
    <div className="h-full overflow-y-auto">
      <div className="mx-auto max-w-2xl px-4 py-6">
        <Link
          to="/library"
          className="mb-4 inline-flex items-center gap-1 text-sm text-muted-foreground hover:text-foreground"
        >
          <ChevronLeft className="size-4" />
          Library
        </Link>
        <ChapterView
          chapterId={chapterId}
          highlight={search.get("p")}
          onNavigate={(id) => {
            void navigate(`/read/${id}`);
          }}
        />
      </div>
    </div>
  );
}
