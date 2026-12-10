import { createContext, useContext } from "react";

export type UnauthorizedHandler = (error: unknown) => void;

// Provided by RequireAuth. Kept in its own file so RequireAuth.tsx exports only components.
export const RedirectOnUnauthorizedContext = createContext<UnauthorizedHandler | null>(
  null,
);

// Returns a handler for trip request errors. A 401 sends the visitor to Log in; any other error is
// left for the caller to handle.
export function useRedirectOnUnauthorized(): UnauthorizedHandler {
  const handler = useContext(RedirectOnUnauthorizedContext);
  if (handler === null) {
    throw new Error("useRedirectOnUnauthorized must be used inside RequireAuth.");
  }
  return handler;
}
