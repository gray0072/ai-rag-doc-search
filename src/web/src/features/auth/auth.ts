import { queryOptions, useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { apiFetch, apiPost } from "@/api/client";
import type { CurrentUser, LoginRequest, RegisterRequest } from "@/api/types";

// Users and access (I18, spec 12). The session is the HttpOnly cookie `ds_auth`: the browser sends it with every
// same-origin request, so the app only asks who the visitor is and tells the API to sign in or out.

export const anonymousUser: CurrentUser = {
  authenticated: false,
  email: null,
  roles: [],
  groups: [],
};

export function getMe(signal?: AbortSignal): Promise<CurrentUser> {
  return apiFetch<CurrentUser>("/api/auth/me", { signal });
}

export function login(request: LoginRequest): Promise<CurrentUser> {
  return apiPost<CurrentUser>("/api/auth/login", request);
}

export function register(request: RegisterRequest): Promise<CurrentUser> {
  return apiPost<CurrentUser>("/api/auth/register", request);
}

export function logout(): Promise<void> {
  return apiPost<undefined>("/api/auth/logout");
}

export const meQuery = queryOptions({
  queryKey: ["me"],
  queryFn: ({ signal }) => getMe(signal),
  // Changes only by signing in or out, which writes the new user into the cache.
  staleTime: 5 * 60_000,
});

/** The visitor: a signed-in user or `authenticated: false`. */
export function useCurrentUser() {
  return useQuery(meQuery);
}

/**
 * Signing in or out changes what the visitor may read (documents have access lists) and whose conversations are
 * listed: the new user goes into the cache, and every other query (books, chapters, conversations) is reset, so no
 * data of the previous visitor stays on the screen. Active queries fetch again.
 */
export function useSetUser() {
  const queryClient = useQueryClient();
  return (user: CurrentUser) => {
    queryClient.setQueryData(meQuery.queryKey, user);
    void queryClient.resetQueries({
      predicate: (query) => query.queryKey[0] !== meQuery.queryKey[0],
    });
  };
}

export function useLogin() {
  const setUser = useSetUser();
  return useMutation({ mutationFn: login, onSuccess: setUser });
}

export function useRegister() {
  const setUser = useSetUser();
  return useMutation({ mutationFn: register, onSuccess: setUser });
}

/** Signs out; the caller leaves the page first (a stored conversation is no longer readable). */
export function useLogout() {
  return useMutation({ mutationFn: logout });
}

/**
 * Where to go after signing in: only a path of this app. `//evil.example`, `/\evil.example` or `https://…` would make
 * the sign-in page an open redirect.
 */
export function safeNextPath(value: string | null): string {
  if (!value?.startsWith("/") || value.startsWith("//") || value.startsWith("/\\")) {
    return "/";
  }
  return value;
}

/** The sign-in page that returns to `path` afterwards. */
export function signInUrl(path: string): string {
  return `/sign-in?${new URLSearchParams({ next: path }).toString()}`;
}
