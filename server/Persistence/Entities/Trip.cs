namespace TripExpenseTracker.Api.Persistence.Entities;

public sealed class Trip
{
    public Guid Id { get; set; }

    // Trimmed by the validator before save. 1 to 100 characters.
    public string Name { get; set; } = string.Empty;

    // The user who owns the trip. Trips are never reassigned.
    public Guid OwnerUserId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
    // The creating user's Id as text (up to 320 characters).
    public string CreatedBy { get; set; } = string.Empty;
    // Null until the trip is first updated; trips are not edited in the MVP.
    public DateTimeOffset? UpdatedAt { get; set; }
    // The updating user's Id as text (up to 320 characters); null until the trip is first updated.
    public string? UpdatedBy { get; set; }
}
