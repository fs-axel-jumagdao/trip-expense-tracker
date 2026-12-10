import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen, waitFor, within } from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  createTrip,
  deleteTrip,
  getTrip,
  listTrips,
  type Trip,
} from "../../features/trips/api/tripsApi";
import { AppRoutes } from "../../routes/AppRoutes";

// Only the network calls are replaced. The real error parsing still runs.
vi.mock("../../features/trips/api/tripsApi", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("../../features/trips/api/tripsApi")>();
  return {
    ...actual,
    listTrips: vi.fn(),
    createTrip: vi.fn(),
    deleteTrip: vi.fn(),
    getTrip: vi.fn(),
  };
});

const listMock = vi.mocked(listTrips);
const createMock = vi.mocked(createTrip);
const deleteMock = vi.mocked(deleteTrip);
const getMock = vi.mocked(getTrip);

const LISBON: Trip = {
  id: "11111111-1111-1111-1111-111111111111",
  name: "Lisbon 2026",
  createdAt: "2026-12-01T10:00:00Z",
};

const NEW_TRIP_ID = "22222222-2222-2222-2222-222222222222";

// Renders the real routes at a path, each render with its own query client and router.
function renderAt(path: string) {
  const queryClient = new QueryClient({
    defaultOptions: { queries: { retry: false } },
  });
  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter initialEntries={[path]}>
        <AppRoutes />
      </MemoryRouter>
    </QueryClientProvider>,
  );
}

const EMPTY_MESSAGE =
  "You don't have any trips yet. Create one to start tracking spending.";

beforeEach(() => {
  vi.resetAllMocks();
});

// Vitest globals are off, so Testing Library does not clean up between tests on its own.
afterEach(() => {
  cleanup();
});

describe("Trip list", () => {
  it("F2.AC11 shows the empty state when the user has no trips", async () => {
    listMock.mockResolvedValue([]);
    renderAt("/trips");

    expect(await screen.findByText(EMPTY_MESSAGE)).toBeInTheDocument();
  });

  it("F2.AC8 keeps the trip and does not call delete when the dialog is cancelled", async () => {
    listMock.mockResolvedValue([LISBON]);
    renderAt("/trips");

    fireEvent.click(await screen.findByRole("button", { name: "Delete Lisbon 2026" }));
    const dialog = screen.getByRole("dialog", { name: "Delete this trip?" });
    fireEvent.click(within(dialog).getByRole("button", { name: "Cancel" }));

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(deleteMock).not.toHaveBeenCalled();
    expect(screen.getByRole("link", { name: "Open Lisbon 2026" })).toBeInTheDocument();
  });

  it("F2.AC8 closes the dialog on Escape without deleting, and returns focus to Delete", async () => {
    listMock.mockResolvedValue([LISBON]);
    renderAt("/trips");

    const deleteButton = await screen.findByRole("button", { name: "Delete Lisbon 2026" });
    fireEvent.click(deleteButton);
    fireEvent.keyDown(screen.getByRole("dialog"), { key: "Escape" });

    await waitFor(() => expect(screen.queryByRole("dialog")).not.toBeInTheDocument());
    expect(deleteMock).not.toHaveBeenCalled();
    expect(deleteButton).toHaveFocus();
  });
});

describe("New trip form", () => {
  it("F2.AC1 creates the trip and opens its page", async () => {
    const created: Trip = {
      id: NEW_TRIP_ID,
      name: "Lisbon 2026",
      createdAt: "2026-12-04T09:00:00Z",
    };
    createMock.mockResolvedValue(created);
    getMock.mockResolvedValue(created);
    renderAt("/trips/new");

    fireEvent.change(screen.getByLabelText("Trip name"), {
      target: { value: "Lisbon 2026" },
    });
    fireEvent.click(screen.getByRole("button", { name: "Create trip" }));

    expect(await screen.findByRole("heading", { name: "Lisbon 2026" })).toBeInTheDocument();
    expect(createMock).toHaveBeenCalledWith({ name: "Lisbon 2026" });
  });

  it("F2.AC2 shows the required message for a name of only spaces and does not create", async () => {
    renderAt("/trips/new");

    fireEvent.change(screen.getByLabelText("Trip name"), {
      target: { value: "     " },
    });
    fireEvent.click(screen.getByRole("button", { name: "Create trip" }));

    expect(await screen.findByText("Enter a trip name.")).toBeInTheDocument();
    expect(screen.getByLabelText("Trip name")).toHaveAccessibleDescription(
      "Enter a trip name.",
    );
    expect(createMock).not.toHaveBeenCalled();
  });

  it("F2.AC3 shows the length message for 101 characters and does not create", async () => {
    renderAt("/trips/new");

    fireEvent.change(screen.getByLabelText("Trip name"), {
      target: { value: "a".repeat(101) },
    });
    fireEvent.click(screen.getByRole("button", { name: "Create trip" }));

    expect(
      await screen.findByText("Trip names can be up to 100 characters."),
    ).toBeInTheDocument();
    expect(createMock).not.toHaveBeenCalled();
  });

  it("F2.AC3 accepts a name of exactly 100 characters", async () => {
    const name = "a".repeat(100);
    const created: Trip = { id: NEW_TRIP_ID, name, createdAt: "2026-12-04T09:00:00Z" };
    createMock.mockResolvedValue(created);
    getMock.mockResolvedValue(created);
    renderAt("/trips/new");

    fireEvent.change(screen.getByLabelText("Trip name"), { target: { value: name } });
    fireEvent.click(screen.getByRole("button", { name: "Create trip" }));

    expect(await screen.findByRole("heading", { name })).toBeInTheDocument();
    expect(createMock).toHaveBeenCalledWith({ name });
  });

  it("F2.AC13 asks only for a name and sends only the name", async () => {
    createMock.mockResolvedValue({
      id: NEW_TRIP_ID,
      name: "Lisbon 2026",
      createdAt: "2026-12-04T09:00:00Z",
    });
    const { container } = renderAt("/trips/new");

    expect(container.querySelectorAll("input, select, textarea")).toHaveLength(1);
    const nameField = screen.getByRole("textbox", { name: "Trip name" });
    expect(screen.getAllByRole("textbox")).toEqual([nameField]);

    fireEvent.change(nameField, { target: { value: "Lisbon 2026" } });
    fireEvent.click(screen.getByRole("button", { name: "Create trip" }));

    await waitFor(() => expect(createMock).toHaveBeenCalledTimes(1));
    expect(createMock).toHaveBeenCalledWith({ name: "Lisbon 2026" });
  });
});
