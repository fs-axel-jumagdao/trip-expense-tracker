import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, render, screen } from "@testing-library/react";
import { AxiosError, type AxiosResponse } from "axios";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { getTrip, type Trip } from "../../features/trips/api/tripsApi";
import { AppRoutes } from "../../routes/AppRoutes";

// Only the network call is replaced. The real error parsing still runs.
vi.mock("../../features/trips/api/tripsApi", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("../../features/trips/api/tripsApi")>();
  return {
    ...actual,
    getTrip: vi.fn(),
  };
});

const getTripMock = vi.mocked(getTrip);

const LISBON: Trip = {
  id: "11111111-1111-1111-1111-111111111111",
  name: "Lisbon 2026",
  createdAt: "2026-12-01T10:00:00Z",
};

const NOT_FOUND_MESSAGE = "This trip couldn't be found. It may have been deleted.";

// Builds the error an Axios request throws for a response with this status.
function httpError(status: number): AxiosError {
  const error = new AxiosError(`Request failed with status code ${status}`);
  error.response = { status } as AxiosResponse;
  return error;
}

// Renders the real routes at the trip's path, each render with its own query client and router.
function renderTripPage(tripId: string) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[`/trips/${tripId}`]}>
        <AppRoutes />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

beforeEach(() => {
  vi.resetAllMocks();
});

// Vitest globals are off, so Testing Library does not clean up between tests on its own.
afterEach(() => {
  cleanup();
});

describe("Trip page", () => {
  it("F2.AC1 shows the name of the trip the owner created as the heading", async () => {
    getTripMock.mockResolvedValue(LISBON);
    renderTripPage(LISBON.id);

    expect(
      await screen.findByRole("heading", { level: 1, name: "Lisbon 2026" }),
    ).toBeInTheDocument();
    expect(getTripMock).toHaveBeenCalledWith(LISBON.id);
  });

  it("F2.AC9 shows the not-found message in an alert when another user's trip is opened", async () => {
    getTripMock.mockRejectedValue(httpError(404));
    renderTripPage(LISBON.id);

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent(NOT_FOUND_MESSAGE);
    expect(screen.queryByRole("heading", { level: 1 })).not.toBeInTheDocument();
  });

  // Not one of this task's ACs: it checks the shared 401 redirect that the trip screens use.
  it("redirects a visitor without a session to Log in on 401", async () => {
    getTripMock.mockRejectedValue(httpError(401));
    renderTripPage(LISBON.id);

    expect(await screen.findByRole("heading", { name: "Log in" })).toBeInTheDocument();
  });
});
