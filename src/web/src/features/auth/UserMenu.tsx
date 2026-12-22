import { LogIn, LogOut } from "lucide-react";
import { Link, useLocation, useNavigate } from "react-router";
import { errorMessage } from "@/api/client";
import { Button } from "@/components/ui/button";
import { anonymousUser, signInUrl, useCurrentUser, useLogout, useSetUser } from "./auth";

/** The header's account part (I18): "Sign in" for a visitor; the email, an admin badge and "Sign out" for a user. */
export function UserMenu() {
  const location = useLocation();
  const navigate = useNavigate();
  const user = useCurrentUser();
  const logout = useLogout();
  const setUser = useSetUser();

  // Nothing while the first answer is on its way: no "Sign in" flash for a signed-in user.
  if (user.isPending) {
    return null;
  }

  if (!user.data?.authenticated) {
    // The sign-in page has its own form; an unreadable `me` counts as anonymous.
    if (location.pathname === "/sign-in") {
      return null;
    }
    return (
      <Button asChild variant="ghost" size="sm">
        <Link to={signInUrl(location.pathname + location.search)}>
          <LogIn aria-hidden />
          Sign in
        </Link>
      </Button>
    );
  }

  const signOut = () => {
    logout.mutate(undefined, {
      onSuccess: () => {
        // Leave a stored conversation first: after signing out it belongs to someone else.
        void Promise.resolve(navigate("/")).then(() => {
          setUser(anonymousUser);
        });
      },
    });
  };

  return (
    <div className="flex min-w-0 items-center gap-2">
      <span className="max-w-48 truncate text-sm" title={user.data.email ?? undefined}>
        {user.data.email}
      </span>
      {user.data.roles.includes("admin") ? (
        <span className="rounded-sm bg-secondary px-1.5 py-0.5 text-xs font-medium text-secondary-foreground">
          admin
        </span>
      ) : null}
      <Button
        variant="ghost"
        size="sm"
        onClick={signOut}
        disabled={logout.isPending}
        title={logout.isError ? errorMessage(logout.error) : undefined}
      >
        <LogOut aria-hidden />
        Sign out
      </Button>
    </div>
  );
}
