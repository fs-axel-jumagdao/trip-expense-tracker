namespace TripExpenseTracker.Api.Features.Auth.Register;

// The handler's result. The token travels to the endpoint only, which sets it as a cookie.
// It is never part of RegisterResponse, so it cannot reach the response body.
public sealed record RegisterResult(RegisterResponse Response, string SessionToken);
