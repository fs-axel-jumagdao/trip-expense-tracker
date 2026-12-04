using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using TripExpenseTracker.Api.Features.Trips.DeleteTrip;
using TripExpenseTracker.Api.Features.Trips.TripDeletion;
using TripExpenseTracker.Api.Persistence;
using TripExpenseTracker.Api.Persistence.Entities;

namespace Application.Tests.Trips;

public sealed class DeleteTripHandlerTests
{
    private static readonly Guid UserA = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private static readonly Guid UserB = Guid.Parse("66666666-7777-8888-9999-000000000000");

    // Hand-written fake for the cascade service. It records every tripId it is called with.
    private sealed class FakeTripDeletionService : ITripDeletionService
    {
        public List<Guid> CalledWith { get; } = new();

        public Task DeleteChildrenAsync(Guid tripId, CancellationToken cancellationToken)
        {
            CalledWith.Add(tripId);
            return Task.CompletedTask;
        }
    }

    // EF Core InMemory with a fresh database name per test: no shared or real database.
    private static AppDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new AppDbContext(options);
    }

    private static DeleteTripHandler CreateHandler(AppDbContext dbContext, ITripDeletionService tripDeletionService) =>
        new(dbContext, tripDeletionService, NullLogger<DeleteTripHandler>.Instance);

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

    // F2.AC7
    [Fact]
    public async Task F2_AC7_OwnerDeleteRemovesTripAndCallsCascadeOnceWithTripId()
    {
        // F2.AC7
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserA, "Lisbon", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var cascade = new FakeTripDeletionService();
        var handler = CreateHandler(dbContext, cascade);

        var result = await handler.Handle(new DeleteTripCommand(trip.Id, UserA), CancellationToken.None);

        Assert.True(result.Deleted);
        Assert.Empty(await dbContext.Trips.ToListAsync());
        var calledWith = Assert.Single(cascade.CalledWith);
        Assert.Equal(trip.Id, calledWith);
    }

    // F2.AC7
    [Fact]
    public async Task F2_AC7_TripOwnedByAnotherUserIsNotDeletedNorCascaded()
    {
        // F2.AC7 (ownership rule; also supports F2.AC9)
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserB, "B trip", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var cascade = new FakeTripDeletionService();
        var handler = CreateHandler(dbContext, cascade);

        var result = await handler.Handle(new DeleteTripCommand(trip.Id, UserA), CancellationToken.None);

        Assert.False(result.Deleted);
        Assert.Empty(cascade.CalledWith);
        Assert.Single(await dbContext.Trips.ToListAsync());
    }

    // F2.AC12
    [Fact]
    public async Task F2_AC12_SecondDeleteByOwnerReturnsNotFoundAndCascadeIsNotCalledAgain()
    {
        // F2.AC12
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserA, "Lisbon", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var cascade = new FakeTripDeletionService();
        var handler = CreateHandler(dbContext, cascade);
        await handler.Handle(new DeleteTripCommand(trip.Id, UserA), CancellationToken.None);

        var second = await handler.Handle(new DeleteTripCommand(trip.Id, UserA), CancellationToken.None);

        Assert.False(second.Deleted);
        Assert.Single(cascade.CalledWith);
    }

    // F2.AC12
    [Fact]
    public async Task F2_AC12_DeletedTripIsNotFoundForAnotherUserEither()
    {
        // F2.AC12
        await using var dbContext = CreateDbContext();
        var trip = SeedTrip(UserA, "Lisbon", new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero));
        dbContext.Trips.Add(trip);
        await dbContext.SaveChangesAsync();
        var cascade = new FakeTripDeletionService();
        var handler = CreateHandler(dbContext, cascade);
        await handler.Handle(new DeleteTripCommand(trip.Id, UserA), CancellationToken.None);

        var otherUserResult = await handler.Handle(new DeleteTripCommand(trip.Id, UserB), CancellationToken.None);

        Assert.False(otherUserResult.Deleted);
        Assert.Single(cascade.CalledWith);
    }

    // F2.AC12
    [Fact]
    public async Task F2_AC12_DeletingAnUnknownTripIdReturnsNotFoundAndCallsNothing()
    {
        // F2.AC12
        await using var dbContext = CreateDbContext();
        var cascade = new FakeTripDeletionService();
        var handler = CreateHandler(dbContext, cascade);

        var result = await handler.Handle(new DeleteTripCommand(Guid.NewGuid(), UserA), CancellationToken.None);

        Assert.False(result.Deleted);
        Assert.Empty(cascade.CalledWith);
    }
}
