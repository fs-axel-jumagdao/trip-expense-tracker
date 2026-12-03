import axios, { isAxiosError } from "axios";

export interface RegisterRequest {
  email: string;
  password: string;
  confirmPassword: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface ApiFieldError {
  field: string;
  code: string;
  message: string;
}

// The session is a server-side cookie. The client never reads or stores a token.
const authClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  withCredentials: true,
});

export async function registerAccount(request: RegisterRequest): Promise<void> {
  await authClient.post("/api/auth/register", request);
}

export async function loginAccount(request: LoginRequest): Promise<void> {
  await authClient.post("/api/auth/login", request);
}

// Ends every session of the user, on all devices (F1.R9). The server answers 401 when no session is left.
export async function logoutAccount(): Promise<void> {
  await authClient.post("/api/auth/logout");
}

function isApiFieldError(value: unknown): value is ApiFieldError {
  if (typeof value !== "object" || value === null) {
    return false;
  }
  return (
    "field" in value &&
    typeof value.field === "string" &&
    "code" in value &&
    typeof value.code === "string" &&
    "message" in value &&
    typeof value.message === "string"
  );
}

// Returns the field errors from a 400 response, or null when the failure has no field errors.
export function getApiFieldErrors(error: unknown): ApiFieldError[] | null {
  if (!isAxiosError(error) || !error.response || error.response.status !== 400) {
    return null;
  }
  const body: unknown = error.response.data;
  if (typeof body !== "object" || body === null || !("errors" in body)) {
    return null;
  }
  if (!Array.isArray(body.errors)) {
    return null;
  }
  const fieldErrors = body.errors.filter(isApiFieldError);
  return fieldErrors.length > 0 ? fieldErrors : null;
}
