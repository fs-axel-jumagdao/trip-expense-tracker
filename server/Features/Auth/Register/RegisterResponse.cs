namespace TripExpenseTracker.Api.Features.Auth.Register;

// Returned on success. Holds the account Id and normalised email only: never the password or its hash (F1.AC5).
public sealed record RegisterResponse(Guid Id, string Email);

// Body returned with a 400 response: one entry per failing check, each with its code and message.
public sealed record RegisterErrorResponse(IReadOnlyList<RegisterFieldError> Errors);

public sealed record RegisterFieldError(string Field, string Code, string Message);
