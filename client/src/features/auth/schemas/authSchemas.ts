import { z } from "zod";

// Copy from the F1 spec, "States & errors". The keys are the server's error codes.
export const authMessages = {
  email_required: "Enter your email address.",
  email_invalid: "Enter an email address, for example name@example.com.",
  email_taken: "An account with this email already exists. Log in instead.",
  password_required: "Enter your password.",
  password_too_short: "Your password must be at least 8 characters.",
  confirm_required: "Re-enter your password.",
  confirm_mismatch: "The passwords don't match. Check both fields.",
  credentials_invalid: "Email or password is incorrect",
  server_error: "Something went wrong. Please try again.",
} as const;

export type AuthErrorCode = Exclude<keyof typeof authMessages, "server_error">;

export function isAuthErrorCode(code: string): code is AuthErrorCode {
  return Object.hasOwn(authMessages, code) && code !== "server_error";
}

export function authMessageFor(code: string): string {
  return isAuthErrorCode(code) ? authMessages[code] : authMessages.server_error;
}

const EMAIL_FORMAT = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

const loginEmailSchema = z
  .string()
  .trim()
  .min(1, authMessages.email_required);

const registerEmailSchema = loginEmailSchema.regex(
  EMAIL_FORMAT,
  authMessages.email_invalid,
);

export const registerSchema = z
  .object({
    email: registerEmailSchema,
    password: z
      .string()
      .min(1, authMessages.password_required)
      .min(8, authMessages.password_too_short),
    confirmPassword: z.string().min(1, authMessages.confirm_required),
  })
  .refine((values) => values.confirmPassword === values.password, {
    path: ["confirmPassword"],
    message: authMessages.confirm_mismatch,
  });

export const loginSchema = z.object({
  email: loginEmailSchema,
  password: z.string().min(1, authMessages.password_required),
});

export type RegisterValues = z.infer<typeof registerSchema>;
export type LoginValues = z.infer<typeof loginSchema>;
