namespace TripExpenseTracker.Api.Features.Trips.TripDeletion;

// Each feature that owns trip child rows (F3 to F6) implements this and registers it in DI.
public interface ITripChildDeleter
{
    Task DeleteForTripAsync(Guid tripId, CancellationToken cancellationToken);
}

// F2.AC7: runs every registered child delete for the trip, in registration order.
// The trip row itself is removed by DeleteTripHandler, not here.
public sealed class TripDeletionService : ITripDeletionService
{
    private readonly IEnumerable<ITripChildDeleter> _childDeleters;

    public TripDeletionService(IEnumerable<ITripChildDeleter> childDeleters)
    {
        _childDeleters = childDeleters;
    }

    public async Task DeleteChildrenAsync(Guid tripId, CancellationToken cancellationToken)
    {
        foreach (var childDeleter in _childDeleters)
        {
            await childDeleter.DeleteForTripAsync(tripId, cancellationToken);
        }
    }
}
