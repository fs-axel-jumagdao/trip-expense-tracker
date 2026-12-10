using FluentValidation;
using MediatR;

namespace TripExpenseTracker.Api.Features.Auth.Login;

public sealed record LoginCommand(
    string Email,
    string Password
) : IRequest<LoginResult>;

// The handler's result. The token travels to the endpoint only, which sets it as a cookie.
// It is never part of LoginResponse, so it cannot reach the response body.
public sealed record LoginResult(LoginResponse Response, string SessionToken);

// Returned on success. Holds the account Id and normalised email only: never the password or its hash.
public sealed record LoginResponse(Guid Id, string Email);

// Checks the presence of each login field (spec States & errors: email_required, password_required).
// Format and credential checks are not run here: an unknown email and a wrong password must look identical.
// Validator sits in this file, as with RegisterCommandValidator, because the F1.T6 file list has no separate validator file.
public sealed class LoginCommandValidator : AbstractValidator<LoginCommand>
{
    public LoginCommandValidator()
    {
        RuleFor(x => x.Email)
            .Must(email => !string.IsNullOrWhiteSpace(email))
            .WithErrorCode("email_required")
            .WithMessage("Enter your email address.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .WithErrorCode("password_required")
            .WithMessage("Enter your password.");
    }
}
