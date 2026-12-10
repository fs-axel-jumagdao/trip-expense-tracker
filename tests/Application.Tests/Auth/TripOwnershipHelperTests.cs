using TripExpenseTracker.Api.Common.Auth;

namespace Application.Tests.Auth;

public sealed class TripOwnershipHelperTests
{
    // F1.AC11: another user's trip gives not-found.
    [Fact]
    public void F1_AC11_AnotherUsersTripGivesNotFound()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        var found = TripOwnershipHelper.IsOwnedBy(tripOwnerId: userB, currentUserId: userA);

        Assert.False(found);
    }

    // F1.AC11: a trip ID that does not exist gives not-found.
    [Fact]
    public void F1_AC11_MissingTripGivesNotFound()
    {
        var userA = Guid.NewGuid();

        var found = TripOwnershipHelper.IsOwnedBy(tripOwnerId: null, currentUserId: userA);

        Assert.False(found);
    }

    // F1.AC11: the owner gets the trip.
    [Fact]
    public void F1_AC11_OwnerGetsTheTrip()
    {
        var userA = Guid.NewGuid();

        var found = TripOwnershipHelper.IsOwnedBy(tripOwnerId: userA, currentUserId: userA);

        Assert.True(found);
    }

    // F1.AC11: another user's trip and a missing trip return the same result, so the response cannot reveal which it was.
    [Fact]
    public void F1_AC11_AnotherUsersTripAndMissingTripGiveTheSameResult()
    {
        var userA = Guid.NewGuid();
        var userB = Guid.NewGuid();

        var anotherUsersTrip = TripOwnershipHelper.IsOwnedBy(tripOwnerId: userB, currentUserId: userA);
        var missingTrip = TripOwnershipHelper.IsOwnedBy(tripOwnerId: null, currentUserId: userA);

        Assert.Equal(missingTrip, anotherUsersTrip);
    }
}
