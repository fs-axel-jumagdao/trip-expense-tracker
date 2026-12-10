namespace TripExpenseTracker.Api.Common.Auth;

// F1.R11, F1.AC11: a trip request may only act on a trip that belongs to the logged-in user.
// Pass null as the owner when the trip does not exist. Another user's trip and a missing trip both return false,
// so the caller gives the same 404 for both and the response never reveals which case it was.
public static class TripOwnershipHelper
{
    public static bool IsOwnedBy(Guid? tripOwnerId, Guid currentUserId) => tripOwnerId == currentUserId;
}
