import { useQuery } from "@tanstack/react-query";
import { useEffect } from "react";
import { useParams } from "react-router-dom";
import { useRedirectOnUnauthorized } from "../../../routes/redirectOnUnauthorized";
import { getTrip, isNotFoundError, isUnauthorizedError } from "../api/tripsApi";
import { tripMessages } from "../schemas/tripSchemas";

// Shows one trip by its name (F2.AC1). The sections for people and expenses are added by later features.
export function TripPage() {
  const { tripId = "" } = useParams();
  const redirectOnUnauthorized = useRedirectOnUnauthorized();

  const tripQuery = useQuery({
    queryKey: ["trips", tripId],
    queryFn: () => getTrip(tripId),
    // A 401 or 404 will not succeed on retry, so they are not retried.
    retry: (failureCount, error) =>
      !isUnauthorizedError(error) && !isNotFoundError(error) && failureCount < 2,
  });
  const loadError = tripQuery.error;

  useEffect(() => {
    if (loadError !== null) {
      redirectOnUnauthorized(loadError);
    }
  }, [loadError, redirectOnUnauthorized]);

  if (tripQuery.isPending) {
    return <main>Loading…</main>;
  }

  if (tripQuery.isError) {
    if (isUnauthorizedError(tripQuery.error)) {
      // The redirect to Log in is already under way.
      return null;
    }
    const message = isNotFoundError(tripQuery.error)
      ? tripMessages.trip_not_found
      : tripMessages.server_error;
    return (
      <main>
        <p role="alert">{message}</p>
      </main>
    );
  }

  return (
    <main>
      <h1>{tripQuery.data.name}</h1>
    </main>
  );
}
