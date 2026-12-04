using FluentValidation;
using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Common.Auth;
using TripExpenseTracker.Api.Features.Trips.CreateTrip;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Trips;

public sealed class CreateTripHandlerTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    private static readonly Guid Owner = Guid.Parse("11111111-2222-3333-4444-555555555555");

    private sealed class FixedClock : IClock
    {
        public DateTimeOffset UtcNow => FixedNow;
    }

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static CreateTripHandler CreateHandler(AppDbContext dbContext) =>
        new(dbContext, new FixedClock(), new CreateTripCommandValidator());

    private static CreateTripCommand CommandFor(string? name) => new(name, Owner);

    // F2.AC1
    [Fact]
    public async Task F2_AC1_ValidCreateSavesOneTripOwnedByRequesterAndReturnsItsIdAndName()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(CommandFor("Lisbon 2026"), CancellationToken.None);

        Assert.NotEqual(Guid.Empty, response.Id);
        Assert.Equal("Lisbon 2026", response.Name);

        var stored = await dbContext.Trips.SingleAsync();
        Assert.Equal(response.Id, stored.Id);
        Assert.Equal(Owner, stored.OwnerUserId);
        Assert.Equal(FixedNow, stored.CreatedAt);
    }

    // F2.AC1
    [Fact]
    public async Task F2_AC1_NameWithSurroundingSpacesIsSavedTrimmed()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(CommandFor("  Lisbon 2026  "), CancellationToken.None);

        Assert.Equal("Lisbon 2026", response.Name);
        var stored = await dbContext.Trips.SingleAsync();
        Assert.Equal("Lisbon 2026", stored.Name);
    }

    // F2.AC13
    [Fact]
    public async Task F2_AC13_SavedTripHoldsOnlyNameOwnerCreationTimeAndCreatedBy()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        await handler.Handle(CommandFor("Lisbon 2026"), CancellationToken.None);

        var stored = await dbContext.Trips.SingleAsync();
        Assert.Equal("Lisbon 2026", stored.Name);
        Assert.Equal(Owner, stored.OwnerUserId);
        Assert.Equal(FixedNow, stored.CreatedAt);
        Assert.Equal(Owner.ToString(), stored.CreatedBy);
        Assert.Null(stored.UpdatedAt);
        Assert.Null(stored.UpdatedBy);
    }

    // F2.AC13
    [Fact]
    public void F2_AC13_ResponseContainsOnlyIdNameAndCreatedAt()
    {
        var propertyNames = typeof(CreateTripResponse)
            .GetProperties()
            .Select(property => property.Name)
            .OrderBy(name => name)
            .ToArray();

        Assert.Equal(new[] { "CreatedAt", "Id", "Name" }, propertyNames);
    }

    // F2.AC4
    [Fact]
    public async Task F2_AC4_TwoTripsWithTheSameNameAreBothSaved()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var first = await handler.Handle(CommandFor("Lisbon 2026"), CancellationToken.None);
        var second = await handler.Handle(CommandFor("Lisbon 2026"), CancellationToken.None);

        Assert.NotEqual(first.Id, second.Id);
        var stored = await dbContext.Trips.ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, trip => Assert.Equal("Lisbon 2026", trip.Name));
    }

    // F2.AC2: a null name is rejected as trip_name_required, and only that code is reported.
    [Fact]
    public void F2_AC2_NullNameIsRejectedWithTripNameRequiredOnly()
    {
        var result = new CreateTripCommandValidator().Validate(CommandFor(null));

        Assert.False(result.IsValid);
        Assert.Equal(new[] { "trip_name_required" }, result.Errors.Select(error => error.ErrorCode));
    }

    // F2.AC2: the handler refuses a null name with a ValidationException and saves nothing.
    [Fact]
    public async Task F2_AC2_NullNameThrowsValidationExceptionAndSavesNothing()
    {
        await using var dbContext = CreateDbContext();
        var handler = CreateHandler(dbContext);

        var exception = await Assert.ThrowsAsync<ValidationException>(
            () => handler.Handle(CommandFor(null), CancellationToken.None));

        Assert.Contains(exception.Errors, error => error.ErrorCode == "trip_name_required");
        Assert.Empty(await dbContext.Trips.ToListAsync());
    }
}
