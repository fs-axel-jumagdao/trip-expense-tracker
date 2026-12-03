using TripExpenseTracker.Api.Features.Auth.Register;

namespace Application.Tests.Auth;

public sealed class EmailNormaliserTests
{
    // F1.AC3
    [Fact]
    public void F1_AC3_StoredEmailIsTrimmedAndLowercased()
    {
        var normalised = EmailNormaliser.Normalise("  Sam@Example.com ");

        Assert.Equal("sam@example.com", normalised);
    }

    // F1.AC12
    [Fact]
    public void F1_AC12_LoginEmailNormalisesToTheStoredEmail()
    {
        var loginEmail = EmailNormaliser.Normalise("  SAM@example.com ");

        Assert.Equal(EmailNormaliser.Normalise("sam@example.com"), loginEmail);
    }
}
