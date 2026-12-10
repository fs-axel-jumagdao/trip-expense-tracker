import { useQuery, useQueryClient } from "@tanstack/react-query";
import { useEffect, useRef, useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { useRedirectOnUnauthorized } from "../../../routes/redirectOnUnauthorized";
import {
  isUnauthorizedError,
  listTrips,
  TRIPS_QUERY_KEY,
  type Trip,
} from "../api/tripsApi";
import { tripMessages } from "../schemas/tripSchemas";
import { DeleteTripDialog } from "./DeleteTripDialog";

interface PendingDelete {
  trip: Trip;
  // The Delete control that opened the dialog. Focus returns to it on cancel.
  trigger: HTMLButtonElement;
}

// Newest first comes from the server (F2.R4, F2.AC6).
export function TripList() {
  const queryClient = useQueryClient();
  const redirectOnUnauthorized = useRedirectOnUnauthorized();
  const headingRef = useRef<HTMLHeadingElement>(null);
  const [pendingDelete, setPendingDelete] = useState<PendingDelete | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const tripsQuery = useQuery({
    queryKey: TRIPS_QUERY_KEY,
    queryFn: listTrips,
    // A 401 will not succeed on retry, so the visitor is sent to Log in without waiting.
    retry: (failureCount, error) => !isUnauthorizedError(error) && failureCount < 2,
  });
  const loadError = tripsQuery.error;

  useEffect(() => {
    if (loadError !== null) {
      redirectOnUnauthorized(loadError);
    }
  }, [loadError, redirectOnUnauthorized]);

  const cancelDelete = () => {
    const trigger = pendingDelete?.trigger;
    setPendingDelete(null);
    if (trigger?.isConnected) {
      trigger.focus();
    } else {
      headingRef.current?.focus();
    }
  };

  const finishDelete = (message: string | null) => {
    setPendingDelete(null);
    setNotice(message);
    void queryClient.invalidateQueries({ queryKey: TRIPS_QUERY_KEY });
    headingRef.current?.focus();
  };

  let content: ReactNode;
  if (tripsQuery.isPending) {
    content = <p>Loading your trips…</p>;
  } else if (tripsQuery.isError) {
    content = <p className="alert" role="alert">{tripMessages.server_error}</p>;
  } else if (tripsQuery.data.length === 0) {
    content = <p className="empty-state">{tripMessages.list_empty}</p>;
  } else {
    content = (
      <ul className="trip-list" aria-label="Your trips">
        {tripsQuery.data.map((trip) => (
          <li key={trip.id}>
            <Link to={`/trips/${trip.id}`} aria-label={`Open ${trip.name}`}>
              {trip.name}
            </Link>{" "}
            <button
              type="button"
              className="btn btn-quiet"
              aria-label={`Delete ${trip.name}`}
              onClick={(event) =>
                setPendingDelete({ trip, trigger: event.currentTarget })
              }
            >
              Delete
            </button>
          </li>
        ))}
      </ul>
    );
  }

  return (
    <div>
      <div className="page-header">
        <h1 ref={headingRef} tabIndex={-1}>
          Trips
        </h1>
        <Link to="/trips/new" className="btn btn-primary">
          New trip
        </Link>
      </div>
      {notice && <p className="alert" role="alert">{notice}</p>}
      {content}
      {pendingDelete && (
        <DeleteTripDialog
          trip={pendingDelete.trip}
          onCancel={cancelDelete}
          onDeleted={() => finishDelete(null)}
          onNotFound={() => finishDelete(tripMessages.trip_not_found)}
        />
      )}
    </div>
  );
}
