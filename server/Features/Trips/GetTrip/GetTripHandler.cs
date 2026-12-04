using MediatR;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;

namespace TripExpenseTracker.Api.Features.Trips.GetTrip;

// F2.AC1: the owner can open the trip they created.
// F2.AC9: another user's trip and a missing trip give the same answer (null).
// F2.AC12: a deleted trip is gone, so it is not found.
public sealed class GetTripHandler : IRequestHandler<GetTripQuery, GetTripResponse?>
{
    private readonly AppDbContext _dbContext;

    public GetTripHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<GetTripResponse?> Handle(GetTripQuery request, CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.TripId, cancellationToken);

        if (trip is null || !TripOwnershipHelper.IsOwnedBy(trip.OwnerUserId, request.OwnerUserId))
        {
            return null;
        }

        return new GetTripResponse(trip.Id, trip.Name, trip.CreatedAt);
    }
}
