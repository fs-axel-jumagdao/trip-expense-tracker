namespace TripExpenseTracker.Api.Features.Trips.ListTrips;

// Returned on success. An empty Items list is a normal result for a user with no trips (F2.AC11).
public sealed record ListTripsResponse(IReadOnlyList<TripListItem> Items);

// One trip in the list. Name, Id and creation time only; no owner or audit fields.
public sealed record TripListItem(Guid Id, string Name, DateTimeOffset CreatedAt);
