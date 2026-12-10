import { z } from "zod";

export const TRIP_NAME_MAX_LENGTH = 100;

// Copy from the F2 spec, "States & errors". The keys for the name errors are the server's error codes.
export const tripMessages = {
  trip_name_required: "Enter a trip name.",
  trip_name_too_long: "Trip names can be up to 100 characters.",
  trip_not_found: "This trip couldn't be found. It may have been deleted.",
  server_error: "Something went wrong. Please try again.",
  list_empty: "You don't have any trips yet. Create one to start tracking spending.",
} as const;

// The name is trimmed before it is checked, as the server does (F2.R1).
export const tripNameSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, tripMessages.trip_name_required)
    .max(TRIP_NAME_MAX_LENGTH, tripMessages.trip_name_too_long),
});

export type NewTripValues = z.infer<typeof tripNameSchema>;

// Returns the copy for a name error code from the server, or null for any other code.
export function tripNameErrorMessage(code: string): string | null {
  if (code === "trip_name_required" || code === "trip_name_too_long") {
    return tripMessages[code];
  }
  return null;
}
