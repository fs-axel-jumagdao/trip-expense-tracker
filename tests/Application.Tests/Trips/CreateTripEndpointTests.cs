using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.CreateTrip;

namespace Application.Tests.Trips;

public sealed class CreateTripEndpointTests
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

    private static Mock<ISender> SenderReturning(CreateTripResponse response)
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<IRequest<CreateTripResponse>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(response);
        return sender;
    }

    private static Mock<ISender> SenderThrowingValidation(string errorCode)
    {
        var failure = new ValidationFailure("Name", "Enter a trip name.") { ErrorCode = errorCode };
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<IRequest<CreateTripResponse>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new ValidationException(new[] { failure }));
        return sender;
    }

    private static int? StatusOf(IResult result) =>
        Assert.IsAssignableFrom<IStatusCodeHttpResult>(result).StatusCode;

    private static bool IsCreateCommandFor(IRequest<CreateTripResponse> request, string name, Guid ownerUserId) =>
        request is CreateTripCommand command && command.Name == name && command.OwnerUserId == ownerUserId;

    // F2.AC1
    [Fact]
    public async Task F2_AC1_CreateReturns201WithTheNewTrip()
    {
        var created = new CreateTripResponse(Guid.NewGuid(), "Lisbon 2026", CreatedAt);
        var sender = SenderReturning(created);

        var result = await CreateTripEndpoint.CreateTripAsync(
            new CreateTripRequest("Lisbon 2026"), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(201, StatusOf(result));
        Assert.Same(created, Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
    }

    // F2.AC1: the command carries the trimmed name from the request and the owner from the session.
    [Fact]
    public async Task F2_AC1_CreateSendsNameAndSessionOwnerToTheSender()
    {
        var sender = SenderReturning(new CreateTripResponse(Guid.NewGuid(), "Lisbon 2026", CreatedAt));

        await CreateTripEndpoint.CreateTripAsync(
            new CreateTripRequest("Lisbon 2026"), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        sender.Verify(
            s => s.Send(
                It.Is<IRequest<CreateTripResponse>>(request => IsCreateCommandFor(request, "Lisbon 2026", Owner)),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    // F2.AC2
    [Fact]
    public async Task F2_AC2_BlankNameReturns400WithTheTripNameRequiredCode()
    {
        var sender = SenderThrowingValidation("trip_name_required");

        var result = await CreateTripEndpoint.CreateTripAsync(
            new CreateTripRequest("   "), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(400, StatusOf(result));
        var body = Assert.IsType<CreateTripErrorResponse>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        var error = Assert.Single(body.Errors);
        Assert.Equal("Name", error.Field);
        Assert.Equal("trip_name_required", error.Code);
        Assert.Equal("Enter a trip name.", error.Message);
    }

    // F2.AC3
    [Fact]
    public async Task F2_AC3_TooLongNameReturns400WithTheTripNameTooLongCode()
    {
        var sender = SenderThrowingValidation("trip_name_too_long");

        var result = await CreateTripEndpoint.CreateTripAsync(
            new CreateTripRequest(new string('a', 101)), sender.Object, LoggedInContext(Owner), CancellationToken.None);

        Assert.Equal(400, StatusOf(result));
        var body = Assert.IsType<CreateTripErrorResponse>(Assert.IsAssignableFrom<IValueHttpResult>(result).Value);
        var error = Assert.Single(body.Errors);
        Assert.Equal("Name", error.Field);
        Assert.Equal("trip_name_too_long", error.Code);
    }

    // F2.AC10
    [Fact]
    public async Task F2_AC10_CreateWithoutLoggedInOwnerReturns401AndDoesNotCallTheSender()
    {
        var sender = new Mock<ISender>();

        var result = await CreateTripEndpoint.CreateTripAsync(
            new CreateTripRequest("Lisbon 2026"), sender.Object, LoggedOutContext(), CancellationToken.None);

        Assert.Equal(401, StatusOf(result));
        Assert.Empty(sender.Invocations);
    }
}
