using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Features.Trips.GetTrip;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Trips;

public sealed class GetTripHandlerTests
{
    private static readonly Guid UserA = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid UserB = Guid.Parse("66666666-7777-8888-9999-000000000000");

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static GetTripHandler CreateHandler(AppDbContext dbContext) => new(dbContext);

    private static Trip SeedTrip(Guid ownerUserId, string name, DateTimeOffset createdAt) => new()
    {
        Id = Guid.NewGuid(),
        Name = name,
        OwnerUserId = ownerUserId,
        CreatedAt = createdAt,
        CreatedBy = ownerUserId.ToString(),
        UpdatedAt = null,
        UpdatedBy = null,
    };

    // F2.AC1
    [Fact]
    public async Task F2_AC1_OwnerOpensTheirOwnTripAndGetsIdNameAndCreatedAt()
    {
        // F2.AC1
        await using var dbContext = CreateDbContext();
        var createdAt = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var trip = SeedTrip(UserA, "Lisbon 2026", createdAt);
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new GetTripQuery(trip.Id, UserA), CancellationToken.None);

        Assert.NotNull(response);
        Assert.Equal(trip.Id, response.Id);
        Assert.Equal("Lisbon 2026", response.Name);
        Assert.Equal(createdAt, response.CreatedAt);
    }

    // F2.AC9
    [Fact]
    public async Task F2_AC9_UserAOpeningUserBsTripReturnsNull()
    {
        // F2.AC9
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserB, "B trip", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new GetTripQuery(trip.Id, UserA), CancellationToken.None);

        Assert.Null(response);
    }

    // F2.AC9
    [Fact]
    public async Task F2_AC9_UnknownTripIdReturnsTheSameNullAsAnotherUsersTrip()
    {
        // F2.AC9
        await using var dbContext = CreateDbContext();
        var otherUsersTrip = SeedTrip(UserB, "B trip", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(otherUsersTrip);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var otherUserResult = await handler.Handle(new GetTripQuery(otherUsersTrip.Id, UserA), CancellationToken.None);
        var missingResult = await handler.Handle(new GetTripQuery(Guid.NewGuid(), UserA), CancellationToken.None);

        Assert.Null(otherUserResult);
        Assert.Null(missingResult);
        Assert.Equal(otherUserResult, missingResult);
    }

    // F2.AC12
    [Fact]
    public async Task F2_AC12_DeletedTripReturnsNullToItsOwner()
    {
        // F2.AC12
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserA, "Lisbon 2026", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        dbContext.Trips.Remove(trip);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new GetTripQuery(trip.Id, UserA), CancellationToken.None);

        Assert.Null(response);
    }
}
