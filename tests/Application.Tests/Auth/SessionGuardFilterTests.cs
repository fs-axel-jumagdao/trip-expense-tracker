using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Auth;

public sealed class SessionGuardFilterTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 2, 9, 0, 0, TimeSpan.Zero);
    private const string HandlerResult = "handler-result";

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

    // Runs the filter with a "next" delegate that records whether the trip handler was reached.
    private static async Task<(object? Result, bool HandlerCalled)> RunFilterAsync(
        SessionGuardFilter filter,
        HttpContext httpContext)
    {
        var handlerCalled = false;
        ValueTask<object?> Next(EndpointFilterInvocationContext _)
        {
            handlerCalled = true;
            return ValueTask.FromResult<object?>(HandlerResult);
        }

        var result = await filter.InvokeAsync(new FakeInvocationContext(httpContext), Next);
        return (result, handlerCalled);
    }

    // F1.AC9
    [Fact]
    public async Task F1_AC9_NoSessionCookieGives401AndDoesNotCallTheHandler()
    {
        await using var dbContext = CreateDbContext();
        await SeedSessionAsync(dbContext, "some-valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);

        var (result, handlerCalled) = await RunFilterAsync(filter, CreateHttpContext(sessionToken: null));

        Assert.False(handlerCalled);
        Assert.IsType<UnauthorizedHttpResult>(result);
    }

    // F1.AC9
    [Fact]
    public async Task F1_AC9_UnauthorizedResponseHasNoBody()
    {
        await using var dbContext = CreateDbContext();
        var filter = CreateFilter(dbContext);
        var httpContext = CreateHttpContext(sessionToken: null);
        httpContext.RequestServices = new ServiceCollection().AddLogging().BuildServiceProvider();
        var body = new MemoryStream();
        httpContext.Response.Body = body;

        var (result, _) = await RunFilterAsync(filter, httpContext);
        await ((IResult)result!).ExecuteAsync(httpContext);

        Assert.Equal(StatusCodes.Status401Unauthorized, httpContext.Response.StatusCode);
        Assert.Equal(0, body.Length);
    }

    // F1.AC9
    [Fact]
    public async Task F1_AC9_UnknownTokenGives401AndDoesNotCallTheHandler()
    {
        await using var dbContext = CreateDbContext();
        await SeedSessionAsync(dbContext, "some-valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);

        var (result, handlerCalled) = await RunFilterAsync(filter, CreateHttpContext("not-a-real-token"));

        Assert.False(handlerCalled);
        Assert.IsType<UnauthorizedHttpResult>(result);
    }

    // F1.AC9
    [Fact]
    public async Task F1_AC9_ExpiredSessionGives401AndDoesNotCallTheHandler()
    {
        await using var dbContext = CreateDbContext();
        await SeedSessionAsync(dbContext, "expired-token", Now.AddSeconds(-1));
        var filter = CreateFilter(dbContext);

        var (result, handlerCalled) = await RunFilterAsync(filter, CreateHttpContext("expired-token"));

        Assert.False(handlerCalled);
        Assert.IsType<UnauthorizedHttpResult>(result);
    }

    // F1.AC9
    [Fact]
    public async Task F1_AC9_ValidSessionLetsTheRequestThrough()
    {
        await using var dbContext = CreateDbContext();
        await SeedSessionAsync(dbContext, "valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);

        var (result, handlerCalled) = await RunFilterAsync(filter, CreateHttpContext("valid-token"));

        Assert.True(handlerCalled);
        Assert.Equal(HandlerResult, result);
    }

    // F1.AC9 (supports F2.AC1: the trip handler needs to know who is asking)
    [Fact]
    public async Task F1_AC9_ValidSessionRecordsTheCurrentUserForTheHandler()
    {
        await using var dbContext = CreateDbContext();
        var userId = await SeedSessionAsync(dbContext, "valid-token", Now.AddDays(1));
        var filter = CreateFilter(dbContext);
        var httpContext = CreateHttpContext("valid-token");

        await RunFilterAsync(filter, httpContext);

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
