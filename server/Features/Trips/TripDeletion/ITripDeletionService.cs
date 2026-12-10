namespace TripExpenseTracker.Api.Features.Trips.TripDeletion;

public interface ITripDeletionService
{
    // Removes the trip's people, expenses, shares and payments through the registered ITripChildDeleter services.
    // Called inside the delete transaction. Does not remove the trip row.
    Task DeleteChildrenAsync(Guid tripId, CancellationToken cancellationToken);
}
