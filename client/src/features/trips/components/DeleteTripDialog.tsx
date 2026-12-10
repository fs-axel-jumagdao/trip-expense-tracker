import { useMutation } from "@tanstack/react-query";
import { useEffect, useRef, type KeyboardEvent } from "react";
import { useRedirectOnUnauthorized } from "../../../routes/redirectOnUnauthorized";
import { deleteTrip, isNotFoundError, type Trip } from "../api/tripsApi";
import { tripMessages } from "../schemas/tripSchemas";

export interface DeleteTripDialogProps {
  trip: Trip;
  onCancel: () => void;
  onDeleted: () => void;
  onNotFound: () => void;
}

// A modal confirmation. Escape and Cancel close it without changing anything (F2.AC8).
export function DeleteTripDialog({
  trip,
  onCancel,
  onDeleted,
  onNotFound,
}: DeleteTripDialogProps) {
  const redirectOnUnauthorized = useRedirectOnUnauthorized();
  const dialogRef = useRef<HTMLDivElement>(null);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const mutation = useMutation({
    mutationFn: (tripId: string) => deleteTrip(tripId),
  });

  // Focus moves into the dialog when it opens. Cancel is the focused button, so Enter does not delete by accident.
  useEffect(() => {
    cancelRef.current?.focus();
  }, []);

  const confirmDelete = async () => {
    try {
      await mutation.mutateAsync(trip.id);
    } catch (error) {
      if (isNotFoundError(error)) {
        onNotFound();
        return;
      }
      redirectOnUnauthorized(error);
      return;
    }
    onDeleted();
  };

  // Keeps Tab and Shift+Tab inside the dialog, since it is modal.
  const keepFocusInside = (event: KeyboardEvent<HTMLDivElement>) => {
    const buttons: HTMLButtonElement[] = Array.from(
      dialogRef.current?.querySelectorAll<HTMLButtonElement>("button:not(:disabled)") ?? [],
    );
    const first = buttons.at(0);
    const last = buttons.at(-1);
    if (!first || !last) {
      return;
    }
    if (event.shiftKey && document.activeElement === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && document.activeElement === last) {
      event.preventDefault();
      first.focus();
    }
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    if (event.key === "Escape") {
      event.preventDefault();
      onCancel();
    } else if (event.key === "Tab") {
      keepFocusInside(event);
    }
  };

  return (
    <div className="dialog-backdrop">
      <div
        ref={dialogRef}
        className="dialog"
        role="dialog"
        aria-modal="true"
        aria-labelledby="delete-trip-title"
        aria-describedby="delete-trip-body"
        onKeyDown={handleKeyDown}
      >
        <h2 id="delete-trip-title">Delete this trip?</h2>
        <p id="delete-trip-body">
          {`${trip.name} and everything in it will be removed: its people, expenses and payments. This can't be undone.`}
        </p>
        {mutation.isError && (
          <p className="alert" role="alert">{tripMessages.server_error}</p>
        )}
        <button
          type="button"
          className="btn btn-danger"
          onClick={() => void confirmDelete()}
          disabled={mutation.isPending}
        >
          Delete trip
        </button>
        <button type="button" className="btn btn-quiet" ref={cancelRef} onClick={onCancel}>
          Cancel
        </button>
      </div>
    </div>
  );
}
