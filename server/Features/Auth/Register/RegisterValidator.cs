using FluentValidation;

namespace TripExpenseTracker.Api.Features.Auth.Register;

// Validates the password rule (F1.R2). Works on the raw password: spaces count and nothing is trimmed.
// RegisterCommand (F1.T5) composes this with SetValidator on its Password property.
public sealed class RegisterValidator : AbstractValidator<string>
{
    public const int MinimumPasswordLength = 8;

    public RegisterValidator()
    {
        RuleFor(password => password)
            .Cascade(CascadeMode.Stop)
            .Must(password => !string.IsNullOrEmpty(password))
            .WithErrorCode("password_required")
            .WithMessage("Enter your password.")
            .MinimumLength(MinimumPasswordLength)
            .WithErrorCode("password_too_short")
            .WithMessage("Your password must be at least 8 characters.");
    }
}
