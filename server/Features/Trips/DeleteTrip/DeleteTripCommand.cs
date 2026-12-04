using MediatR;

namespace TripExpenseTracker.Api.Features.Trips.DeleteTrip;

// The owner comes from the session, never from the client. The handler returns not found for a missing trip
// and for a trip owned by someone else, so the two cases cannot be told apart (F1.R11).
public sealed record DeleteTripCommand(Guid TripId, Guid OwnerUserId) : IRequest<DeleteTripResult>;

// Deleted is false when the trip does not exist or is not the requester's; nothing is removed in that case.
public sealed record DeleteTripResult(bool Deleted);
