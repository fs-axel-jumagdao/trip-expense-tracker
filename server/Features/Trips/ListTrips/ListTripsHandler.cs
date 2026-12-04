using MediatR;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Persistence;

namespace TripExpenseTracker.Api.Features.Trips.ListTrips;

public sealed class ListTripsHandler : IRequestHandler<ListTripsQuery, ListTripsResponse>
{
    private readonly AppDbContext _dbContext;

    public ListTripsHandler(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<ListTripsResponse> Handle(ListTripsQuery request, CancellationToken cancellationToken)
    {
        // F2.R4: the owner filter runs in the database, so other users' trips are never loaded.
        // F2.AC6: newest first.
        var items = await _dbContext.Trips
            .AsNoTracking()
            .Where(trip => trip.OwnerUserId == request.OwnerUserId)
            .OrderByDescending(trip => trip.CreatedAt)
            .Select(trip => new TripListItem(trip.Id, trip.Name, trip.CreatedAt))
            .ToListAsync(cancellationToken);

        return new ListTripsResponse(items);
    }
}
