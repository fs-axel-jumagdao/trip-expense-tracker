using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Auth;

public sealed class RegisterSessionTests
{
    private static readonly TimeSpan Tolerance = TimeSpan.FromSeconds(5);

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static string Sha256Hex(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();

    // F1.AC1
    [Fact]
    public async Task F1_AC1_IssuingSessionCreatesExactlyOneSessionRowForTheUser()
    {
        await using var dbContext = CreateDbContext();
        var userId = Guid.NewGuid();
        var issuer = new SessionTokenIssuer(dbContext);

        await issuer.IssueAsync(userId, CancellationToken.None);

        var session = await dbContext.Sessions.SingleAsync();
        Assert.Equal(userId, session.UserId);
        Assert.Equal(userId.ToString(), session.CreatedBy);
        Assert.Null(session.UpdatedAt);
        Assert.Null(session.UpdatedBy);
    }

    // F1.AC1
    [Fact]
    public async Task F1_AC1_StoredTokenIsSha256HexAndNotTheRawToken()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);

        var token = await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);

        var session = await dbContext.Sessions.SingleAsync();
        Assert.NotEqual(token, session.TokenHash);
        Assert.Equal(64, session.TokenHash.Length);
        Assert.Matches("^[0-9a-f]{64}$", session.TokenHash);
        Assert.Equal(Sha256Hex(token), session.TokenHash);
    }

    // F1.AC1
    [Fact]
    public async Task F1_AC1_RawTokenIsReturnedAsBase64UrlWithoutPadding()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);

        var token = await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);

        // 32 random bytes encode to 43 Base64Url characters with no padding.
        Assert.Equal(43, token.Length);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
    }

    // F1.AC1
    [Fact]
    public async Task F1_AC1_RawTokenIsNotStoredAnywhereInTheSessionRow()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);

        var token = await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);

        var session = await dbContext.Sessions.SingleAsync();
        var storedValues = new[] { session.TokenHash, session.CreatedBy, session.UpdatedBy ?? string.Empty };
        Assert.DoesNotContain(token, storedValues);
    }

    // F1.R8
    [Fact]
    public async Task F1_R8_SessionExpiresAboutSevenDaysAfterCreation()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);

        await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);

        var session = await dbContext.Sessions.SingleAsync();
        var lifetime = session.ExpiresAt - session.CreatedAt;
        Assert.InRange(lifetime, TimeSpan.FromDays(7) - Tolerance, TimeSpan.FromDays(7) + Tolerance);
    }

    // F1.R8
    [Fact]
    public async Task F1_R8_SessionCreatedAtIsCurrentUtcTime()
    {
        await using var dbContext = CreateDbContext();
        var issuer = new SessionTokenIssuer(dbContext);
        var before = DateTimeOffset.UtcNow;

        await issuer.IssueAsync(Guid.NewGuid(), CancellationToken.None);

        var after = DateTimeOffset.UtcNow;
        var session = await dbContext.Sessions.SingleAsync();
        Assert.Equal(TimeSpan.Zero, session.CreatedAt.Offset);
        Assert.InRange(session.CreatedAt, before - Tolerance, after + Tolerance);
    }
}
