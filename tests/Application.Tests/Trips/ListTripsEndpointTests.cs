using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.ListTrips;

namespace Application.Tests.Trips;

public sealed class ListTripsEndpointTests
{
    private static readonly Guid Owner = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private static HttpContext LoggedInContext(Guid userId)
    {
        var httpContext = new DefaultHttpContext();
        httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey] = userId;
        return httpContext;
    }

    private static HttpContext LoggedOutContext() => new DefaultHttpContext();

    private static Mock<ISender> SenderReturning(ListTripsResponse response)
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<IRequest<ListTripsResponse>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return sender;
    }

    private static int? StatusOf(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;

    private static bool IsListQueryFor(IRequest<ListTripsResponse> request, Guid ownerUserId) =>
        request is ListTripsQuery query && query.OwnerUserId == ownerUserId;

    // F2.AC5, F2.AC6: the endpoint returns the items the handler gives it, in the handler's order.
    // Which trips are included and their order are tested in ListTripsHandlerTests.
    [Fact]
    public async Task F2_AC5_F2_AC6_ListReturns200WithTheItemsInTheHandlersOrder()
    {
        var items = new List<TripListItem>
        {
            new(Guid.NewGuid(), "Porto", CreatedAt.AddDays(2)),
            new(Guid.NewGuid(), "Lisbon 2026", CreatedAt),
        };
        var response = new ListTripsResponse(items);
        var sender = SenderReturning(response);

        var result = await ListTripsEndpoint.ListTripsAsync(sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(200, StatusOf(result));
        var body = Assert.IsType<ListTripsResponse>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Equal(new[] { "Porto", "Lisbon 2026" }, body.Items.Select(item => item.Name));
    }

    // F2.AC5: the query carries the owner from the session, never from the client.
    [Fact]
    public async Task F2_AC5_ListSendsSessionOwnerToTheSender()
    {
        var sender = SenderReturning(new ListTripsResponse(new List<TripListItem>()));

        await ListTripsEndpoint.ListTripsAsync(sender.Object, LoggedInContext(Owner), CancellationToken.None);

        sender.Verify(
            s => s.Send(
                It.Is<IRequest<ListTripsResponse>>(request => IsListQueryFor(request, Owner)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // F2.AC11
    [Fact]
    public async Task F2_AC11_UserWithNoTripsReturns200WithAnEmptyItemsList()
    {
        var sender = SenderReturning(new ListTripsResponse(new List<TripListItem>()));

        var result = await ListTripsEndpoint.ListTripsAsync(sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(200, StatusOf(result));
        var body = Assert.IsType<ListTripsResponse>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        Assert.Empty(body.Items);
    }

    // F2.AC10
    [Fact]
    public async Task F2_AC10_ListWithoutLoggedInOwnerReturns401AndDoesNotCallTheSender()
    {
        var sender = new Mock<ISender>();

        var result = await ListTripsEndpoint.ListTripsAsync(sender.Object, LoggedOutContext(), CancellationToken.None);

        Assert.Equal(401, StatusOf(result));
        Assert.Empty(sender.Invocations);
    }
}
