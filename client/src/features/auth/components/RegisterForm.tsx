import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { useForm, type UseFormReturn } from "react-hook-form";
import {
  getApiFieldErrors,
  registerAccount,
  type RegisterRequest,
} from "../api/authApi";
import {
  authMessageFor,
  authMessages,
  registerSchema,
  type RegisterValues,
} from "../schemas/authSchemas";

interface RegisterFormProps {
  onSuccess: () => void;
}

type RegisterField = keyof RegisterValues;

function isRegisterField(name: string): name is RegisterField {
  return name === "email" || name === "password" || name === "confirmPassword";
}

function showSubmitError(
  form: UseFormReturn<RegisterValues>,
  error: unknown,
): void {
  const fieldErrors = getApiFieldErrors(error);
  if (!fieldErrors) {
    form.setError("root", { message: authMessages.server_error });
    return;
  }
  for (const fieldError of fieldErrors) {
    const message = authMessageFor(fieldError.code);
    if (isRegisterField(fieldError.field)) {
      form.setError(fieldError.field, { type: fieldError.code, message });
    } else {
      form.setError("root", { type: fieldError.code, message });
    }
  }
}

export function RegisterForm({ onSuccess }: RegisterFormProps) {
  const form = useForm<RegisterValues>({
    resolver: zodResolver(registerSchema),
    defaultValues: { email: "", password: "", confirmPassword: "" },
  });
  // Pass only the form values: TanStack Query would otherwise also pass its mutation context as a second argument.
  const mutation = useMutation({
    mutationFn: (values: RegisterRequest) => registerAccount(values),
  });
  const isPending = mutation.isPending;
  const errors = form.formState.errors;

  const submit = async (values: RegisterValues) => {
    form.clearErrors("root");
    try {
      await mutation.mutateAsync(values);
    } catch (error) {
      showSubmitError(form, error);
      return;
    }
    onSuccess();
  };

  return (
    <form className="form auth-card" noValidate onSubmit={form.handleSubmit(submit)}>
      {errors.root && <p className="alert" role="alert">{errors.root.message}</p>}

      <div className="field">
        <label htmlFor="register-email">Email</label>
        <input
          id="register-email"
          type="email"
          autoComplete="email"
          aria-invalid={errors.email ? true : undefined}
          aria-describedby={errors.email ? "register-email-error" : undefined}
          {...form.register("email")}
        />
        {errors.email && (
          <p id="register-email-error" className="field-error">{errors.email.message}</p>
        )}
      </div>

      <div className="field">
        <label htmlFor="register-password">Password</label>
        <input
          id="register-password"
          type="password"
          autoComplete="new-password"
          aria-invalid={errors.password ? true : undefined}
          aria-describedby={
            errors.password ? "register-password-error" : undefined
          }
          {...form.register("password")}
        />
        {errors.password && (
          <p id="register-password-error" className="field-error">{errors.password.message}</p>
        )}
      </div>

      <div className="field">
        <label htmlFor="register-confirm-password">Confirm password</label>
        <input
          id="register-confirm-password"
          type="password"
          autoComplete="new-password"
          aria-invalid={errors.confirmPassword ? true : undefined}
          aria-describedby={
            errors.confirmPassword ? "register-confirm-password-error" : undefined
          }
          {...form.register("confirmPassword")}
        />
        {errors.confirmPassword && (
          <p id="register-confirm-password-error" className="field-error">
            {errors.confirmPassword.message}
          </p>
        )}
      </div>

      <button type="submit" className="btn btn-primary btn-block" disabled={isPending}>
        {isPending ? "Creating account…" : "Create account"}
      </button>
    </form>
  );
}
