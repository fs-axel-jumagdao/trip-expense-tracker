using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TripExpenseTracker.Api.Persistence;

namespace TripExpenseTracker.Api.Common.Auth;

// F1.R10, F1.AC9: every trip request needs a valid session. Without one the response is 401 with no body,
// and the next delegate is not called, so no trip data is read or returned. The guard only reads the Sessions table.
public sealed class SessionGuardFilter : IEndpointFilter
{
    public const string SessionCookieName = "session";

    private readonly AppDbContext _dbContext;
    private readonly SessionExpiryRule _expiryRule;
    private readonly ILogger<SessionGuardFilter> _logger;

    public SessionGuardFilter(AppDbContext dbContext, SessionExpiryRule expiryRule, ILogger<SessionGuardFilter> logger)
    {
        _dbContext = dbContext;
        _expiryRule = expiryRule;
        _logger = logger;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var httpContext = context.HttpContext;
        var sessionToken = httpContext.Request.Cookies[SessionCookieName];

        if (!await HasValidSessionAsync(sessionToken, httpContext.RequestAborted))
        {
            _logger.LogInformation("Trip request rejected: no valid session");
            return Results.Unauthorized();
        }

        return await next(context);
    }

    private async Task<bool> HasValidSessionAsync(string? sessionToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionToken))
        {
            return false;
        }

        // The database stores the SHA-256 hash of the token, never the token itself (see SessionTokenIssuer).
        var tokenHash = SessionTokenHash.Compute(sessionToken);

        var expiresAt = await _dbContext.Sessions
            .Where(session => session.TokenHash == tokenHash)
            .Select(session => (DateTimeOffset?)session.ExpiresAt)
            .FirstOrDefaultAsync(cancellationToken);

        return expiresAt is { } expiry && _expiryRule.IsValid(expiry);
    }
}
