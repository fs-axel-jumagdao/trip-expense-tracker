namespace TripExpenseTracker.Api.Common.Auth;

// Source of the current time, so time-dependent rules can be tested with an injected clock.
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
