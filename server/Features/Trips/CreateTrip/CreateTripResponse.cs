namespace TripExpenseTracker.Api.Features.Trips.CreateTrip;

// Returned on success. Holds the trip's Id, trimmed name and creation time only (F2.AC13).
public sealed record CreateTripResponse(Guid Id, string Name, DateTimeOffset CreatedAt);

// Body returned with a 400 response: one entry per failing check, each with its code and message.
public sealed record CreateTripErrorResponse(IReadOnlyList<CreateTripFieldError> Errors);

public sealed record CreateTripFieldError(string Field, string Code, string Message);
