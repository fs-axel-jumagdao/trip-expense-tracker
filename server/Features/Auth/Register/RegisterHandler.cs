using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Infrastructure;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Features.Auth.Register;

// Failed checks are raised as FluentValidation's ValidationException, so each carries its field and code.
// The endpoint maps them to the 400 response with the codes from the spec's States & errors table.
public sealed class RegisterHandler : IRequestHandler<RegisterCommand, RegisterResult>
{
    public const string EmailTakenCode = "email_taken";
    public const string EmailTakenMessage = "An account with this email already exists. Log in instead.";

    // SQL Server error numbers for a unique-index violation (2601: unique index, 2627: unique constraint).
    public static bool IsDuplicateKey(int sqlErrorNumber) => sqlErrorNumber is 2601 or 2627;

    private static ValidationException DuplicateEmail() =>
        new(new[]
        {
            new ValidationFailure(nameof(RegisterCommand.Email), EmailTakenMessage)
            {
                ErrorCode = EmailTakenCode
            }
        });

    private readonly AppDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;
    private readonly IValidator<RegisterCommand> _validator;
    private readonly SessionTokenIssuer _sessionTokenIssuer;

    public RegisterHandler(
        AppDbContext dbContext,
        IPasswordHasherService passwordHasher,
        IValidator<RegisterCommand> validator,
        SessionTokenIssuer sessionTokenIssuer)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _validator = validator;
        _sessionTokenIssuer = sessionTokenIssuer;
    }

    public async Task<RegisterResult> Handle(RegisterCommand request, CancellationToken cancellationToken)
    {
        var validation = await _validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            throw new ValidationException(validation.Errors);
        }

        var email = EmailNormaliser.Normalise(request.Email);

        // F1.R3: the duplicate check runs on the normalised email. The unique index is the database-level backstop.
        var emailTaken = await _dbContext.Users.AnyAsync(user => user.Email == email, cancellationToken);
        if (emailTaken)
        {
            throw DuplicateEmail();
        }

        var userId = Guid.NewGuid();
        var user = new User
        {
            Id = userId,
            Email = email,
            PasswordHash = _passwordHasher.Hash(request.Password),
            CreatedAt = DateTimeOffset.UtcNow,
            CreatedBy = userId.ToString(),
        };

        _dbContext.Users.Add(user);

        // Two registrations of the same email can both pass the check above. The unique index then
        // rejects the second save; that is reported as the same email_taken error, not a server error.
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException sqlException
            && IsDuplicateKey(sqlException.Number))
        {
            throw DuplicateEmail();
        }

        // F1.R7 and F1.AC1: a successful registration logs the new user in.
        var sessionToken = await _sessionTokenIssuer.IssueAsync(user.Id, cancellationToken);

        return new RegisterResult(new RegisterResponse(user.Id, user.Email), sessionToken);
    }
}
