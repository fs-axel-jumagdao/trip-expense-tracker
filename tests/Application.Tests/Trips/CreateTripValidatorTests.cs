using TripExpenseTracker.Api.Features.Trips.CreateTrip;

namespace Application.Tests.Trips;

// The trip name rules come from the spec's F2.R1 and States & errors table. Tests assert the error
// codes, not the message text.
public sealed class CreateTripValidatorTests
{
    private static IReadOnlyList<string> ErrorCodesFor(string? name) =>
        new CreateTripValidator()
            .Validate(name)
            .Errors
            .Select(error => error.ErrorCode)
            .ToList();

    // F2.AC2: a name of only spaces is rejected as trip_name_required.
    [Fact]
    public void F2_AC2_RejectsANameOfOnlySpaces()
    {
        Assert.Equal(new[] { "trip_name_required" }, ErrorCodesFor("     "));
    }

    // F2.AC2: an empty name is also rejected as trip_name_required.
    [Fact]
    public void F2_AC2_RejectsAnEmptyName()
    {
        Assert.Equal(new[] { "trip_name_required" }, ErrorCodesFor(string.Empty));
    }

    // F2.AC3: a name of 101 characters is rejected as trip_name_too_long.
    [Fact]
    public void F2_AC3_Rejects101Characters()
    {
        var name = new string('a', 101);

        Assert.Equal(new[] { "trip_name_too_long" }, ErrorCodesFor(name));
    }

    // F2.AC3: a name of exactly 100 characters is accepted.
    [Fact]
    public void F2_AC3_Accepts100Characters()
    {
        var name = new string('a', 100);

        Assert.Empty(ErrorCodesFor(name));
    }

    // F2.AC3: spaces around a name are trimmed first, so 2 spaces plus 100 characters is accepted.
    [Fact]
    public void F2_AC3_Accepts100CharactersAfterTrimmingSurroundingSpaces()
    {
        var name = "  " + new string('a', 100);

        Assert.Empty(ErrorCodesFor(name));
    }

    // F2.AC3: 2 spaces plus 99 characters is accepted after trimming.
    [Fact]
    public void F2_AC3_Accepts99CharactersWithSurroundingSpaces()
    {
        var name = "  " + new string('a', 99);

        Assert.Empty(ErrorCodesFor(name));
    }

    // F2.AC3: 2 spaces plus 101 characters is still too long once trimmed to 101.
    [Fact]
    public void F2_AC3_Rejects101CharactersWithSurroundingSpaces()
    {
        var name = "  " + new string('a', 101);

        Assert.Equal(new[] { "trip_name_too_long" }, ErrorCodesFor(name));
    }

    // F2.R1: a normal name passes every rule.
    [Fact]
    public void StatesAndErrors_NormalNamePasses()
    {
        Assert.Empty(ErrorCodesFor("Lisbon 2026"));
    }
}
