import { Link } from "react-router";

export function NotFoundPage() {
  return (
    <div className="mx-auto max-w-xl p-8">
      <h1 className="text-xl font-semibold">Page not found</h1>
      <p className="mt-2 text-muted-foreground">
        <Link to="/" className="underline underline-offset-4">
          Ask a question
        </Link>{" "}
        or open the{" "}
        <Link to="/library" className="underline underline-offset-4">
          library
        </Link>
        .
      </p>
    </div>
  );
}
