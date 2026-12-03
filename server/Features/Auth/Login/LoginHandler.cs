using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Auth.Register;
using TripExpenseTracker.Api.Infrastructure;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Features.Auth.Login;

// Failed checks are raised as FluentValidation's ValidationException, so each carries its field and code.
// The endpoint maps them to the 400 response.
public sealed class LoginHandler : IRequestHandler<LoginCommand, LoginResult>
{
    public const string CredentialsInvalidCode = "credentials_invalid";

    // F1.R6: unknown email and wrong password produce this same error, so the message never reveals which one failed.
    public const string CredentialsInvalidMessage = "Email or password is incorrect";

    private static ValidationException CredentialsInvalid() =>
        new(new[]
        {
            new ValidationFailure(nameof(LoginCommand.Email), CredentialsInvalidMessage)
            {
                ErrorCode = CredentialsInvalidCode
            }
        });

    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IValidator<LoginCommand> _validator;
    private readonly SessionTokenIssuer _sessionTokenIssuer;

    public LoginHandler(
        AppDbContext dbContext,
        IPasswordHasherService passwordHasher,
        IValidator<LoginCommand> validator,
        SessionTokenIssuer sessionTokenIssuer)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _validator = validator;
        _sessionTokenIssuer = sessionTokenIssuer;
    }

    public async Task<LoginResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }

        // F1.R5 and F1.AC12: the email is normalised the same way as at registration before the lookup.
        var email = EmailNormaliser.Normalise(request.Email);
        var user = await _dbContext.Users.FirstOrDefaultAsync(candidate => candidate.Email == email, cancellationToken);

        if (user is null || !_passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            throw CredentialsInvalid();
        }

        // F1.R8 and F1.AC6: a successful login creates a server-side session.
        var sessionToken = await _sessionTokenIssuer.IssueAsync(user.Id, cancellationToken);

        return new LoginResult(new LoginResponse(user.Id, user.Email), sessionToken);
    }
}
