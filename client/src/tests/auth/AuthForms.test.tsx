import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";
import { AxiosError, type AxiosResponse } from "axios";
import type { ReactElement } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import {
  loginAccount,
  registerAccount,
} from "../../features/auth/api/authApi";
import { LoginForm } from "../../features/auth/components/LoginForm";
import { RegisterForm } from "../../features/auth/components/RegisterForm";

// Only the network calls are replaced. The real error parsing still runs.
vi.mock("../../features/auth/api/authApi", async (importOriginal) => {
  const actual =
    await importOriginal<typeof import("../../features/auth/api/authApi")>();
  return { ...actual, registerAccount: vi.fn(), loginAccount: vi.fn() };
});

const registerMock = vi.mocked(registerAccount);
const loginMock = vi.mocked(loginAccount);

function renderWithQuery(ui: ReactElement) {
  const queryClient = new QueryClient();
  return render(
    <QueryClientProvider client={queryClient}>{ui}</QueryClientProvider>,
  );
}

// Builds the Axios error the real client throws for a 400 response with this body.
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

function submit(buttonName: string): void {
  fireEvent.click(screen.getByRole("button", { name: buttonName }));
}

beforeEach(() => {
  vi.resetAllMocks();
});

// Vitest globals are off, so Testing Library does not clean up between tests on its own.
afterEach(() => {
  cleanup();
});

describe("RegisterForm", () => {
  it("F1.AC1 shows the password length message and does not send a 7-character password", async () => {
    renderWithQuery(<RegisterForm onSuccess={vi.fn()} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "1234567");
    fillField("Confirm password", "1234567");
    submit("Create account");

    expect(
      await screen.findByText("Your password must be at least 8 characters."),
    ).toBeInTheDocument();
    expect(registerMock).not.toHaveBeenCalled();
  });

  it("F1.AC1 shows the mismatch message when the confirm password differs", async () => {
    renderWithQuery(<RegisterForm onSuccess={vi.fn()} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    fillField("Confirm password", "password124");
    submit("Create account");

    expect(
      await screen.findByText("The passwords don't match. Check both fields."),
    ).toBeInTheDocument();
    expect(registerMock).not.toHaveBeenCalled();
  });

  it("F1.AC1 creates the account and calls onSuccess", async () => {
    registerMock.mockResolvedValue(undefined);
    const onSuccess = vi.fn();
    renderWithQuery(<RegisterForm onSuccess={onSuccess} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    fillField("Confirm password", "password123");
    submit("Create account");

    await waitFor(() => expect(onSuccess).toHaveBeenCalledTimes(1));
    expect(registerMock).toHaveBeenCalledWith({
      email: "sam@example.com",
      password: "password123",
      confirmPassword: "password123",
    });
  });

  it("F1.AC1 shows the duplicate-email message under the email field", async () => {
    registerMock.mockRejectedValue(
      apiFailure(400, {
        errors: [{ field: "email", code: "email_taken", message: "taken" }],
      }),
    );
    const onSuccess = vi.fn();
    renderWithQuery(<RegisterForm onSuccess={onSuccess} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    fillField("Confirm password", "password123");
    submit("Create account");

    const message = "An account with this email already exists. Log in instead.";
    expect(await screen.findByText(message)).toBeInTheDocument();
    expect(screen.getByLabelText("Email")).toHaveAccessibleDescription(message);
    expect(onSuccess).not.toHaveBeenCalled();
  });

  it("F1.AC1 disables the button and shows the loading label while the request is in flight", async () => {
    registerMock.mockReturnValue(new Promise<void>(() => {}));
    renderWithQuery(<RegisterForm onSuccess={vi.fn()} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    fillField("Confirm password", "password123");
    submit("Create account");

    const pendingButton = await screen.findByRole("button", {
      name: "Creating account…",
    });
    expect(pendingButton).toBeDisabled();
  });
});

describe("LoginForm", () => {
  it("F1.AC6 shows the generic error above the form and clears the password on wrong credentials", async () => {
    loginMock.mockRejectedValue(
      apiFailure(400, {
        errors: [
          { field: "email", code: "credentials_invalid", message: "invalid" },
        ],
      }),
    );
    const onSuccess = vi.fn();
    renderWithQuery(<LoginForm onSuccess={onSuccess} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "wrong-password");
    submit("Log in");

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("Email or password is incorrect");
    expect(
      alert.compareDocumentPosition(screen.getByLabelText("Email")) &
        Node.DOCUMENT_POSITION_FOLLOWING,
    ).toBeTruthy();
    expect(screen.getByLabelText("Password")).toHaveValue("");
    expect(onSuccess).not.toHaveBeenCalled();
  });

  it("F1.AC6 shows the same message for an unknown email", async () => {
    loginMock.mockRejectedValue(
      apiFailure(400, {
        errors: [
          { field: "email", code: "credentials_invalid", message: "invalid" },
        ],
      }),
    );
    renderWithQuery(<LoginForm onSuccess={vi.fn()} />);

    fillField("Email", "nobody@example.com");
    fillField("Password", "password123");
    submit("Log in");

    expect(await screen.findByRole("alert")).toHaveTextContent(
      "Email or password is incorrect",
    );
  });

  it("F1.AC6 logs in and calls onSuccess when the credentials are correct", async () => {
    loginMock.mockResolvedValue(undefined);
    const onSuccess = vi.fn();
    renderWithQuery(<LoginForm onSuccess={onSuccess} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    submit("Log in");

    await waitFor(() => expect(onSuccess).toHaveBeenCalledTimes(1));
    expect(loginMock).toHaveBeenCalledWith({
      email: "sam@example.com",
      password: "password123",
    });
  });

  it("F1.AC6 disables the button and shows the loading label while the request is in flight", async () => {
    loginMock.mockReturnValue(new Promise<void>(() => {}));
    renderWithQuery(<LoginForm onSuccess={vi.fn()} />);

    fillField("Email", "sam@example.com");
    fillField("Password", "password123");
    submit("Log in");

    const pendingButton = await screen.findByRole("button", {
      name: "Logging in…",
    });
    expect(pendingButton).toBeDisabled();
  });
});
