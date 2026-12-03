using Microsoft.AspNetCore.Identity;

namespace TripExpenseTracker.Api.Infrastructure;

public sealed class PasswordHasherService : IPasswordHasherService
{
    private readonly PasswordHasher<PasswordHasherService> _hasher = new();

    public string Hash(string password) => _hasher.HashPassword(this, password);

    public bool Verify(string hash, string password) =>
        _hasher.VerifyHashedPassword(this, hash, password) != PasswordVerificationResult.Failed;
}
