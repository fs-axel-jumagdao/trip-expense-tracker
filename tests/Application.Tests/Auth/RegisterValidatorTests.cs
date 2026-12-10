using TripExpenseTracker.Api.Features.Auth.Register;

namespace Application.Tests.Auth;

public sealed class RegisterValidatorTests
{
    private readonly RegisterValidator _validator = new();

    // F1.AC2
    [Fact]
    public void F1_AC2_RejectsSevenCharacterPasswordWithPasswordTooShortError()
    {
        var result = _validator.Validate("1234567");

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.ErrorCode == "password_too_short");
    }

    // F1.AC2
    [Fact]
    public void F1_AC2_AcceptsEightCharacterPassword()
    {
        var result = _validator.Validate("12345678");

        Assert.True(result.IsValid);
    }

    // F1.AC2
    [Fact]
    public void F1_AC2_CountsSpacesTowardsTheMinimumLength()
    {
        var result = _validator.Validate("        ");

        Assert.True(result.IsValid);
    }

    // F1.AC2
    [Fact]
    public void F1_AC2_EmptyPasswordReportsPasswordRequiredOnly()
    {
        var result = _validator.Validate(string.Empty);

        Assert.False(result.IsValid);
        Assert.Single(result.Errors);
        Assert.Equal("password_required", result.Errors[0].ErrorCode);
    }
}
