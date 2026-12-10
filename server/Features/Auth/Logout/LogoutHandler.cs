using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Persistence;

namespace TripExpenseTracker.Api.Features.Auth.Logout;

// F1.R9: logout ends every session of the user who owns the current session, on all devices.
public sealed class LogoutHandler : IRequestHandler<LogoutCommand, LogoutResult>
{
    private readonly AppDbContext _dbContext;
    private readonly IClock _clock;
    private readonly ILogger<LogoutHandler> _logger;

    public LogoutHandler(AppDbContext dbContext, IClock clock, ILogger<LogoutHandler> logger)
    {
        _dbContext = dbContext;
        _clock = clock;
        _logger = logger;
    }

    public async Task<LogoutResult> Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.SessionToken))
        {
            return new LogoutResult(SessionEnded: false);
        }

        // The database stores the SHA-256 hash of the token, never the token itself (see SessionTokenHash).
        var tokenHash = SessionTokenHash.Compute(request.SessionToken);
        var now = _clock.UtcNow;

        var userId = await _dbContext.Sessions
            .Where(session => session.TokenHash == tokenHash && session.ExpiresAt > now)
            .Select(session => (Guid?)session.UserId)
            .FirstOrDefaultAsync(cancellationToken);

        if (userId is null)
        {
            return new LogoutResult(SessionEnded: false);
        }

        // Every session of the user is removed in one save. SaveChanges runs in a single transaction on SQL Server,
        // so either all of the user's sessions end or none do (project rules: multi-record writes).
        // ExecuteDelete is not used because the EF Core InMemory provider used by the unit tests does not support it.
        var userSessions = await _dbContext.Sessions
            .Where(session => session.UserId == userId.Value)
            .ToListAsync(cancellationToken);
        _dbContext.Sessions.RemoveRange(userSessions);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("All sessions ended for user {UserId}", userId.Value);

        return new LogoutResult(SessionEnded: true);
    }
}
