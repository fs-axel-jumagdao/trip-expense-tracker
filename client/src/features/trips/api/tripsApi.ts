import axios, { isAxiosError } from "axios";

// The server sends ids as GUIDs, so the client keeps them as text.
export interface Trip {
  id: string;
  name: string;
  createdAt: string;
}

export interface CreateTripRequest {
  name: string;
}

export interface TripFieldError {
  field: string;
  code: string;
}

export const TRIPS_QUERY_KEY = ["trips"] as const;

// Same pattern as the auth client, with its own instance. The session is a server-side cookie.
const tripsClient = axios.create({
  baseURL: import.meta.env.VITE_API_URL,
  withCredentials: true,
});

export async function listTrips(): Promise<Trip[]> {
  const response = await tripsClient.get<{ items: Trip[] }>("/api/trips");
  return response.data.items;
}

export async function getTrip(tripId: string): Promise<Trip> {
  const response = await tripsClient.get<Trip>(`/api/trips/${encodeURIComponent(tripId)}`);
  return response.data;
}

export async function createTrip(request: CreateTripRequest): Promise<Trip> {
  const response = await tripsClient.post<Trip>("/api/trips", request);
  return response.data;
}

export async function deleteTrip(tripId: string): Promise<void> {
  await tripsClient.delete(`/api/trips/${encodeURIComponent(tripId)}`);
}

export function isUnauthorizedError(error: unknown): boolean {
  return isAxiosError(error) && error.response?.status === 401;
}

export function isNotFoundError(error: unknown): boolean {
  return isAxiosError(error) && error.response?.status === 404;
}

function isTripFieldError(value: unknown): value is TripFieldError {
  if (typeof value !== "object" || value === null) {
    return false;
  }
  return (
    "field" in value &&
    typeof value.field === "string" &&
    "code" in value &&
    typeof value.code === "string"
  );
}

// Returns the field errors from a 400 response, or null when the failure has no field errors.
export function getTripFieldErrors(error: unknown): TripFieldError[] | null {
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
  const fieldErrors = body.errors.filter(isTripFieldError);
  return fieldErrors.length > 0 ? fieldErrors : null;
}
