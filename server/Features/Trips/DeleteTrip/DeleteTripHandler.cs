using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.TripDeletion;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Features.Trips.DeleteTrip;

// F2.AC7: a confirmed delete removes the trip with its people, expenses and payments.
// F2.AC12: a deleted trip is gone, so any later request for it returns not found.
public sealed class DeleteTripHandler : IRequestHandler<DeleteTripCommand, DeleteTripResult>
{
    private static readonly DeleteTripResult NotFound = new(Deleted: false);

    private readonly AppDbContext _dbContext;
    private readonly ITripDeletionService _tripDeletionService;
    private readonly ILogger<DeleteTripHandler> _logger;

    public DeleteTripHandler(
        AppDbContext dbContext,
        ITripDeletionService tripDeletionService,
        ILogger<DeleteTripHandler> logger)
    {
        _dbContext = dbContext;
        _tripDeletionService = tripDeletionService;
        _logger = logger;
    }

    public async Task<DeleteTripResult> Handle(DeleteTripCommand request, CancellationToken cancellationToken)
    {
        var trip = await _dbContext.Trips
            .FirstOrDefaultAsync(x => x.Id == request.TripId, cancellationToken);

        // A missing trip and another user's trip get the same answer, and nothing is deleted or cascaded.
        if (trip is null || !TripOwnershipHelper.IsOwnedBy(trip.OwnerUserId, request.OwnerUserId))
        {
            return NotFound;
        }

        // The children and the trip row are removed together, so a failure leaves the trip and its data intact.
        // The InMemory provider used by the unit tests does not support transactions, so the transaction runs only on a relational provider.
        if (_dbContext.Database.IsRelational())
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
            await DeleteTripWithChildrenAsync(trip, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        else
        {
            await DeleteTripWithChildrenAsync(trip, cancellationToken);
        }

        _logger.LogInformation("Trip {TripId} deleted", trip.Id);

        return new DeleteTripResult(Deleted: true);
    }

    private async Task DeleteTripWithChildrenAsync(Trip trip, CancellationToken cancellationToken)
    {
        await _tripDeletionService.DeleteChildrenAsync(trip.Id, cancellationToken);
        _dbContext.Trips.Remove(trip);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
