using FluentValidation;
using MediatR;

namespace TripExpenseTracker.Api.Features.Auth.Register;

public sealed record RegisterCommand(
    string Email,
    string Password,
    string ConfirmPassword
) : IRequest<RegisterResult>;

// Validates the registration form in the order of the spec's States & errors table.
// The first failing code is the only one reported per field (Cascade Stop).
// The password rule is delegated to RegisterValidator (F1.R2).
// Validator sits in this file because the F1.T5 file list has no separate validator file.
public sealed class RegisterCommandValidator : AbstractValidator<RegisterCommand>
{
    public RegisterCommandValidator()
    {
        RuleFor(x => x.Email)
            .Cascade(CascadeMode.Stop)
            .Must(email => !string.IsNullOrWhiteSpace(email))
            .WithErrorCode("email_required")
            .WithMessage("Enter your email address.")
            .Must(IsBasicEmailFormat)
            .WithErrorCode("email_invalid")
            .WithMessage("Enter an email address, for example name@example.com.");

        RuleFor(x => x.Password)
            .SetValidator(new RegisterValidator());

        RuleFor(x => x.ConfirmPassword)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode("confirm_required")
            .WithMessage("Re-enter your password.")
            .Equal(x => x.Password)
            .WithErrorCode("confirm_mismatch")
            .WithMessage("The passwords don't match. Check both fields.");
    }

    // F1.R3: one '@', a non-empty local part, and a dot in the domain part with no empty labels.
    private static bool IsBasicEmailFormat(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var parts = EmailNormaliser.Normalise(email).Split('@');
        if (parts.Length != 2 || parts[0].Length == 0)
        {
            return false;
        }

        var domain = parts[1];
        return domain.Contains('.') && domain.Split('.').All(label => label.Length > 0);
    }
}
