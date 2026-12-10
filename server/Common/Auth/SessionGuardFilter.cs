using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TripExpenseTracker.Api.Persistence;

namespace TripExpenseTracker.Api.Common.Auth;

// F1.R10, F1.AC9: every trip request needs a valid session. Without one the response is 401 with no body,
// and the next delegate is not called, so no trip data is read or returned. With a valid session the guard
// records the session owner's user Id in HttpContext.Items so the handler knows who is asking.
public sealed class SessionGuardFilter : IEndpointFilter
{
    public const string SessionCookieName = "session";

    // Key under which a valid session stores the current user's Id (a Guid) in HttpContext.Items.
    public const string CurrentUserIdItemKey = "CurrentUserId";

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

        var userId = await ResolveUserIdAsync(sessionToken, httpContext.RequestAborted);
        if (userId is null)
        {
            _logger.LogInformation("Trip request rejected: no valid session");
            return Results.Unauthorized();
        }

        httpContext.Items[CurrentUserIdItemKey] = userId.Value;
        return await next(context);
    }

    private async Task<Guid?> ResolveUserIdAsync(string? sessionToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(sessionToken))
        {
            return null;
        }

        // The database stores the SHA-256 hash of the token, never the token itself (see SessionTokenIssuer).
        var tokenHash = SessionTokenHash.Compute(sessionToken);

        var session = await _dbContext.Sessions
            .Where(candidate => candidate.TokenHash == tokenHash)
            .Select(candidate => new { candidate.UserId, candidate.ExpiresAt })
            .FirstOrDefaultAsync(cancellationToken);

        if (session is null || !_expiryRule.IsValid(session.ExpiresAt))
        {
            return null;
        }

        return session.UserId;
    }
}
