import { zodResolver } from "@hookform/resolvers/zod";
import { useMutation } from "@tanstack/react-query";
import { useForm, type UseFormReturn } from "react-hook-form";
import { getApiFieldErrors, loginAccount, type LoginRequest } from "../api/authApi";
import {
  authMessageFor,
  authMessages,
  loginSchema,
  type LoginValues,
} from "../schemas/authSchemas";

interface LoginFormProps {
  onSuccess: () => void;
}

type LoginField = keyof LoginValues;

function isLoginField(name: string): name is LoginField {
  return name === "email" || name === "password";
}

function showSubmitError(form: UseFormReturn<LoginValues>, error: unknown): void {
  const fieldErrors = getApiFieldErrors(error);
  if (!fieldErrors) {
    form.setError("root", { message: authMessages.server_error });
    return;
  }
  for (const fieldError of fieldErrors) {
    const message = authMessageFor(fieldError.code);
    if (fieldError.code === "credentials_invalid") {
      // The login failure is shown above the form, and the password is cleared.
      form.setError("root", { type: fieldError.code, message });
      form.setValue("password", "");
    } else if (isLoginField(fieldError.field)) {
      form.setError(fieldError.field, { type: fieldError.code, message });
    } else {
      form.setError("root", { type: fieldError.code, message });
    }
  }
}

export function LoginForm({ onSuccess }: LoginFormProps) {
  const form = useForm<LoginValues>({
    resolver: zodResolver(loginSchema),
    defaultValues: { email: "", password: "" },
  });
  // Pass only the form values: TanStack Query would otherwise also pass its mutation context as a second argument.
  const mutation = useMutation({
    mutationFn: (values: LoginRequest) => loginAccount(values),
  });
  const isPending = mutation.isPending;
  const errors = form.formState.errors;

  const submit = async (values: LoginValues) => {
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
        <label htmlFor="login-email">Email</label>
        <input
          id="login-email"
          type="email"
          autoComplete="email"
          aria-invalid={errors.email ? true : undefined}
          aria-describedby={errors.email ? "login-email-error" : undefined}
          {...form.register("email")}
        />
        {errors.email && (
          <p id="login-email-error" className="field-error">{errors.email.message}</p>
        )}
      </div>

      <div className="field">
        <label htmlFor="login-password">Password</label>
        <input
          id="login-password"
          type="password"
          autoComplete="current-password"
          aria-invalid={errors.password ? true : undefined}
          aria-describedby={errors.password ? "login-password-error" : undefined}
          {...form.register("password")}
        />
        {errors.password && (
          <p id="login-password-error" className="field-error">{errors.password.message}</p>
        )}
      </div>

      <button type="submit" className="btn btn-primary btn-block" disabled={isPending}>
        {isPending ? "Logging in…" : "Log in"}
      </button>
    </form>
  );
}
