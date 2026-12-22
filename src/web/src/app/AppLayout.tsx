import { BookOpen, MessagesSquare } from "lucide-react";
import { NavLink, Outlet } from "react-router";
import { UserMenu } from "@/features/auth/UserMenu";
import { cn } from "@/lib/utils";

const navClass = ({ isActive }: { isActive: boolean }) =>
  cn(
    "inline-flex items-center gap-1.5 rounded-md px-3 py-1.5 text-sm font-medium transition-colors",
    isActive ? "bg-secondary text-foreground" : "text-muted-foreground hover:text-foreground",
  );

export function AppLayout() {
  return (
    <div className="flex h-dvh flex-col">
      <header className="flex h-14 shrink-0 items-center gap-6 border-b px-4">
        <NavLink to="/" className="flex items-center gap-2 font-semibold tracking-tight">
          <img src="/favicon.svg" alt="" className="size-6" />
          DocSearch
        </NavLink>
        <nav aria-label="Main" className="flex items-center gap-1">
          <NavLink to="/" className={navClass} end>
            <MessagesSquare className="size-4" />
            Ask
          </NavLink>
          <NavLink to="/library" className={navClass}>
            <BookOpen className="size-4" />
            Library
          </NavLink>
        </nav>
        <div className="ml-auto flex min-w-0 items-center gap-4">
          <p className="hidden text-xs text-muted-foreground lg:block">
            Answers with citations from the library, asked in English, Russian or Swedish
          </p>
          <UserMenu />
        </div>
      </header>
      <main className="min-h-0 flex-1">
        <Outlet />
      </main>
    </div>
  );
}
