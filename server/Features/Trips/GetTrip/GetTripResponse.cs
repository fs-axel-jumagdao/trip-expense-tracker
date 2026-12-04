namespace TripExpenseTracker.Api.Features.Trips.GetTrip;

// Returned on success. Id, Name and creation time only; no owner or audit fields.
public sealed record GetTripResponse(Guid Id, string Name, DateTimeOffset CreatedAt);
