import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { AxiosError, type AxiosResponse } from "axios";
import { useEffect, useState, type ReactElement } from "react";
import { MemoryRouter, Route, Routes } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  loginAccount,
  registerAccount,
} from "../../features/auth/api/authApi";
import { AppRoutes, LoginPage } from "../../routes/AppRoutes";
import {
  RequireAuth,
  type LoginReturnState,
} from "../../routes/RequireAuth";
import { useRedirectOnUnauthorized } from "../../routes/redirectOnUnauthorized";

// Only the network calls are replaced. The real error parsing and routing still run.
vi.mock("../../features/auth/api/authApi", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("../../features/auth/api/authApi")>();
  return { ...actual, registerAccount: vi.fn(), loginAccount: vi.fn() };
});

const registerMock = vi.mocked(registerAccount);
const loginMock = vi.mocked(loginAccount);

// Stands in for a trip page until F2 builds one. It makes one trip request, as a trip page would.
const fetchTripMock = vi.fn<() => Promise<string>>();

function StubTripPage() {
  const redirectOnUnauthorized = useRedirectOnUnauthorized();
  const [trip, setTrip] = useState<string | null>(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    fetchTripMock().then(setTrip, (error: unknown) => {
      redirectOnUnauthorized(error);
      setFailed(true);
    });
  }, [redirectOnUnauthorized]);

  if (failed) {
    return <p>Could not load the trip.</p>;
  }
  return trip === null ? null : <h1>{trip}</h1>;
}

interface Entry {
  pathname: string;
  state?: LoginReturnState;
}

function renderInRouter(entry: Entry, routes: ReactElement) {
  return render(
    <QueryClientProvider client={new QueryClient()}>
      <MemoryRouter initialEntries={[entry]}>{routes}</MemoryRouter>
    </QueryClientProvider>,
  );
}

// A trip page inside RequireAuth, with the real login page at /login.
function renderTripRoutes(entry: Entry) {
  return renderInRouter(
    entry,
    <Routes>
      <Route path="/login" element={<LoginPage />} />
      <Route element={<RequireAuth />}>
        <Route path="/trips/:tripId" element={<StubTripPage />} />
      </Route>
    </Routes>,
  );
}

function renderAppRoutes(entry: Entry) {
  return renderInRouter(entry, <AppRoutes />);
}

// Builds the Axios error the real client throws for a response with this status.
function apiFailure(status: number, body: unknown): AxiosError {
  const response = {
    data: body,
    status,
    statusText: "",
    headers: {},
    config: {},
  } as AxiosResponse;
  return new AxiosError(
    "Request failed",
    "ERR_BAD_REQUEST",
    undefined,
    undefined,
    response,
  );
}

function fillField(label: string, value: string): void {
  fireEvent.change(screen.getByLabelText(label), { target: { value } });
}

function logIn(): void {
  fillField("Email", "sam@example.com");
  fillField("Password", "password123");
  fireEvent.click(screen.getByRole("button", { name: "Log in" }));
}

beforeEach(() => {
  vi.resetAllMocks();
});

// Vitest globals are off, so Testing Library does not clean up between tests on its own.
afterEach(() => {
  cleanup();
});

describe("RequireAuth", () => {
  it("F1.AC9 sends a trip request that gets 401 to Log in, without showing trip data", async () => {
    fetchTripMock.mockRejectedValue(apiFailure(401, {}));
    renderTripRoutes({ pathname: "/trips/42" });

    expect(
      await screen.findByRole("heading", { name: "Log in" }),
    ).toBeInTheDocument();
    expect(fetchTripMock).toHaveBeenCalledTimes(1);
    expect(screen.queryByText("Lisbon trip")).not.toBeInTheDocument();
  });

  it("F1.AC10 sends a logged-out visitor to log in and back to the trip after login", async () => {
    fetchTripMock
      .mockRejectedValueOnce(apiFailure(401, {}))
      .mockResolvedValue("Lisbon trip");
    loginMock.mockResolvedValue(undefined);
    renderTripRoutes({ pathname: "/trips/42" });

    await screen.findByRole("heading", { name: "Log in" });
    logIn();

    expect(
      await screen.findByRole("heading", { name: "Lisbon trip" }),
    ).toBeInTheDocument();
    expect(loginMock).toHaveBeenCalledWith({
      email: "sam@example.com",
      password: "password123",
    });
  });

  it("F1.AC10 keeps the visitor on the trip page when the trip request succeeds", async () => {
    fetchTripMock.mockResolvedValue("Lisbon trip");
    renderTripRoutes({ pathname: "/trips/42" });

    expect(
      await screen.findByRole("heading", { name: "Lisbon trip" }),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("heading", { name: "Log in" }),
    ).not.toBeInTheDocument();
  });

  it("F1.AC10 leaves a non-401 trip error on the page instead of redirecting", async () => {
    fetchTripMock.mockRejectedValue(apiFailure(500, {}));
    renderTripRoutes({ pathname: "/trips/42" });

    expect(
      await screen.findByText("Could not load the trip."),
    ).toBeInTheDocument();
    expect(
      screen.queryByRole("heading", { name: "Log in" }),
    ).not.toBeInTheDocument();
  });
});

describe("AppRoutes", () => {
  it("F1.AC10 sends a login with no return path to the trip list", async () => {
    loginMock.mockResolvedValue(undefined);
    renderAppRoutes({ pathname: "/login" });

    logIn();

    expect(await screen.findByRole("heading", { name: "Trips" })).toBeInTheDocument();
  });

  it("F1.AC10 ignores a return path that leaves the app and goes to the trip list", async () => {
    loginMock.mockResolvedValue(undefined);
    renderAppRoutes({
      pathname: "/login",
      state: { from: "//evil.example/steal" },
    });

    logIn();

    expect(await screen.findByRole("heading", { name: "Trips" })).toBeInTheDocument();
  });

  it("F1.AC1 sends a new user from the register screen to the trip list", async () => {
    registerMock.mockResolvedValue(undefined);
    renderAppRoutes({ pathname: "/register" });

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    fillField("Confirm password", "password123");
    fireEvent.click(screen.getByRole("button", { name: "Create account" }));

    expect(await screen.findByRole("heading", { name: "Trips" })).toBeInTheDocument();
  });
});
