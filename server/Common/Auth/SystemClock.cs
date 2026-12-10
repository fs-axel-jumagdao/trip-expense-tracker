namespace TripExpenseTracker.Api.Common.Auth;

// Production clock: the real current time in UTC. Tests inject a fake IClock instead.
public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
