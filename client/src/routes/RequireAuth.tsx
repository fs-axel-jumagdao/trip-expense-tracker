import { isAxiosError } from "axios";
import { useCallback } from "react";
import { Outlet, useLocation, useNavigate } from "react-router-dom";
import {
  RedirectOnUnauthorizedContext,
  type UnauthorizedHandler,
} from "./redirectOnUnauthorized";

const LOGIN_PATH = "/login";

// Stored in the login route's location state, so a successful login can return to the page asked for.
export interface LoginReturnState {
  from: string;
}

// Layout route for the pages that need a session. The server enforces the session (a trip request
// without one gets 401). This component cannot check the session itself, so it only supplies the
// redirect that a 401 from a trip request uses.
export function RequireAuth() {
  const { pathname, search, hash } = useLocation();
  const navigate = useNavigate();

  const redirectOnUnauthorized = useCallback<UnauthorizedHandler>(
    (error) => {
      if (!isUnauthorizedResponse(error)) {
        return;
      }
      const state: LoginReturnState = { from: pathname + search + hash };
      navigate(LOGIN_PATH, { state, replace: true });
    },
    [pathname, search, hash, navigate],
  );

  return (
    <RedirectOnUnauthorizedContext.Provider value={redirectOnUnauthorized}>
      <Outlet />
    </RedirectOnUnauthorizedContext.Provider>
  );
}

function isUnauthorizedResponse(error: unknown): boolean {
  return isAxiosError(error) && error.response?.status === 401;
}
