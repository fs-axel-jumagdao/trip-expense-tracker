namespace TripExpenseTracker.Api.Features.Auth.Register;

public static class EmailNormaliser
{
    public static string Normalise(string email) => email.Trim().ToLowerInvariant();
}
