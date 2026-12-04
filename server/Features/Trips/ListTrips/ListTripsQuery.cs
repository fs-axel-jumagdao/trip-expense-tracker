using MediatR;

namespace TripExpenseTracker.Api.Features.Trips.ListTrips;

// The owner comes from the session, never from the client. The handler filters on it in the database (F2.R4).
public sealed record ListTripsQuery(Guid OwnerUserId) : IRequest<ListTripsResponse>;
