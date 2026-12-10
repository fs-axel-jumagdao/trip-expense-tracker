using TripExpenseTracker.Api.Features.Auth.Register;

namespace Application.Tests.Auth;

// The command validator's rules come from the spec's States & errors table. That table has no AC of
// its own, so these tests are named for their error codes rather than an AC ID.
public sealed class RegisterCommandValidatorTests
{
    private const string Password = "correct-horse-battery";

    private static IReadOnlyList<string> ErrorCodesFor(RegisterCommand command) =>
        new RegisterCommandValidator()
            .Validate(command)
            .Errors
            .Select(error => error.ErrorCode)
            .ToList();

    // F1.AC1: valid input passes every rule.
    [Fact]
    public void F1_AC1_ValidCommandHasNoValidationErrors()
    {
        var command = new RegisterCommand("sam@example.com", Password, Password);

        Assert.Empty(ErrorCodesFor(command));
    }

    [Fact]
    public void StatesAndErrors_EmptyEmailReportsEmailRequired()
    {
        var command = new RegisterCommand("   ", Password, Password);

        Assert.Equal(new[] { "email_required" }, ErrorCodesFor(command));
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("sam@example")]
    [InlineData("@example.com")]
    public void StatesAndErrors_MalformedEmailReportsEmailInvalid(string email)
    {
        var command = new RegisterCommand(email, Password, Password);

        Assert.Equal(new[] { "email_invalid" }, ErrorCodesFor(command));
    }

    [Fact]
    public void StatesAndErrors_EmptyConfirmPasswordReportsConfirmRequired()
    {
        var command = new RegisterCommand("sam@example.com", Password, string.Empty);

        Assert.Equal(new[] { "confirm_required" }, ErrorCodesFor(command));
    }

    [Fact]
    public void StatesAndErrors_MismatchedConfirmPasswordReportsConfirmMismatch()
    {
        var command = new RegisterCommand("sam@example.com", Password, "different-password");

        Assert.Equal(new[] { "confirm_mismatch" }, ErrorCodesFor(command));
    }
}
