import { useState, type SyntheticEvent } from "react";
import { Link, Navigate, useNavigate, useSearchParams } from "react-router";
import { ApiError, errorMessage } from "@/api/client";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Label } from "@/components/ui/label";
import { safeNextPath, useCurrentUser, useLogin, useRegister } from "@/features/auth/auth";

/** Same limits as the API (spec 12): passwords of 8–128 characters, no composition rules. */
const passwordMinLength = 8;
const passwordMaxLength = 128;

type Mode = "sign-in" | "register";
type Field = "email" | "password";

/**
 * Sign in or create an account (I18, spec 10 §2): `/sign-in?next=/c/…`, `&mode=register` for the second form. Both
 * return to `next` (a path of this app only) and reset the cached data, which depends on who the visitor is.
 */
export function SignInPage() {
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const rawNext = searchParams.get("next");
  const next = safeNextPath(rawNext);
  const mode: Mode = searchParams.get("mode") === "register" ? "register" : "sign-in";
  const user = useCurrentUser();
  const login = useLogin();
  const register = useRegister();
  const mutation = mode === "sign-in" ? login : register;
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");

  // Already signed in (an old tab, the Back button): nothing to do here.
  if (user.data?.authenticated && !login.isSuccess && !register.isSuccess) {
    return <Navigate to={next} replace />;
  }

  const onSubmit = (event: SyntheticEvent<HTMLFormElement>) => {
    event.preventDefault();
    mutation.mutate(
      { email: email.trim(), password },
      {
        onSuccess: () => {
          void navigate(next, { replace: true });
        },
      },
    );
  };

  const switchTo = (other: Mode) => {
    const params = new URLSearchParams();
    if (rawNext !== null) {
      params.set("next", next);
    }
    if (other === "register") {
      params.set("mode", "register");
    }
    const query = params.toString();
    return query === "" ? "/sign-in" : `/sign-in?${query}`;
  };

  const { fieldErrors, otherErrors } = problemErrors(mutation.error);
  const title = mode === "sign-in" ? "Sign in" : "Create account";

  return (
    <div className="h-full overflow-y-auto">
      <section className="mx-auto flex w-full max-w-sm flex-col gap-6 px-4 py-12">
        <div className="space-y-2">
          <h1 className="text-2xl font-semibold tracking-tight">{title}</h1>
          <p className="text-sm text-muted-foreground">
            {mode === "sign-in"
              ? "Signed-in users can read the documents shared with them and keep their conversations."
              : "An account keeps your conversations; an administrator can share more documents with it."}
          </p>
        </div>

        <form onSubmit={onSubmit} className="flex flex-col gap-4">
          <div className="flex flex-col gap-2">
            <Label htmlFor="auth-email">Email</Label>
            <Input
              id="auth-email"
              type="email"
              name="email"
              autoComplete="email"
              required
              maxLength={256}
              value={email}
              aria-invalid={fieldErrors.email ? true : undefined}
              aria-describedby={fieldErrors.email ? "auth-email-error" : undefined}
              onChange={(event) => {
                setEmail(event.target.value);
              }}
            />
            <FieldError id="auth-email-error" messages={fieldErrors.email} />
          </div>
          <div className="flex flex-col gap-2">
            <Label htmlFor="auth-password">Password</Label>
            <Input
              id="auth-password"
              type="password"
              name="password"
              autoComplete={mode === "sign-in" ? "current-password" : "new-password"}
              required
              minLength={mode === "register" ? passwordMinLength : undefined}
              maxLength={passwordMaxLength}
              value={password}
              aria-invalid={fieldErrors.password ? true : undefined}
              aria-describedby={
                [
                  mode === "register" ? "auth-password-hint" : null,
                  fieldErrors.password ? "auth-password-error" : null,
                ]
                  .filter(Boolean)
                  .join(" ") || undefined
              }
              onChange={(event) => {
                setPassword(event.target.value);
              }}
            />
            {mode === "register" ? (
              <p id="auth-password-hint" className="text-xs text-muted-foreground">
                At least {passwordMinLength} characters.
              </p>
            ) : null}
            <FieldError id="auth-password-error" messages={fieldErrors.password} />
          </div>

          {otherErrors.length > 0 ? (
            <div role="alert" className="space-y-1 text-sm text-destructive">
              {otherErrors.map((message) => (
                <p key={message}>{message}</p>
              ))}
            </div>
          ) : null}

          <Button type="submit" disabled={mutation.isPending}>
            {mutation.isPending ? "Please wait…" : title}
          </Button>
        </form>

        <p className="text-sm text-muted-foreground">
          {mode === "sign-in" ? "No account yet? " : "Already have an account? "}
          <Link
            to={switchTo(mode === "sign-in" ? "register" : "sign-in")}
            replace
            className="font-medium text-foreground underline underline-offset-4"
            onClick={() => {
              login.reset();
              register.reset();
            }}
          >
            {mode === "sign-in" ? "Create an account" : "Sign in instead"}
          </Link>
        </p>
      </section>
    </div>
  );
}

function FieldError({ id, messages }: { id: string; messages: string[] | undefined }) {
  if (!messages || messages.length === 0) {
    return null;
  }
  return (
    <p id={id} className="text-sm text-destructive">
      {messages.join(" ")}
    </p>
  );
}

/**
 * Splits a failed call into messages per field (a validation problem's `errors`, keyed `Email` / `Password`) and the
 * rest (a known `code`, other keys, or the problem's own text).
 */
function problemErrors(error: unknown): {
  fieldErrors: Partial<Record<Field, string[]>>;
  otherErrors: string[];
} {
  if (!error) {
    return { fieldErrors: {}, otherErrors: [] };
  }
  const fieldErrors: Partial<Record<Field, string[]>> = {};
  const otherErrors: string[] = [];
  const errors = error instanceof ApiError ? error.problem.errors : undefined;
  if (errors && Object.keys(errors).length > 0) {
    for (const [key, messages] of Object.entries(errors)) {
      const field = key.toLowerCase();
      if (field === "email" || field === "password") {
        fieldErrors[field] = [...(fieldErrors[field] ?? []), ...messages];
      } else {
        otherErrors.push(...messages);
      }
    }
    return { fieldErrors, otherErrors };
  }
  return { fieldErrors, otherErrors: [errorMessage(error)] };
}
