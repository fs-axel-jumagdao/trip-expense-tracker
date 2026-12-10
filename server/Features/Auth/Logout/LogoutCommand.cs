using MediatR;

namespace TripExpenseTracker.Api.Features.Auth.Logout;

// SessionToken is the raw value of the client's "session" cookie, or null when the request has no cookie.
public sealed record LogoutCommand(string? SessionToken) : IRequest<LogoutResult>;

// SessionEnded is false when the token does not match a live session (no cookie, unknown or expired).
public sealed record LogoutResult(bool SessionEnded);
