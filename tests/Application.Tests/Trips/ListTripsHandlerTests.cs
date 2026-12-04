using Microsoft.EntityFrameworkCore;
using TripExpenseTracker.Api.Features.Trips.ListTrips;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Trips;

public sealed class ListTripsHandlerTests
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

    private static ListTripsHandler CreateHandler(AppDbContext dbContext) => new(dbContext);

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

    // F2.AC5
    [Fact]
    public async Task F2_AC5_ListShowsOnlyTheRequestersTrips()
    {
        await using var dbContext = CreateDbContext();
        var baseTime = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        var aTripOne = SeedTrip(UserA, "A one", baseTime);
        var aTripTwo = SeedTrip(UserA, "A two", baseTime.AddDays(1));
        var bTripOne = SeedTrip(UserB, "B one", baseTime.AddDays(2));
        dbContext.Trips.AddRange(aTripOne, aTripTwo, bTripOne);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new ListTripsQuery(UserA), CancellationToken.None);

        var ids = response.Items.Select(item => item.Id).ToHashSet();
        Assert.Equal(2, response.Items.Count);
        Assert.Contains(aTripOne.Id, ids);
        Assert.Contains(aTripTwo.Id, ids);
        Assert.DoesNotContain(bTripOne.Id, ids);
    }

    // F2.AC5
    [Fact]
    public async Task F2_AC5_ListForAnotherUserReturnsOnlyThatUsersTrips()
    {
        await using var dbContext = CreateDbContext();
        var baseTime = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        dbContext.Trips.AddRange(
            SeedTrip(UserA, "A one", baseTime),
            SeedTrip(UserB, "B one", baseTime.AddDays(1)));
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new ListTripsQuery(UserB), CancellationToken.None);

        var item = Assert.Single(response.Items);
        Assert.Equal("B one", item.Name);
    }

    // F2.AC6
    [Fact]
    public async Task F2_AC6_TripsAreListedNewestFirst()
    {
        await using var dbContext = CreateDbContext();
        var tripA = SeedTrip(UserA, "A", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        var tripB = SeedTrip(UserA, "B", new DateTimeOffset(2026, 12, 2, 9, 0, 0, TimeSpan.Zero));
        var tripC = SeedTrip(UserA, "C", new DateTimeOffset(2026, 12, 3, 9, 0, 0, TimeSpan.Zero));

        // Inserted out of creation order, so the result cannot depend on insertion order.
        dbContext.Trips.AddRange(tripA, tripC, tripB);
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new ListTripsQuery(UserA), CancellationToken.None);

        Assert.Equal(new[] { "C", "B", "A" }, response.Items.Select(item => item.Name));
    }

    // F2.AC11
    [Fact]
    public async Task F2_AC11_UserWithNoTripsGetsAnEmptyList()
    {
        await using var dbContext = CreateDbContext();
        var baseTime = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        dbContext.Trips.Add(SeedTrip(UserB, "B one", baseTime));
        await dbContext.SaveChangesAsync();
        var handler = CreateHandler(dbContext);

        var response = await handler.Handle(new ListTripsQuery(UserA), CancellationToken.None);

        Assert.NotNull(response.Items);
        Assert.Empty(response.Items);
    }
}
