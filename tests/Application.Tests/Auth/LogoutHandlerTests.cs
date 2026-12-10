using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Auth.Logout;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Auth;

public sealed class LogoutHandlerTests
{
    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static LogoutHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, new SystemClock(), NullLogger<LogoutHandler>.Instance);

    // F1.AC7
    [Fact]
    public async Task F1_AC7_LogoutRemovesEverySessionForTheUser()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);
        var userId = Guid.NewGuid();
        var phoneToken = await issuer.IssueAsync(userId, CancellationToken.None);
        var laptopToken = await issuer.IssueAsync(userId, CancellationToken.None);
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LogoutCommand(phoneToken), CancellationToken.None);

        Assert.True(result.SessionEnded);
        Assert.Empty(await dbContext.Sessions.ToListAsync());

        // The second device's session is gone too, so it can no longer log out or count as logged in.
        var secondDevice = await handler.Handle(new LogoutCommand(laptopToken), CancellationToken.None);
        Assert.False(secondDevice.SessionEnded);
    }

    // F1.AC7
    [Fact]
    public async Task F1_AC7_LogoutLeavesOtherUsersSessionsUntouched()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);
        var loggingOutUser = Guid.NewGuid();
        var otherUser = Guid.NewGuid();
        var token = await issuer.IssueAsync(loggingOutUser, CancellationToken.None);
        await issuer.IssueAsync(otherUser, CancellationToken.None);
        var handler = CreateHandler(dbContext);

        await handler.Handle(new LogoutCommand(token), CancellationToken.None);

        var remaining = await dbContext.Sessions.SingleAsync();
        Assert.Equal(otherUser, remaining.UserId);
    }

    // F1.AC7
    [Fact]
    public async Task F1_AC7_UnknownTokenEndsNothingAndReportsNoSession()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);
        await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LogoutCommand("not-a-real-token"), CancellationToken.None);

        Assert.False(result.SessionEnded);
        Assert.Single(await dbContext.Sessions.ToListAsync());
    }

    // F1.AC7
    [Fact]
    public async Task F1_AC7_MissingCookieEndsNothingAndReportsNoSession()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);
        await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LogoutCommand(null), CancellationToken.None);

        Assert.False(result.SessionEnded);
        Assert.Single(await dbContext.Sessions.ToListAsync());
    }

    // F1.AC7
    [Fact]
    public async Task F1_AC7_ExpiredSessionEndsNothingAndReportsNoSession()
    {
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        const string expiredToken = "expired-token-value";
        dbContext.Sessions.Add(new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = Convert.ToHexString(
                System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(expiredToken)))
                .ToLowerInvariant(),
            ExpiresAt = DateTimeOffset.UnixEpoch,
            CreatedAt = DateTimeOffset.UnixEpoch,
            CreatedBy = userId.ToString(),
        });
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var result = await handler.Handle(new LogoutCommand(expiredToken), CancellationToken.None);

        Assert.False(result.SessionEnded);
        Assert.Single(await dbContext.Sessions.ToListAsync());
    }
}
