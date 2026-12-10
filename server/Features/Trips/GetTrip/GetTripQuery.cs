using MediatR;

namespace TripExpenseTracker.Api.Features.Trips.GetTrip;

// The owner comes from the session, never from the client. A null result means not found (F2.AC9, F2.AC12).
public sealed record GetTripQuery(Guid TripId, Guid OwnerUserId) : IRequest<GetTripResponse?>;
