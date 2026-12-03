using System.Security.Cryptography;
using System.Text;

namespace TripExpenseTracker.Api.Common.Auth;

// The database stores a session token only as its SHA-256 hash, in lowercase hex. Every session lookup
// and every write uses this one helper, so the stored form cannot drift between callers.
public static class SessionTokenHash
{
    public static string Compute(string token)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
