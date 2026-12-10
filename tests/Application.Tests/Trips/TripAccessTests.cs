using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Trips;

public sealed class TripAccessTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 9, 0, 0, TimeSpan.Zero);
    private const string HandlerResult = "handler-result";

    private static readonly Guid CurrentUser = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid OtherUser = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static SessionGuardFilter CreateFilter(AppDbContext dbContext) =>
        new(dbContext, new SessionExpiryRule(new FakeClock(Now)), NullLogger<SessionGuardFilter>.Instance);

    private static DefaultHttpContext CreateHttpContext(string? sessionToken)
    {
        var httpContext = new DefaultHttpContext();
        if (sessionToken is not null)
        {
            httpContext.Request.Headers.Cookie = $"{SessionGuardFilter.SessionCookieName}={sessionToken}";
        }

        return httpContext;
    }

    private static async Task<Guid> SeedSessionAsync(AppDbContext dbContext, string token, DateTimeOffset expiresAt)
    {
        var userId = Guid.NewGuid();
        dbContext.Sessions.Add(new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant(),
            ExpiresAt = expiresAt,
            CreatedAt = expiresAt.AddDays(-7),
            CreatedBy = userId.ToString(),
        });
        await dbContext.SaveChangesAsync();
        return userId;
    }

    // Runs the guard with a "next" delegate standing in for the trip handler.
    private static async Task<(object? Result, bool HandlerCalled)> RunGuardAsync(
        SessionGuardFilter filter,
        HttpContext httpContext)
    {
        var handlerCalled = false;
        ValueTask<object?> Handler(EndpointFilterInvocationContext _)
        {
            handlerCalled = true;
            return ValueTask.FromResult<object?>(HandlerResult);
        }

        var result = await filter.InvokeAsync(new FakeInvocationContext(httpContext), Handler);
        return (result, handlerCalled);
    }

    // F2.AC9: another user's trip is treated as not owned, the same as a missing trip.
    [Fact]
    public void F2_AC9_OtherUsersTripIsNotOwnedByTheCurrentUser()
    {
        Assert.False(TripOwnershipHelper.IsOwnedBy(OtherUser, CurrentUser));
    }

    // F2.AC9: a missing trip (null owner) and another user's trip give the same outcome, so both map to not found.
    [Fact]
    public void F2_AC9_OtherUsersTripAndMissingTripGiveTheSameOutcome()
    {
        var otherUsersTrip = TripOwnershipHelper.IsOwnedBy(OtherUser, CurrentUser);
        var missingTrip = TripOwnershipHelper.IsOwnedBy(null, CurrentUser);

        Assert.False(missingTrip);
        Assert.Equal(otherUsersTrip, missingTrip);
    }

    // F2.AC10: a logged-out visitor gets 401 and the trip handler is never reached.
    [Fact]
    public async Task F2_AC10_LoggedOutRequestGives401AndDoesNotCallTheHandler()
    {
        await using var dbContext = CreateDbContext();
        await SeedSessionAsync(dbContext, "valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);

        var (result, handlerCalled) = await RunGuardAsync(filter, CreateHttpContext(sessionToken: null));

        Assert.False(handlerCalled);
        Assert.IsType<UnauthorizedHttpResult>(result);
    }

    // F2.AC10: a valid session lets the request reach the trip handler, with the owner's Id recorded for it.
    [Fact]
    public async Task F2_AC10_ValidSessionCallsTheHandlerAndRecordsTheOwner()
    {
        await using var dbContext = CreateDbContext();
        var userId = await SeedSessionAsync(dbContext, "valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);
        var httpContext = CreateHttpContext("valid-token");

        var (result, handlerCalled) = await RunGuardAsync(filter, httpContext);

        Assert.True(handlerCalled);
        Assert.Equal(HandlerResult, result);
        Assert.Equal(userId, httpContext.Items[SessionGuardFilter.CurrentUserIdItemKey]);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }

    private sealed class FakeInvocationContext : EndpointFilterInvocationContext
    {
        public FakeInvocationContext(HttpContext httpContext)
        {
            HttpContext = httpContext;
        }

        public override HttpContext HttpContext { get; }

        public override IList<object?> Arguments { get; } = new List<object?>();

        public override T GetArgument<T>(int index) => (T)Arguments[index]!;
    }
}
