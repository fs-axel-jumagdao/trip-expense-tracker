using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.DeleteTrip;

namespace Application.Tests.Trips;

public sealed class DeleteTripEndpointTests
{
    private static readonly Guid Owner = Guid.Parse("11111111-2222-3333-4444-555555555555");

    private static HttpContext LoggedInContext(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey] = userId;
        return httpContext;
    }

    private static HttpContext LoggedOutContext() => new DefaultHttpContext();

    private static Mock<ISender> SenderReturning(bool deleted)
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<IRequest<DeleteTripResult>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new DeleteTripResult(deleted));
        return sender;
    }

    private static int? StatusOf(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;

    private static bool IsDeleteCommandFor(IRequest<DeleteTripResult> request, Guid tripId, Guid ownerUserId) =>
        request is DeleteTripCommand command && command.TripId == tripId && command.OwnerUserId == ownerUserId;

    // F2.AC7
    [Fact]
    public async Task F2_AC7_DeleteReturns204WhenTheTripIsDeleted()
    {
        var sender = SenderReturning(deleted: true);

        var result = await DeleteTripEndpoint.DeleteTripAsync(
            Guid.NewGuid(), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(204, StatusOf(result));
    }

    // F2.AC7: the command carries the trip Id from the route and the owner from the session.
    [Fact]
    public async Task F2_AC7_DeleteSendsTripIdAndSessionOwnerToTheSender()
    {
        var tripId = Guid.NewGuid();
        var sender = SenderReturning(deleted: true);

        await DeleteTripEndpoint.DeleteTripAsync(tripId, sender.Object, LoggedInContext(Owner), CancellationToken.None);

        sender.Verify(
            s => s.Send(
                It.Is<IRequest<DeleteTripResult>>(request => IsDeleteCommandFor(request, tripId, Owner)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // F2.AC12: the handler reports Deleted false for a missing trip, a trip owned by someone else, and a trip
    // already deleted. The endpoint turns all three into 404; the handler tests prove each case gives false.
    [Fact]
    public async Task F2_AC12_DeleteReturns404WhenTheTripIsNotFound()
    {
        var sender = SenderReturning(deleted: false);

        var result = await DeleteTripEndpoint.DeleteTripAsync(
            Guid.NewGuid(), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(404, StatusOf(result));
    }

    // F2.AC10
    [Fact]
    public async Task F2_AC10_DeleteWithoutLoggedInOwnerReturns401AndDoesNotCallTheSender()
    {
        var sender = new Mock<ISender>();

        var result = await DeleteTripEndpoint.DeleteTripAsync(
            Guid.NewGuid(), sender.Object, LoggedOutContext(), CancellationToken.None);

        Assert.Equal(401, StatusOf(result));
        Assert.Empty(sender.Invocations);
    }
}
