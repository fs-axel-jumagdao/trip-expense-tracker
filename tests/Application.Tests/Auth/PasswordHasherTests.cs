using TripExpenseTracker.Api.Infrastructure;

namespace Application.Tests.Auth;

public sealed class PasswordHasherTests
{
    private const string Password = "correct-horse-battery";
    private const string WrongPassword = "wrong-horse-battery";

    // F1.AC5
    [Fact]
    public void F1_AC5_HashDiffersFromPassword()
    {
        IPasswordHasherService hasher = new PasswordHasherService();

        var hash = hasher.Hash(Password);

        Assert.NotEqual(Password, hash);
    }

    // F1.AC5
    [Fact]
    public void F1_AC5_HashDoesNotContainPlainPassword()
    {
        IPasswordHasherService hasher = new PasswordHasherService();

        var hash = hasher.Hash(Password);

        Assert.DoesNotContain(Password, hash);
    }

    // F1.AC5
    [Fact]
    public void F1_AC5_HashVerifiesCorrectPassword()
    {
        IPasswordHasherService hasher = new PasswordHasherService();
        var hash = hasher.Hash(Password);

        var verified = hasher.Verify(hash, Password);

        Assert.True(verified);
    }

    // F1.AC5
    [Fact]
    public void F1_AC5_HashRejectsWrongPassword()
    {
        IPasswordHasherService hasher = new PasswordHasherService();
        var hash = hasher.Hash(Password);

        var verified = hasher.Verify(hash, WrongPassword);

        Assert.False(verified);
    }
}
