import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import type { ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { logoutAccount } from "../../features/auth/api/authApi";
import { LogoutButton } from "../../features/auth/components/LogoutButton";

vi.mock("../../features/auth/api/authApi", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("../../features/auth/api/authApi")>();
  return { ...actual, logoutAccount: vi.fn() };
});

const logoutMock = vi.mocked(logoutAccount);

function renderWithQuery(ui: ReactElement) {
  const queryClient = new QueryClient();
  return render(
    <QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>,
  );
}

beforeEach(() => {
  vi.resetAllMocks();
});

// Vitest globals are off, so Testing Library does not clean up between tests on its own.
afterEach(() => {
  cleanup();
});

describe("LogoutButton", () => {
  it("F1.AC7 ends the session and calls onDone", async () => {
    logoutMock.mockResolvedValue(undefined);
    const onDone = vi.fn();
    renderWithQuery(<LogoutButton onDone={onDone} />);

    fireEvent.click(screen.getByRole("button", { name: "Log out" }));

    await waitFor(() => expect(onDone).toHaveBeenCalledTimes(1));
    expect(logoutMock).toHaveBeenCalledTimes(1);
  });

  it("F1.AC7 still calls onDone when the session was already gone (401)", async () => {
    logoutMock.mockRejectedValue(new Error("401"));
    const onDone = vi.fn();
    renderWithQuery(<LogoutButton onDone={onDone} />);

    fireEvent.click(screen.getByRole("button", { name: "Log out" }));

    await waitFor(() => expect(onDone).toHaveBeenCalledTimes(1));
  });
});
