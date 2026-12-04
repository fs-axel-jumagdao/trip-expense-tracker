import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { useForm, type UseFormReturn } from "react-hook-form";
import { useRedirectOnUnauthorized } from "../../../routes/redirectOnUnauthorized";
import {
  createTrip,
  getTripFieldErrors,
  type CreateTripRequest,
  type Trip,
} from "../api/tripsApi";
import {
  tripMessages,
  tripNameErrorMessage,
  tripNameSchema,
  type NewTripValues,
} from "../schemas/tripSchemas";

interface NewTripFormProps {
  onSuccess: (trip: Trip) => void;
}

function showSubmitError(form: UseFormReturn<NewTripValues>, error: unknown): void {
  const fieldErrors = getTripFieldErrors(error);
  if (!fieldErrors) {
    form.setError("root", { message: tripMessages.server_error });
    return;
  }
  for (const fieldError of fieldErrors) {
    const nameMessage =
      fieldError.field === "name" ? tripNameErrorMessage(fieldError.code) : null;
    if (nameMessage) {
      form.setError("name", { type: fieldError.code, message: nameMessage });
    } else {
      form.setError("root", { message: tripMessages.server_error });
    }
  }
}

// The form asks only for a name (F2.AC13).
export function NewTripForm({ onSuccess }: NewTripFormProps) {
  const redirectOnUnauthorized = useRedirectOnUnauthorized();
  const form = useForm<NewTripValues>({
    resolver: zodResolver(tripNameSchema),
    defaultValues: { name: "" },
  });
  // Pass only the request: TanStack Query would otherwise also pass its mutation context as a second argument.
  const mutation = useMutation({
    mutationFn: (request: CreateTripRequest) => createTrip(request),
  });
  const isPending = mutation.isPending;
  const errors = form.formState.errors;

  const submit = async (values: NewTripValues) => {
    form.clearErrors("root");
    let trip: Trip;
    try {
      trip = await mutation.mutateAsync({ name: values.name });
    } catch (error) {
      redirectOnUnauthorized(error);
      showSubmitError(form, error);
      return;
    }
    onSuccess(trip);
  };

  return (
    <form className="form card" noValidate onSubmit={form.handleSubmit(submit)}>
      {errors.root && <p className="alert" role="alert">{errors.root.message}</p>}

      <div className="field">
        <label htmlFor="trip-name">Trip name</label>
        <input
          id="trip-name"
          type="text"
          autoComplete="off"
          aria-invalid={errors.name ? true : undefined}
          aria-describedby={errors.name ? "trip-name-error" : undefined}
          {...form.register("name")}
        />
        {errors.name && (
          <p id="trip-name-error" className="field-error">{errors.name.message}</p>
        )}
      </div>

      <button type="submit" className="btn btn-primary btn-block" disabled={isPending}>
        {isPending ? "Creating trip…" : "Create trip"}
      </button>
    </form>
  );
}
