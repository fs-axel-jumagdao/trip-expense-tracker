using System.Buffers.Text;
using System.Security.Cryptography;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace TripExpenseTracker.Api.Common.Auth;

// Creates a server-side session for a user (F1.R7, F1.R8). The raw token goes to the client cookie only;
// the database keeps its SHA-256 hash as lowercase hex.
public sealed class SessionTokenIssuer
{
    private const int TokenByteLength = 32;

    private readonly AppDbContext _dbContext;

    public SessionTokenIssuer(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<string> IssueAsync(Guid userId, CancellationToken cancellationToken)
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenByteLength));
        var now = DateTimeOffset.UtcNow;

        _dbContext.Sessions.Add(new Session
        {
            Id = Guid.NewGuid(),
            UserId = userId,
            TokenHash = SessionTokenHash.Compute(token),
            ExpiresAt = now + SessionExpiryRule.SessionLifetime,
            CreatedAt = now,
            CreatedBy = userId.ToString(),
        });

        await _dbContext.SaveChangesAsync(cancellationToken);

        return token;
    }
}
