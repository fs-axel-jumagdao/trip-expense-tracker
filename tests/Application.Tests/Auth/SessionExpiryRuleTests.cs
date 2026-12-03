using TripExpenseTracker.Api.Common.Auth;

namespace Application.Tests.Auth;

public sealed class SessionExpiryRuleTests
{
    private static readonly DateTimeOffset CreatedAt = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ExpiresAt = CreatedAt + SessionExpiryRule.SessionLifetime;

    private static SessionExpiryRule CreateRule(DateTimeOffset now) =>
        new(new FakeClock(now));

    // F1.AC8
    [Fact]
    public void F1_AC8_SessionIsValidOneSecondBeforeSevenDays()
    {
        var rule = CreateRule(ExpiresAt - TimeSpan.FromSeconds(1));

        Assert.True(rule.IsValid(ExpiresAt));
    }

    // F1.AC8
    [Fact]
    public void F1_AC8_SessionIsInvalidExactlyAtSevenDays()
    {
        var rule = CreateRule(ExpiresAt);

        Assert.False(rule.IsValid(ExpiresAt));
    }

    // F1.AC8
    [Fact]
    public void F1_AC8_SessionIsInvalidOneSecondAfterSevenDays()
    {
        var rule = CreateRule(CreatedAt + TimeSpan.FromDays(7) + TimeSpan.FromSeconds(1));

        Assert.False(rule.IsValid(ExpiresAt));
    }

    // F1.AC8
    [Fact]
    public void F1_AC8_SessionLifetimeIsSevenDays()
    {
        Assert.Equal(TimeSpan.FromDays(7), SessionExpiryRule.SessionLifetime);
    }

    private sealed class FakeClock : IClock
    {
        public FakeClock(DateTimeOffset utcNow)
        {
            UtcNow = utcNow;
        }

        public DateTimeOffset UtcNow { get; }
    }
}
