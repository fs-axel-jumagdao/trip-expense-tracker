using TripExpenseTracker.Api.Features.Trips.TripDeletion;

namespace Application.Tests.Trips;

public sealed class TripDeletionServiceTests
{
    private static readonly Guid TripA = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid TripB = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    // Hand-written fake child deleter. It records every call in a shared log so order can be checked.
    private sealed class FakeChildDeleter : ITripChildDeleter
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly Exception? _throws;

        public FakeChildDeleter(string name, List<string> log, Exception? throws = null)
        {
            _name = name;
            _log = log;
            _throws = throws;
        }

        public List<Guid> CalledWith { get; } = new();

        public Task DeleteForTripAsync(Guid tripId, CancellationToken cancellationToken)
        {
            CalledWith.Add(tripId);
            _log.Add(_name);
            if (_throws is not null)
            {
                throw _throws;
            }

            return Task.CompletedTask;
        }
    }

    // F2.AC7
    [Fact]
    public async Task F2_AC7_CallsEachRegisteredDeleterOnceWithTripIdInRegistrationOrder()
    {
        // F2.AC7
        var log = new List<string>();
        var first = new FakeChildDeleter("first", log);
        var second = new FakeChildDeleter("second", log);
        var service = new TripDeletionService(new ITripChildDeleter[] { first, second });

        await service.DeleteChildrenAsync(TripA, CancellationToken.None);

        Assert.Equal(new[] { TripA }, first.CalledWith);
        Assert.Equal(new[] { TripA }, second.CalledWith);
        Assert.Equal(new[] { "first", "second" }, log);
    }

    // F2.AC7
    [Fact]
    public async Task F2_AC7_WithNoDeletersRegisteredCompletesWithoutThrowing()
    {
        // F2.AC7
        var service = new TripDeletionService(Array.Empty<ITripChildDeleter>());

        var exception = await Record.ExceptionAsync(() => service.DeleteChildrenAsync(TripA, CancellationToken.None));

        Assert.Null(exception);
    }

    // F2.AC7
    [Fact]
    public async Task F2_AC7_DeleterThatThrowsPropagatesAndLaterDeletersAreNotCalled()
    {
        // F2.AC7 (errors are not swallowed, so the handler's transaction rolls back)
        var log = new List<string>();
        var failing = new FakeChildDeleter("failing", log, new InvalidOperationException("delete failed"));
        var later = new FakeChildDeleter("later", log);
        var service = new TripDeletionService(new ITripChildDeleter[] { failing, later });

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.DeleteChildrenAsync(TripA, CancellationToken.None));

        Assert.Equal("delete failed", exception.Message);
        Assert.Equal(new[] { "failing" }, log);
        Assert.Empty(later.CalledWith);
    }

    // F2.AC7
    [Fact]
    public async Task F2_AC7_DeletingTripACallsEachDeleterWithTripAOnly()
    {
        // F2.AC7
        var log = new List<string>();
        var deleter = new FakeChildDeleter("only", log);
        var service = new TripDeletionService(new ITripChildDeleter[] { deleter });

        await service.DeleteChildrenAsync(TripA, CancellationToken.None);

        Assert.Equal(new[] { TripA }, deleter.CalledWith);
        Assert.DoesNotContain(TripB, deleter.CalledWith);
    }
}
