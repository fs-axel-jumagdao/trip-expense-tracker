namespace TripExpenseTracker.Api.Common.Auth;

// A session is valid only while the current time is before its expiry (F1.R8, F1.AC8).
// The expiry is fixed at creation and is not extended by activity.
public sealed class SessionExpiryRule
{
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromDays(7);

    private readonly IClock _clock;

    public SessionExpiryRule(IClock clock)
    {
        _clock = clock;
    }

    public bool IsValid(DateTimeOffset expiresAt) => _clock.UtcNow < expiresAt;
}
