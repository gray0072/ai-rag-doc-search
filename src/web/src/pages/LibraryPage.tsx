import { useQuery } from "@tanstack/react-query";
import { Link } from "react-router";
import { errorMessage } from "@/api/client";
import { booksQuery } from "@/api/queries";
import { Skeleton } from "@/components/ui/skeleton";
import { formatTokens, languageName } from "@/lib/format";

/** The library (spec 10 §6): the imported books and their chapters, to read without asking. */
export function LibraryPage() {
  const books = useQuery(booksQuery);

  return (
    <div className="h-full overflow-y-auto">
      <div className="mx-auto max-w-6xl space-y-6 px-4 py-6">
        <div className="space-y-1">
          <h1 className="text-2xl font-semibold tracking-tight">Library</h1>
          <p className="text-muted-foreground">
            The books the answers come from, as the service imported them. Open a chapter to read
            it.
          </p>
        </div>

        {books.isPending ? (
          <div className="grid gap-4 md:grid-cols-3">
            <Skeleton className="h-96" />
            <Skeleton className="h-96" />
            <Skeleton className="h-96" />
          </div>
        ) : books.isError ? (
          <p role="alert" className="text-destructive">
            {errorMessage(books.error)}
          </p>
        ) : books.data.length === 0 ? (
          <p className="text-muted-foreground">
            No books are imported yet. The API imports them on startup in Development.
          </p>
        ) : (
          <div className="grid items-start gap-4 md:grid-cols-3">
            {books.data.map((book) => (
              <article
                key={book.edition}
                aria-label={book.title}
                className="rounded-xl border bg-card p-4 shadow-xs"
              >
                <header className="space-y-1 border-b pb-3">
                  <h2 className="font-serif text-lg leading-snug font-semibold">{book.title}</h2>
                  <p className="text-sm text-muted-foreground">
                    {book.author ?? ""}
                    {book.translator ? ` · translated by ${book.translator}` : ""}
                  </p>
                  <p className="text-xs text-muted-foreground">
                    {languageName(book.language)} · {book.chapters.length} chapters ·{" "}
                    {formatTokens(book.paragraphs)} paragraphs · version {book.version}
                  </p>
                </header>
                <ol className="mt-2 space-y-0.5" aria-label={`Chapters of ${book.title}`}>
                  {book.chapters.map((chapter) => (
                    <li key={chapter.id}>
                      <Link
                        to={`/read/${chapter.id}`}
                        className="flex gap-2 rounded-md px-2 py-1 text-sm transition-colors hover:bg-secondary"
                      >
                        <span>{chapter.title}</span>
                      </Link>
                    </li>
                  ))}
                </ol>
              </article>
            ))}
          </div>
        )}
      </div>
    </div>
  );
}
